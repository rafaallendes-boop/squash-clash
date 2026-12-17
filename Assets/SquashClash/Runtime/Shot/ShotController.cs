using SquashClash.Core.Localization;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Input;
using SquashClash.Runtime.Feedback;
using UnityEngine;
namespace SquashClash.Runtime.Shot
{
    // Volley v2 (design 2026-11-20): the director's answer to a touch while the amber ring shows. Ok: the plan to present, the body path the
    // causal reference reads, and Apply, which sends the body to the intercept once the controller has accepted the commit.
    public readonly struct VolleyCommit
    {
        public readonly bool Ok;public readonly ContactPlan Plan;public readonly Func<long,BodyFrame> Body;public readonly Action Apply;public readonly string Reason;
        public VolleyCommit(bool ok,ContactPlan plan,Func<long,BodyFrame> body,Action apply,string reason){Ok=ok;Plan=plan;Body=body;Apply=apply;Reason=reason;}
    }
    // Receives immutable closures from GesturePreview; never subscribes to another input source.
    public sealed class ShotController : MonoBehaviour
    {
        private AppBootstrap app;
        private Func<long,BodyFrame> nextCausalBody,causalBody;
        private double nextReceptionFatigue,receptionFatigue;
        public double ServeReceptionEarlyMs {get;private set;}
        private double nextServeReceptionEarlyMs;
        public void SetNextServeReceptionEarlyMs(double margin)=>nextServeReceptionEarlyMs=margin;
        private bool nextRecordsFatigue,recordsFatigue;
        private Func<long,bool,FatigueArm> nextStrikerFatigue,strikerFatigue;
        // Only Rally/Match call this, so only their shot events carry f_r; practice, SL and AutoQA keep the main schema.
        public void SetNextReceptionFatigue(double factor){nextReceptionFatigue=factor;nextRecordsFatigue=true;}
        // Presentation only: this reception is the rival's serve (the caption on the white ring is shown only then).
        public void SetNextReceptionServe(bool serve){nextServe=serve;}
        public bool ServeReception {get;private set;}
        private bool nextServe;
        // Only Rally/Match call this, for the human's next launch: the striker's arm as (contact step, authoritative). Authoritative is the
        // exact contact (the scheduled callback, or a contact already reached); the preview in between reads the energy as it is now.
        // Practice, SL and AutoQA never set it, so their Solve is the old one.
        public void SetNextStrikerFatigue(Func<long,bool,FatigueArm> provider)=>nextStrikerFatigue=provider;
        // Consumed only by the next launch, then copied into its immutable reference.
        public void SetNextReceptionBody(Func<long,BodyFrame> bodyAt)=>nextCausalBody=bodyAt;
        // Volley v1 (design 2026-11-18): only Rally/Match and the VL1 practice recipe set it, for the next launch only. Given the
        // visible prediction and the bounce plan it returns the volley opportunity. Everything else keeps the single bounce plan.
        public void SetNextVolley(Func<Trajectory,ContactPlan,VolleyOpportunity> planner)=>nextVolley=planner;
        private Func<Trajectory,ContactPlan,VolleyOpportunity> nextVolley,volleyPlanner;
        // Volley v2 (design 2026-11-20): only Rally/Match set it, for the next launch only. With it the offered volley is chosen by a touch
        // while the amber ring shows (GestureBegan); any other touch, and an order without a touch (autopilot), plays the bounce.
        public void SetNextVolleyCommit(Func<Trajectory,double,VolleyCommit> commit)=>nextVolleyCommit=commit;
        private Func<Trajectory,double,VolleyCommit> nextVolleyCommit,volleyCommitter;
        public bool VolleyChoiceByTouch=>volleyCommitter!=null;
        public bool VolleyCommitted {get;private set;}
        // Null until the touch decides: "committed", or why the volley was given up (touch-outside-amber, commit-unreachable...).
        public string VolleyChoice {get;private set;}
        // The light tick when the amber ring becomes visible (v2 only), once per reception.
        public int VolleyHapticCount {get;private set;}
        private bool volleyHapticFired;
        private Func<long,BodyFrame> receptionBody;
        private bool volleySwitched;
        public VolleyOpportunity Volley {get;private set;}
        public PresentedPlans VolleyPresented {get;private set;}
        public CausalReference VolleyCausalReference {get;private set;}
        // The reference of the opportunity the accepted order used (the bounce one unless it was a volley).
        public CausalReference UsedCausalReference {get;private set;}
        public Opportunity LastOpportunity {get;private set;}
        // The volley ring is shown first, until the split instant S; then the bounce ring.
        public bool VolleyShown=>Volley.Exists&&!volleySwitched;
        public ContactPlan ShownPlan=>VolleyShown?Volley.Plan:Plan;
        public static readonly Color VolleyTint=new Color(1f,.72f,.16f);
        private readonly Queue<(ClosedGesture Gesture, GuidedOrder Guided)> orders =
            new Queue<(ClosedGesture, GuidedOrder)>();
        private GuidedOrder guidedOrder;
        private object guidedToken;
        private long guidedLaunch;
        private Func<ClosedGesture, bool> guidedAdmission;
        private sealed class GuidedOrder
        {
            internal object Token;
            internal ContactPlan Plan;
            internal double Target;
            internal string Kind;
            internal string AttemptId;
        }

