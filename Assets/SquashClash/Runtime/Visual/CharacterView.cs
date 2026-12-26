using System.Collections.Generic;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Titan;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using UnityEngine;
namespace SquashClash.Runtime.Visual
{
    // Art pass: the drawn player. A figure of simple vertex-coloured parts posed in code every frame (two-bone IK for
    // legs and arms). It only reads state: the transform gameplay places, the rally bodies (velocity, phase), the swing
    // view's racket path, the gesture preview (how far the pull is), the stroke effects (result and power) and the
    // rival's swing event. It owns no gameplay state, colliders, rigs or Animator.
    // Feel pass: the body turns toward where it runs, backpedals with short steps, leans into accelerations, takes a
    // split step when the opponent hits, winds up and follows through in proportion to power, and both players have an
    // elbow and a racket that shows its face to the camera. E1 adds hand-specific preparation and follow-through;
    // the human's drawn head matches SwingView throughout the approved contact window. SwingView is read-only.
    // SP-94 mobility (MobilityPose): the split step lands low and wide, the body prepares while it still runs to
    // the ball, a stroke near the front wall becomes a lunge, and the way back to the T eases out of it. The human's
    // racket head still follows SwingView (E1); its early preparation shows in the shoulders, elbow and free arm.
    public sealed partial class CharacterView : MonoBehaviour
    {
        public struct Palette { public Color Shirt,Accent,Shorts,Hair,Skin,Shoes,Socks; }
        public static Palette HumanPalette => AthleteModel.Kit(AthleteModel.AllRound);
        public static Palette RivalPalette => AthleteModel.Kit(AthleteModel.Finisher, away: true);
        public string ProfileId { get; private set; }
        private bool portrait;

        // An animation choice, never a shot command. The human's order does not have a
        // drop/lob enum: read the wall target and power, then confirm on actual delivery.
        public enum StrokeShape { Drive, Lob, Drop, Volley }
        public StrokeShape Shape { get; private set; }
        private float load, extension;
        private static StrokeShape HumanShape(bool volley, float height, float power)
        {
            if (volley) return StrokeShape.Volley;
            if (height >= 2.8f) return StrokeShape.Lob;
            return height <= 1.25f && power < .36f ? StrokeShape.Drop : StrokeShape.Drive;
        }

        private StrokeShape RivalShape(bool volley)
        {
            if (volley) return StrokeShape.Volley;
            if (rally == null || !rally.Active) return StrokeShape.Drive;
            var intention = rally.RivalVisualIntent;
            if (!intention.Swing || intention.Option.Line == ShotLine.Boast) return StrokeShape.Drive;
            if (intention.Option.Line == ShotLine.Drop) return StrokeShape.Drop;
            return intention.Option.Height == ShotHeight.High ? StrokeShape.Lob : StrokeShape.Drive;
        }

        private static float Stretch(Vector3 at)
        {
            // Deep or low contacts need a longer plant. Only the hip and feet of the model move.
            return Mathf.Clamp01(Mathf.Max((new Vector2(at.x, at.z).magnitude - .54f) * 2.4f, (.8f - at.y) * 1.7f));
        }
        public const int TrailPoints=8;
        public const float ContactHalfWindow=.060f;
        private const float ContactWindowEnd=SwingView.ReachSeconds+ContactHalfWindow;
        // A longer ease lowers the geometric speed peak; this is a duration, not a velocity clamp.
        private const float HumanFollowSeconds=.28f;
        private const float HumanFollowSpeed=7.8f;
        // Return during SwingView's existing hold, ending with its 540 ms Impact: the finish is held long enough to be seen.
        private const float HumanReturnStart=.34f,HumanReturnSeconds=.20f;
        public const float SplitStepSeconds=.24f,TrailFadeSeconds=.14f,MaxFootSwing=.26f,MaxStride=1.5f;
        private const float Thigh=.40f,Shin=.40f,UpperArm=.27f,Forearm=.26f,HipHeight=.80f,GripBack=.32f,CentreHeight=.9f;
        private static readonly Vector3 RacketScale=new Vector3(.22f,.03f,.30f),ToCamera=new Vector3(0,.55f,.83f);
        private static readonly Color HumanTrail=new Color(1f,.90f,.35f),RivalTrail=new Color(.45f,.98f,.90f),PerfectTrail=new Color(1f,.80f,.16f),MissTrail=new Color(.62f,.66f,.72f);
        private readonly List<Mesh> meshes=new List<Mesh>();
        private readonly Transform[] thigh=new Transform[2],shin=new Transform[2],shoe=new Transform[2],upper=new Transform[2],lower=new Transform[2];
        private readonly Vector3[] trailPoints=new Vector3[TrailPoints];
        private Transform torso,head,racket;private LineRenderer trail;private Material trailMaterial;
        private bool human,built,hasLast,swingHidden,trailLive;
        private Vector2 lastPosition,direction=new Vector2(0,-1),lastVelocity,accelLean;
        private float freeTuck,freeOpen,runPhase,move,yaw,crouch=.04f,idle,headYaw,swingClock=-1,racketSign=1,backpedal,wind,strokeClock=-1,strokePower=.5f,trailAlpha,footSwing;
        private StrokeKind strokeKind;private int seenHuman,seenRival;
        private Vector3 racketPosition,shoulderRacket,contactExit;private bool met;
        private float contactAge=-1;private bool firstContactFrame,awaitingDelivery;private Vector3 deliveredAt;
        private long acceptedLaunch;private string acceptedAttempt;
        private RallyDirector rally;private SwingView swing;private AppBootstrap app;private StrokeFx fx;private GesturePreview preview;private ShotController controller;private BallSimulationHost host;
        private int lookup;private bool subscribed;
        public bool IsHuman=>human;
        public float RunPhase=>runPhase;
        public float Move=>move;
        public float RacketSign=>racketSign;
        // How this player takes the end of the point (PointReactionPose): above 0 it won it, below 0 it lost it.
        public float Mood{private get;set;}
        public bool Swinging=>human&&swing!=null?swing.Phase!=SwingPhase.Idle:swingClock>=0;
        public Vector3 RacketLocalPosition=>racketPosition+Apart;
        // Feel-pass read-outs for the tests.
        public float Yaw=>AthleteMotion.Enabled&&!portrait?motion.ChestYaw:yaw;
        public float Backpedal=>backpedal;
        public float FootSwing=>footSwing;
        public float WindUp=>wind;
        // Rival volley pose (2026-11-20): the drawn rival volleyed (short backswing, contact at the planned height, punch follow-through).
        public bool VolleyPose {get;private set;}
        public bool HighVolley=>VolleyPose&&volleyHeight>=SwingView.HighVolleyFrom;
        public float VolleyHeight=>volleyHeight;
        public bool VolleyArmed {get;private set;}
        private float volleyHeight,armedHeight;
        // Short backswing (over the shoulder when high, open at mid height when low), contact at the planned height, short punch after it.
        private static Vector3 VolleyBackPose(float s,bool high)=>high?new Vector3(s*.40f,1.75f,.20f):new Vector3(s*.45f,1.15f,.25f);
        private static Vector3 VolleyContactPose(float s,float height)=>new Vector3(s*.62f,Mathf.Clamp(height,.55f,1.95f),-.40f);
        private static Vector3 VolleyFollowPose(float s,float height)=>new Vector3(-s*.12f,Mathf.Clamp(height,.55f,1.95f)+.05f,-.62f);
        public const float VolleySwingSeconds=.4f;
        public bool SplitStepping=>mobility.SplitStepping;
        // SP-94 mobility read-outs (view only): the curve weights and where the hip and the feet are drawn (figure space).
        private readonly MobilityPose mobility=new MobilityPose();
        // Titan Motion (view only): feet planted on the court, weight, and a stroke prepared for the contact the rally has already fixed.
        private readonly AthleteMotion motion=new AthleteMotion();private readonly RootPath path=new RootPath();
        private StrokeCue cue;private Vector3 swingFrom,swingAt,racketAxis,axisAt;private float racketSinks,sunkFrom;private bool downswing,swingRound,swingHit,homing;private RoundTheBody swingBody;private PlayerBody carriedBody;
        private static readonly Vector3 ShadowRest=new Vector3(0,.004f,.03f);private Transform shadow;private Transform[] parts;
        public AthleteMotion Motion=>motion;
        public StrokeCue Stroke=>cue;
        public float EarlyPrep=>mobility.EarlyPrep;
        public float Lunge=>mobility.Lunge;
        public float Recover=>mobility.Recover;
        public float SplitOpen=>mobility.SplitOpen;
        public Vector3 HipLocal=>torso.localPosition;
        public Vector3 ShoeLocal(int index)=>shoe[index].localPosition;
        public Vector3 LeadFootLocal=>shoe[AthleteMotion.Enabled?motion.LeadFoot:racketSign<0?0:1].localPosition;
        public float StanceWidth=>Mathf.Abs(shoe[1].localPosition.x-shoe[0].localPosition.x);
        // The opponent's contact: the same split step the rally events start.
        public void TriggerSplitStep(){mobility.TriggerSplit();motion.Feet.Hop();}
        public bool TrailVisible=>trail!=null&&trail.enabled;
        public float StrokePower=>strokePower;
        // The end of the stroke as drawn in this frame (FollowThroughPose). Yaw stays the turn the figure always had: the trunk may show up to 12 degrees more.
        public FollowThrough Follow {get;private set;}
        // Fatigue feel, section 3: how tired the figure looks (0..1, smoothed); view only.
        public float Tired=>tired;
        private float tired;
        // Device robustness read-outs: which of the player's own hands holds the racket (-1 left, +1 right) and how far
        // the wrist is from the grip. The player faces the front wall and +x is the left wall (AX-1), so the left hand
        // is the arm on +x (the parts whose names end in "R" are named after the sign of x, not after the player's side).
        public int RacketHand {get;private set;}=-1;
        public float GripGap {get;private set;}
        // The portrait has no scene dependencies, listeners or paused-game clock. The selector
        // can keep its camera, layers and render target while the athlete changes underneath.
        public void InitializePortrait(string profileId, bool away = false)
        {
            if (built) return;
            portrait = true;
            ProfileId = AthleteModel.KnownId(profileId);
            Initialize(!away, AthleteModel.Kit(ProfileId, away));
        }

        // A Titan worn over the profile; null draws the profile's own look. ProfileId, and so the pose, is untouched.
        private TitanLook titan;
        // What the meshes show now. The version tells a reader that they changed even when ProfileId did not.
        internal AthleteLook Look { get; private set; }
        internal int LookVersion { get; private set; }
        private Color paintedFrame,paintedSkin;
        private static readonly Color RacketStrings = new Color(1, .95f, .82f);

        private Mesh RacketMesh(AthleteModel model)
        {
            var mesh = VisualKit.TeardropRacket("Figure racket", Look.Frame, VisualKit.Ink, RacketStrings);
            if (hands && loose == null) model.Fist(mesh, RacketScale, GripBack);
            paintedFrame = Look.Frame; paintedSkin = Look.Kit.Skin;
            return mesh;
        }

        // The forearms: 0 and 1 end in the open hand of that side, 2 in the hand on the racket. With the hands switched off all of them are the last one.
        private readonly Mesh[] forearms = new Mesh[3];
        private bool hands;
        private int holding = -1;
        // Which arm holds the racket: 0 is the one on -x, the player's right.
        internal void HoldWith(int arm)
        {
            if (holding == arm) return;
            holding = arm;
            for (int i = 0; i < 2; i++) lower[i].GetComponent<MeshFilter>().sharedMesh = forearms[hands && i != arm ? i : 2];
        }

