using System;
using System.Linq;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
namespace SquashClash.Runtime.App
{
    // Racket greeting (spec 2026-12-02-tarjeta-compacta-saludo, PR 2): VIEW ONLY and mute. When a match is over and both bodies stand
    // waiting, the two figures turn to face each other, lift the racket and lower it again; they stay turned until the match is left.
    // It runs after CharacterView in the same frame and turns the pose that was just drawn, writing only child parts of its own Figure:
    // the Figure transform stays at the identity, so CharacterView keeps converting world points as always. Its clock is a presentation
    // clock: it stops with the paused clock and touches no simulation state, phase or timing.
    [DefaultExecutionOrder(60)]
    public sealed class RacketGreetingPose : MonoBehaviour
    {
        // Visual constants, not game thresholds (spec 4.1): 1.2 s is the visual cap; the racket is up at 0.45 s and held until 0.85 s.
        public const double Seconds=1.2,TurnSeconds=.35,RiseSeconds=.45,HoldUntil=.85;
        // The lifted racket stops this far short of vertical, so the arm reads as raised and not as a pole.
        private const float RacketTiltDegrees=12;
        // CharacterView's own head pitch: while it greets, the head looks ahead of the figure instead of following the dead ball.
        private static readonly Quaternion HeadAhead=Quaternion.Euler(-4,0,0);
        private static readonly string[] TurnedParts={"Torso","Head","ThighL","ThighR","ShinL","ShinR","UpperArmL","UpperArmR","ForearmL","ForearmR","Racket"};
        public static bool Enabled {get;set;}=true;
        public bool IsHuman {get;private set;}
        public bool Greeting {get;private set;}
        public float TurnWeight {get;private set;}
        public float RacketWeight {get;private set;}
        // The whole greeting has been played (the replay button of the result card waits for it, spec 2026-12-04-repeticion-mejor-punto 8.7).
        public bool Finished=>Greeting&&elapsed>=Seconds-1e-6;

        private CharacterView figure,opponent;private AppBootstrap app;private RallyDirector rally;
        private Transform head,racket,shadow;private Transform[] turned;
        private readonly Transform[] shoes=new Transform[2],upper=new Transform[2],lower=new Transform[2];
        private Vector3 shadowRest;
        private MatchScore greeted; // the match that has had its greeting: one per match
        private double elapsed;private bool posed;private int lastFrame=-1;

        public void Initialize(CharacterView view,bool isHuman)
        {
            figure=view;IsHuman=isHuman;var root=view.transform;
            turned=TurnedParts.Select(root.Find).ToArray();head=root.Find("Head");racket=root.Find("Racket");
            upper[0]=root.Find("UpperArmL");upper[1]=root.Find("UpperArmR");lower[0]=root.Find("ForearmL");lower[1]=root.Find("ForearmR");
            // CharacterView never writes the rotation of the shoes and the shadow (nor the shadow's position): they are set in absolute terms.
            shoes[0]=root.Find("ShoeL");shoes[1]=root.Find("ShoeR");shadow=root.Find("Contact shadow");shadowRest=shadow.localPosition;
        }

        // Called after CharacterView drew this frame's pose.
        public void Apply(float dt)
        {
            // Point-end freeze: CharacterView holds what it drew, so there is nothing new to turn.
            if(PointEndFreeze.Active){Greeting=false;TurnWeight=RacketWeight=0;return;}
            Advance(dt);
            if(Greeting)Pose();else Restore();
        }
        private void LateUpdate()
        {
            if(figure==null||!figure.isActiveAndEnabled)return;
            if(lastFrame==Time.frameCount)return; // at most one application per frame: the turn is cumulative on top of CharacterView's pose
            lastFrame=Time.frameCount;Apply(Time.unscaledDeltaTime); // not capped: long frames must not stretch the 1.2 s (spec 4.3 a)
        }

