using SquashClash.Core.Rally;
using SquashClash.Runtime.Input;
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
        private VisualElement vsLayer,vsCard,vsLeft,vsRight;private Label vsYou,vsVersus,vsRivalLabel,vsStyleLabel;
        private TouchInputAdapter vsInput;
        private IVisualElementScheduledItem vsSwallowCompletion;
        private double vsShownAt,vsSwallowUntil;private bool vsVisible,vsSwallowing;private long vsLaunchId;
        // Read-out for the tests and the HUD: the plate is on screen right now.
        public bool VsPlateVisible=>vsVisible;
        // The plate takes touches only while its own phase lasts. HUD and director run in no fixed order, so for one frame the plate can still be up
        // after the phase left RivalReception; that stale plate must not swallow the first touch of the player's reception (GesturePreview.OverUi).
        public bool VsPlateBlocksTouch=>vsVisible&&rally!=null&&rally.Active&&rally.Phase==RallyPhase.RivalReception;
        private static float VsTotal=>RallyText.VsInSeconds+RallyText.VsHoldSeconds+RallyText.VsOutSeconds;
        private void BuildVsPlate(VisualElement top)
        {
            vsInput=app.GetComponent<TouchInputAdapter>();
            vsLayer=new VisualElement{name="vs-plate-layer",pickingMode=PickingMode.Position};vsLayer.AddToClassList("sc-vs-layer");vsLayer.style.display=DisplayStyle.None;top.Add(vsLayer);
            vsSwallowCompletion=vsLayer.schedule.Execute(EndVsSwallow);
            vsSwallowCompletion.Pause();
            vsLayer.RegisterCallback<PointerDownEvent>(_=>{CloseVsPlate(TouchReason());EndVsSwallow();});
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
            EndVsSwallow();
            vsStyleLabel.text=RallyText.VsStyle(rally.Style);
            vsShownAt=VsPlate.Now();vsVisible=true;vsSwallowing=false;ResetVsLayerBox();vsLaunchId=app.Host!=null?app.Host.LaunchId:0;
            vsCard.style.display=DisplayStyle.Flex;vsLayer.style.display=DisplayStyle.Flex;vsLayer.style.opacity=1;
            PlaceVsPlate();PaintVsPlate(0);
            app.UserEvents?.Menu("vs","shown");
        }
        private void CloseVsPlate(string reason)
        {
            if(!vsVisible)return;
            vsVisible=false;vsSwallowing=false;vsLayer.style.display=DisplayStyle.None;
            app.UserEvents?.Menu("vs",reason);
        }
        // GesturePreview.OverUi closes the plate in the Began frame. Claim that raw contact so a later UI action cannot hit the court or a control below it.
        // Keep the small shield for the rest of this panel pass, then retire it even if the panel would never have generated a PointerDown.
        // First of: the plate's age reached the total (timeout) or the touch (tapped), decided with the same clock as RefreshVsPlate (spec §1), because a
        // touch can arrive between the moment the age expired and the next refresh.
        private string TouchReason()=>VsPlate.Now()-vsShownAt>=VsTotal?"timeout":"tapped";
        // The layer keeps taking only the touch that closed the plate: a small box around that point (panel coordinates), so another finger or a control
        // elsewhere (for example «Seguir») is never captured while the delivery is pending.
        public void CloseVsPlateByTouch(Vector2 panelPoint)
        {
            if(!vsVisible)return;
            CloseVsPlate(TouchReason());
            vsCard.style.display=DisplayStyle.None;vsLayer.style.opacity=0;vsLayer.style.display=DisplayStyle.Flex;
            var local=vsLayer.parent!=null?vsLayer.parent.WorldToLocal(panelPoint):panelPoint;
            vsLayer.style.left=local.x-VsSwallowBox/2;vsLayer.style.top=local.y-VsSwallowBox/2;vsLayer.style.width=VsSwallowBox;vsLayer.style.height=VsSwallowBox;
            vsLayer.style.right=StyleKeyword.Auto;vsLayer.style.bottom=StyleKeyword.Auto;
            vsSwallowing=true;vsSwallowUntil=VsPlate.Now()+VsSwallowSeconds;
            if(vsInput?.ConsumeOrdinaryUiTouch()==true)vsSwallowCompletion.ExecuteLater(0);
        }
        private const double VsSwallowSeconds=0.5;
        private const float VsSwallowBox=64;
        private void ResetVsLayerBox(){vsLayer.style.left=StyleKeyword.Null;vsLayer.style.right=StyleKeyword.Null;vsLayer.style.bottom=StyleKeyword.Null;vsLayer.style.width=StyleKeyword.Null;vsLayer.style.height=StyleKeyword.Null;}
        private void EndVsSwallow(){vsSwallowCompletion.Pause();if(!vsSwallowing)return;vsSwallowing=false;vsLayer.style.display=DisplayStyle.None;ResetVsLayerBox();}
        // The phase leaves RivalReception inside the director's own call (the human's reception launches, or the point ends), so these close the plate
        // in that frame whatever the order of HUD.Update and RallyDirector.Update. RefreshVsPlate stays as the net for any other way out.
        private void OnVsHostLaunched(SquashClash.Core.Config.EffectiveConfig _){if(vsVisible&&app.Host.LaunchId!=vsLaunchId)CloseVsPlate("phase");}
        private void OnVsPointEnded(PointResult _){if(vsVisible)CloseVsPlate("phase");}
        // Every frame (from Refresh). The age is real time, Now()-shownAt, never a sum of the HUD's clipped dt.
        private void RefreshVsPlate()
        {
            if(vsSwallowing&&VsPlate.Now()>=vsSwallowUntil)EndVsSwallow();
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
        }
    }
}