        // For a pose that spins the racket: the hand goes from the racket to the forearm, in the place where it is now, and the racket turns inside.
        internal void LetTheRacketTurn()
        {
            if (!hands || loose != null) return;
            var model = new AthleteModel(Look); var arm = lower[holding];
            loose = Own(new Mesh { name = "Athlete forearm with its hand" });
            model.ClosedArm(loose, RacketScale, GripBack, arm.worldToLocalMatrix * racket.localToWorldMatrix);
            arm.GetComponent<MeshFilter>().sharedMesh = loose;
            racket.GetComponent<MeshFilter>().sharedMesh = Own(RacketMesh(model));
        }
        private Mesh loose;

        internal void SetTitan(TitanLook look)
        {
            // Nothing worn and nothing to wear: the figure is left as it was drawn.
            if (titan == null && look == null) return;
            titan = look;
            if (!built) return;
            Dress(AthleteLook.Of(ProfileId, away: !human));
            if (portrait) Animate(0);
        }

        internal void InitializePortrait(string profileId, TitanLook look)
        {
            if (built) return;
            titan = look;
            InitializePortrait(profileId);
        }

        public void SetProfile(string profileId)
        {
            string id = AthleteModel.KnownId(profileId);
            if (!built || ProfileId == id) return;
            ProfileId = id;
            Dress(AthleteLook.Of(id, away: !human));
            if (portrait) Animate(0);
        }

        private void Dress(AthleteLook profile)
        {
            Look = titan != null ? AthleteLook.Of(titan) : profile;
            LookVersion++;
            var model = new AthleteModel(Look);
            // Left and right share the same geometry. Refill in place for any live replay clones.
            Mesh Geometry(Transform part) => part.GetComponent<MeshFilter>().sharedMesh;
            model.Head(Geometry(head));
            model.Jersey(Geometry(torso));
            model.Thigh(Geometry(thigh[0]));
            model.Shin(Geometry(shin[0]));
            model.Shoe(Geometry(shoe[0]));
            model.Sleeve(Geometry(upper[0]));
            if (hands)
            {
                model.GripArm(forearms[2]);
                for (int i = 0; i < 2; i++) model.OpenArm(forearms[i], i == 0 ? -1 : 1);
            }
            else model.Forearm(forearms[2]);
            // Only the colours of the racket change, and on its own mesh: the replay copies share it.
            if (racket == null || paintedFrame == Look.Frame && paintedSkin == Look.Kit.Skin) return;
            var painted = RacketMesh(model);
            var colours = new List<Color>();
            painted.GetColors(colours);
            Geometry(racket).SetColors(colours);
            Destroy(painted);
        }