        [Serializable] private sealed class GuidedTouch
        {
            public long LaunchId;
            public string AttemptId;
            public double TouchBeganAtReal, TouchReleaseAtReal, TouchReceivedAtReal, ReleaseEventAtReal;
        }
        private readonly HashSet<string> seen=new HashSet<string>();
        private ShotRecord pendingContact;
        private int recordVersion;
        private double? closedAt;
        private double plannerCost,lastTempo,lastSlow;
        private bool lastPaused;
        private long lastDrops;
        private TimingRingView ring;
        private ShotNoteView notes;
        private ShotFeedback feedback;
        public CausalReference CausalReference {get;private set;}
        public CausalShotResult LastCausal {get;private set;}
        // Front deep drive (design 2026-11-20): DEV switch to compare with and without the human side-wall guard. Default on,
        // not remembered between launches and not a DefaultPreset key.
        public static bool FrontDeepDriveOn=true;
        // Lob guard (design 2026-12-14-guardia-globo): DEV switch for the human guard that slows a lob (aim of 3 m or more) that would go out or hit
        // the back wall before its first bounce. Default on, not remembered between launches and not a DefaultPreset key.
        public static bool LobGuardOn=true;
        // Two-wall shot (design 2026-11-20-boast-predeclaration): the director opens the side-wall aim for Rally/Match play. Never while the
        // human chooses the serve (ServeAim), and never in practice, SL or AutoQA, where no gate is set.
        public Func<bool> SideAimGate {get;set;}
        public bool SideAimOpen=>ServeAim==null&&SideAimGate!=null&&SideAimGate();
        public BoastInfo LastBoast {get;private set;}
        // The stroke leaving through ShotResolved was an applied two-wall shot: its authoritative solve used the boast solver and did not fall back
        // to the front wall. Read it inside the ShotResolved callback; cleared at every launch. Not derived from LastBoast.
        public bool LastStrokeBoast {get;private set;}
        private bool authoritativeBoast;
        // Serve kinds (design 2026-11-20-serve): set by the director only in the pause before the human's own serve with «Saque nuevo» on. While
        // set, a touch may begin, the volley choice is skipped and the closed gesture goes here instead of the stroke path (no shot record, no timing).
        public Func<ClosedGesture,bool> ServeAim {get;set;}
        // A released touch with a front-wall aim: a pulled swing, a tap or a touch released without pulling. Cancels choose nothing.
        private static bool ServeOrder(in ClosedGesture o)=>o.HasRelease&&Finite(o.Aim.x)&&Finite(o.Aim.y)&&(o.Outcome==GestureOutcome.Swing||o.Outcome==GestureOutcome.Tap||o.Outcome==GestureOutcome.AbandonedNoPull);
        public ShotConfig Snapshot {get;private set;}
        public ContactPlan Plan {get;private set;}
        public PresentedPlans Presented {get;private set;}=new PresentedPlans();
        public ShotRecord LastRecord {get;private set;}
        public ShotRecord LastClosureRecord {get;private set;}
        public ShotSolution LastSolution {get;private set;}
        public bool AttemptConsumed {get;private set;}
        public bool WaitingForContact {get;private set;}
        public bool PracticeEnabled=>Snapshot?.Reception.GetBool("practice.enabled")??false;
        public bool Available=>PracticeEnabled&&app.Host.ActiveConfig.Backend=="P2-Analytic";
        public string UnavailableReason=>PracticeEnabled&&!Available?Loc.Get("shot.p1Unavailable"):"";
        public string LastDiscardReason {get;private set;}
        public event Action<ShotRecord> GestureClosed;
        public event Action<ShotRecord> ShotResolved;
        public event Action<ShotPresentation> PresentationDelivered;
        public event Action<SwingIntent> SwingAccepted;
        public ShotPresentation? LastPresentation {get;private set;}
        public int PresentationCount {get;private set;}
        public int PresentationDiscrepancyCount=>gate.DiscrepancyCount;
        public string LastPresentationDiscrepancy=>gate.LastDiscrepancy;
        private readonly ShotPresentationGate gate=new ShotPresentationGate();
        public void Initialize(AppBootstrap app)
        {
            if(this.app!=null)return;this.app=app;
            app.Host.Launched+=OnLaunched;app.Host.ShotApplied+=OnApplied;
            ring=gameObject.AddComponent<TimingRingView>();ring.CutoffActivated+=RecordAidCutoff;notes=gameObject.AddComponent<ShotNoteView>();notes.Initialize(app);
            feedback=gameObject.AddComponent<ShotFeedback>();feedback.Initialize();PresentationDelivered+=feedback.Present;
            gameObject.AddComponent<SwingView>().Initialize(app,this);gameObject.AddComponent<PerfectFlashView>().Initialize(app,this);gameObject.AddComponent<VolleyBurstView>().Initialize(app,this);gameObject.AddComponent<ReceptionCaptionView>().Initialize(app,this,ring);
            OnLaunched(app.Host.ActiveConfig);
        }
        private void OnLaunched(EffectiveConfig cfg)
        {
            ServeReceptionEarlyMs=nextServeReceptionEarlyMs;nextServeReceptionEarlyMs=0;
            ServeReception=nextServe;nextServe=false;
            strikerFatigue=nextStrikerFatigue;nextStrikerFatigue=null;
            receptionFatigue=nextReceptionFatigue;nextReceptionFatigue=0;recordsFatigue=nextRecordsFatigue;nextRecordsFatigue=false;
            CausalReference=null;LastCausal=default;causalBody=nextCausalBody;nextCausalBody=null;
            volleyPlanner=nextVolley;nextVolley=null;volleyCommitter=nextVolleyCommit;nextVolleyCommit=null;VolleyCommitted=false;VolleyChoice=null;volleyHapticFired=false;receptionBody=causalBody;volleySwitched=false;Volley=default;VolleyPresented=null;VolleyCausalReference=null;UsedCausalReference=null;LastOpportunity=Opportunity.Bounce;LastStrokeBoast=authoritativeBoast=false;
            Snapshot=new ShotConfig(cfg.Source);ring.BeginReception(Snapshot.Reception.GetInt("timing.aidLevel"));Haptics.Enabled=Snapshot.Reception.GetBool("feedback.haptics");seen.Clear();Presented=new PresentedPlans();AttemptConsumed=WaitingForContact=false;
            guidedOrder=null;
            LastRecord=LastClosureRecord=pendingContact=null;gate.Reset(app.Host.LaunchId);LastPresentation=null;PresentationCount=0;LastDiscardReason=null;LastSolution=default;closedAt=null;recordVersion=0;
            double start=Stopwatch.GetTimestamp();
            var legal=new LegalSettings((float)cfg.Source.Get("legal.minHeight"),(float)cfg.Source.Get("legal.maxHeight"),cfg.Physics.StepHz,cfg.Physics.Gravity,cfg.Physics.BallRadius,cfg.Court);
            Plan=Available?ContactPlanner.Plan(app.Host.Prediction,Snapshot.Body,cfg.Court,legal,1):default;
            if(Available&&volleyPlanner!=null){Volley=volleyPlanner(app.Host.Prediction,Plan);if(Volley.Exists)VolleyPresented=new PresentedPlans();}
            plannerCost=(Stopwatch.GetTimestamp()-start)*1000/Stopwatch.Frequency;
            CaptureClockContext();PresentCurrentPlan();
            if(Available&&volleyPlanner!=null)RecordOpportunity();
            app.GetComponentInChildren<AimReticleView>(true)?.ShowFeasible(default,false);
            if(PracticeEnabled&&!Available)notes.ShowText(UnavailableReason);
        }
        private void CaptureClockContext(){lastTempo=app.Clock.Tempo;lastSlow=app.Clock.DebugSlowMotion;lastPaused=app.Clock.Paused;lastDrops=app.Clock.DroppedSinceRestart;}
        private void PresentCurrentPlan()
        {
            if(!Available){ring.Show(default,0,false,Snapshot.Timing);return;}
            double target=0;
            bool mapped=Plan.Exists&&Plan.TStarStep>=0&&app.Host.ClockMap.TrySimToReal(Plan.TStarStep,0,out target);
            double presented=Time.realtimeSinceStartupAsDouble;
            // A paused map has no target yet: do not publish a fabricated target=0.
            // With no visible mapped plan the existing contract returns NotEvaluable.
            if(!Plan.Exists||mapped)Presented.Present(presented,Plan,target);
            if(mapped&&CausalReference==null)
            {
                CausalReference=CausalQuality.Prepare(app.Host.Prediction,Plan,app.Host.ClockMap,Snapshot.Timing,presented,app.Host.ActiveConfig.Tempo,causalBody);
                causalBody=null;
            }
            double volleyTarget=0;bool volleyMapped=false;
            if(Volley.Exists)
            {
                volleyMapped=app.Host.ClockMap.TrySimToReal(Volley.Plan.TStarStep,0,out volleyTarget);
                if(volleyMapped)
                {
                    VolleyPresented.Present(presented,Volley.Plan,volleyTarget);
                    // Its own frozen zone, prepared before any attempt with the same body path (D36 within each opportunity).
                    if(VolleyCausalReference==null)
                        try{VolleyCausalReference=CausalQuality.Prepare(app.Host.Prediction,Volley.Plan,app.Host.ClockMap,Snapshot.Timing,presented,app.Host.ActiveConfig.Tempo,receptionBody);}
                        catch(ArgumentException){DropVolley("causal-zone");}
                        catch(InvalidOperationException){DropVolley("causal-zone");}
                }
            }
            if(VolleyShown){ring.SetTint(VolleyTint);ring.Show(Volley.Plan,volleyTarget,volleyMapped&&!AttemptConsumed,Snapshot.Timing);}
            else{ring.SetTint(Color.white);ring.Show(Plan,target,mapped&&!AttemptConsumed,Snapshot.Timing);}
            RecordLaunchTiming();
        }
        private void DropVolley(string reason)
        {if(AttemptConsumed)return;Volley=VolleyOpportunity.None(reason);VolleyPresented=null;VolleyCausalReference=null;}
        // At the split instant S the volley ring gives way to the bounce ring (a new opportunity, not a replan).
        private void TickVolleySwitch()
        {
            if(!VolleyShown||!Available||double.IsInfinity(Volley.SplitSteps))return;
            var split=SimTime.FromSteps(Volley.SplitSteps);
            if(!app.Host.ClockMap.TrySimToReal(split.Step,split.Fraction,out double at)||app.Host.ObservedRealTime<at)return;
            volleySwitched=true;ring.BeginOpportunity();ring.SetTint(Color.white);
            double target=0;bool mapped=Plan.Exists&&Plan.TStarStep>=0&&app.Host.ClockMap.TrySimToReal(Plan.TStarStep,0,out target);
            ring.Show(Plan,target,mapped&&!AttemptConsumed,Snapshot.Timing);
        }
        // The amber ring's window in real time: from the moment it shows (its presentation at the launch) to the split S.
        public bool TryVolleyWindow(out double from,out double until)
        {
            from=until=0;if(!Volley.Exists||!app.Host.ClockMap.TrySimToReal(Volley.Plan.TStarStep,0,out double target))return false;
            from=app.Host.LaunchRealTime;
            if(double.IsPositiveInfinity(Volley.SplitSteps)){until=double.PositiveInfinity;return true;}
            var split=SimTime.FromSteps(Volley.SplitSteps);return app.Host.ClockMap.TrySimToReal(split.Step,split.Fraction,out until);
        }
        // Volley v2: the touch-down of a gesture (GesturePreview, after CanBegin). Inside the amber window it chooses the volley; any other
        // touch gives the volley up for this reception. Without a v2 offer it does nothing.
        public void GestureBegan(double eventTimeReal)
        {
            if(ServeAim!=null||volleyCommitter==null||!Volley.Exists||VolleyCommitted||AttemptConsumed||!Available)return;
            // Judged in simulation steps, like OpportunityContract.Select: a real time recomputed from S can move in its last bit as the
            // clock map grows, so the end of the window is S itself (plus a micro-step tolerance).
            bool inside=TryVolleyWindow(out double from,out _)&&eventTimeReal>=from&&app.Host.ClockMap.TryRealToSim(eventTimeReal,out long touchStep,out double touchFraction)
                &&touchStep+touchFraction<=Volley.SplitSteps+1e-6;
            if(!inside){DeclineVolley("touch-outside-amber",eventTimeReal);return;}
            var c=volleyCommitter(app.Host.Prediction,eventTimeReal);
            if(!c.Ok||!c.Plan.Exists||c.Plan.TStarStep<0||!app.Host.ClockMap.TrySimToReal(c.Plan.TStarStep,0,out double target)){DeclineVolley(c.Reason??"commit-unreachable",eventTimeReal);return;}
            CausalReference reference;
            try{reference=CausalQuality.Prepare(app.Host.Prediction,c.Plan,app.Host.ClockMap,Snapshot.Timing,eventTimeReal,app.Host.ActiveConfig.Tempo,c.Body);}
            catch(ArgumentException){DeclineVolley("causal-zone",eventTimeReal);return;}
            catch(InvalidOperationException){DeclineVolley("causal-zone",eventTimeReal);return;}
            // The chosen volley is now the only opportunity of this reception: no split, every release is judged against it.
            Volley=new VolleyOpportunity(c.Plan,double.PositiveInfinity,"offered");VolleyCommitted=true;VolleyChoice="committed";
            VolleyPresented=new PresentedPlans();VolleyPresented.Present(eventTimeReal,c.Plan,target);VolleyCausalReference=reference;
            c.Apply?.Invoke();
            ring.SetTint(VolleyTint);ring.Show(c.Plan,target,!AttemptConsumed,Snapshot.Timing);
            RecordVolleyChoice(eventTimeReal);
        }
        private void DeclineVolley(string reason,double eventTimeReal)
        {
            if(AttemptConsumed)return;
            VolleyChoice=reason;Volley=VolleyOpportunity.None(reason);VolleyPresented=null;VolleyCausalReference=null;
            if(!volleySwitched)
            {
                volleySwitched=true;ring.BeginOpportunity();ring.SetTint(Color.white);
                double target=0;bool mapped=Plan.Exists&&Plan.TStarStep>=0&&app.Host.ClockMap.TrySimToReal(Plan.TStarStep,0,out target);
                ring.Show(Plan,target,mapped&&!AttemptConsumed,Snapshot.Timing);
            }
            RecordVolleyChoice(eventTimeReal);
        }
        private void TickVolleyHaptic()
        {
            if(volleyCommitter==null||volleyHapticFired||!VolleyShown||!Available||!TryVolleyWindow(out double from,out _)||app.Host.ObservedRealTime<from)return;
            volleyHapticFired=true;VolleyHapticCount++;Haptics.Impact(HapticStyle.Discreet);
        }
        public bool CanBegin(double eventTime,out string reason)
        {
            reason=null;if(ServeAim!=null||!PracticeEnabled)return true;
            if(!Available){reason="unsupported-backend";return false;}
            if(AttemptConsumed){reason="attempt-consumed";return false;}
            if(double.IsNaN(eventTime)||double.IsInfinity(eventTime)||eventTime<app.Host.LaunchRealTime||closedAt.HasValue&&eventTime>closedAt.Value)
            {reason="outside-reception";return false;}
            return true;
        }
        internal void ArmGuided(object token, long launchId, Func<ClosedGesture, bool> admission)
        {
            guidedToken = token;
            guidedLaunch = launchId;
            guidedAdmission = admission;
        }