        private bool Resolve()
        {
            if(opponent!=null)return true;
            var instance=AppBootstrap.Instance;if(instance==null||instance.Rally==null||instance.Players==null)return false;
            var other=IsHuman?instance.Players.Rival:instance.Players.Human;if(other==null)return false;
            app=instance;rally=instance.Rally;opponent=other.GetComponentInChildren<CharacterView>(true);
            return opponent!=null;
        }

        private void Advance(float dt)
        {
            // The figures can outlive the app and the rally: Unity's «!=null» is false for a destroyed object, nothing of theirs is read then.
            bool over=Enabled&&Resolve()&&app!=null&&rally!=null&&rally.Active&&rally.Phase==RallyPhase.MatchOver;
            var match=over?rally.Match:null;
            bool started=match!=null&&ReferenceEquals(match,greeted);
            // It begins once both bodies stand waiting and neither figure is still swinging.
            bool begins=match!=null&&!started&&rally.Human.Phase==BodyPhase.Waiting&&rally.Rival.Phase==BodyPhase.Waiting&&!figure.Swinging&&!opponent.Swinging;
            if(begins){greeted=match;elapsed=0;}
            else if(started&&(app.Clock==null||!app.Clock.Paused))elapsed=Math.Min(Seconds,elapsed+Math.Max(0,dt));
            Greeting=begins||started;
            if(!Greeting){TurnWeight=RacketWeight=0;return;}
            double t=elapsed>Seconds-1e-6?Seconds:elapsed;
            TurnWeight=Smooth(t/TurnSeconds);
            RacketWeight=t<=HoldUntil?Smooth(t/RiseSeconds):Smooth((Seconds-t)/(Seconds-HoldUntil));
        }
        private static float Smooth(double u){float x=Mathf.Clamp01((float)u);return x*x*(3-2*x);}

        private void Pose()
        {
            posed=true;
            if(RacketWeight>0){Lift(RacketWeight);head.localRotation=Quaternion.Slerp(head.localRotation,HeadAhead,RacketWeight);}
            // The figure's front is -z. Everything turns rigidly about its vertical axis (the local Y of the Figure) toward the other player.
            var toOther=opponent.transform.position-figure.transform.position;
            var turn=Quaternion.Euler(0,Mathf.Atan2(-toOther.x,-toOther.z)*Mathf.Rad2Deg*TurnWeight,0);
            foreach(var part in turned){part.localPosition=turn*part.localPosition;part.localRotation=turn*part.localRotation;}
            foreach(var shoe in shoes){shoe.localPosition=turn*shoe.localPosition;shoe.localRotation=turn;}
            shadow.localPosition=turn*shadowRest;shadow.localRotation=turn;
        }
        private void Lift(float weight)
        {
            // The parts named «R» belong to +x, which is the player's left hand (CharacterView.RacketHand: -1 left, +1 right).
            int arm=figure.RacketHand<0?1:0;
            var shoulder=upper[arm].localPosition;var reach=racket.localPosition-shoulder;
            var axis=Vector3.Cross(reach,Vector3.up);
            // A racket hanging straight down has no plane of its own: raise it forward.
            if(axis.sqrMagnitude<1e-8f)axis=Vector3.right; // a positive turn about +x takes «down» toward -z, the front
            var lift=Quaternion.AngleAxis(Mathf.Max(0,Vector3.Angle(reach,Vector3.up)-RacketTiltDegrees)*weight,axis.normalized);
            // A rigid block around the shoulder: the hand keeps its grip on the racket, so no IK is redone.
            Raise(upper[arm],shoulder,lift);Raise(lower[arm],shoulder,lift);Raise(racket,shoulder,lift);
        }
        private static void Raise(Transform part,Vector3 shoulder,Quaternion lift)
        {
            part.localPosition=shoulder+lift*(part.localPosition-shoulder);part.localRotation=lift*part.localRotation;
        }

        // CharacterView redraws the rest in the same frame; only what it never writes has to be put back.
        private void Restore()
        {
            if(!posed)return;posed=false;
            foreach(var shoe in shoes)shoe.localRotation=Quaternion.identity;
            shadow.localPosition=shadowRest;shadow.localRotation=Quaternion.identity;
        }
    }
}