        public void Initialize(bool isHuman,Palette palette)
        {
            if(built)return;built=true;human=isHuman;
            ProfileId ??= isHuman ? AthleteModel.AllRound : AthleteModel.Finisher;
            transform.localPosition=new Vector3(0,-CentreHeight,0);
            var toon=portrait?VisualKit.ToonStudio:VisualKit.Toon;
            Mesh Piece(string label) => Own(new Mesh { name = "Athlete " + label });
            torso = VisualKit.Part("Torso", transform, Piece("jersey"), toon).transform;
            head = VisualKit.Part("Head", transform, Piece("face"), toon).transform;
            var thighMesh = Piece("shorts");
            var shinMesh = Piece("socks");
            var upperMesh = Piece("sleeve");
            hands = AthleteModel.Hands;
            forearms[2] = Piece("wrist tape");
            if (hands) for (int i = 0; i < 2; i++) forearms[i] = Piece("open hand");
            var shoeMesh = Piece("trainer");
            for(int i=0;i<2;i++)
            {
                string side=i==0?"L":"R";
                thigh[i]=VisualKit.Part("Thigh"+side,transform,thighMesh,toon).transform;shin[i]=VisualKit.Part("Shin"+side,transform,shinMesh,toon).transform;
                shoe[i]=VisualKit.Part("Shoe"+side,transform,shoeMesh,toon).transform;
                upper[i]=VisualKit.Part("UpperArm"+side,transform,upperMesh,toon).transform;lower[i]=VisualKit.Part("Forearm"+side,transform,forearms[2],toon).transform;
            }
            HoldWith(0);
            Dress(AthleteLook.Of(ProfileId, away: !isHuman).WithKit(palette));
            // SP-97: the figure's own teardrop racket. SwingView keeps VisualKit.Racket (hidden), and the head still follows its path (E1).
            racket=VisualKit.Part("Racket",transform,Own(RacketMesh(new AthleteModel(Look))),toon).transform;
            racket.localScale=RacketScale;
            // On a court there is a floor to take their silhouette.
            if(!portrait){var both=new[]{toon,VisualKit.Silhouette};foreach(var part in GetComponentsInChildren<MeshRenderer>(true))part.sharedMaterials=both;}
            shadow=VisualKit.Part("Contact shadow",transform,Own(VisualKit.FloorQuad("Figure shadow")),VisualKit.ContactShadow).transform;
            shadow.localPosition=ShadowRest;shadow.localScale=new Vector3(BlobShadowLook.Footprint.x,1,BlobShadowLook.Footprint.y);
            parts=System.Array.ConvertAll(GetComponentsInChildren<MeshRenderer>(true),part=>part.transform);
            // The racket head leaves a short arc while it swings: it is what makes the instant of the stroke readable from the camera.
            var line=new GameObject("Racket trail");line.transform.SetParent(transform,false);
            trail=line.AddComponent<LineRenderer>();trailMaterial=VisualKit.NewFx("Racket trail",Color.white,false,Texture2D.whiteTexture);
            trail.sharedMaterial=trailMaterial;trail.useWorldSpace=true;trail.positionCount=TrailPoints;trail.numCapVertices=3;trail.widthMultiplier=.2f;
            trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;trail.receiveShadows=false;trail.enabled=false;
            racketPosition=RelaxedPose(1);
            Animate(0);
        }
        private Mesh Own(Mesh mesh){meshes.Add(mesh);return mesh;}
        // Racket-head centres in figure space (x lateral, y from the floor, -z toward the front wall).
        private static Vector3 RelaxedPose(float s)=>new Vector3(s*.40f,.62f,-.22f);
        private static Vector3 ReadyPose(float s)=>new Vector3(s*.34f,1.22f,-.58f);
        private static Vector3 BackPose(float s)=>new Vector3(s*.52f,1.38f,.42f);
        private static Vector3 HitPose(float s)=>new Vector3(s*.62f,.95f,-.30f);
        // Backhand (the racket arm reaches across): armed high behind the contact-side shoulder, finishing high and open on
        // the hitting-arm side after crossing the body. s is the sign of the contact side.
        public static Vector3 BackhandPrepPose(float s,float wind)=>new Vector3(s*.50f,1.62f+.06f*wind,.36f+.06f*wind);
        public static Vector3 BackhandFinishPose(float s,float power)=>new Vector3(-s*(.36f+.06f*power),1.60f+.25f*power,-.34f-.10f*power);
        private static Vector3 FollowPose(float s)=>new Vector3(-s*.28f,1.40f,-.52f);
        private void Resolve()
        {
            if(subscribed&&(!human||swing!=null))return;
            if(lookup>0){lookup--;return;}
            lookup=30;
            if(app==null)app=AppBootstrap.Instance;if(app==null)return;
            if(!subscribed)
            {
                rally=app.Rally;host=app.Host;if(rally==null||host==null)return;
                fx=app.GetComponent<StrokeFx>();preview=app.GetComponent<GesturePreview>();controller=app.GetComponent<ShotController>();
                rally.RivalSwing+=OnRivalSwing;host.ShotApplied+=OnShotApplied;host.Launched+=OnLaunched;
                if(human&&controller!=null){controller.SwingAccepted+=OnAccepted;controller.PresentationDelivered+=OnDelivered;}subscribed=true;
                if(fx!=null){seenHuman=fx.HumanStrokes;seenRival=fx.RivalStrokes;}
            }
            if(human&&swing==null)swing=app.GetComponent<SwingView>();
        }
        private void OnLaunched(SquashClash.Core.Config.EffectiveConfig config)
        {contactAge=-1;firstContactFrame=false;awaitingDelivery=false;acceptedAttempt=null;}
        private void OnAccepted(SwingIntent intent)
        {
            // SwingView's listener runs first. Record only the intention that it actually accepted.
            if(swing==null||intent.LaunchId!=host.LaunchId||string.IsNullOrEmpty(intent.AttemptId)||
                swing.Phase!=SwingPhase.Intention||swing.StartCountFor(intent.AttemptId)!=1)return;
            acceptedLaunch=intent.LaunchId;acceptedAttempt=intent.AttemptId;awaitingDelivery=true;contactAge=-1;
            var order = controller.LastClosureRecord;
            Shape = order != null && order.LaunchId == intent.LaunchId && order.AttemptId == intent.AttemptId
                ? HumanShape(intent.Volley, order.AimY, order.Power)
                : intent.Volley ? StrokeShape.Volley : StrokeShape.Drive;
        }
        private void OnDelivered(ShotPresentation presentation)
        {
            if(!awaitingDelivery||presentation.LaunchId!=host.LaunchId||presentation.LaunchId!=acceptedLaunch||
                presentation.AttemptId!=acceptedAttempt||swing==null)return;
            // At this subscriber, SwingView has already left Intention if it accepted this final delivery.
            // A duplicate, unrelated identity or delivery after Idle must not restart the local window.
            if(presentation.Category==PresentationCategory.Failed)
            {if(swing.Phase==SwingPhase.AirFollowThrough)awaitingDelivery=false;return;}
            if(!presentation.HasContact||swing.Phase!=SwingPhase.Impact)return;
            awaitingDelivery=false;
            // This is a local presentation age, never a game clock. The first draw does not consume time: if the
            // delivery occurred after SwingView.Update, the lock may end a frame later, never a frame early.
            contactAge=0;firstContactFrame=true;deliveredAt=presentation.ContactPosition;leaves=true;
            met=false;struckLate=Mathf.Clamp(-SecondsTo(presentation.ContactStep),0,.05f);
            mobility.TriggerStroke();
            extension = Stretch(transform.InverseTransformPoint(presentation.ContactPosition));
            var shot = controller.LastRecord;
            if (shot != null && shot.AttemptId == acceptedAttempt && shot.LaunchId == acceptedLaunch)
                Shape = controller.LastStrokeBoast && !swing.VolleyPose ? StrokeShape.Drive :
                    HumanShape(swing.VolleyPose, shot.TargetUsedY, shot.Power);
        }
        private void OnRivalSwing(StrokeSide side,bool contact)
        {
            // The opponent just hit: the human takes a split step. The rival swings.
            if(human){if(contact&&rally!=null&&rally.Active&&!AlreadySplit())TriggerSplitStep();return;}
            ShowRivalSwing(side,contact,rally!=null&&rally.RivalSwingVolley,rally!=null?rally.RivalSwingHeight:0);
        }
        // The rival's swing. A volley (when the DEV pose toggle is on) draws the volley pose; everything else is the ground stroke it always was.
        public void ShowRivalSwing(StrokeSide side,bool contact,bool volley,float height)
        {
            if(human)return;
            racketSign=side==StrokeSide.Drive?-1:1;
            VolleyPose=volley&&RivalVolleyPose.Enabled;volleyHeight=VolleyPose?height:0;
            Shape = RivalShape(VolleyPose);
            extension = 0;
            if(host!=null&&host.ActiveConfig!=null)
            {
                var ball=transform.InverseTransformPoint(host.RenderPosition);
                if (contact) extension = Stretch(ball);
                // The racket meets the ball where the contact happened, when that is within reach of the drawn arm.
                if(contact)racketPosition=new Vector2(ball.x,ball.z).magnitude<1.1f&&ball.y<1.9f?ball:VolleyPose?VolleyContactPose(racketSign,volleyHeight):HitPose(racketSign);
            }
            swingClock=contact?.07f:0;strokeClock=0;strokeKind=contact?StrokeKind.Rival:StrokeKind.Failed;strokePower=.6f;
            if(contact){mobility.TriggerStroke();leaves=true;}
        }
        // Once the ball has left, which way it goes, against the side it was hit on. From one back corner to the other it is some 18 degrees across.
        private void SeeWhereItGoes(float side)
        {
            if(!leaves||host==null||!host.IsRunning)return;
            var ball=host.Current.Velocity;if(ball.z>-1)return;
            leaves=false;goesAcross=Mathf.Clamp(ball.x*side/ball.z,-.2f,.7f);crossed=Mathf.Clamp((Mathf.Atan(goesAcross)*Mathf.Rad2Deg-7)/7,-1,1);
        }
        private void OnShotApplied(ShotApplyResult result)
        {
            if(!human&&result.Applied&&rally!=null&&rally.Active&&!AlreadySplit())TriggerSplitStep();
        }
        private void LateUpdate()
        {
            if (portrait) { Animate(Mathf.Min(Time.unscaledDeltaTime, .05f)); return; }
            if(PointEndFreeze.Active)return; // point-end freeze: hold the drawn pose
            Resolve();
            bool paused=app!=null&&app.Clock!=null&&app.Clock.Paused;
            Animate(paused?0:Mathf.Min(Time.unscaledDeltaTime,.05f));
        }
        private static float Smooth(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}
        // dt drives only smoothing, the idle breath and the stroke clocks; the stride follows the distance actually
        // travelled, so feet do not slide and a paused clock (dt 0, no travel) freezes the figure.
        public void Animate(float dt)
        {
            if(!built)return;
            if (portrait) { PosePortrait(dt); return; }
            var parent=transform.parent;var world=parent!=null?parent.position:transform.position;
            var position=new Vector2(world.x,world.z);
            var step=hasLast?position-lastPosition:Vector2.zero;float travelled=step.magnitude;
            if(travelled>.6f){travelled=0;step=Vector2.zero;} // a teleport (new point, practice placement) is not a stride
            lastPosition=position;hasLast=true;
            PlayerBody body=rally!=null&&rally.Active?(human?rally.Human:rally.Rival):null;
            // A frame without time (pause) keeps the last velocity: nothing derived from it may move.
            var velocity=body!=null?body.Velocity:(dt>0?step/dt:lastVelocity);float speed=velocity.magnitude;
            var bodyPhase=body!=null?body.Phase:BodyPhase.Waiting;
            float blend=1-Mathf.Exp(-dt*12),slow=1-Mathf.Exp(-dt*6);
            if(travelled>1e-4f&&dt>0)
            {
                var turned=Vector2.Lerp(direction,step/travelled,1-Mathf.Exp(-dt*16));
                direction=turned.sqrMagnitude>1e-4f?turned.normalized:step/travelled;
            }
            // Away from the front wall (+z) the player backpedals: short quick steps, facing the wall, instead of running with the back to the ball.
            backpedal=Mathf.Lerp(backpedal,speed>.25f?Mathf.Clamp01(velocity.y/speed*1.4f-.2f):0,slow);
            // Above 3 m/s the cadence rises instead of the stride: the step never gets longer than at a run.
            float stride=Mathf.Lerp(Mathf.Clamp(.9f+.2f*speed,.9f,MaxStride),Mathf.Clamp(.62f+.13f*speed,.62f,1.05f),backpedal);
            runPhase+=travelled*(2*Mathf.PI/stride);
            move=Mathf.MoveTowards(move,Mathf.Clamp01(speed/1.4f),dt*7);idle+=dt;
            if(dt>0)
            {
                var accel=Vector2.ClampMagnitude((velocity-lastVelocity)/dt*.9f,9);
                accelLean=Vector2.Lerp(accelLean,accel,slow);lastVelocity=velocity;
            }
            // Stroke clocks: the result and power of the human's stroke come from the stroke effects; the rival's power too.
            if(fx!=null)
            {
                if(human&&fx.HumanStrokes!=seenHuman){seenHuman=fx.HumanStrokes;strokeClock=0;strokeKind=fx.HumanKind;strokePower=fx.HumanPower;}
                if(!human&&fx.RivalStrokes!=seenRival){seenRival=fx.RivalStrokes;strokePower=fx.LastPower;}
            }
            if(strokeClock>=0){strokeClock+=dt;if(strokeClock>.9f)strokeClock=-1;}
            bool waitingToServe = rally != null && (human ? rally.HumanWaitingToServe : rally.RivalWaitingToServe);
            if (waitingToServe)
            {
                move = backpedal = 0;
                accelLean = Vector2.zero;
                strokeClock = -1;
            }
            if(AthleteMotion.Enabled&&dt>0)WatchTheOpponent(body!=null&&!waitingToServe);
            ReadThePause(dt,body,position);
            // SP-94: the mobility curves read plain copies of the game state (never a reference they could write through).
            bool swingingNow=human?swing!=null&&swing.Phase!=SwingPhase.Idle:swingClock>=0;
            mobility.Step(dt,new MobilityInput
            {
                OwnReception=body!=null&&rally.Phase==(human?RallyPhase.HumanReception:RallyPhase.RivalReception),
                Approaching=body!=null&&bodyPhase==BodyPhase.Approaching&&!swingingNow,
                Recovering=body!=null&&bodyPhase==BodyPhase.Recovering,
                Waiting=body!=null&&bodyPhase==BodyPhase.Waiting,
                Serving=waitingToServe,
                PointOver=rally!=null&&(rally.Phase==RallyPhase.PointOver&&!hopped||rally.Phase==RallyPhase.MatchOver),
                FrontDistance=world.z
            });
            GatherForTheHop(dt);
            float early=mobility.EarlyPrep,lungeWeight=mobility.Lunge,open=mobility.SplitOpen;
            bool swingDriven=human&&swing!=null&&!waitingToServe&&!strolling&&!ServeStroke;var swingPhase=swingDriven?swing.Phase:SwingPhase.Idle;
            if(contactAge>=0){if(firstContactFrame)firstContactFrame=false;else contactAge+=dt;}
            bool contactLock=swingDriven&&swingPhase==SwingPhase.Impact&&contactAge>=0&&contactAge<=ContactWindowEnd+1e-5f;
            bool preContactReference=swingDriven&&(swingPhase==SwingPhase.Idle||swingPhase==SwingPhase.Intention);
            // The proposal about rule E1: the racket belongs to the stroke, as the rival's does, and not to SwingView.
            meets=swingDriven&&AthleteMotion.Enabled&&AthleteMotion.RacketMeetsTheBall;
            if(meets)contactLock=preContactReference=false;
            if(swingDriven&&!swingHidden&&swing.Rig!=null)
            {
                // SwingView keeps computing its racket path (the figure follows it); its two boxes are no longer drawn.
                swingHidden=true;foreach(var part in swing.Rig.GetComponentsInChildren<MeshRenderer>(true))part.enabled=false;
            }
            // Which side holds the racket: the side of the planned contact.
            if(swingDriven&&swingPhase!=SwingPhase.Idle)racketSign=swing.ShoulderSign;
            else if(human&&controller!=null&&controller.Snapshot!=null&&controller.ShownPlan.Exists)
            {
                var frame=controller.Snapshot.Body;racketSign=frame.IdealContactPoint(Expected.Side).x-frame.PositionXZ.x<0?-1:1;
            }
            if(strolling||ServeStroke)racketSign=serves&&serveClock<1.2f?serveSide:human&&Handedness.Left?1:-1;
            bool prepare=false;planned=0;
            if(human&&!waitingToServe&&!strolling&&!ServeStroke)
            {
                // Wind-up follows the pull of the finger while it aims; in Demo the body prepares when it plants.
                bool aiming=preview!=null&&preview.M24!=null&&preview.M24.Active&&preview.M24.HasAim;
                bool planted=body!=null&&rally.Phase==RallyPhase.HumanReception&&(bodyPhase==BodyPhase.Set||bodyPhase==BodyPhase.Approaching&&Vector2.Distance(body.Position,body.Target)<1.1f);
                prepare=swingPhase==SwingPhase.Idle&&(aiming||planted);
                if (prepare)
                    Shape = aiming && !preview.M24.Side.Exists
                        ? HumanShape(controller != null && controller.VolleyShown, preview.M24.Aim.y, preview.M24.P)
                        : StrokeShape.Drive;
                if(swingPhase==SwingPhase.Idle)wind=Mathf.Lerp(wind,aiming?.5f+.5f*Mathf.Clamp01(preview.M24.P):planted?.8f:.6f*early,blend);
            }
            else if(!human&&!strolling&&!ServeStroke)
            {
                prepare=body!=null&&swingClock<0&&rally.Phase==RallyPhase.RivalReception&&
                    (bodyPhase==BodyPhase.Set||bodyPhase==BodyPhase.Approaching&&Vector2.Distance(body.Position,body.Target)<1.1f);
                if(prepare&&host.ActiveConfig!=null)
                {
                    float x=host.RenderPosition.x-world.x;
                    if(Mathf.Abs(x)>.2f)racketSign=Mathf.Sign(x);
                }
                // Still running to the ball: arm on the side of the planned contact (read-only plan).
                else if(early>0&&body!=null&&swingClock<0&&rally.RivalPlan.Reachable)
                {
                    float x=rally.RivalPlan.Contact.PStar.x-body.Position.x;
                    if(Mathf.Abs(x)>.05f)racketSign=Mathf.Sign(x);
                }
                // Its shoulders need the side of the stroke that is coming, not where the ball is now. As they turn, the racket goes to that side too:
                // until then it is carried back on the side where it sees the ball.
                if(AthleteMotion.Enabled&&body!=null&&swingClock<0&&rally.RivalStrokeAhead(out _,out bool volleys))
                {
                    planned=(volleys?rally.RivalPlan.Volley.Plan:rally.RivalPlan.Contact).Side==StrokeSide.Drive?-1:1;
                    if(prepare||early<=0||motion.Coil>.2f)racketSign=planned;
                }
                if(swingClock<0)wind=Mathf.Lerp(wind,prepare?.6f:.6f*early,blend);
                // The rival is about to volley: the short backswing instead of the full one (read-only: the plan is not touched).
                VolleyArmed=prepare&&RivalVolleyPose.Enabled&&rally.RivalVolleyIntended;
                if(VolleyArmed)armedHeight=rally.RivalPlan.Volley.Plan.PStar.y;
                if (prepare) Shape = RivalShape(VolleyArmed);
            }
            float sign=racketSign,power=Mathf.Clamp01(strokePower);
            // The human keeps the chosen hand on either contact side: left on +x, right on -x (AX-1).
            // Across the body, that arm reaches over for a backhand. The rival is always right-handed.
            float holds=human&&Handedness.Left?1:-1;bool across=holds!=sign;
            bool striking=swingDriven?swingPhase==SwingPhase.Impact||swingPhase==SwingPhase.AirFollowThrough:swingClock>=0;
            bool missed=striking&&strokeKind==StrokeKind.Failed;
            bool fullWind=swingDriven?swingPhase==SwingPhase.Intention||prepare:prepare;
            // The early preparation winds the body in proportion to its weight while the player still runs.
            float windWeight=fullWind?1:striking?0:early;
            bool winding=windWeight>.01f;
            // Reaching across, the hitting shoulder turns toward the ball instead of opening away from it: the backhand goes
            // clearly side-on (the chest faces the contact side), far more than the forehand's open stance.
            float twist=striking?(across?-(missed?54:62+10*power):missed?58:26+20*power)*sign:winding?-(across?46+24*wind:14+18*wind)*sign*windWeight:0;
            // The drop shows a quiet shoulder, the volley a short block, the lob a low load.
            // An accepted and delivered stroke can share a frame, so no minimum wind-up is assumed.
            bool soft = Shape == StrokeShape.Drop, liftShot = Shape == StrokeShape.Lob, punch = Shape == StrokeShape.Volley;
            load = Mathf.Lerp(load, winding ? (.6f + .4f * wind) * windWeight : 0, blend);
            if (!missed && (soft || punch)) twist *= across ? .9f : .69f;
            // The body turns toward where it runs; moving back it turns only side-on.
            float travelYaw=0;
            if(speed>.2f)
            {
                float theta=Mathf.Atan2(-velocity.x,-velocity.y)*Mathf.Rad2Deg,a=Mathf.Abs(theta);
                travelYaw=Mathf.Sign(theta)*(a<=90?Mathf.Min(a*.85f,62):(180-a)*.69f)*move*(bodyPhase==BodyPhase.Set?.35f:1);
            }
            // The body goes on with the racket after the contact window, for both players. It turns the trunk only: yaw keeps its meaning.
            Follow=FollowThroughPose.Enabled&&!waitingToServe?FollowThroughPose.At(human?meets&&contactAge>=0?contactAge+SwingView.ReachSeconds:contactAge:strokeClock,power,Shape,missed||!human&&strokeKind==StrokeKind.Failed,speed):default;
            // Winding, the shoulders go side-on while the legs keep running.
            float keep=striking?.3f:Mathf.Lerp(1,.3f,windWeight*(fullWind?1:.86f));
            yaw=waitingToServe?0:Mathf.Lerp(yaw,travelYaw*keep+twist,blend);
            float ready=mobility.Ready;
            // Fatigue feel (section 3), view only: below 25 energy the figure stands lower, leans forward and breathes deeper (DEV toggle).
            var fatigue=body!=null?rally.FatigueSettings:null;var energy=body==null?null:human?rally.HumanEnergy:rally.RivalEnergy;
            tired=Mathf.MoveTowards(tired,TiredPose.Amount(TiredPose.Enabled&&fatigue!=null&&fatigue.Enabled&&energy!=null,energy?.Energy??100),dt*1.5f);
            crouch=Mathf.MoveTowards(crouch,(body==null?.04f:bodyPhase==BodyPhase.Set?.13f:bodyPhase==BodyPhase.Waiting?.09f:.06f+.03f*backpedal)+TiredPose.HipDrop*tired,dt*.6f);
            var along=new Vector3(direction.x,0,direction.y);
            // The stroke carries the body: a short lunge toward the front wall that grows with power; a miss stumbles across.
            float lunge=strokeClock>=0?Mathf.Sin(Mathf.PI*Mathf.Clamp01(strokeClock/.42f)):0;
            var carry=missed?new Vector3(-sign*.09f,-.05f,-.04f)*lunge:new Vector3(sign*.03f,-(.03f+.05f*power),-(.05f+.11f*power))*lunge;
            float stretch = !missed && striking ? extension * lunge : 0;
            float dip = (soft ? .074f : liftShot ? .095f : punch ? -.032f : .018f) * load;
            carry += new Vector3(sign * .114f * stretch, -.082f * stretch - dip, -.066f * stretch);
            if (!missed && striking)
            {
                if (soft) carry += new Vector3(sign * .03f, -.058f, -.075f) * lunge;
                if (liftShot) carry.y += .091f * lunge;
                if (punch) carry.y += .034f * lunge;
            }
            float bob=Mathf.Abs(Mathf.Sin(runPhase))*.035f*move*(1-.5f*backpedal)+Mathf.Sin(idle*2.4f)*(.008f+TiredPose.BreathAmplitude*tired)*(1-move);
            var hip=new Vector3(0,HipHeight-crouch+bob+mobility.SplitHip,0)+carry;
            // The lunge: the hip goes down and forward over the lead knee.
            hip+=new Vector3(0,-.20f,-.12f)*lungeWeight;
            hip+=new Vector3(0,-Follow.Dip,-Follow.Forward);
            var turn=Quaternion.Euler(0,yaw,0);
            var lean=Quaternion.AngleAxis(Mathf.Min(speed*2.8f,13)*move*(1-backpedal),Vector3.Cross(Vector3.up,along));
            // A backhand leans the trunk toward the contact side.
            lean=Quaternion.AngleAxis(-sign*9*Mathf.Max(freeTuck,freeOpen),Vector3.forward)*lean;
            float push=accelLean.magnitude;
            if(push>.05f)lean=Quaternion.AngleAxis(push,Vector3.Cross(Vector3.up,new Vector3(accelLean.x,0,accelLean.y)/push))*lean;
            if(missed)lean=Quaternion.AngleAxis(9*lunge,Vector3.forward*sign)*lean;
            float pitch = -8 - crouch * 45 - 6 * lunge * (missed ? 0 : power) - TiredPose.PitchDeg * tired;
            pitch -= 5 * stretch + 42 * dip;
            pitch -= 6 * mobility.SplitLand + 16 * lungeWeight;
            if (striking && !missed) pitch += (soft ? -6 : liftShot ? 13 : punch ? 4 : 0) * lunge;
            var spine = lean * Quaternion.Euler(pitch + Follow.Rise, yaw + (across ? -sign : sign) * Follow.Twist, 0);
            bool carried=AthleteMotion.Enabled;var lag=Vector3.zero;float stepsBehind=0;
            if(carried)
            {
                // The ball is drawn between the last two simulation steps and so is the body. At 60 frames a second the steps come one
                // and two at a time, which reads as a shake at a run. A step moves the body exactly Velocity / StepHz: the drawing stays on
                // the step it is taking and the player itself stays where the simulation has it. At a crawl there is nothing to smooth.
                if(body!=null&&!waitingToServe&&(rally.Phase==RallyPhase.HumanReception||rally.Phase==RallyPhase.RivalReception)&&host!=null&&host.IsRunning)
                {
                    stepsBehind=(1-Mathf.Clamp01(app.Clock.Alpha))*Mathf.Clamp01((body.Velocity.magnitude-.25f)*2);
                    var behind=body.Velocity*(-stepsBehind/app.Clock.StepHz);lag=new Vector3(behind.x,0,behind.y);
                }
                var drawn=position+apart+new Vector2(lag.x,lag.z);
                if(leaves){crossed=0;goesAcross=RacketPath.Ordinary;SeeWhereItGoes(sign);}
                // The way comes first: the stroke asks it where the body will be at the contact.
                float pace=Pace(body);var real=strolling?stroll.Velocity:waitingToServe?Vector2.zero:velocity*pace+drift;
                if(strolling)path.Follow(stroll);else if(body!=null&&!waitingToServe)path.Follow(body,app.Clock.StepHz*pace,stepsBehind);else path.Coast(drawn,real);
                if(!ReadServe(across))ReadStroke(dt,body,drawn,waitingToServe,across,missed);
                cue.Crossed=cue.Exists&&cue.Seconds<=0&&!missed?crossed:0;
                CarryBody(dt,body,drawn,real,waitingToServe,holds,across?-sign:sign,ref hip,ref spine);
            }
            // Hand-specific preparation and finish are visual only. The contact interval bypasses smoothing
            // and offsets completely; its target is transformed from the untouched SwingView rig.
            int racketArm=holds>0?1:0;RacketHand=racketArm==1?-1:1;HoldWith(racketArm);
            Vector3 target;float rate;var round=new RoundTheBody(hip,spine);
            var rest=body==null?(human?ReadyPose(holds):RelaxedPose(holds)):bodyPhase==BodyPhase.Waiting?ReadyPose(holds):RelaxedPose(holds);
            // The rival's guard: racket up in front on the landing of the split step and on the way back to the T,
            // unless it is already taking the racket back for the next ball.
            if(!human||meets)rest=Vector3.Lerp(rest,ReadyPose(holds),Mathf.Max(open,mobility.Recover)*(1-early));
            bool free=carried&&Free;
            // Reaching across, the racket is taken back close to the far shoulder, where the arm can hold it.
            // On the forehand the elbow stays bent and the hand up by the head.
            var back=across?BackhandPrepPose(sign,wind):free?new Vector3(sign*.50f,1.50f+.12f*wind,.42f):BackPose(sign)+new Vector3(sign*.05f,.16f,.12f)*wind;
            if (prepare && soft) back = new Vector3(sign * .39f, across ? 1.45f : 1.25f, .13f);
            if (prepare && liftShot) back = new Vector3(sign * .61f, across ? 1.21f : 1.04f, .31f);
            if(VolleyArmed)back=VolleyBackPose(sign,armedHeight>=SwingView.HighVolleyFrom);
            // After the contact: hard strokes finish high and across the body, soft ones short and low; a miss wraps around.
            float through=strokeClock>=0?Smooth((strokeClock-.06f)/.16f):0;
            // (Reaching across, the follow-through opens outward, away from the body.)
            var cleanFollow=across?BackhandFinishPose(sign,power):
                FollowPose(sign)+new Vector3(-sign*.22f,.36f,-.14f)*(power-.35f);
            if (soft) cleanFollow = new Vector3(sign * (across ? -.14f : .14f), 1.02f + .16f * power, -.65f);
            if (liftShot) cleanFollow = new Vector3(-sign * (across ? .35f : .18f), 1.84f + .13f * power, -.40f);
            // Down the wall the racket ends in front of the player; across the court it goes further round.
            if(carried&&!missed&&crossed!=0)
            {
                var middle=new Vector3(hip.x,0,hip.z);
                cleanFollow=middle+Quaternion.Euler(0,sign*crossed*(crossed>0?30:14)*(soft?.5f:1),0)*(cleanFollow-middle);
            }
            var finish=missed?new Vector3(-sign*.30f,-.34f,.02f):new Vector3((across?sign:-sign)*.22f,.36f,-.14f)*(power-.35f);
            if(carried&&(strolling||ServeStroke))target=RacketInThePause(holds,sign,across,cleanFollow,out rate);
            else if(meets)
            {
                bool ahead=cue.Exists&&cue.Seconds>0;float since=cue.Exists?-cue.Seconds:9;
                if(missed){target=transform.InverseTransformPoint(swing.Rig.TransformPoint(swing.RacketLocalPosition))+finish*through;rate=16;}
                else if(!ahead&&since<.55f){target=cleanFollow;rate=16;}
                else if(ahead){target=round.Between(rest,back,prepare||swingPhase==SwingPhase.Intention?1:Mathf.Min(1,1.5f*early),sign);rate=prepare?9:16;}
                else{target=rest;rate=7;}
            }
            else if(swingDriven)
            {
                rate=60;
                var reference=transform.InverseTransformPoint(swing.Rig.TransformPoint(swing.RacketLocalPosition));
                if (punch) cleanFollow = reference;
                if(contactLock){target=reference;contactExit=reference;}
                // Acceptance and delivery can share a frame. Align the resting head as well as Intention,
                // so there is no unmatched preparation offset at either entry. The torso still winds up.
                else if(preContactReference)target=reference;
                else if(swingPhase==SwingPhase.Impact)
                {
                    float gone=Smooth((contactAge-ContactWindowEnd)/HumanFollowSeconds),home=Smooth((contactAge-HumanReturnStart)/HumanReturnSeconds);
                    var follow=carried?round.Between(contactExit,cleanFollow,gone,sign):Vector3.Lerp(contactExit,cleanFollow,gone);
                    target=contactAge<0?reference:carried?round.Between(follow,reference,home):Vector3.Lerp(follow,reference,home);
                }
                else target=reference+finish*through;
            }
            else if(!human&&swingClock>=0)
            {
                swingClock+=dt;
                if(swingClock<.07f){target=VolleyPose?VolleyContactPose(sign,volleyHeight):HitPose(sign);rate=45;}
                else if(VolleyPose&&swingClock<VolleySwingSeconds){target=VolleyFollowPose(sign,volleyHeight);rate=16;}
                else if(!VolleyPose&&swingClock<.55f){target=missed?FollowPose(sign)+finish*through:cleanFollow;rate=16;}
                else{swingClock=-1;VolleyPose=false;target=rest;rate=7;}
            }
            else if(prepare){target=Vector3.Lerp(rest,back,human?wind:1);rate=9;}
            // Running to the ball the take-back leads the weight, so the racket is back before the player arrives.
            else if(!human&&early>0){float share=Mathf.Min(1,1.5f*early);target=carried?round.Between(rest,back,share,sign):Vector3.Lerp(rest,back,share);rate=16;}
            else{target=rest;rate=7;}
            float nearer=1-Mathf.Exp(-dt*rate);var was=racketPosition;
            racketPosition=contactLock||preContactReference?target:free?round.Between(racketPosition,target,nearer):Vector3.Lerp(racketPosition,target,nearer);
            // On its way it is kept off the head frame by frame. In a pause it is not on its way.
            if(carried&&dt>0&&!contactLock&&!preContactReference)racketPosition=OffTheHead(racketPosition,hip+spine*HeadAt);
            // The way round the body is longer than the straight one, not faster: it can outlast the swing, and so can the end of a miss, even
            // into the walk to the next point. So is the way back from a serve, for both.
            homing=carried&&(ServeStroke?serveAge>=ServeFinish:human&&!meets&&(swingDriven?swingPhase==SwingPhase.Idle?homing:swingPhase!=SwingPhase.Intention:strolling));
            if(homing&&!contactLock&&swingPhase!=SwingPhase.AirFollowThrough)
            {
                float most=HumanFollowSpeed*dt,far=(racketPosition-was).magnitude;if(far>most)racketPosition=round.Between(was,racketPosition,most/far,sign);
                racketPosition=Vector3.MoveTowards(was,OffTheHead(racketPosition,hip+spine*HeadAt),most);
                homing=swingPhase!=SwingPhase.Idle||(racketPosition-target).sqrMagnitude>1e-6f;
            }
            if(free){SwingAtTheBall(sign,missed,cleanFollow,round);if(dt>0||downswing)racketPosition=OffTheHead(racketPosition,hip+spine*HeadAt);}

            var shoulderOffset = new Vector3(holds * .205f, .50f, 0);
            var plant = Vector3.zero;
            // A lunge in a practice drill near the front wall bends the model the same way, so the hand keeps the grip.
            // Titan Motion turns the shoulders before the contact too, so the hand is kept on the grip all along. The rival's racket is
            // free: away from the ball it comes to the hand, and only at the contact the body stretches for it.
            // A racket that is on a point of the court stays on it; any other goes with the body.
            bool onTheBall=carried&&(swingDriven&&!meets?swingPhase==SwingPhase.Impact?contactAge<ContactWindowEnd+HumanFollowSeconds:swingPhase!=SwingPhase.Idle:downswing);
            if(onTheBall)racketPosition-=lag;
            if (free) racketPosition = WithinTheArm(racketPosition, hip + spine * shoulderOffset);
            if (carried) GoWithTheArm(dt, racketPosition, shoulderOffset, body != null || !cue.Sudden, ref hip, ref spine);
            else if (swingDriven && swingPhase == SwingPhase.Impact && (body != null || lungeWeight > 0))
                plant = ReachForGrip(racketPosition, shoulderOffset, ref hip, ref spine);
            torso.localPosition=hip;torso.localRotation=spine;

            var headAt=hip+spine*HeadAt;
            float look=0;
            if((!waitingToServe||strolling)&&host!=null&&host.ActiveConfig!=null)
            {
                var to=transform.InverseTransformPoint(carried?Watched():host.RenderPosition)-headAt-(carried?Apart:Vector3.zero);
                look=Mathf.Atan2(-to.x,-to.z)*Mathf.Rad2Deg;
                if(carried)look=LookOver(look);else look=Mathf.Clamp(look,-70,70);
            }
            else gaze=0;
            headYaw=waitingToServe&&!strolling?0:Mathf.Lerp(headYaw,look,1-Mathf.Exp(-dt*10));
            head.localPosition=headAt;head.localRotation=Quaternion.Euler((missed?-4+16*lunge:-4)-(carried?14*motion.Rest+22*Mathf.Max(0,-spirit)-4*Mathf.Max(0,spirit):0),headYaw,0);

            // Legs: the stride is bounded (it gets quicker, not longer, at top speed) and shortens going back.
            footSwing=Mathf.Min(MaxFootSwing,stride*.18f)*Mathf.Lerp(1,.8f,backpedal);
            float lift=Mathf.Lerp(.17f,.07f,backpedal),stance=Mathf.Lerp(Mathf.Lerp(.22f,.12f,move),.20f,backpedal)+.05f*ready*(1-move)+.10f*open;
            if(carried)
            {
                motion.SolveLegs(hip,Follow.Heel);
                for(int i=0;i<2;i++)
                {
                    VisualKit.Bone(thigh[i],motion.Joint[i],motion.Knee[i]);VisualKit.Bone(shin[i],motion.Knee[i],motion.Ankle[i]);
                    shoe[i].localPosition=motion.ShoeAt[i];shoe[i].localRotation=motion.Shoe[i];
                }
                motion.Shade(out var shift,out float shadowYaw,out float longer);
                shadow.localPosition=ShadowRest+shift;shadow.localRotation=Quaternion.Euler(0,shadowYaw,0);
                shadow.localScale=new Vector3(BlobShadowLook.Footprint.x+longer*.8f,1,BlobShadowLook.Footprint.y);
            }
            else
            {
                shadow.localPosition=ShadowRest;shadow.localRotation=Quaternion.identity;shadow.localScale=new Vector3(BlobShadowLook.Footprint.x,1,BlobShadowLook.Footprint.y);
            }
            for(int i=0;i<2&&!carried;i++)
            {
                float s=i==0?-1:1,phase=runPhase+(i==0?Mathf.PI:0);
                var joint=hip+turn*new Vector3(s*.095f,0,0);
                var foot=new Vector3(s*stance,.05f+Mathf.Max(0,Mathf.Cos(phase))*lift*move+mobility.SplitLift,.02f)+along*(Mathf.Sin(phase)*footSwing*move);
                // Lunge: the racket-side foot reaches toward the front wall, the back leg extends with the heel up.
                if(s==sign)foot+=new Vector3(sign*.10f,0,-.42f)*lungeWeight;
                else foot+=new Vector3(0,.04f,.22f)*lungeWeight+new Vector3(0,.045f*Follow.Heel,0);
                // The foot on the racket side steps into the stroke.
                if (s == sign && !missed)
                {
                    foot.x += sign * (.20f * stretch + .067f * load);
                    foot.z -= (.10f + .14f * power) * lunge + .14f * stretch;
                    foot.x += plant.x;
                    foot.z += plant.z;
                }
                var knee=VisualKit.Joint(joint,foot+Vector3.up*.03f,Thigh,Shin,new Vector3(s*(.25f+.35f*open),0,-1),out var ankle);
                VisualKit.Bone(thigh[i],joint,knee);VisualKit.Bone(shin[i],knee,ankle);
                shoe[i].localPosition=ankle+new Vector3(0,-.03f,-.05f);shoe[i].localRotation=Quaternion.identity;
            }

            shoulderRacket = hip + spine * shoulderOffset;
            var reach=racketPosition-shoulderRacket;float length=reach.magnitude;
            var aim=length>1e-4f?reach/length:Vector3.forward;
            if(carried)
            {
                // It turns in the hand as fast as a wrist does, not from one frame to the next, and not at all in a pause: only a stroke that is
                // delivered with the clock stopped takes the racket to the ball at once, and the hand with it.
                bool taken=dt<=0&&(racketPosition-axisAt).sqrMagnitude>1e-4f;axisAt=racketPosition;
                if(dt>0||taken||racketAxis==Vector3.zero)
                {
                    racketSinks=dt>0?Mathf.Lerp(racketSinks,(racketPosition.y-sunkFrom)/dt,1-Mathf.Exp(-dt*25)):0;sunkFrom=racketPosition.y;
                    // Through the ball it turns with the arm. The rest of the time no faster than a wrist, or somewhat more to get round the body.
                    var line=aim;bool hitting=onTheBall&&(swingDriven&&!meets?contactLock||preContactReference:Mathf.Abs(cue.Seconds)<.08f);
                    float most=dt*(hitting?70:cue.Exists&&cue.Seconds<0?36:24);bool held=racketAxis!=Vector3.zero&&!taken;
                    aim=RacketAxis(line,sign,hip,hip+spine*new Vector3(holds*.44f,.25f,-.08f));if(held)aim=Vector3.RotateTowards(racketAxis,aim,most,0);
                    var clear=AroundTheBody(aim,hip,spine,headAt,out float still);
                    if(held)
                    {
                        // A wrist that stops half way takes the nearest way out from there.
                        aim=Vector3.RotateTowards(racketAxis,clear,most,0);
                        if(still>.004f||aim!=clear)aim=Vector3.RotateTowards(racketAxis,Past(aim,hip,spine,headAt,out _),dt*(hitting?80:46),0);
                        clear=WithinReach(line,aim);
                    }
                    racketAxis=clear;
                }
                aim=racketAxis;
            }
            // The strings face the camera behind the court, so the racket never shows edge-on at the contact.
            var face=ToCamera-aim*Vector3.Dot(ToCamera,aim);
            racket.localPosition=racketPosition;
            racket.localRotation=Quaternion.LookRotation(aim,face.sqrMagnitude>.02f?face:Vector3.up);
            // The hit used to be shown by a racket that swelled. A racket with a hand on it would take the hand off the arm.
            float pop=!human&&!hands&&strokeClock>=0&&!missed?1-Smooth(strokeClock/.16f):0;
            racket.localScale=RacketScale*(contactLock?1:1+.25f*pop);

            freeTuck=Mathf.Lerp(freeTuck,across&&winding&&!striking?1:0,blend);freeOpen=Mathf.Lerp(freeOpen,across&&striking&&!missed?1:0,blend);
            for(int i=0;i<2;i++)
            {
                float s=i==0?-1:1;
                var shoulder=hip+spine*new Vector3(s*.205f,.50f,0);
                Vector3 hand,hint;
                if(i==racketArm)
                {
                    var toHead=racketPosition-shoulder;float distance=Mathf.Max(toHead.magnitude,1e-4f);
                    hand=racketPosition-(carried?aim:toHead/distance)*GripBack;
                    // Reaching across the elbow leads, in front of the chest, and the hand trails it.
                    hint=across?new Vector3(s*.35f,-.45f,-.8f):new Vector3(s*.7f,-.6f,.5f);
                    // A lifted elbow shows a volley. Underhand and soft swings start from below.
                    hint.y += load * (punch ? .83f : liftShot ? -.52f : soft ? -.23f : .2f);
                }
                else if(carried)
                {
                    hand=motion.FreeHand(i,hip,spine,cue,out hint);
                    if(holdsBall>0){hand=Vector3.Lerp(hand,transform.InverseTransformPoint(hold)-Apart,holdsBall);hint=Vector3.Lerp(hint,new Vector3(s*.25f,-.2f,1),holdsBall);}
                }
                else
                {
                    float phase=runPhase+(i==0?0:Mathf.PI);
                    var running=hip+new Vector3(s*.27f,.20f,-.06f)+along*(Mathf.Sin(phase)*.24f);
                    var balance=hip+new Vector3(s*.40f,.26f,-.10f);
                    var waiting=hip+new Vector3(s*.34f,.30f,-.20f);
                    hand=Vector3.Lerp(waiting,Vector3.Lerp(running,balance,backpedal),move);
                    // The free arm counters the stroke.
                    hand+=new Vector3(s*.10f,.10f,.14f)*lunge*(missed?1:power);hint=new Vector3(s*.6f,-.4f,.7f);
                    hand += new Vector3(s * .115f, punch ? .28f : liftShot ? .20f : .08f, -.16f) * load;
                    hand += new Vector3(s * .13f, .11f, .17f) * stretch;
                    // Split step: the free arm opens for balance; lunge: it reaches back behind the body.
                    hand += new Vector3(s * .10f, .04f, 0) * open + new Vector3(s * .18f, .12f, .30f) * lungeWeight;
                    // Backhand balance: the free hand is held in at the chest while the racket is taken back, then opens
                    // backwards along the shoulder line as the racket comes through (torso space, so it follows the turn).
                    hand=Vector3.Lerp(hand,hip+spine*new Vector3(s*.10f,.42f,-.30f),freeTuck);
                    hand=Vector3.Lerp(hand,hip+spine*new Vector3(s*.74f,.55f,.10f),freeOpen);
                }
                var elbow=VisualKit.Joint(shoulder,hand,UpperArm,Forearm,hint,out var wrist);
                if(i==racketArm)GripGap=(wrist-hand).magnitude;
                VisualKit.Bone(upper[i],shoulder,elbow);VisualKit.Bone(lower[i],elbow,wrist,VisualKit.InsideOfElbow(shoulder,elbow));
            }
            drawnAt=position+apart;drawnVelocity=strolling?stroll.Velocity:waitingToServe?Vector2.zero:velocity*Pace(body)+drift;seen=dt>0||seen;
            var shifted=lag+Apart;if(carried&&shifted!=Vector3.zero)foreach(var part in parts)part.localPosition+=shifted;
            if(onTheBall)racketPosition+=lag;
            PaintTrail(dt,striking||ServeStroke&&serveAge<StrokeTiming.SwingOver||swingDriven&&swingPhase==SwingPhase.Intention,missed,power,contactLock||!human&&swingClock>=0&&swingClock<=.13f||(meets||ServeStroke)&&cue.Exists&&cue.Seconds<=0&&cue.Seconds>=-ContactHalfWindow);
        }