        internal void DisarmGuided(object token)
        {
            if (!ReferenceEquals(token, guidedToken)) return;
            guidedToken = null;
            guidedAdmission = null;
        }

        internal bool HasPendingSwing(long launchId)
        {
            foreach (var entry in orders)
                if (entry.Gesture.LaunchId == launchId && entry.Gesture.Outcome == GestureOutcome.Swing) return true;
            return WaitingForContact && app.Host.LaunchId == launchId;
        }

        internal bool CanDeliverGuided(ClosedGesture order, ContactPlan plan, double target)
        {
            var host = app.Host;
            return order.LaunchId == host.LaunchId && guidedLaunch == host.LaunchId && app.DevHasInputFocus &&
                !app.Clock.Paused && Plan.Version == plan.Version && !AttemptConsumed &&
                host.ObservedRealTime >= order.ReleaseAt &&
                GuidedShotTiming.Matches(Presented, order.ReleaseAt, plan, target, out double publishedAt) &&
                !host.ClockMap.InvalidSince(Math.Max(order.BeganAt, publishedAt)) &&
                (plan.TStarStep > host.Current.Step ? host.IsRunning : host.TryGetHistoricalState(plan.TStarStep, out _));
        }

        internal bool EnqueueGuided(object token, ClosedGesture order, ClosedGesture original, ContactPlan plan,
            double target, bool held)
        {
            if (guidedOrder != null || token == null || !ReferenceEquals(token, guidedToken) ||
                !CanDeliverGuided(order, plan, target)) return false;

            guidedOrder = new GuidedOrder
            {
                Token = token, Plan = plan, Target = target, AttemptId = order.AttemptId,
                Kind = held ? "guided-held" : "guided-scheduled"
            };
            var trace = new GuidedTouch
            {
                LaunchId = order.LaunchId, AttemptId = order.AttemptId, TouchBeganAtReal = original.BeganAt,
                TouchReleaseAtReal = original.ReleaseAt, TouchReceivedAtReal = original.ReceivedAt,
                ReleaseEventAtReal = order.ReleaseAt
            };
            app.Metrics?.Write(guidedOrder.Kind + "-touch", app.Host.ActiveConfig, app.ActivePresetName,
                app.ActivePresetFileHash, app.Tuning.PendingKeys.Count, app.MetricsSeed, !app.Clock.MetricsInvalid,
                app.Clock.DroppedSinceRestart, JsonUtility.ToJson(trace));
            orders.Enqueue((order, guidedOrder));
            return true;
        }

