using System;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
namespace SquashClash.Runtime.App
{
    // Point-end reaction (spec 2026-12-01-reaccion-punto): VIEW ONLY. A mute pose in the pause between points, after the point-end freeze:
    // the winner opens the chest and lifts the racket, the loser sinks and lowers racket and head. It never writes hips or legs, so no foot slides: CharacterView bends the knees, told by Mood. It runs after CharacterView in the same frame and adds a deviation
    // proportional to Weight to the pose CharacterView just drew; with Weight 0 the figure is exactly what CharacterView drew. It reads only public,
    // read-only state of the rally and writes only child parts of its own Figure. The timeline is the pause clock (rally.PauseElapsed): it does not
    // advance with the clock paused, jumps to the end on «Seguir» and never adds time to the pause.
    [DefaultExecutionOrder(50)]
    public sealed class PointReactionPose : MonoBehaviour
    {
        public enum Role { None, Winner, Loser }
        // Visual constants, not game thresholds (SC-Lead, 1 Dec): 0.8 s is the visual cap.
        public const double MaxSeconds=.8,NeutralBeforeServe=.1,MinSeconds=.3,RiseSeconds=.2,FallSeconds=.25;
        public const float WinnerArmDegrees=25,LoserArmDegrees=-35,LoserHeadDegrees=20;
        // The trunk (spec 2026-12-21-pase-pro-3d-show-court, D3), about the hips: the winner opens it and turns to the racket, the loser sinks it and drops the free shoulder.
        public const float WinnerOpenDegrees=8,WinnerTurnDegrees=10,LoserSinkDegrees=10,LoserDropDegrees=6;
        // A long rally, or the point that closes a game.
        public const float GreatPoint=1.3f;
        // Lowest height the racket head may reach when the loser lowers the arm (world y, the floor is 0).
        private const float RacketFloor=.12f;
        public static bool Enabled {get;set;}=true;
        public bool IsHuman {get;private set;}
        public float Weight {get;private set;}
        public Role Current {get;private set;}
        // How big this point is celebrated: 1 for an ordinary one. It depends on the point, never on the rival's style or level.
        public float Intensity {get;private set;}=1f;

        public static Role RoleFor(PlayerId? winner,bool isHuman)
        {
            if(!winner.HasValue)return Role.None;
            return (winner.Value==PlayerId.Human)==isHuman?Role.Winner:Role.Loser;
        }
        // Start of the reaction inside a pause of `pause` seconds: right after the point-end freeze (same formula as the simulation's mirror of it).
        public static double Start(double pause)=>Math.Min(PointEndFreeze.Seconds,Math.Max(0,pause));
        // End: the earliest of the 0.8 s cap, the neutral margin before the serve and the rival ritual (`ritualStart`, infinity when there is none).
        public static double End(double pause,double ritualStart)=>Math.Min(Math.Min(Start(pause)+MaxSeconds,pause-NeutralBeforeServe),ritualStart);
        // False when the window is shorter than MinSeconds: the reaction is skipped, nothing is stretched.
        public static bool Plays(double pause,double ritualStart)=>End(pause,ritualStart)-Start(pause)>=MinSeconds-1e-9;
        // 0 outside (start,end); a smooth rise and fall inside, 1 in between. Ramps shrink in proportion in a window shorter than the cap.
        public static float Envelope(double elapsed,double start,double end)
        {
            double length=end-start;
            if(length<=0||elapsed<=start||elapsed>=end)return 0;
            double scale=Math.Min(1,length/MaxSeconds);
            double u=Math.Min((elapsed-start)/(RiseSeconds*scale),(end-elapsed)/(FallSeconds*scale));
            u=Math.Max(0,Math.Min(1,u));
            return (float)(u*u*(3-2*u));
        }

        private CharacterView figure;private AppBootstrap app;private RallyDirector rally;
        private Transform torso,head,racket;private readonly Transform[] upper=new Transform[2],lower=new Transform[2];
        private FigureArms arms;
        private MatchScore match;private int gamesClosed;
        private bool cancelled,swung;private double resumeAt=-1;private int lastFrame=-1;