        // The split step lands with the opponent's contact, which the game already knows: it starts this much earlier. When the
        // contact comes as a surprise, the step answers to it.
        private const float SplitLead=.11f;
        private bool splitTaken;private float opponentIn=-1;
        // Most volleys on offer are left to bounce: both players get ready for the bounce until the finger chooses the volley.
        private ContactPlan Expected=>AthleteMotion.Enabled&&controller.VolleyShown&&!controller.VolleyCommitted&&controller.Plan.Exists?controller.Plan:controller.ShownPlan;
        private bool AlreadySplit(){bool taken=splitTaken;splitTaken=false;return taken;}
        private void WatchTheOpponent(bool playing)
        {
            opponentIn=-1;
            if(!playing||rally.Phase!=(human?RallyPhase.RivalReception:RallyPhase.HumanReception)){splitTaken=false;return;}
            if(human){if(rally.RivalStrokeAhead(out long step,out _))opponentIn=SecondsTo(step);}
            // The split step is one, and it is for the hit: an offered volley only counts once it has been chosen.
            else if(controller!=null&&Expected.Exists&&Expected.TStarStep>=0)opponentIn=SecondsTo(Expected.TStarStep);
            if(splitTaken||opponentIn<=0||opponentIn>SplitLead)return;
            TriggerSplitStep();splitTaken=true;
        }

