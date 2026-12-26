using System;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using UnityEngine;
namespace SquashClash.Runtime.Visual
{
    // Best-point replay, PR 3 (spec 2026-12-04-repeticion-mejor-punto, sections 2, 3, 5.3 and 8): records what is DRAWN, never re-simulates.
    // VIEW ONLY, like PointEndFreeze: it reads transforms and rally events in LateUpdate (order 1000, after the camera and the poses of
    // order 50 and 60) and writes nothing in the game. It has no interface: PR 4 and later read Tally, Best and Current.
    // It records one point at a time into Current, from RallyStarted until at most one second after PointEnded (the freeze and the
    // reaction are in), and keeps the chosen point in Best. When a point closes as the new selection of Tally the two buffers swap (O(1))
    // once its tail is recorded. Current is cleared at every RallyStarted, so the ring's clock (a float sum) never grows past one point.
    // Only a match is recorded: not practice, not a rally without a match, and, by the PO (spec 8.6), not a match the autopilot (Demo) played any
    // part of: as the HUD remembers it (autopilotSeen), the autopilot is watched at every frame, so switching it on in the middle of a match drops
    // the point being recorded and the selection and keeps the rest of the match out, and switching it off does not let the match record again.
    // A new match (or a rematch) starts clean. Enabled is read when a point starts and rules that whole point. DEV toggle: Enabled (default on).
    [DefaultExecutionOrder(1000)]
    public sealed class ReplayRecorder : MonoBehaviour
    {
        public static bool Enabled {get;set;}=true;
        // Test seam, off by default and compiled out of the production player (editor and DEV builds only): records autopilot matches too, so the
        // isolation test (a) has frames to compare. Spec 8.6 holds with it off.
#if UNITY_EDITOR || SQUASH_DEV
        public static bool IncludeAutopilot {get;set;}
#else
        private const bool IncludeAutopilot=false;
#endif
        // Real time source (unscaled), replaceable by tests as PointEndFreeze.Now is. The one second after PointEnded is measured with it, from the event.
        public static Func<double> Now=()=>Time.unscaledTimeAsDouble;
        public static void Reset()
        {
            Enabled=true;Now=()=>Time.unscaledTimeAsDouble;
#if UNITY_EDITOR || SQUASH_DEV
            IncludeAutopilot=false;
#endif
        }
        public const float MaxSeconds=40f,TailSeconds=1f,MaxFrameSeconds=.25f;
        public const int CapacityFrames=2500,EventCapacity=512; // 40 s at 60 fps with some margin
        // Being recorded: a point of an eligible match is open (running, or in its one-second tail).
        public bool Recording {get;private set;}
        // The match's tally of best-point candidates (PR 2). When a point is chosen, Best holds it once its tail has been recorded.
        public BestPoint Tally {get;}=new BestPoint();
        // The point being recorded, and the best one kept. Both null until the first point of a match is recorded; the buffers swap.
        public ReplayBuffer Current {get;private set;}
        public ReplayBuffer Best {get;private set;}
        private AppBootstrap app;private RallyDirector rally;private ShotController controller;private BallView ball;private PlaceholderPlayers players;
        private readonly Transform[] figure=new Transform[ReplayBuffer.Figures];private readonly CharacterView[] views=new CharacterView[ReplayBuffer.Figures];
        private readonly Transform[] parts=new Transform[ReplayBuffer.Figures*ReplayBuffer.Parts];
        private readonly LineRenderer[] trail=new LineRenderer[ReplayBuffer.Figures];
        private readonly Vector3[] trailPoints=new Vector3[ReplayBuffer.TrailPoints];
        private MatchScore match;private double tailEndAt;private bool tailOpen,swapPending,pilotUsed;
        public void Initialize(AppBootstrap app,RallyDirector rally,ShotController controller,BallView ball,PlaceholderPlayers players)
        {
            if(this.app!=null)return;
            this.app=app;this.rally=rally;this.controller=controller;this.ball=ball;this.players=players;
            rally.RallyStarted+=OnRallyStarted;rally.PointEnded+=OnPointEnded;rally.RivalSwing+=OnRivalSwing;rally.ModeChanged+=OnModeChanged;
            controller.ShotResolved+=OnStroke;app.Host.ContactRaised+=OnContact;
        }
        private void OnDestroy()
        {
            if(rally!=null){rally.RallyStarted-=OnRallyStarted;rally.PointEnded-=OnPointEnded;rally.RivalSwing-=OnRivalSwing;rally.ModeChanged-=OnModeChanged;}
            if(controller!=null)controller.ShotResolved-=OnStroke;
            if(app!=null&&app.Host!=null)app.Host.ContactRaised-=OnContact;
        }
        private void LateUpdate()=>Tick(Time.unscaledDeltaTime);
        // What LateUpdate does with the real time since the last frame (public so a test can feed it a frame jump).
        public void Tick(float unscaledDeltaTime)=>Capture(unscaledDeltaTime);