        public void Initialize(CharacterView view,bool isHuman){figure=view;IsHuman=isHuman;Resolve();}
        private void Resolve()
        {
            if(rally!=null)return;
            var instance=AppBootstrap.Instance;if(instance==null||instance.Rally==null)return;
            app=instance;rally=instance.Rally;rally.PointEnded+=OnPointEnded;
        }
        private void OnDestroy(){if(rally!=null)rally.PointEnded-=OnPointEnded;}

        // Arms the reaction only for a point that really has a winner, closed in PointOver (MatchOver is excluded: it sets the phase before the event).
        public void OnPointEnded(PointResult result)
        {
            Resolve();Current=Role.None;cancelled=false;swung=false;resumeAt=-1;
            Intensity=ClosedAGame()||LongRally.IsLong(result.Winner,result.Shots)?GreatPoint:1f;
            if(!Enabled||rally==null||!rally.Active||rally.Phase!=RallyPhase.PointOver)return;
            Current=RoleFor(result.Winner,IsHuman);
        }

        // The match has already counted the point when PointEnded is raised.
        private bool ClosedAGame()
        {
            var score=rally!=null?rally.Match:null;
            if(score!=match){match=score;gamesClosed=0;}
            int games=score!=null?score.CompletedGames.Count:0;bool closed=games>gamesClosed;gamesClosed=games;
            return closed;
        }

        // Called after CharacterView drew this frame's pose (or held it, during the freeze).
        public void Apply()
        {
            Resolve();Weight=ComputeWeight();
            // The knees are the figure's own: it bends them in the next frame it draws.
            if(figure!=null)figure.Mood=Current==Role.None?0:(Current==Role.Winner?Weight:-Weight)*Intensity;
            if(Weight>0)Pose(Weight);
        }
        private void LateUpdate()
        {
            if(figure==null||!figure.isActiveAndEnabled)return;
            if(lastFrame==Time.frameCount)return; // at most one application per frame: the pose is cumulative on top of CharacterView's
            lastFrame=Time.frameCount;Apply();
        }

        private float ComputeWeight()
        {
            if(!Enabled||rally==null||Current==Role.None||cancelled||figure==null)return 0;
            if(!rally.Active||rally.Phase!=RallyPhase.PointOver)return 0;
            if(app.Clock!=null&&app.Clock.Paused){cancelled=true;return 0;} // a paused point does not come back
            if(PointEndFreeze.Active)return 0;
            double pause=rally.WaitBetweenPoints;
            double ritual=rally.RivalServePause&&RivalServeRitual.Enabled&&RivalServeRitual.Fits(pause)?RivalServeRitual.Start(pause):double.PositiveInfinity;
            if(!Plays(pause,ritual))return 0;
            double elapsed=rally.PauseElapsed,end=End(pause,ritual),start=Start(pause);
            if(elapsed>=end)return 0;
            // A swinging figure keeps CharacterView's pose (E1 contact window); the reaction comes in after the swing, with a rise, never past the end.
            if(figure.Swinging){swung=true;resumeAt=-1;return 0;}
            if(swung){if(resumeAt<0)resumeAt=Math.Max(start,elapsed);start=resumeAt;}
            return Envelope(elapsed,start,end);
        }

        private bool FindParts()
        {
            if(torso!=null&&head!=null&&racket!=null&&upper[0]!=null&&upper[1]!=null&&lower[0]!=null&&lower[1]!=null)return true;
            var root=figure.transform;torso=root.Find("Torso");head=root.Find("Head");racket=root.Find("Racket");
            upper[0]=root.Find("UpperArmL");upper[1]=root.Find("UpperArmR");lower[0]=root.Find("ForearmL");lower[1]=root.Find("ForearmR");
            return torso!=null&&head!=null&&racket!=null&&upper[0]!=null&&upper[1]!=null&&lower[0]!=null&&lower[1]!=null;
        }