        // The knees give before the hop, which is pushed from the floor: at the top of it nothing is left of that.
        private const float GatherDeep=.05f,GatherFrom=.38f,GatherOver=.14f;
        private float gather;
        private void GatherForTheHop(float dt)
        {
            if(mobility.SplitStepping){gather=Mathf.Min(gather,1-mobility.SplitOpen);return;}
            float coming=strolling?serves||hopped?-1:untilNext:splitTaken?-1:opponentIn;
            gather=Mathf.MoveTowards(gather,coming>SplitLead?Smooth((GatherFrom-coming)/GatherOver):0,11*dt);
        }

        // Real seconds until a simulation step is drawn (the ball and the bodies are drawn between the last two steps).
        private float SecondsTo(long step)
        {
            var clock=app.Clock;
            return (float)((step-(host.Current.Step-1+clock.Alpha))/(clock.StepHz*clock.Tempo*clock.DebugSlowMotion));
        }
        private long StepIn(float seconds)
        {
            var clock=app.Clock;
            return host.Current.Step+(long)System.Math.Round(clock.Alpha-1+seconds*clock.StepHz*clock.Tempo*clock.DebugSlowMotion);
        }

        // The player's stroke as it is drawn when its racket meets the ball (the proposal about E1). Behind the ball it waits for the finger;
        // once the contact is known it catches up with it, in two frames at most of a phone at 60.
        private const float BehindTheBall=.045f,CatchUpSeconds=.034f,CatchUpPace=4.5f;
        private const float AfterTheBall=.10f;
        private float planned; // the side of the rival's next stroke, 0 when it has none
        private bool leaves;private float crossed,goesAcross=RacketPath.Ordinary; // where the last ball it hit went
        private bool meets;private float struckLate,drawnIn=9,chase,strokeOpened;
        private float Drawn(float due,float dt)
        {
            if(due>=drawnIn){chase=0;return drawnIn=due;}
            if(dt<=0)return drawnIn; // stopped in the frame of the hit, a hair before the contact is due
            float behind=drawnIn-due;
            if(chase<=0&&behind>dt*1.5f+.004f)chase=Mathf.Max(CatchUpPace,behind/CatchUpSeconds);
            float next=chase>0?Mathf.Max(due,drawnIn-dt*chase):due;
            if(drawnIn>0&&next<0)next=0; // the frame of the hit shows the racket on the ball
            drawnIn=next;if(drawnIn<=due)chase=0;
            return drawnIn;
        }