        // ---- rally events ----
        private void OnModeChanged(bool active){ResetAll();match=null;}
        // The tally belongs to one MatchScore: a new match or a rematch starts it over, as RallyHud.SyncStrokes does for the match's tally.
        private void OnRallyStarted()
        {
            if(!ReferenceEquals(match,rally.Match)){ResetAll();match=rally.Match;}else EndPoint();
            WatchPilot();
            if(!Enabled||!rally.Active||rally.Match==null||pilotUsed||!FindFigures())return;
            if(Current==null){Current=new ReplayBuffer(CapacityFrames,MaxSeconds,EventCapacity);Best=new ReplayBuffer(CapacityFrames,MaxSeconds,EventCapacity);}
            Current.Clear();tailOpen=false;swapPending=false;Recording=true;
        }
        private void OnPointEnded(PointResult result)
        {
            if(!Recording||tailOpen||rally.Match==null)return;
            // The same gate and classification as RallyHud's «Golpe del partido»: the human won, and the shots of the point.
            swapPending=Tally.OnPointEnded(result.Winner==PlayerId.Human,result.Shots);
            Current.AddPointEnd();tailEndAt=Now();tailOpen=true;
        }
        private void OnRivalSwing(StrokeSide side,bool contact){if(Recording&&!tailOpen)Current.AddRivalSwing();}
        private void OnContact(ContactEvent contact)
        {
            if(!Recording||contact.Persistent)return;
            // ContactRaised comes in Update, before this frame's LateUpdate has closed the tail: the same one-second cut as Capture applies here.
            if(tailOpen&&Now()-tailEndAt>TailSeconds)return;
            Current.AddContact((int)contact.Surface,Mathf.Abs(Vector3.Dot(contact.ApproachVelocity,contact.Normal)));
        }
        // Same gate as RallyDirector.OnResolved and RallyHud.OnStrokeResolved (the player's reception in a match); controller state is read inside the callback.
        private void OnStroke(ShotRecord record)
        {
            if(!Recording||tailOpen||!(rally.Active&&rally.Match!=null&&rally.Phase==RallyPhase.HumanReception))return;
            bool perfect=record.Applied&&record.Result==nameof(ShotResult.Perfect),applied=perfect||(record.Applied&&record.Result==nameof(ShotResult.Valid));
            bool volley=applied&&controller.LastOpportunity==Opportunity.Volley,boast=controller.LastStrokeBoast;
            Tally.OnStroke(applied,perfect,volley,boast);
            if(applied)Current.AddHumanStroke(perfect,volley,boast);
        }

        // ---- the buffers ----
        // The point is done (its tail recorded, or the next one begins): if it became the selection, its buffer becomes Best.
        private void EndPoint()
        {
            if(Recording&&swapPending){var kept=Current;Current=Best;Best=kept;}
            swapPending=false;Recording=false;tailOpen=false;
        }
        // The point being recorded and every selection are forgotten; the buffers stay reserved.
        private void Discard()
        {
            Recording=false;swapPending=false;tailOpen=false;Tally.Reset();Current?.Clear();Best?.Clear();
        }
        // The whole match is forgotten, the autopilot's trace in it included.
        private void ResetAll(){Discard();pilotUsed=false;}
        // Spec 7.6 and 8.6: the autopilot (Demo) leaves no recording and no selection, in any part of the match (the HUD keeps the same memory, autopilotSeen).
        private void WatchPilot()
        {
            // A match that is over (MatchOver) was not played by the autopilot switched on now (the result screen keeps the DEV button): what it left stays.
            if(pilotUsed||IncludeAutopilot||!rally.Autopilot||!rally.Active||rally.Match==null||rally.Phase==RallyPhase.MatchOver||!ReferenceEquals(match,rally.Match))return;
            pilotUsed=true;Discard();
        }
        // Resolves the 15 pieces of each figure and its trail once per point; false (nothing recorded) if the figure is not what the buffer holds.
        private bool FindFigures()
        {
            if(players==null||players.Human==null||players.Rival==null||ball==null)return false;
            for(int f=0;f<ReplayBuffer.Figures;f++)
            {
                var view=(f==0?players.Human:players.Rival).GetComponentInChildren<CharacterView>(true);
                if(view==null||view.transform.childCount!=ReplayBuffer.Parts)return false;
                views[f]=view;figure[f]=view.transform;trail[f]=view.transform.Find("Racket trail")?.GetComponent<LineRenderer>();
                if(trail[f]==null)return false;
                for(int p=0;p<ReplayBuffer.Parts;p++)parts[f*ReplayBuffer.Parts+p]=figure[f].GetChild(p);
            }
            return true;
        }

        // One frame of what is drawn. The game calls it from LateUpdate; tests call it by hand. EVERY field is written in EVERY frame:
        // the ring reuses its slots, and a field left out would show the frame that used the slot before (review of PR 2, L3).
        // realDt is the real time since the previous frame; the ring stores it capped at MaxFrameSeconds so that a hitch (the app in the background) does not
        // push the point out of its window. The tail is NOT counted from frame deltas: spec 2 says at most one second after the end, so it is measured from
        // the event itself with the real clock (Now). A pause does not stretch it and a hitch before the event (PointEnded fires in Update, this frame's
        // delta includes the time before it) is not charged to it.
        public void Capture(float realDt)
        {
            WatchPilot();
            if(!Recording)return;
            if(tailOpen&&Now()-tailEndAt>TailSeconds){EndPoint();return;}
            if(app.Clock.Paused)return;
            var buffer=Current;
            buffer.Append(Mathf.Min(realDt,MaxFrameSeconds),ball.transform.position,ball.Hidden);
            for(int f=0;f<ReplayBuffer.Figures;f++)
            {
                var root=figure[f];if(root==null){EndPoint();return;}
                root.GetPositionAndRotation(out var rootPos,out var rootRot);buffer.SetRoot(f,rootPos,rootRot);buffer.SetStanding(f,views[f].Standing);
                for(int p=0;p<ReplayBuffer.Parts;p++)
                {
                    var piece=parts[f*ReplayBuffer.Parts+p];
                    buffer.SetPart(f,p,piece.localPosition,piece.localRotation,piece.localScale);
                }
                var line=trail[f];line.GetPositions(trailPoints);
                buffer.SetTrail(f,line.enabled,line.endColor.a);
                for(int i=0;i<ReplayBuffer.TrailPoints;i++)buffer.SetTrailPoint(f,i,trailPoints[i]);
            }
        }
    }
}