        private void Pose(float weight)
        {
            if(!FindParts())return;
            // The parts named «R» belong to +x, which is the player's left hand (CharacterView.RacketHand: -1 left, +1 right).
            int arm=figure.RacketHand<0?1:0;
            int free = 1 - arm;
            float side = free == 0 ? -1 : 1;
            bool won = Current == Role.Winner;
            // The height the loser's racket had before the trunk took it down with it.
            float floor=Mathf.Min(racket.position.y,RacketFloor),amount=weight*Intensity;
            MoveTrunk(won,side,amount);
            // A boss with a gesture of his own celebrates with it (spec 2026-12-22-jefes-personalidad, §3): same trunk, window and envelope.
            if (won && !IsHuman && BossGestures.Has(rally.PersonaId))
            {
                BossGesturePose.RaiseUpright(arms ??= new FigureArms(figure.transform), arm, weight, Intensity);
                return;
            }
            var shoulder=upper[arm].position;var reach=racket.position-shoulder;
            var axis=Vector3.Cross(reach,Vector3.up);
            if(axis.sqrMagnitude>1e-8f)
            {
                axis.Normalize();
                float degrees=(won?WinnerArmDegrees:LoserArmDegrees)*amount;
                // The racket head never goes below the floor (nor lower, if it already was): the arm stops there, and gives back what the trunk took it past.
                if(!won)degrees=Mathf.Max(degrees,Elevation(floor-shoulder.y,reach.magnitude)-Elevation(reach.y,reach.magnitude));
                var turn=Quaternion.AngleAxis(degrees,axis);
                // A rigid block around the shoulder: the hand keeps its grip on the racket, so no IK is redone.
                void Rotate(Transform part)
                {
                    part.position=shoulder+turn*(part.position-shoulder);part.rotation=turn*part.rotation;
                }
                Rotate(upper[arm]); Rotate(lower[arm]); Rotate(racket);
            }
            // Pump the off-hand fist above the elbow after a winner. Open the arm and
            // look away after an error. Both gestures dissolve on the existing envelope.
            Vector3 direction = won ? new Vector3(side * .3f, 1, -.3f) : new Vector3(side, -.72f, .3f);
            var forearm = lower[free];
            Quaternion bend = Quaternion.FromToRotation(forearm.localRotation * Vector3.up, direction);
            forearm.localRotation = Quaternion.Slerp(Quaternion.identity, bend, weight) * forearm.localRotation;
            if (!won)
                head.localRotation *= Quaternion.Euler(-LoserHeadDegrees * amount, side * 17 * amount, -side * 8 * amount);
        }

        private static float Elevation(float rise,float length)=>Mathf.Asin(Mathf.Clamp(rise/length,-1,1))*Mathf.Rad2Deg;

        // Head, arms and racket ride on the trunk, about the hips. The winner's eyes stay where they were: only the neck moves.
        private void MoveTrunk(bool won, float freeSide, float amount)
        {
            // The chest opens square to the spine: the gesture is as big whichever way the trunk leans.
            var spine = torso.localRotation * Vector3.up;
            var turn = won
                ? Quaternion.AngleAxis(WinnerOpenDegrees * amount, Vector3.ProjectOnPlane(Vector3.right, spine)) * Quaternion.AngleAxis(freeSide * WinnerTurnDegrees * amount, spine)
                : Quaternion.AngleAxis(-LoserSinkDegrees * amount, Vector3.right) * Quaternion.AngleAxis(-freeSide * LoserDropDegrees * amount, Vector3.forward);
            var hips = torso.localPosition;
            torso.localRotation = turn * torso.localRotation;
            void Ride(Transform part)
            {
                part.localPosition = hips + turn * (part.localPosition - hips);
                part.localRotation = turn * part.localRotation;
            }
            for (int i = 0; i < 2; i++) { Ride(upper[i]); Ride(lower[i]); }
            Ride(racket);
            var look = head.localRotation;
            Ride(head);
            if (won) head.localRotation = look;
        }
    }
}