        // The stroke this player is about to play, or has just played, read from what the rally already decided.
        private void ReadStroke(float dt,PlayerBody body,Vector2 root,bool waitingToServe,bool across,bool missed)
        {
            // The human's step into the ball ends here until the finger releases: loaded, front foot down. A volley on offer is
            // only waited for, side on: most are left to bounce.
            const float Waiting=.07f,Offered=.36f;
            // The human's racket reaches the ball this long after the delivery (SwingView, E1): the body goes with the racket.
            float late=swing!=null&&human&&!meets?SwingView.ReachSeconds:0;
            float played=human&&contactAge>=0?contactAge+(meets?struckLate:0):strokeClock;
            // The frame of the hit shows the rival's racket on the ball: the clock of its stroke has already counted that frame.
            if(!human&&played>=0){if(played<=dt+1e-5f)strokeOpened=played;played-=strokeOpened;}
            if(played>=0&&!waitingToServe)
            {
                if(!cue.Exists||cue.Seconds>late-played+.25f||late-played>cue.Seconds+.02f)
                {
                    // Nobody announced it: it is read where the stroke was recorded, or where the racket is drawn at the ball.
                    var at=transform.TransformPoint(HitPose(racketSign));var record=human&&contactAge>=0&&controller!=null?controller.LastRecord:null;
                    if(record!=null&&(new Vector2(record.ContactX,record.ContactZ)-root).sqrMagnitude<1.7f)at=new Vector3(record.ContactX,record.ContactY,record.ContactZ);
                    Aim(at,root,racketSign);cue.Sudden=true;
                }
                // Early or late, the ball is met up to 60 cm from the planned point: the racket goes to where it was.
                if(body!=null&&human&&contactAge>=0)cue.Contact=deliveredAt;
                cue.Seconds=meets?Drawn(-played,dt):late-played;cue.Across=across;cue.Shape=Shape;cue.Missed=missed;cue.Offered=false;
                return;
            }
            bool own=body!=null?rally.Phase==(human?RallyPhase.HumanReception:RallyPhase.RivalReception):human&&host!=null&&host.IsRunning;
            if(!own||waitingToServe){cue=default;drawnIn=9;return;}
            if(human)
            {
                var plan=controller!=null?controller.ShownPlan:default;
                float left=plan.Exists&&plan.TStarStep>=0?SecondsTo(plan.TStarStep):-1;
                // The finger let go a little early: the contact is already on its way, at a step of its own.
                bool released=meets&&awaitingDelivery&&controller.WaitingForContact&&controller.LastRecord!=null;var at=plan.PStar;
                if(released)
                {
                    long step=controller.LastRecord.ContactStep;left=Mathf.Max(SecondsTo(step),.001f);
                    if(Predicted(step,out var ball))at=ball;
                }
                if(left<-.14f){cue=default;drawnIn=9;return;}
                // Past the point where it was going to be hit, with the finger still holding: the body goes after the ball. It answers
                // late, so it is sent to where the ball will be when it gets there.
                if(!released&&left<0&&Predicted(StepIn(Mathf.Min(AfterTheBall,-1.5f*left)),out var gone))at=gone;
                Aim(at,left>0?path.After(left):root,racketSign);
                cue.Offered=!released&&controller.VolleyShown&&!controller.VolleyCommitted;
                cue.Seconds=meets?Drawn(released?left:Mathf.Max(left,cue.Offered?Offered:BehindTheBall),dt):Mathf.Max(left+late,cue.Offered?Offered:Waiting);
            }
            else
            {
                if(!rally.RivalStrokeAhead(out long step,out bool volley)){cue=default;return;}
                float left=SecondsTo(step);var plan=volley?rally.RivalPlan.Volley.Plan:rally.RivalPlan.Contact;
                float side=planned!=0?planned:racketSign;if(side!=racketSign)across=!across;
                Aim(Predicted(step,out var ball)?ball:plan.PStar,left>0?path.After(left):root,side);
                cue.Seconds=Mathf.Max(left,.001f);
            }
            cue.Across=across;cue.Shape=Shape;cue.Missed=false;
        }

