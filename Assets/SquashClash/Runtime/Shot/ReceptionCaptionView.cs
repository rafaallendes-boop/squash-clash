using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Shot
{
    // The white-ring half of the rule («Anillo blanco: espera el bote y golpea.», ReceptionRule.White), on the white (bounce) ring of the human's reception of the rival's serve (PO, 23 nov). Pure view: it reads the
    // ring and the controller and never touches a clock, a timing window, a contact or the ball. Its look lives in Visual/Hud.uss
    // (.sc-ring-caption): a small glass pill above the ring's outer circle, kept inside the panel.
    // With «Golpe asistido» on, the rhythm guide (spec 2026-12-20-assisted-rhythm-guide.md) takes the pill's place: three phase dots,
    // the verb of the step (Apunta / Espera el bote / Carga / ¡Suelta!) and a side accent. It is built the first time it is needed and
    // sits in the panel only while it shows, so with the assist off (from the start, or switched off after use) the panel holds exactly
    // what it held before.
    public sealed class ReceptionCaptionView : MonoBehaviour
    {
        public static string BounceText=>ReceptionRule.White;
        private const float Gap=.05f,Side=8,FallbackHalfWidth=60;
        private static readonly string[] StepClasses={"sc-rhythm--aim","sc-rhythm--wait","sc-rhythm--charge","sc-rhythm--release"};
        private AppBootstrap app;private ShotController controller;private TimingRingView ring;private VisualElement root;private Label label;
        private RallyDirector rally;private GesturePreview preview;private AssistedCoach coach;
        private VisualElement guide;private readonly VisualElement[] dots=new VisualElement[3];private Label verb;private int painted=-1;
        private System.Func<long,bool> historyHolds;private readonly Trajectory authoritative=new Trajectory();private Trajectory authoritativeFrom;private long authoritativeStep=-1;private int authoritativeContacts=-1;
        public string Text=>GuideShown?GuideText:BounceText;
        public bool IsShown {get;private set;}
        // The guide as last drawn: whether it shows, its step, how many dots are lit, the verb ("" when compact hides it), the side.
        public bool GuideShown {get;private set;}
        public RhythmStep GuideStep {get;private set;}
        public int GuideDots=>GuideShown?RhythmGuide.Dots(GuideStep):0;
        public string GuideText {get;private set;}="";
        public bool GuideSideRight {get;private set;}
        public bool GuideCompact {get;private set;}
        public void Initialize(AppBootstrap app,ShotController controller,TimingRingView ring)
        {
            if(this.controller!=null)return;this.app=app;this.controller=controller;this.ring=ring;
            root=app.GetComponent<UIDocument>().rootVisualElement;
            label=new Label(BounceText){name="ring-caption",pickingMode=PickingMode.Ignore};label.AddToClassList("sc-ring-caption");
            label.style.display=DisplayStyle.None;root.Add(label);
        }
        // Off: the white serve reminder only, as before. On: the guide replaces it (its first step says «Espera el bote» there).
        public void Tick()
        {
            if(controller==null||label==null)return;
            if(rally==null)rally=GetComponent<RallyDirector>();
            bool volley=ring.Tint==ShotController.VolleyTint;
            bool assisted=rally!=null&&rally.AssistedReception;
            bool reminder=!assisted&&controller.ServeReception&&!volley;
            IsShown=ring.Visible&&(reminder||assisted);
            bool showReminder=ring.Visible&&reminder;
            label.style.display=showReminder?DisplayStyle.Flex:DisplayStyle.None;
            if(showReminder){label.text=BounceText;Place(label);}
            GuideShown=ring.Visible&&assisted;
            // Hidden is out of the tree, not display: none (spec §1, C2).
            if(GuideShown)TickGuide(volley);else guide?.RemoveFromHierarchy();
        }
        private void TickGuide(bool volley)
        {
            if(preview==null)preview=GetComponent<GesturePreview>();
            if(coach==null)coach=GetComponent<AssistedCoach>();
            var clock=app.Host.ClockMap;double now=app.Host.ObservedRealTime;
            // What a release now would get, read as the stroke reads it (ShotController.Process): the volley only as offered there (by
            // touch, once a touch chose it), the opportunity by the compensated instant against the split, then the contract's window on
            // the authoritative trajectory, and last the history the controller plays a past contact from (history-expired otherwise).
            // The ring's colour only tells which ring is drawn.
            var offered=controller.VolleyChoiceByTouch&&!controller.VolleyCommitted?VolleyOpportunity.None("not-chosen"):controller.Volley;
            if(historyHolds==null)historyHolds=step=>app.Host.TryGetHistoricalState(step,out _);
            bool open=RhythmGuide.ReleaseOpen(now,controller.Presented,offered.Exists?controller.VolleyPresented:null,offered,clock,Authoritative(),
                controller.Snapshot.Timing,controller.ServeReceptionEarlyMs,app.Host.Current.Step,historyHolds,out var used);
            var plan=used==Opportunity.Volley?controller.Volley.Plan:controller.Plan;
            bool waitBounce=!volley&&used==Opportunity.Bounce&&rally.AssistedBounceFirst&&BounceAhead(now);
            GuideStep=RhythmGuide.StepFor(waitBounce,preview!=null&&preview.Active,open);
            GuideCompact=coach!=null&&coach.Compact;
            // The side as #260 named it, drawn rather than written: drive on the right, backhand on the left, for the drawn hand.
            GuideSideRight=(plan.Side==StrokeSide.Drive)!=Handedness.Left;
            bool word=!GuideCompact||GuideStep==RhythmStep.Release;
            GuideText=word?Loc.Get(RhythmGuide.TextKey(GuideStep)):"";
            EnsureGuide();
            if(guide.parent==null){root.Add(guide);painted=-1;}
            int key=(int)GuideStep|(GuideCompact?8:0)|(GuideSideRight?16:0)|((int)Loc.Current<<5);
            if(key!=painted)
            {
                painted=key;
                for(int i=0;i<StepClasses.Length;i++)guide.EnableInClassList(StepClasses[i],i==(int)GuideStep);
                guide.EnableInClassList("sc-rhythm--compact",GuideCompact);
                guide.EnableInClassList("sc-rhythm--right",GuideSideRight);guide.EnableInClassList("sc-rhythm--left",!GuideSideRight);
                int lit=RhythmGuide.Dots(GuideStep);
                for(int i=0;i<dots.Length;i++)dots[i].EnableInClassList("sc-rhythm-dot--on",i<lit);
                verb.text=GuideText;verb.style.display=word?DisplayStyle.Flex:DisplayStyle.None;
            }
            Place(guide);
        }
        private void EnsureGuide()
        {
            if(guide!=null)return;
            guide=new VisualElement{name="rhythm-guide",pickingMode=PickingMode.Ignore};guide.AddToClassList("sc-rhythm");
            var row=new VisualElement{name="rhythm-guide-dots",pickingMode=PickingMode.Ignore};row.AddToClassList("sc-rhythm-dots");guide.Add(row);
            for(int i=0;i<dots.Length;i++)
            {
                dots[i]=new VisualElement{name="rhythm-guide-dot",pickingMode=PickingMode.Ignore};
                dots[i].AddToClassList("sc-rhythm-dot");dots[i].AddToClassList("sc-rhythm-dot--"+(i+1));row.Add(dots[i]);
            }
            verb=new Label{name="rhythm-guide-verb",pickingMode=PickingMode.Ignore};verb.AddToClassList("sc-rhythm-verb");guide.Add(verb);
        }
        // The trajectory the stroke judges against, built as ShotController builds it at each release: the history where it exists and
        // the prediction ahead, the canonical contacts and the predicted ones still to come. Rebuilt in place when the step, the
        // prediction or the canonical contacts change, so drawing the guide allocates nothing per frame.
        private Trajectory Authoritative()
        {
            var host=app.Host;var prediction=host.Prediction;long current=host.Current.Step;int canonical=host.CanonicalContacts.Count;
            if(ReferenceEquals(prediction,authoritativeFrom)&&current==authoritativeStep&&canonical==authoritativeContacts)return authoritative;
            authoritativeFrom=prediction;authoritativeStep=current;authoritativeContacts=canonical;
            authoritative.States.Clear();authoritative.Contacts.Clear();
            if(prediction==null)return authoritative;
            foreach(var predicted in prediction.States)authoritative.States.Add(host.TryGetHistoricalState(predicted.Step,out var actual)?actual:predicted);
            authoritative.Contacts.AddRange(host.CanonicalContacts);
            foreach(var e in prediction.Contacts)if(e.Step>current)authoritative.Contacts.Add(e);
            authoritative.Exit=prediction.Exit;return authoritative;
        }
        // The bounce still to come (spec §2): the first floor contact of the prediction, taken to the real clock with ClockMap at its
        // fractional instant, as the launch metrics read it. A bounce the rules already counted is never ahead.
        private bool BounceAhead(double now)
        {
            if(rally.Rules.FloorBounces>0)return false;
            var host=app.Host;
            if(host.Prediction!=null)
                foreach(var e in host.Prediction.Contacts)
                    if(e.Surface==SurfaceId.Floor&&!e.Persistent)
                        return host.ClockMap.TrySimToReal(e.Step-1,e.TimeInStep*app.Clock.StepHz,out double bounce)&&now<bounce;
            return true;
        }
        private void LateUpdate()=>Tick();
        private void Place(VisualElement element)
        {
            var camera=UnityEngine.Camera.main;float panelW=root.layout.width,panelH=root.layout.height;
            if(camera==null||float.IsNaN(panelW)||float.IsNaN(panelH)||panelW<=0||panelH<=0)return;
            var top=ring.CuePosition+camera.transform.up*(TimingRingView.OuterRadius+Gap);
            // Through the camera's viewport, as the serve guide projects (RallyHud): the same point on a phone, where the camera fills the
            // screen, and also right when the camera draws into a texture of another size (device tests and captures).
            var point=camera.WorldToViewportPoint(top);if(point.z<=0)return;var viewport=camera.rect;
            float half=element.resolvedStyle.width;half=float.IsNaN(half)||half<=0?FallbackHalfWidth:half/2;
            float x=Mathf.Clamp((viewport.x+point.x*viewport.width)*panelW,half+Side,Mathf.Max(half+Side,panelW-half-Side));
            element.style.left=x;element.style.top=(1-viewport.y-point.y*viewport.height)*panelH;
            element.style.translate=new Translate(Length.Percent(-50),Length.Percent(-100));
        }
        private void OnDestroy(){label?.RemoveFromHierarchy();guide?.RemoveFromHierarchy();}
    }
}