        public void Enqueue(ClosedGesture gesture)
        {
            if (guidedToken != null && gesture.LaunchId == guidedLaunch &&
                guidedAdmission?.Invoke(gesture) == true) return;
            orders.Enqueue((gesture, null));
        }
        public void ProcessPending()
        {
            if(app==null)return;
            RefreshClockPresentation();TickVolleySwitch();TickVolleyHaptic();
            while(orders.Count>0)
            {
                var entry=orders.Dequeue();
                var guided=entry.Guided;
                if(guided!=null&&(!ReferenceEquals(guided.Token,guidedToken)||
                    !CanDeliverGuided(entry.Gesture,guided.Plan,guided.Target)))
                {
                    Discard(entry.Gesture,"guided-context-changed",guided.Kind);
                    continue;
                }
                Process(entry.Gesture,guided?.Kind);
            }
        }
        private void Process(ClosedGesture order,string provenance)
        {
            if(ServeAim!=null){if(ServeOrder(order))ServeAim(order);return;}
            if(order.LaunchId!=app.Host.LaunchId){Discard(order,"wrong-launch",provenance);return;}
            if(!PracticeEnabled)return;
            if(!Available){Discard(order,"unsupported-backend",provenance);return;}
            if(string.IsNullOrEmpty(order.AttemptId)||!seen.Add(order.AttemptId)){Discard(order,"duplicate-order",provenance);return;}
            LastClosureRecord=BaseRecord(order);LastClosureRecord.Result="Closure";Write("shot-gesture",LastClosureRecord,provenance);GestureClosed?.Invoke(LastClosureRecord);
            if(order.Outcome!=GestureOutcome.Swing)return;
            if(AttemptConsumed){Discard(order,"attempt-consumed",provenance);return;}
            if(!order.HasRelease||!Finite(order.ReleaseAt)||!Finite(order.BeganAt)||order.ReleaseAt<order.BeganAt||!Finite(order.P)||order.P<0||order.P>1||!Finite(order.Aim.x)||!Finite(order.Aim.y)||order.Source==null)
            {Discard(order,"invalid-order",provenance);return;}
            if(!CanBegin(order.BeganAt,out var reason)){Discard(order,reason,provenance);return;}
            // Reserve before any callback or solver. Failed timing / no plan / system failure never reopens it.
            AttemptConsumed=true;authoritativeBoast=false;var shot=Snapshot.WithGesture(order.Source);
            // The opportunity whose segment holds the release (spec 7.1.3 case 14); always the bounce one without a volley.
            // v2: an offered volley that no touch chose is never taken (autopilot orders have no touch).
            var offered=volleyCommitter!=null&&!VolleyCommitted?VolleyOpportunity.None("not-chosen"):Volley;
            LastOpportunity=OpportunityContract.Select(order.ReleaseAt,app.Host.ClockMap,shot.Timing,offered);
            bool volley=LastOpportunity==Opportunity.Volley;var used=volley?Volley.Plan:Plan;UsedCausalReference=volley?VolleyCausalReference:CausalReference;
            SwingAccepted?.Invoke(new SwingIntent(order.LaunchId,order.AttemptId,used.Side,volley,used.PStar.y));
            var authoritative=AuthoritativeTrajectory();
            var decision=OpportunityContract.Decide(order.ReleaseAt,Presented,offered.Exists?VolleyPresented:null,offered,app.Host.ClockMap,authoritative,shot.Timing,false,out _,ServeReceptionEarlyMs);
            var record=BaseRecord(order);
            if(volley){record.KInSteps=used.KIn.Steps;record.KOutSteps=used.KOut.Steps;record.TStarStep=used.TStarStep;record.Side=used.Side.ToString();}
            FillDecision(record,decision);record.Version=++recordVersion;LastRecord=record;Write("shot-order",record,provenance);
            if(volleyPlanner!=null)RecordOpportunityOrder(order.AttemptId);
            ring.Show(Plan,record.TargetContactAtReal,false,Snapshot.Timing);
            if(decision.Result!=ShotResult.Perfect&&decision.Result!=ShotResult.Valid){Finish(record);return;}
            if(decision.ContactStep<=app.Host.Current.Step&&!app.Host.TryGetHistoricalState(decision.ContactStep,out _))
            {Fault(record,ShotResult.NotEvaluable,"history-expired");return;}
            long offset=decision.ContactStep-authoritative.States[0].Step;
            if(offset<0||offset>=authoritative.States.Count){Fault(record,ShotResult.NotEvaluable,"contact-state-unavailable");return;}
            var contact=authoritative.States[(int)offset];
            LastSolution=Solve(shot,order,contact,record,decision.ContactStep<=app.Host.Current.Step);FillSolution(record,LastSolution,contact);
            var reticle=app.GetComponentInChildren<AimReticleView>(true);reticle.gameObject.SetActive(true);
            ShowShot(reticle,order,LastSolution);
            if(!LastSolution.Solved){Fault(record,ShotResult.SystemFault,LastSolution.Reason);return;}
            pendingContact=record;
            if(decision.ContactStep>app.Host.Current.Step)
            {
                WaitingForContact=true;
                bool accepted=app.Host.ScheduleShot(order.LaunchId,decision.ContactStep,state=>
                {
                    LastSolution=Solve(shot,order,state,record,true);FillSolution(record,LastSolution,state);ShowShot(reticle,order,LastSolution);
                    return LastSolution.Solved?LastSolution.Velocity:new Vector3(float.NaN,0,0);
                },order.ReleaseAt);
                if(!accepted)Fault(record,ShotResult.SystemFault,"schedule-rejected");
            }
            else
            {
                var result=app.Host.ApplyShot(order.LaunchId,decision.ContactStep,LastSolution.Velocity,order.ReleaseAt);
                if(!result.Applied)Fault(record,result.Reason=="history-expired"?ShotResult.NotEvaluable:ShotResult.SystemFault,result.Reason);
            }
        }
        private Trajectory AuthoritativeTrajectory()
        {
            var host=app.Host;var t=new Trajectory();
            foreach(var predicted in host.Prediction.States)t.States.Add(host.TryGetHistoricalState(predicted.Step,out var actual)?actual:predicted);
            t.Contacts.AddRange(host.CanonicalContacts);
            foreach(var e in host.Prediction.Contacts)if(e.Step>host.Current.Step)t.Contacts.Add(e);
            t.Exit=host.Prediction.Exit;return t;
        }
        private ShotSolution Solve(ShotConfig shot,ClosedGesture order,BallState contact,ShotRecord record,bool authoritative)
        {
            double start=Stopwatch.GetTimestamp();
            var cfg=app.Host.ActiveConfig;
            string provenance=GuidedProvenance(order.LaunchId,order.AttemptId);
            var reference=UsedCausalReference??CausalReference;var body=reference.BodyAt(contact.Step);
            var arm=strikerFatigue!=null?strikerFatigue(contact.Step,authoritative):FatigueArm.None;
            var factory=new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold);
            var aim=order.Aim;
            if(!order.Side.Exists)
            {
                var court=cfg.Court;
                float radius=cfg.Physics.BallRadius,maxX=(float)(court.Width-radius);
                if(aim.x>=0&&aim.x<=court.Width)
                {
                    if(aim.x<radius)aim.x=radius;
                    else if(aim.x>maxX)aim.x=maxX;
                }
            }
            // A side-wall aim is the two-wall shot: the same causal vectors and arm, the boast solver, and no front deep drive guard.
            var boast=default(BoastInfo);
            LastCausal=order.Side.Exists?CausalQuality.SolveBoast(reference,body,contact.Position,order.Side,order.P,cfg,factory,arm,ShotIntentSolver.DefaultFootprintRadius,out boast)
                :CausalQuality.Solve(reference,body,contact.Position,aim,order.P,cfg,factory,arm);
            if(order.Side.Exists)
            {
                LastBoast=boast;
                var line=new BoastTrace{launchId=order.LaunchId,attemptId=order.AttemptId,contactStep=contact.Step,authoritative=authoritative,wall=order.Side.Wall.ToString(),aimZ=order.Side.Z,aimY=order.Side.Y,
                    usedZ=boast.Used.Z,usedY=boast.Used.Y,frontX=boast.Front.x,frontY=boast.Front.y,requestedSpeed=boast.RequestedSpeed,speed=boast.Speed,evaluations=boast.Evaluations,reason=boast.Reason,solved=boast.Solved,
                    fellBack=LastCausal.FellBack,fallbackX=LastCausal.FallbackAim.x,fallbackY=LastCausal.FallbackAim.y};
                app.Metrics?.Write(TraceKind("shot-boast",provenance),cfg,record.Preset,record.FileHash,record.Pending,record.Seed,!app.Clock.MetricsInvalid,app.Clock.DroppedSinceRestart,JsonUtility.ToJson(line));
            }
            // Only the authoritative solve decides what the stroke was; a preview solve before the contact claims nothing.
            if(authoritative)authoritativeBoast=order.Side.Exists&&boast.Solved&&!LastCausal.FellBack;
            var trace=CausalShotTrace.Create("Human",order.LaunchId,order.AttemptId,contact.Step,reference,body,LastCausal);
            app.Metrics?.Write(TraceKind("shot-causal",provenance),cfg,record.Preset,record.FileHash,record.Pending,record.Seed,!app.Clock.MetricsInvalid,app.Clock.DroppedSinceRestart,JsonUtility.ToJson(trace));
            var solution=LastCausal.Solution;
            // Front deep drive (design 2026-11-20): human-only side-wall guard after the causal layer and the intention. Off, or
            // outside its zone, the causal solution is used bit for bit. One metrics line per solve inside the zone.
            // A boast that fell back is a front-wall shot at its fallback aim, so it takes the whole front-wall path, the guard included.
            var frontAim=order.Side.Exists?LastCausal.FallbackAim:aim;
            if((!order.Side.Exists||LastCausal.FellBack)&&FrontDeepDrive.Active(order.P,contact.Position,frontAim,cfg.Court))
            {
                var original=solution;var info=new FrontDeepInfo("switched-off",0,0);
                if(FrontDeepDriveOn)solution=FrontDeepDrive.Apply(contact.Position,frontAim,order.P,original,cfg.Court,factory,cfg.Physics,ShotIntentSolver.DefaultFootprintRadius,out info);
                var deep=new FrontDeepTrace{launchId=order.LaunchId,attemptId=order.AttemptId,contactStep=contact.Step,on=FrontDeepDriveOn,acted=info.Acted,reason=info.Reason,
                    t=info.T,evaluations=info.Evaluations,originalX=original.TargetUsed.x,chosenX=solution.TargetUsed.x,y=solution.TargetUsed.y};
                app.Metrics?.Write(TraceKind("front-deep",provenance),cfg,record.Preset,record.FileHash,record.Pending,record.Seed,!app.Clock.MetricsInvalid,app.Clock.DroppedSinceRestart,JsonUtility.ToJson(deep));
            }
            // Lob guard (design 2026-12-14): human-only, after the front deep drive and never for a declared two-wall shot. Off, or outside its
            // zone, the solution is used bit for bit. One metrics line per solve inside the zone.
            if(!order.Side.Exists&&LobGuard.Active(aim,solution))
            {
                var original=solution;var info=new LobGuardInfo("switched-off",0,0,0);
                if(LobGuardOn)solution=LobGuard.Apply(contact.Position,aim,order.P,original,cfg.Court,factory,cfg.Physics,ShotIntentSolver.DefaultFootprintRadius,ShotPaceSettings.From(cfg.Source).VMin,out info);
                var lob=new LobGuardTrace{launchId=order.LaunchId,attemptId=order.AttemptId,contactStep=contact.Step,on=LobGuardOn,acted=info.Acted,reason=info.Reason,
                    originalSpeed=original.Speed,chosenSpeed=solution.Speed,y=solution.TargetUsed.y,evaluations=info.Evaluations};
                app.Metrics?.Write(TraceKind("lob-guard",provenance),cfg,record.Preset,record.FileHash,record.Pending,record.Seed,!app.Clock.MetricsInvalid,app.Clock.DroppedSinceRestart,JsonUtility.ToJson(lob));
            }
            record.PaceDistanceM=LastCausal.Pace.DistanceM;record.PaceGamma=LastCausal.Pace.Gamma;record.RequestedSpeedLinear=LastCausal.Pace.LinearSpeed;record.RequestedSpeed=LastCausal.Pace.Speed;
            record.SolverCostMs+=(Stopwatch.GetTimestamp()-start)*1000/Stopwatch.Frequency;return solution;
        }
        // The frozen reticle marks the aim the ball really takes: lowered for feasibility, moved by the drive intention (G1 A2) or by the front deep drive or lob guard.
        // A boast marks where it will meet the front wall.
        private static void ShowEffectiveAim(AimReticleView reticle,ShotSolution s)
            =>reticle.ShowFeasible(s.TargetUsed,s.Solved&&(s.TargetLowered||s.Reason=="intent-drive"||s.Reason==FrontDeepDrive.ReasonActed||s.Reason==LobGuard.ReasonActed||s.Reason==BoastSolver.ReasonExact||s.Reason==BoastSolver.ReasonNearest));
        // The reticle shows the shot that goes out: the boast on its side wall with its front-wall point, a boast that fell back as a
        // front-wall aim at its fallback point, every other order as before.
        private void ShowShot(AimReticleView reticle,ClosedGesture order,ShotSolution s)
        {
            var court=app.Host.ActiveConfig.Court;
            if(!order.Side.Exists)reticle.SetAim(order.Aim,AimState.Frozen,court);
            else if(LastCausal.FellBack)reticle.SetAim(LastCausal.FallbackAim,AimState.Frozen,court);
            else reticle.SetSideAim(order.Side,court);
            ShowEffectiveAim(reticle,s);
        }
        [Serializable] private sealed class BoastTrace
        {public long launchId,contactStep;public string attemptId,wall,reason;public bool authoritative,solved,fellBack;public float aimZ,aimY,usedZ,usedY,frontX,frontY,requestedSpeed,speed,fallbackX,fallbackY;public int evaluations;}
        private static void FillSolution(ShotRecord r,ShotSolution s,BallState contact)
        {
            r.Solved=s.Solved;r.ContactX=contact.Position.x;r.ContactY=contact.Position.y;r.ContactZ=contact.Position.z;r.SpeedRaised=s.SpeedRaised;r.TargetLowered=s.TargetLowered;
            r.TargetUsedX=s.TargetUsed.x;r.TargetUsedY=s.TargetUsed.y;r.Speed=s.Speed;r.VelocityX=s.Velocity.x;r.VelocityY=s.Velocity.y;r.VelocityZ=s.Velocity.z;
        }
        private void OnApplied(ShotApplyResult result)
        {
            if(pendingContact==null||pendingContact.LaunchId!=app.Host.LaunchId||pendingContact.ContactStep!=result.ContactStep)return;
            var record=pendingContact;pendingContact=null;WaitingForContact=false;
            if(!result.Applied){Fault(record,ShotResult.SystemFault,result.Reason);return;}
            record.Applied=true;record.Reason=result.Reason;record.StepsResimulated=result.StepsResimulated;record.JumpMeters=result.JumpMeters;
            record.JumpPixels=Finite(result.JumpPixels)?result.JumpPixels:0;record.HasJumpPixels=Finite(result.JumpPixels);record.JumpBallDiameters=result.JumpBallDiameters;
            record.ObsoleteEffects=result.ObsoleteEffects;record.OrderAgeMs=result.OrderAgeMs;record.ReconstructionCostMs=result.ReconstructionCostMs;
            record.PredictionCostMs=result.PredictionCostMs;record.ReconciliationCostMs=result.ReconciliationCostMs;
            Finish(record);
        }
        private void Fault(ShotRecord record,ShotResult result,string reason)
        {pendingContact=null;WaitingForContact=false;record.Result=result.ToString();record.Reason=reason;Finish(record);}
        private void Finish(ShotRecord record)
        {
            string provenance=GuidedProvenance(record.LaunchId,record.AttemptId);
            bool heldPerfect=provenance=="guided-held"&&record.Applied&&record.Result==nameof(ShotResult.Perfect);
            record.Version=++recordVersion;LastRecord=record;Write("shot",record,provenance);
            if(heldPerfect)notes.ShowText(string.Empty);else notes.Show(record);
            LastStrokeBoast=authoritativeBoast&&record.Applied&&(record.Result==nameof(ShotResult.Perfect)||record.Result==nameof(ShotResult.Valid));
            Present(record,provenance,heldPerfect);
            ShotResolved?.Invoke(record);
        }
        private void Present(ShotRecord record,string provenance,bool heldPerfect)
        {
            int before=gate.DiscrepancyCount;
            if(!gate.TryDeliver(record,app.Host.LaunchId,out var p,out _))
            {if(gate.DiscrepancyCount>before)WriteDiscrepancy(record,provenance);return;}
            if(heldPerfect)
                p=new ShotPresentation(p.LaunchId,p.AttemptId,PresentationCategory.Valid,p.Version,p.Fail,p.DeltaMs,
                    p.HasContact,p.ContactStep,p.ContactPosition,p.Side);
            LastPresentation=p;PresentationCount++;WritePresentation(p,provenance);PresentationDelivered?.Invoke(p);
        }
        public void CloseReception()
        {
            if(!PracticeEnabled||!Available||closedAt.HasValue)return;
            closedAt=app.Host.ObservedRealTime;ring.Show(Plan,0,false,Snapshot.Timing);
            if(AttemptConsumed)return;
            var record=new ShotRecord{LaunchId=app.Host.LaunchId,Version=++recordVersion,Result=(Plan.Exists||Volley.Exists?ShotResult.NoOrder:ShotResult.Unreachable).ToString(),Reason="reception-ended-without-order",
                LaunchHash=Snapshot.Reception.Hash,Preset=app.ActivePresetName,FileHash=app.ActivePresetFileHash,Build=app.Build.Label,Seed=app.MetricsSeed,ProcessingAtReal=app.Host.ObservedRealTime,
                PlanVersion=Plan.Version,KInSteps=Plan.KIn.Steps,KOutSteps=Plan.KOut.Steps,TStarStep=Plan.TStarStep,PlannerCostMs=plannerCost};
            LastRecord=record;Write("shot",record);notes.Show(record);ShotResolved?.Invoke(record);
        }
        private ShotRecord BaseRecord(ClosedGesture o)
        {
            var timing=Snapshot.Timing;
            return new ShotRecord{LaunchId=o.LaunchId,AttemptId=o.AttemptId,PredecessorId=o.PredecessorId,FingerId=o.FingerId,GestureOutcome=o.Outcome.ToString(),Reason=o.Reason,
                HasRelease=o.HasRelease,BeganAtReal=o.BeganAt,ReleaseEventAtReal=o.HasRelease?o.ReleaseAt:0,InputReceivedAtReal=o.ReceivedAt,ProcessingAtReal=app.Host.ObservedRealTime,
                Power=o.P,AimX=o.Aim.x,AimY=o.Aim.y,LaunchHash=o.LaunchHash??Snapshot.Reception.Hash,GestureHash=o.Source?.Hash,Preset=o.PresetName??app.ActivePresetName,FileHash=o.FileHash??app.ActivePresetFileHash,
                Build=o.BuildLabel??app.Build.Label,Seed=o.BuildLabel!=null?o.Seed:app.MetricsSeed,Pending=o.BuildLabel!=null?o.Pending:app.Tuning.PendingKeys.Count,O2Count=o.O2Count,ProjectionObservedAt=o.ProjectionObservedAt,LockObservedAt=o.LockObservedAt,
                AidLevel=Snapshot.Reception.GetInt("timing.aidLevel"),AidCutoff=ring.CutoffLatched,AidCutoffTarget=ring.CutoffTarget,AidCutoffPlanVersion=ring.CutoffPlanVersion,
                CuePhase=CueAt(o.HasRelease?o.ReleaseAt:app.Host.ObservedRealTime),
                ValidLimitOn=timing.ValidLimitOn,EarlySoft=timing.EarlySoft,AssistMs=timing.AssistMs,ValidMs=timing.ValidMs,LatencyCompMs=timing.LatencyCompMs,
                KInSteps=Plan.KIn.Steps,KOutSteps=Plan.KOut.Steps,TStarStep=Plan.TStarStep,Side=Plan.Side.ToString(),PlannerCostMs=plannerCost};
        }
        private void FillDecision(ShotRecord r,ContactDecision d)
        {
            r.Result=d.Result.ToString();r.Fail=d.Fail.ToString();r.Reason=d.Reason;r.DeltaMs=d.DeltaMs;r.ContactStep=d.ContactStep;r.Scheduled=d.Scheduled;r.EarlyGeometry=d.EarlyGeometry;
            r.PlanVersion=d.PlanVersionUsed;r.PlanPresentedAtReal=d.PlanPresentedAtReal;r.TargetContactAtReal=d.TargetContactAtReal;r.ReleaseCorrectedAtReal=d.ReleaseCorrectedAtReal;
            r.QuantizationErrorMsSigned=d.QuantizationErrorMsSigned;r.UsedNeighborLegalStep=d.UsedNeighborLegalStep;r.QuantizationAboveThirdOfA=d.QuantizationAboveThirdOfA;
        }
        private void Discard(ClosedGesture o,string reason,string provenance)
        {LastDiscardReason=reason;if(Snapshot==null)return;var r=BaseRecord(o);r.Result="Discarded";r.Reason=reason;Write("shot-discarded",r,provenance);}
        private void Write(string kind,ShotRecord record,string provenance=null)
        {record.f_r=recordsFatigue?receptionFatigue:0;app.Metrics?.Write(TraceKind(kind,provenance),app.Host.ActiveConfig,record.Preset,record.FileHash,record.Pending,record.Seed,!app.Clock.MetricsInvalid,app.Clock.DroppedSinceRestart,record.ToJson(recordsFatigue));}
        // Runs even with an empty queue: preparation follows clock availability, never attempt data.
        private void RefreshClockPresentation()
        {
            if(lastTempo!=app.Clock.Tempo||lastSlow!=app.Clock.DebugSlowMotion||lastPaused!=app.Clock.Paused||lastDrops!=app.Clock.DroppedSinceRestart)
            {
                CaptureClockContext();var p=Plan;
                Plan=new ContactPlan(p.Exists,p.KIn,p.KOut,p.TStarStep,p.PStar,p.Side,p.Version+1,p.Body,p.Legal,p.Court,p.Reason);
                if(Volley.Exists)Volley=Volley.WithVersion(Volley.Plan.Version+1);
                PresentCurrentPlan();
            }
        }
        // Presentation only (24 nov): while the amber offer is shown and not chosen, the ring closes over its tap window; otherwise no closing.
        public void UpdateRingClosing()
        {
            if(app!=null&&VolleyShown&&!VolleyCommitted&&TryVolleyWindow(out double from,out double until))ring.SetClosingWindow(from,until);
            else ring.SetClosingWindow(0,0);
        }
        private void LateUpdate()
        {
            ProcessPending();if(app==null)return;
            UpdateRingClosing();ring.Tick(Time.realtimeSinceStartupAsDouble);notes.SetVisible(app.Tuning.Applied.GetBool("timing.showNotes"));
        }
        [Serializable] private sealed class LaunchTiming
        {public long launchId;public int planVersion,aidLevel;public string hash;public bool hasPlan,hasFront,hasBounce;public double launchReal,frontReal,bounceReal,kInReal,kOutReal,targetReal,plannerCostMs;}
        private void RecordLaunchTiming()
        {
            if(!PracticeEnabled||!Available)return;
            var host=app.Host;var t=new LaunchTiming{launchId=host.LaunchId,planVersion=Plan.Version,aidLevel=Snapshot.Reception.GetInt("timing.aidLevel"),hash=Snapshot.Reception.Hash,hasPlan=Plan.Exists,launchReal=host.LaunchRealTime,plannerCostMs=plannerCost};
            foreach(var e in host.Prediction.Contacts)
            {
                if(e.Surface==SurfaceId.FrontWall&&!t.hasFront)t.hasFront=host.ClockMap.TrySimToReal(e.Step-1,e.TimeInStep*app.Clock.StepHz,out t.frontReal);
                if(e.Surface==SurfaceId.Floor&&!e.Persistent&&!t.hasBounce)t.hasBounce=host.ClockMap.TrySimToReal(e.Step-1,e.TimeInStep*app.Clock.StepHz,out t.bounceReal);
            }
            if(Plan.Exists){host.ClockMap.TrySimToReal(Plan.KIn.Step,Plan.KIn.Fraction,out t.kInReal);host.ClockMap.TrySimToReal(Plan.KOut.Step,Plan.KOut.Fraction,out t.kOutReal);host.ClockMap.TrySimToReal(Plan.TStarStep,0,out t.targetReal);}
            app.Metrics?.Write("shot-plan",host.ActiveConfig,app.ActivePresetName,app.ActivePresetFileHash,app.Tuning.PendingKeys.Count,app.MetricsSeed,!app.Clock.MetricsInvalid,app.Clock.DroppedSinceRestart,JsonUtility.ToJson(t));
        }
        private string CueAt(double eventTime)
        {
            if(!Presented.TryVisibleAt(eventTime,out var plan,out var target,out var presented))return ImpactCuePhase.Hidden.ToString();
            return ImpactCue.Evaluate(eventTime-Snapshot.Timing.LatencyCompMs/1000,presented,target,Snapshot.Timing,plan.Exists,false).Phase.ToString();
        }
        // Volley metrics (spec 7.3.5) in their own lines: ShotRecord keeps its schema.
        [Serializable] private sealed class OpportunityLine
        {public long launchId;public string attemptId,reason,opportunity,choice;public bool offered;public double kIn,kOut,splitSteps,bounceKIn,heightM,touchAt;public long tStar;public int planVersion,mode;}
        private void RecordOpportunity()
        {
            var v=Volley;var line=new OpportunityLine{launchId=app.Host.LaunchId,offered=v.Exists,reason=v.Reason,kIn=v.Plan.KIn.Steps,kOut=v.Plan.KOut.Steps,tStar=v.Plan.TStarStep,
                splitSteps=double.IsInfinity(v.SplitSteps)?-1:v.SplitSteps,bounceKIn=Plan.KIn.Steps,heightM=v.Plan.PStar.y,planVersion=v.Plan.Version,mode=volleyCommitter!=null?2:1};
            app.Metrics?.Write("shot-opportunity",app.Host.ActiveConfig,app.ActivePresetName,app.ActivePresetFileHash,app.Tuning.PendingKeys.Count,app.MetricsSeed,!app.Clock.MetricsInvalid,app.Clock.DroppedSinceRestart,JsonUtility.ToJson(line));
        }
        private void RecordVolleyChoice(double touchAt)
        {
            var v=Volley;var line=new OpportunityLine{launchId=app.Host.LaunchId,offered=v.Exists,reason=v.Reason,choice=VolleyChoice,touchAt=touchAt,kIn=v.Plan.KIn.Steps,kOut=v.Plan.KOut.Steps,tStar=v.Plan.TStarStep,
                splitSteps=-1,bounceKIn=Plan.KIn.Steps,heightM=v.Plan.PStar.y,planVersion=v.Plan.Version,mode=2};
            app.Metrics?.Write("shot-opportunity-choice",app.Host.ActiveConfig,app.ActivePresetName,app.ActivePresetFileHash,app.Tuning.PendingKeys.Count,app.MetricsSeed,!app.Clock.MetricsInvalid,app.Clock.DroppedSinceRestart,JsonUtility.ToJson(line));
        }
        private void RecordOpportunityOrder(string attemptId)
        {
            var line=new OpportunityLine{launchId=app.Host.LaunchId,attemptId=attemptId,offered=Volley.Exists,reason=Volley.Reason,opportunity=LastOpportunity.ToString(),tStar=LastRecord.TStarStep,kIn=LastRecord.KInSteps,kOut=LastRecord.KOutSteps};
            app.Metrics?.Write("shot-opportunity-order",app.Host.ActiveConfig,app.ActivePresetName,app.ActivePresetFileHash,app.Tuning.PendingKeys.Count,app.MetricsSeed,!app.Clock.MetricsInvalid,app.Clock.DroppedSinceRestart,JsonUtility.ToJson(line));
        }
        [Serializable] private sealed class AidCutoffLine
        {public long launchId;public int aidLevel,planVersion;public double target,observedAt;}
        private void RecordAidCutoff()
        {
            var line=new AidCutoffLine{launchId=app.Host.LaunchId,aidLevel=ring.AidLevel,planVersion=ring.CutoffPlanVersion,target=ring.CutoffTarget,observedAt=Time.realtimeSinceStartupAsDouble};
            app.Metrics?.Write("shot-aid-cutoff",app.Host.ActiveConfig,app.ActivePresetName,app.ActivePresetFileHash,app.Tuning.PendingKeys.Count,app.MetricsSeed,!app.Clock.MetricsInvalid,app.Clock.DroppedSinceRestart,JsonUtility.ToJson(line));
        }
        [Serializable] private sealed class PresentationLine
        {public long launchId,contactStep;public string attemptId,category,fail,description;public int version;public bool hasContact;public double observedRealTime;}
        private string GuidedProvenance(long launchId,string attemptId)
            =>guidedOrder!=null&&launchId==guidedLaunch&&attemptId==guidedOrder.AttemptId?guidedOrder.Kind:null;
        private static string TraceKind(string kind,string provenance)=>provenance==null?kind:provenance+"-"+kind;
        private void WritePresentation(ShotPresentation p,string provenance)
        {WriteLine(TraceKind("shot-presentation",provenance),new PresentationLine{launchId=p.LaunchId,attemptId=p.AttemptId,category=p.Category.ToString(),version=p.Version,hasContact=p.HasContact,contactStep=p.ContactStep,fail=p.Fail,observedRealTime=app.Host.ObservedRealTime});}
        private void WriteDiscrepancy(ShotRecord record,string provenance)
        {WriteLine(TraceKind("shot-presentation-discrepancy",provenance),new PresentationLine{launchId=record.LaunchId,attemptId=record.AttemptId,category=record.Result,version=record.Version,description=gate.LastDiscrepancy,observedRealTime=app.Host.ObservedRealTime});}
        private void WriteLine(string kind,PresentationLine line)
        {app.Metrics?.Write(kind,app.Host.ActiveConfig,app.ActivePresetName,app.ActivePresetFileHash,app.Tuning.PendingKeys.Count,app.MetricsSeed,!app.Clock.MetricsInvalid,app.Clock.DroppedSinceRestart,JsonUtility.ToJson(line));}
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private void OnDestroy(){if(app!=null){app.Host.Launched-=OnLaunched;app.Host.ShotApplied-=OnApplied;}if(feedback!=null)PresentationDelivered-=feedback.Present;}
    }
}