        // Where the prediction has the ball at that step.
        private bool Predicted(long step,out Vector3 at)
        {
            var states=host.Prediction!=null?host.Prediction.States:null;long index=states!=null&&states.Count>0?step-states[0].Step:-1;
            bool known=index>=0&&index<(states!=null?states.Count:0);at=known?states[(int)index].Position:default;return known;
        }

        // How the body meets that ball: on which side, and how deep. Short, low and far balls are lunged for.
        private void Aim(Vector3 at,Vector2 body,float side)
        {
            float away=Vector2.Distance(new Vector2(at.x,at.z),body);
            cue.Exists=true;cue.Contact=at;cue.Body=body;cue.Side=side;cue.Sudden=cue.Offered=false;
            cue.Depth=Mathf.Clamp01(Mathf.Max(AthleteMotion.Frontness(body.y),Mathf.Max((.85f-at.y)*1.25f,(away-.70f)*2.4f)));
        }

        // The body as Titan Motion carries it, plus what the older layers add to it: the split step, the finish and the tiredness.
        private void CarryBody(float dt,PlayerBody body,Vector2 root,Vector2 real,bool waitingToServe,float holds,float turnSense,ref Vector3 hip,ref Quaternion spine)
        {
            // Every point of a match starts from a new body, put on its spot: nothing of the last point is carried over.
            if(body!=carriedBody){carriedBody=body;if(body!=null&&rally.Match!=null&&!arrived)motion.Place();}
            motion.Step(new AthleteMotion.Input
            {
                Dt=dt,Root=root,Velocity=real,Target=strolling?stroll.Goal:body!=null?body.Target:root,Path=path,
                Approaching=strolling?stroll.Left>1.2f:body!=null&&body.Phase==BodyPhase.Approaching,
                Ready=strolling?!serves&&untilNext<.9f:body!=null&&!waitingToServe&&(rally.Phase==RallyPhase.HumanReception||rally.Phase==RallyPhase.RivalReception),
                Still=waitingToServe&&!strolling,Stroke=cue,Crouch=crouch,SplitHip=mobility.SplitHip-GatherDeep*gather,Tired=tired,BallYaw=gaze,Spirit=spirit,
                Spare=body!=null&&rally.Phase==RallyPhase.PointOver?float.MaxValue:opponentIn,Mood=Mood,
                Shoulder=new Vector3(holds*.205f,.50f,0),Arm=ArmAndRacket,
                Held=human&&!meets&&swing!=null&&swing.Phase!=SwingPhase.Impact&&swing.Phase!=SwingPhase.AirFollowThrough,Racket=racketPosition,
                Pull=human&&preview!=null&&preview.M24!=null&&preview.M24.Active&&preview.M24.HasAim?Mathf.Clamp01(preview.M24.P):0
            });
            hip=motion.Hip+new Vector3(0,0,-Follow.Forward); // the knees already give with the stroke itself
            spine=motion.Upheld(motion.Lean*Quaternion.Euler(motion.Pitch+Follow.Rise-6*mobility.SplitLand-TiredPose.PitchDeg*tired,motion.ChestYaw+turnSense*Follow.Twist,0));
        }

        private float Pace(PlayerBody body){if(body==null)return 1;var clock=app.Clock;return (float)(clock.Tempo*clock.DebugSlowMotion);}

        // The rival's racket comes down from behind, meets the ball at the very step of the contact and goes round to its finish.
        private void SwingAtTheBall(float side,bool missed,Vector3 finish,in RoundTheBody round)
        {
            if(!cue.Exists||missed){downswing=false;return;}
            float s=cue.Seconds;
            var line=RacketPath.Line(side,strolling||ServeStroke?.35f:Shape==StrokeShape.Lob?.80f:Shape==StrokeShape.Drop?.05f:Shape==StrokeShape.Volley?0:.18f);
            if(s>StrokeTiming.SwingFrom){downswing=false;return;}
            if(s>0)
            {
                if(!downswing)
                {
                    downswing=true;swingFrom=racketPosition;swingBody=round;
                    swingRound=RacketPath.ThroughTheBody(swingFrom,new Vector3(cue.Contact.x-cue.Body.x,cue.Contact.y,cue.Contact.z-cue.Body.y),line,round);
                }
                swingAt=transform.InverseTransformPoint(cue.Contact)-Apart;swingHit=false;
                racketPosition=RacketPath.Before(swingFrom,swingAt,line,s,round,swingBody,side,swingRound);
                return;
            }
            // Over: from here it goes home with the body.
            if(-s>=StrokeTiming.SwingOver){downswing=false;return;}
            line=RacketPath.Line(side,line.y/-line.z,goesAcross);
            // A stroke nobody announced starts where the racket was put for the contact.
            if(!downswing){downswing=true;swingAt=racketPosition;swingHit=false;}
            if(!swingHit){swingHit=true;swingBody=round;}
            // The player's was going to the planned point: the ball was met wherever the finger let go.
            if(meets&&contactAge>=0&&!met){met=true;swingAt=transform.InverseTransformPoint(deliveredAt);}
            racketPosition=RacketPath.After(swingAt,VolleyPose?VolleyFollowPose(side,volleyHeight):finish,line,-s,VolleyPose||Shape==StrokeShape.Drop?.55f:1,round,swingBody,side);
        }

        // The strings go round the head as the shaft does: a trunk that leans to a low ball takes it to where the racket waits. Not at the
        // ball itself, wherever that is.
        private static readonly Vector3 HeadAt=new Vector3(0,.745f,0);
        private Vector3 OffTheHead(Vector3 at,Vector3 head)
        {
            const float Near=.22f,From=.36f;
            var off=at-head;float far=off.magnitude;if(far>=From||far<1e-4f)return at;
            float hitting=cue.Exists?Mathf.Clamp01(Mathf.Abs(cue.Seconds)/.05f):1;
            return at+off*((Near/far-Near/From)*hitting);
        }

        private const float ArmAndRacket=UpperArm+Forearm+GripBack-.005f;
        private Vector3 WithinTheArm(Vector3 at,Vector3 shoulder)
        {
            // Near the contact it may be out of the arm, as far as the ball is: the body goes the rest of the way.
            float free=cue.Exists?1-Mathf.Clamp01(Mathf.Abs(cue.Seconds)/.09f):0;
            float reach=ArmAndRacket+(free>0?free*Mathf.Max(0,(swingAt-shoulder).magnitude-ArmAndRacket):0);
            var off=at-shoulder;if(off.magnitude<=reach)return at;
            // It comes closer to the body, and stays as far behind the ball or past it as it was.
            float along=Mathf.Clamp(off.z,-.95f*reach,.95f*reach),near=Mathf.Sqrt(reach*reach-along*along),flat=new Vector2(off.x,off.y).magnitude,share=flat>near?near/flat:1;
            return shoulder+new Vector3(off.x*share,off.y*share,along);
        }

        // Which way the racket points from the hand. In line with the arm at the ball; before it the racket is held up over the
        // hand, as far as the arm can reach the grip that way, and trails it on the way down. One that is low by the leg hangs from the hand.
        private Vector3 RacketAxis(Vector3 line,float side,Vector3 hip,Vector3 hand)
        {
            float calm=!cue.Exists?1:cue.Seconds>0?1-StrokeTiming.Between(StrokeTiming.SwingFrom,.02f,cue.Seconds):0;
            float hung=calm*(1-Smooth((racketPosition.y+racketSinks*.08f-hip.y-.05f)/.35f)),up=cue.Exists?motion.Coil*calm*.85f*(1-hung):0;
            // Closer to the shoulder than the racket is long, the hand cannot be on the way: it holds it from below.
            up=Mathf.Max(up,(1-Smooth(((racketPosition-shoulderRacket).magnitude-GripBack-.02f)/.20f))*(1-hung));
            if(up+hung<=.01f)return line;
            Vector3 held=(cue.Exists&&!cue.Across?new Vector3(side*.50f,.84f,.20f):new Vector3(side*.10f,1,.30f)).normalized,low=new Vector3(side*.15f,-1,.10f).normalized;
            // From one to the other the hand goes round its own side of the body, and the racket points from there: any other way is through the shirt.
            var beside=(racketPosition-hand).normalized;
            return WithinReach(line,(line*Mathf.Max(0,1-up-hung)+held*up+low*hung+beside*(4*up*hung)).normalized);
        }

        // The nearest to `wanted`, coming from an axis the arm reaches the grip with, that it still does.
        private Vector3 WithinReach(Vector3 from,Vector3 wanted)
        {
            const float arm=UpperArm+Forearm-.012f;
            if((racketPosition-wanted*GripBack-shoulderRacket).magnitude<=arm)return wanted;
            float low=0,high=1;
            for(int n=0;n<7;n++)
            {
                float middle=(low+high)*.5f;var way=Vector3.Slerp(from,wanted,middle);
                if((racketPosition-way*GripBack-shoulderRacket).magnitude<=arm)low=middle;else high=middle;
            }
            return Vector3.Slerp(from,wanted,low);
        }

        // The racket is where it is: the hand that holds it, and the shaft, go around the player's own trunk and head, within the arm.
        private Vector3 AroundTheBody(Vector3 aim,Vector3 hip,Quaternion spine,Vector3 head,out float still)
        {
            var best=Past(aim,hip,spine,head,out float least);still=least;
            // Near where it is; or near where the stroke wants it, for a racket that goes round the body itself.
            if(least<=.004f&&(Vector3.Dot(best,racketAxis)>.8f||Free&&Vector3.Dot(best,aim)>.8f))return best;
            // From where it was heading there may be no way out, or only one on the other side of the body: then the way it is held, from below,
            // or from the front of the chest. A quarter of a turn is worth a hand a few centimetres into the shirt.
            least+=Turned(best);
            for(int n=0;n<3&&least>.01f;n++)
            {
                var way=Past(n==0&&racketAxis!=Vector3.zero?racketAxis:n<2?Vector3.up:spine*new Vector3(0,.2f,1),hip,spine,head,out float left);float price=left+Turned(way);
                if(price<least-.01f){least=price;best=way;still=left;}
            }
            return best;
        }
        private float Turned(Vector3 way)=>Vector3.Angle(racketAxis,way)*.0006f;

