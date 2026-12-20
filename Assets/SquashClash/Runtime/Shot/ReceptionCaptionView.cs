using SquashClash.Core.Localization;
using SquashClash.Core.Shot;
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
    public sealed class ReceptionCaptionView : MonoBehaviour
    {
        public static string BounceText=>ReceptionRule.White;
        private const float Gap=.05f,Side=8,FallbackHalfWidth=60;
        private ShotController controller;private TimingRingView ring;private VisualElement root;private Label label;
        private RallyDirector rally;
        public string Text=>IsShown ? label.text : BounceText;
        public bool IsShown {get;private set;}
        // RED stub: the rhythm guide's read-outs, no behaviour yet.
        public bool GuideShown=>false;
        public RhythmStep GuideStep=>(RhythmStep)(-1);
        public int GuideDots=>-1;
        public string GuideText=>null;
        public bool GuideSideRight=>false;
        public bool GuideCompact=>false;
        public void Initialize(AppBootstrap app,ShotController controller,TimingRingView ring)
        {
            if(this.controller!=null)return;this.controller=controller;this.ring=ring;
            root=app.GetComponent<UIDocument>().rootVisualElement;
            label=new Label(BounceText){name="ring-caption",pickingMode=PickingMode.Ignore};label.AddToClassList("sc-ring-caption");
            label.style.display=DisplayStyle.None;root.Add(label);
        }
        // Keep the white serve reminder. In assisted play show the side of the visible opportunity,
        // using the drawn hand only for the label. Neither the plan nor the stroke is mirrored.
        public void Tick()
        {
            if(controller==null||label==null)return;
            if(rally==null)rally=GetComponent<RallyDirector>();
            bool volley=ring.Tint==ShotController.VolleyTint;
            bool reminder=controller.ServeReception&&!volley;
            bool assisted=rally!=null&&rally.AssistedReception;
            IsShown=ring.Visible&&(reminder||assisted);
            label.style.display=IsShown?DisplayStyle.Flex:DisplayStyle.None;
            if(!IsShown)return;
            if(assisted)
            {
                var plan=volley?controller.Volley.Plan:controller.Plan;
                bool drive=(plan.Side==StrokeSide.Drive)!=Handedness.Left;
                string side=Loc.Get(drive?"trait.forehand":"trait.backhand");
                label.text=reminder?side+"\n"+BounceText:side;
            }
            else label.text=BounceText;
            Place();
        }
        private void LateUpdate()=>Tick();
        private void Place()
        {
            var camera=UnityEngine.Camera.main;float panelW=root.layout.width,panelH=root.layout.height;
            if(camera==null||float.IsNaN(panelW)||float.IsNaN(panelH)||panelW<=0||panelH<=0||Screen.width<=0||Screen.height<=0)return;
            var top=ring.CuePosition+camera.transform.up*(TimingRingView.OuterRadius+Gap);
            var screen=camera.WorldToScreenPoint(top);if(screen.z<=0)return;
            float half=label.resolvedStyle.width;half=float.IsNaN(half)||half<=0?FallbackHalfWidth:half/2;
            float x=Mathf.Clamp(screen.x/Screen.width*panelW,half+Side,Mathf.Max(half+Side,panelW-half-Side));
            label.style.left=x;label.style.top=(Screen.height-screen.y)/Screen.height*panelH;
            label.style.translate=new Translate(Length.Percent(-50),Length.Percent(-100));
        }
        private void OnDestroy()=>label?.RemoveFromHierarchy();
    }
}
