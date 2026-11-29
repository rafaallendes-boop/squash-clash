using SquashClash.Core.Rally;
using UnityEngine;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Rally
{
    // Front 4 «vs» plate (spec 2026-11-22-front-4-vs-plate): «TÚ vs RIVAL» with the rival's style, over the first serve's flight.
    // VIEW ONLY: it pauses nothing, delays nothing and reads or writes no game state; it only reads the phase and the pause flag.
    // Closes on the first of: its age reaching the total (timeout), a tap on the layer (tapped), the phase leaving RivalReception (phase)
    // or the player pausing (pause); each logs exactly one closing line. Tap, phase and pause hide it with no exit animation.
    public sealed partial class RallyHud
    {
        public const float VsPlateHeight=64,VsPlateMargin=8,VsPlateGap=6;
        private static readonly float[] VsStyleSizes={34,28,26,24,20};
        private VisualElement vsLayer,vsCard,vsLeft,vsRight;private Label vsYou,vsVersus,vsRivalLabel,vsStyleLabel;
        private double vsShownAt;private bool vsVisible;private float vsStyleSize=34;
        // Read-out for the tests and the HUD: the plate is on screen right now.
        public bool VsPlateVisible=>vsVisible;
        private static float VsTotal=>RallyText.VsInSeconds+RallyText.VsHoldSeconds+RallyText.VsOutSeconds;
        private void BuildVsPlate(VisualElement top)
        {
            vsLayer=new VisualElement{name="vs-plate-layer",pickingMode=PickingMode.Position};vsLayer.AddToClassList("sc-vs-layer");vsLayer.style.display=DisplayStyle.None;top.Add(vsLayer);
            vsLayer.RegisterCallback<PointerDownEvent>(_=>CloseVsPlate("tapped"));
            vsCard=new VisualElement{name="vs-plate-card",pickingMode=PickingMode.Ignore};vsCard.AddToClassList("sc-vs-card");vsLayer.Add(vsCard);
            vsLeft=new VisualElement{name="vs-plate-left",pickingMode=PickingMode.Ignore};vsLeft.AddToClassList("sc-vs-half");vsLeft.AddToClassList("sc-vs-half--human");vsCard.Add(vsLeft);
            vsYou=Text(RallyText.VsYou,"sc-vs-you");vsYou.name="vs-plate-you";vsLeft.Add(vsYou);
            vsVersus=Text(RallyText.VsVersus,"sc-vs-versus");vsVersus.name="vs-plate-versus";vsLeft.Add(vsVersus);
            vsRight=new VisualElement{name="vs-plate-right",pickingMode=PickingMode.Ignore};vsRight.AddToClassList("sc-vs-half");vsRight.AddToClassList("sc-vs-half--rival");vsCard.Add(vsRight);
            vsRivalLabel=Text(RallyText.VsRival,"sc-vs-rival-label");vsRivalLabel.name="vs-plate-rival-label";vsRight.Add(vsRivalLabel);
            vsStyleLabel=Text("","sc-vs-style");vsStyleLabel.name="vs-plate-style";vsRight.Add(vsStyleLabel);
            var line=new VisualElement{name="vs-plate-line",pickingMode=PickingMode.Ignore};line.AddToClassList("sc-vs-line");vsCard.Add(line);
        }
        // Called by FirstRunFlow.StartMatch only: a match started from the menu, in the frame its first serve is in flight to the rival.
        public void ShowVsPlate()
        {
            if(!VsPlateOn||vsLayer==null||vsVisible||rally==null||!rally.Active||rally.Match==null||rally.Phase!=RallyPhase.RivalReception)return;
            vsStyleLabel.text=RallyText.VsStyle(rally.Style);
            vsShownAt=VsPlate.Now();vsVisible=true;vsStyleSize=-1;
            vsLayer.style.display=DisplayStyle.Flex;vsLayer.style.opacity=1;
            PlaceVsPlate();PaintVsPlate(0);
            app.UserEvents?.Menu("vs","shown");
        }
        private void CloseVsPlate(string reason)
        {
            if(!vsVisible)return;
            vsVisible=false;vsLayer.style.display=DisplayStyle.None;
            app.UserEvents?.Menu("vs",reason);
        }
        // Every frame (from Refresh). The age is real time, Now()-shownAt, never a sum of the HUD's clipped dt.
        private void RefreshVsPlate()
        {
            if(!vsVisible)return;
            if(app.Clock!=null&&app.Clock.Paused){CloseVsPlate("pause");return;}
            if(!rally.Active||rally.Phase!=RallyPhase.RivalReception){CloseVsPlate("phase");return;}
            double age=VsPlate.Now()-vsShownAt;
            if(age>=VsTotal){CloseVsPlate("timeout");return;}
            PlaceVsPlate();PaintVsPlate((float)age);
        }
        // In: the halves slide in from opposite edges and meet on the line. Hold. Out: the whole plate fades.
        private void PaintVsPlate(float age)
        {
            float k=Ease(age/RallyText.VsInSeconds),span=float.IsNaN(vsCard.layout.width)||vsCard.layout.width<=0?240:vsCard.layout.width/2;
            vsLeft.style.translate=new Translate(-(1-k)*span,0);vsRight.style.translate=new Translate((1-k)*span,0);
            float outAge=age-RallyText.VsInSeconds-RallyText.VsHoldSeconds;
            vsLayer.style.opacity=outAge>0?1-Mathf.Clamp01(outAge/RallyText.VsOutSeconds):1;
        }
        // Under the header; the card in the band under the court like the shot note (CourtBottomEdge), or on the safe bottom edge when the band is too short.
        private void PlaceVsPlate()
        {
            var parent=vsLayer.parent;
            if(parent==null||header==null||float.IsNaN(header.worldBound.yMax)||float.IsNaN(parent.worldBound.yMin))return;
            vsLayer.style.top=header.worldBound.yMax-parent.worldBound.yMin;
            var safe=serveGuideSafeArea;float left=safe!=null?safe.Left:0,right=safe!=null?safe.Right:0,safeBottom=safe!=null?safe.Bottom:0;
            float panelWidth=parent.layout.width;
            if(float.IsNaN(panelWidth)||panelWidth<=0)return;
            vsCard.style.left=left+VsPlateMargin;vsCard.style.right=right+VsPlateMargin;
            if(noteView==null)noteView=app.GetComponent<SquashClash.Runtime.Shot.ShotController>()?.GetComponent<SquashClash.Runtime.Shot.ShotNoteView>();
            float floor=noteView!=null&&noteView.Floor>0?noteView.Floor:safeBottom;
            float edge=noteView!=null?noteView.CourtBottomEdge():float.NaN;
            float bottom=float.IsNaN(edge)||edge-floor<VsPlateHeight+2*VsPlateGap?floor+VsPlateGap:floor+(edge-floor-VsPlateHeight)/2;
            float layerHeight=vsLayer.layout.height;
            if(!float.IsNaN(layerHeight)&&layerHeight>0)bottom=Mathf.Min(bottom,Mathf.Max(floor,layerHeight-VsPlateHeight));
            vsCard.style.bottom=Mathf.Max(floor,bottom);
            // The style name keeps 34 when it fits its half, and steps down the type scale otherwise (never wrapped, never cut).
            float half=(panelWidth-left-right-2*VsPlateMargin)/2-28;
            // Measured width at the size now drawn, scaled linearly to each candidate (text width is proportional to the font size).
            float current=vsStyleLabel.resolvedStyle.fontSize;if(float.IsNaN(current)||current<=0)current=34;
            float measured=vsStyleLabel.MeasureTextSize(vsStyleLabel.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x;
            float per=float.IsNaN(measured)||measured<=0?vsStyleLabel.text.Length*.6f:measured/current;
            float size=34;foreach(var candidate in VsStyleSizes){size=candidate;if(per*candidate<=half)break;}
            if(!Mathf.Approximately(size,vsStyleSize)){vsStyleSize=size;vsStyleLabel.style.fontSize=size;}
        }
    }
}