        // The nearest axis that keeps the hand off the trunk and the shaft off the head, and how far from that it still is, in metres.
        private Vector3 Past(Vector3 aim,Vector3 hip,Quaternion spine,Vector3 head,out float left)
        {
            const float arm=UpperArm+Forearm-.012f,Wide=.20f,Deep=.16f,Cap=.12f,Neck=.5f,FromTheHead=.19f;
            var back=Quaternion.Inverse(spine);var hand=racketPosition-aim*GripBack;
            // In front of the chest, or round the side the racket is on when that is behind the back.
            var held=back*(racketPosition-hip);float beside=held.x<0?-1:1,behind=Smooth((held.z+.02f)/.20f),round=Mathf.Atan2(held.z/Deep,Mathf.Abs(held.x)/Wide);
            left=0;
            for(int n=0;n<20;n++)
            {
                left=0;
                var at=back*(hand-hip);float over=Mathf.Max(0,Mathf.Max(at.y-Neck,-at.y))/Cap,oval=1-over*over,inside=oval>0?oval-at.x*at.x/(Wide*Wide)-at.z*at.z/(Deep*Deep):0;
                if(inside>1e-3f)
                {
                    float size=Mathf.Sqrt(oval),angle=Mathf.Lerp(-Mathf.Acos(Mathf.Clamp(at.x*beside/(Wide*size),-1,1)),round,behind);
                    at.x=beside*Wide*size*Mathf.Cos(angle);at.z=Deep*size*Mathf.Sin(angle);var skin=hip+spine*at;left=(skin-hand).magnitude;hand=skin;
                }
                var shaft=racketPosition-hand;float t=Mathf.Clamp01(Vector3.Dot(head-hand,shaft)/Mathf.Max(1e-6f,shaft.sqrMagnitude));
                var off=hand+shaft*t-head;float gap=off.magnitude;
                if(gap<FromTheHead&&t<.95f){left=Mathf.Max(left,FromTheHead-gap);hand+=(gap>1e-3f?off/gap:spine*Vector3.back)*((FromTheHead-gap)/Mathf.Max(.3f,1-t));}
                float far=(hand-shoulderRacket).magnitude;
                if(far>arm){left=Mathf.Max(left,far-arm);hand=shoulderRacket+(hand-shoulderRacket)*(arm/far);}
                hand=racketPosition+(hand-racketPosition).normalized*GripBack;
                if(left<.002f)break;
            }
            return (racketPosition-hand).normalized;
        }

        // A low return can be beyond the reach of an upright drawing. Lean from
        // the hips first, then bring the lead foot and hips through the remaining
        // distance. The root and the racket stay fixed. Only the model bends.
        private static Vector3 ReachForGrip(Vector3 target, Vector3 shoulder, ref Vector3 hip, ref Quaternion spine)
        {
            const float radius = UpperArm + Forearm + GripBack - .005f;
            var offset = spine * shoulder;
            float extra = (target - hip - offset).magnitude - radius;
            if (extra <= 0) return Vector3.zero;

            var tilt = Quaternion.FromToRotation(offset, target - hip);
            spine = Quaternion.RotateTowards(Quaternion.identity, tilt, Mathf.Min(38, extra * 90)) * spine;
            var gap = target - hip - spine * shoulder;
            var shift = gap - Vector3.ClampMagnitude(gap, radius);
            hip += shift;
            return shift;
        }

        // The same with Titan Motion, which already carries the body to a ball it knows of: what the arm still has to pull is
        // little, and it is let go slowly. The racket may leave in one frame; the body it pulled does not.
        private Vector3 armBend,armPull,ownHip,hipAt;private int hipPlaced=-1;
        // Metres a second, over the floor under the player.
        private const float FastestHip=5.8f;
        // How far the hips go for the racket to be within the arm. No lower than the knees take them: the rest of the way is along the floor.
        private static Vector3 TheWay(Vector3 gap,float down)
        {
            var way=gap-Vector3.ClampMagnitude(gap,ArmAndRacket);
            if(way.y>=down)return way;
            float high=gap.y-down,flat=new Vector2(gap.x,gap.z).magnitude,near=Mathf.Sqrt(Mathf.Max(0,ArmAndRacket*ArmAndRacket-high*high)),share=flat>1e-3f?Mathf.Max(0,1-near/flat):0;
            return new Vector3(gap.x*share,down,gap.z*share);
        }

        private void GoWithTheArm(float dt,Vector3 target,Vector3 shoulder,bool bend,ref Vector3 hip,ref Quaternion spine)
        {
            if(hipPlaced!=motion.Placed)armPull=armBend=Vector3.zero;
            // In a pause it stays as it was. Only a stroke that is delivered with the clock stopped takes it to the ball.
            if(dt<=0&&hipPlaced==motion.Placed&&(target-axisAt).sqrMagnitude<=1e-4f)
            {
                if(armBend!=Vector3.zero)spine=motion.Upheld(Quaternion.AngleAxis(armBend.magnitude,armBend.normalized)*spine);
                hip=hipAt;return;
            }
            var offset=spine*shoulder;float extra=(target-hip-offset).magnitude-ArmAndRacket;var turn=Vector3.zero;
            if(extra>0&&bend)
            {
                Quaternion.FromToRotation(offset,target-hip).ToAngleAxis(out float angle,out var axis);
                turn=axis*Mathf.Min(angle,Mathf.Min(38,extra*90));
            }
            armBend=!bend||turn.sqrMagnitude>=armBend.sqrMagnitude?turn:Vector3.MoveTowards(armBend,turn,dt*110);
            if(armBend!=Vector3.zero)spine=motion.Upheld(Quaternion.AngleAxis(armBend.magnitude,armBend.normalized)*spine);
            // The way the body has gone by itself since the last frame, the arm no longer has to pull it.
            float pulled=armPull.magnitude;if(pulled>1e-4f)armPull*=1-Mathf.Clamp01(Vector3.Dot(hip-ownHip,armPull)/(pulled*pulled));
            ownHip=hip;
            var gap=target-hip-spine*shoulder;
            float down=Mathf.Min(0,motion.Floor-hip.y);
            // The racket that kept it back is on its way to the ball: the body is let go at once.
            bool freed=cue.Exists&&cue.Seconds>0&&Vector3.Dot(armPull,gap)<0;
            armPull=Vector3.MoveTowards(armPull,TheWay(gap,down),dt*(freed?8:1.4f));armPull.y=Mathf.Max(armPull.y,down);
            hip+=armPull;gap-=armPull;
            var rest=TheWay(gap,Mathf.Min(0,motion.Floor-hip.y));hip+=rest;armPull+=rest;
            // The racket may be at the ball in one frame. The body goes after it as fast as a body does, and the hand catches up with the grip.
            var went=hip-hipAt;float most=dt*FastestHip;
            if(dt>0&&hipPlaced==motion.Placed&&went.magnitude>most){hip=hipAt+went*(most/went.magnitude);armPull=hip-ownHip;}
            hipAt=hip;hipPlaced=motion.Placed;
        }

        private void PosePortrait(float dt)
        {
            idle += dt;
            float breath = Mathf.Sin(idle * 2.5f);
            bool sprinter = ProfileId == AthleteModel.Finisher, runner = ProfileId == AthleteModel.Retriever;
            bool thinker = ProfileId == AthleteModel.Tactician;
            float angle = (sprinter ? 22 : runner ? -16 : thinker ? -32 : 14) + 3 * breath;
            var hip = new Vector3(0, (runner ? .687f : .74f) + .012f * breath, 0);
            var spine = Quaternion.Euler(runner ? -14 : -4, angle, sprinter ? 4 : -3);
            torso.SetLocalPositionAndRotation(hip, spine);
            head.SetLocalPositionAndRotation(hip + spine * HeadAt,
                Quaternion.Euler(2 + 2 * breath, angle * .28f, thinker ? -6 : 0));
            racketPosition = sprinter ? new Vector3(-.49f, 1.74f, -.42f) :
                runner ? new Vector3(-.26f, 1.18f, -.81f) :
                thinker ? new Vector3(.33f, 1.36f, -.65f) : new Vector3(-.55f, .74f, -.46f);
            racketPosition.y += .044f * breath;
            for (int i = 0; i < 2; i++)
            {
                float sign = i == 0 ? -1 : 1;
                var joint = hip + new Vector3(sign * .095f, 0, 0);
                var foot = new Vector3(sign * (runner ? .33f : .225f), .08f, sign * (sprinter ? -.22f : .09f));
                var knee = VisualKit.Joint(joint, foot, Thigh, Shin, new Vector3(sign * .3f, 0, -1), out var ankle);
                VisualKit.Bone(thigh[i], joint, knee);
                VisualKit.Bone(shin[i], knee, ankle);
                shoe[i].localPosition = ankle + new Vector3(0, -.03f, -.05f);
                var shoulder = hip + spine * new Vector3(sign * .205f, .50f, 0);
                Vector3 hand;
                if (i == 0)
                {
                    var reach = (racketPosition - shoulder).normalized;
                    hand = racketPosition - GripBack * reach;
                    racket.SetLocalPositionAndRotation(racketPosition, Quaternion.LookRotation(reach, Vector3.back));
                }
                else hand = hip + spine * (runner ? new Vector3(.20f,.36f,-.42f) :
                    sprinter ? new Vector3(.31f,.10f,-.19f) :
                    thinker ? new Vector3(.08f,.52f,-.42f) : new Vector3(.17f,.16f,-.12f));
                var elbow = VisualKit.Joint(shoulder, hand, UpperArm, Forearm, new Vector3(sign, -.62f, .28f), out var wrist);
                VisualKit.Bone(upper[i], shoulder, elbow);
                VisualKit.Bone(lower[i], elbow, wrist, VisualKit.InsideOfElbow(shoulder, elbow));
            }
        }
        private void PaintTrail(float dt,bool swinging,bool missed,float power,bool clearContact)
        {
            // No opaque trail over the ball while the head is at contact. The open racket rim remains visible.
            if(clearContact){trail.enabled=false;trailLive=false;return;}
            if(dt<=0)return;
            trailAlpha=Mathf.MoveTowards(trailAlpha,swinging?1:0,dt/(swinging?.03f:TrailFadeSeconds));
            if(trailAlpha<=0){if(trail.enabled)trail.enabled=false;trailLive=false;return;}
            var headAt=transform.TransformPoint(racketPosition+Apart);
            // The head's speed this frame: a subtle trail for fast swings only (RacketTrailLook).
            float headSpeed=trailLive?Vector3.Distance(headAt,trailPoints[TrailPoints-1])/dt:0;
            if(!trailLive){trailLive=true;for(int i=0;i<TrailPoints;i++)trailPoints[i]=headAt;}
            else{for(int i=0;i<TrailPoints-1;i++)trailPoints[i]=trailPoints[i+1];trailPoints[TrailPoints-1]=headAt;}
            trail.SetPositions(trailPoints);
            bool perfect=human&&strokeClock>=0&&strokeKind==StrokeKind.Perfect;
            var colour=RacketTrailLook.Tint(missed?MissTrail:perfect?PerfectTrail:human?HumanTrail:RivalTrail);
            trail.widthMultiplier=RacketTrailLook.Width(perfect?1:power);
            trail.startColor=new Color(colour.r,colour.g,colour.b,0);trail.endColor=new Color(colour.r,colour.g,colour.b,RacketTrailLook.Alpha(headSpeed)*(missed?.65f:1)*trailAlpha);
            if(!trail.enabled)trail.enabled=true;
        }
        private void OnDestroy()
        {
            if(subscribed){if(rally!=null)rally.RivalSwing-=OnRivalSwing;if(host!=null){host.ShotApplied-=OnShotApplied;host.Launched-=OnLaunched;}
                if(human&&controller!=null){controller.SwingAccepted-=OnAccepted;controller.PresentationDelivered-=OnDelivered;}}
            if(trailMaterial!=null)Destroy(trailMaterial);
            foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);
            meshes.Clear();
        }
    }
}
