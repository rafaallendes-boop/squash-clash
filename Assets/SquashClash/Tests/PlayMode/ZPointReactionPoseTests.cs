using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Input;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // The pieces the reaction may move, read by name from a figure: the pose after CharacterView.Animate and after PointReactionPose.Apply.
    internal static class PartPoses
    {
        public static readonly string[] Names={"Head","Racket","UpperArmL","UpperArmR","ForearmL","ForearmR"};
        public struct Part {public Vector3 P;public Quaternion Q;}
        public static Part[] Snap(Transform figure)
        {
            var parts=new Part[Names.Length];
            for(int i=0;i<Names.Length;i++)
            {
                var t=figure.Find(Names[i]);Assert.That(t,Is.Not.Null,"figure part "+Names[i]);
                parts[i]=new Part{P=t.localPosition,Q=t.localRotation};
            }
            return parts;
        }
        public static bool Same(Part[] a,Part[] b)
        {
            for(int i=0;i<a.Length;i++)if(!a[i].P.Equals(b[i].P)||!a[i].Q.Equals(b[i].Q))return false;
            return true;
        }
    }

    // Point-end reaction (spec 2026-12-01-reaccion-punto, section 4): a mute pose in the pause between points, view only.
    // The views are driven by hand (Animate, then Apply), as ZPointEndFreezeTests does: PointEndFreeze.Now is fake and the views are disabled.
    public sealed class ZPointReactionPoseTests : ZFirstRunFixture
    {
        private double t;
        private CharacterView[] views;private PointReactionPose[] poses;private SwingView swingView;
        private PartPoses.Part[][] neutral=new PartPoses.Part[2][],drawn=new PartPoses.Part[2][];
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return Boot(false);app.Clock.Paused=false;PointEndFreeze.Reset();RivalServeRitual.Reset();PointReactionPose.Enabled=true;t=1000;PointEndFreeze.Now=()=>t;
            yield return null;
            views=new[]{app.Players.Human.GetComponentInChildren<CharacterView>(true),app.Players.Rival.GetComponentInChildren<CharacterView>(true)};
            poses=new[]{app.Players.Human.GetComponentInChildren<PointReactionPose>(true),app.Players.Rival.GetComponentInChildren<PointReactionPose>(true)};
            Assert.That(poses[0],Is.Not.Null,"the human figure has a PointReactionPose");Assert.That(poses[1],Is.Not.Null,"the rival figure has a PointReactionPose");
            swingView=UnityEngine.Object.FindFirstObjectByType<SwingView>();Assert.That(swingView,Is.Not.Null);
            foreach(var v in views)v.enabled=false;
            foreach(var p in poses)p.enabled=false;
        }
        [UnityTearDown] public IEnumerator Cleanup(){PointEndFreeze.Reset();RivalServeRitual.Reset();PointReactionPose.Enabled=true;return Shutdown();}

        // ---- harness ----
        private float Dt=>app.Clock.Paused?0:(float)StepReal;
        // What a render frame does: CharacterView animates (unless the freeze holds the pose), then the reaction is applied on top.
        private void Frame()
        {
            if(!PointEndFreeze.Active)foreach(var v in views)v.Animate(Dt);
            for(int i=0;i<2;i++){neutral[i]=PartPoses.Snap(views[i].transform);poses[i].Apply();drawn[i]=PartPoses.Snap(views[i].transform);}
        }
        private void Step(){app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();scape.Tick((float)StepReal);swingView.Tick(StepReal);t+=StepReal;Frame();}
        private void RawTick(){app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();}
        private bool IsNeutral(int i)=>PartPoses.Same(neutral[i],drawn[i]);
        private void AssertNeutral(string why){for(int i=0;i<2;i++){Assert.That(poses[i].Weight,Is.EqualTo(0f),why+" (weight "+i+")");Assert.That(IsNeutral(i),Is.True,why+" (pose "+i+")");}}
        private bool Until(Func<bool> done,int guard=600000){for(int i=0;i<guard;i++){if(done())return true;Step();}return done();}
        private float MaxWeight(int i)=>poses[i].Weight;
        private void StartMatchAuto(long seed=3)
        {
            flow.ClosePractice();rally.Autopilot=true;rally.AutopilotTimingSigmaMs=0;rally.Level=AiLevel.Easy;rally.Seed=seed;rally.AutoRestart=true;
            Assert.That(rally.StartMatch(),Is.True);
        }
        private void StartRallyAuto()
        {
            flow.ClosePractice();rally.Autopilot=true;rally.AutopilotTimingSigmaMs=0;rally.Level=AiLevel.Easy;rally.Seed=5;rally.AutoRestart=true;rally.StartMode();
        }
        // A PointOver of the wanted kind (the pause that is starting), reached from wherever the rally is.
        private bool NextPointOver(Func<bool> kind=null)
        {
            if(rally.Phase==RallyPhase.PointOver&&!Until(()=>rally.Phase!=RallyPhase.PointOver,200000))return false;
            return Until(()=>rally.Phase==RallyPhase.PointOver&&(kind==null||kind()),600000);
        }
        // Steps through the current pause until a figure shows the reaction at full weight.
        private bool UntilFullWeight(){return Until(()=>rally.Phase!=RallyPhase.PointOver||poses[0].Weight>=.99f||poses[1].Weight>=.99f,200000)&&rally.Phase==RallyPhase.PointOver;}
        private ClosedGesture Touch(float y,string id){double now=app.Host.ObservedRealTime;return new ClosedGesture(app.Host.LaunchId,id,0,now-.2,now,true,GestureOutcome.Swing,new Vector2(3.2f,y),.5f,controller.Snapshot.Reception,"test",now);}

        // ---- (a) only in PointOver of the Match and the Rally ----
        [Test] public void EveryFigure_HasItsReaction_WithItsOwnSide()
        {
            Assert.That(poses[0].IsHuman,Is.True);Assert.That(poses[1].IsHuman,Is.False);
            Assert.That(poses[0].transform,Is.EqualTo(views[0].transform));Assert.That(poses[1].transform,Is.EqualTo(views[1].transform));
        }
        [Test] public void Match_BothFiguresReact_InTheFirstPointOver()
        {
            StartMatchAuto();Assert.That(NextPointOver(),Is.True);Assert.That(rally.Phase,Is.EqualTo(RallyPhase.PointOver));
            float[] max={0,0};
            while(rally.Phase==RallyPhase.PointOver){for(int i=0;i<2;i++)max[i]=Mathf.Max(max[i],poses[i].Weight);Step();}
            Assert.That(max[0],Is.GreaterThanOrEqualTo(.99f),"human figure");Assert.That(max[1],Is.GreaterThanOrEqualTo(.99f),"rival figure");
        }
        [Test] public void Rally_BothFiguresReact_InTheFirstPointOver()
        {
            StartRallyAuto();Assert.That(rally.Match,Is.Null,"a rally without a match");
            Assert.That(NextPointOver(),Is.True);
            float[] max={0,0};
            while(rally.Phase==RallyPhase.PointOver){for(int i=0;i<2;i++)max[i]=Mathf.Max(max[i],poses[i].Weight);Step();}
            Assert.That(max[0],Is.GreaterThanOrEqualTo(.99f),"human figure");Assert.That(max[1],Is.GreaterThanOrEqualTo(.99f),"rival figure");
        }
        [Test] public void Practice_NeverReacts()
        {
            flow.ClosePractice();rally.StopMode();Assert.That(rally.Active,Is.False);app.LaunchCurrent();
            for(int i=0;i<(int)(3/StepReal);i++){app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();t+=StepReal;Frame();AssertNeutral("practice, step "+i);}
        }
        [Test] public void MatchOver_NeverReacts()
        {
            flow.ClosePractice();rally.Autopilot=true;rally.AutopilotTimingSigmaMs=0;rally.Level=AiLevel.Easy;rally.Seed=3;
            rally.SetParams(new RallyParams{MatchTarget=1,MatchMargin=1});Assert.That(rally.StartMatch(),Is.True);
            Assert.That(Until(()=>rally.Phase==RallyPhase.MatchOver),Is.True,"the one-point match ends");
            for(int i=0;i<(int)(2/StepReal);i++){Step();Assert.That(rally.Phase,Is.EqualTo(RallyPhase.MatchOver));AssertNeutral("match over, step "+i);}
        }

        // ---- (b) starts after PointEndFreeze and does not alter it ----
        [Test] public void Freeze_StillLasts100ms_AndEndsExactlyThere()
        {
            StartMatchAuto();int guard=0;while(rally.Phase!=RallyPhase.PointOver&&guard++<600000)RawTick();
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.PointOver));
            Assert.That(PointEndFreeze.Duration,Is.EqualTo(.1).Within(1e-9));Assert.That(PointEndFreeze.Active,Is.True);
            t+=.099;Assert.That(PointEndFreeze.Active,Is.True);t+=.002;Assert.That(PointEndFreeze.Active,Is.False);
        }
        [Test] public void WhileFrozen_NothingMoves_AndTheFirstWeightComesAfterTheFreeze()
        {
            StartMatchAuto();Assert.That(NextPointOver(),Is.True);
            PartPoses.Part[][] held=null;int frozenFrames=0;bool saw=false;
            while(rally.Phase==RallyPhase.PointOver)
            {
                bool frozen=PointEndFreeze.Active;
                if(frozen)
                {
                    frozenFrames++;AssertNeutral("frozen frame");
                    if(held!=null)for(int i=0;i<2;i++)Assert.That(PartPoses.Same(held[i],drawn[i]),Is.True,"the frozen pose does not move (figure "+i+")");
                    held=new[]{drawn[0],drawn[1]};
                }
                else if(poses[0].Weight>0||poses[1].Weight>0)
                {
                    saw=true;Assert.That(PointEndFreeze.Active,Is.False);
                    Assert.That(rally.PauseElapsed,Is.GreaterThanOrEqualTo(PointReactionPose.Start(rally.WaitBetweenPoints)-1e-9),"first weight at or after the end of the freeze");
                    break;
                }
                Step();
            }
            Assert.That(frozenFrames,Is.GreaterThan(0),"there were frozen frames");Assert.That(saw,Is.True,"a figure reacted after the freeze");
        }

        // ---- (c) ends in neutral before the phase changes ----
        private void CheckNaturalEnd(Func<bool> kind,double wait,bool ritual)
        {
            Assert.That(NextPointOver(kind),Is.True,"the wanted kind of pause happened");
            double w=rally.WaitBetweenPoints;Assert.That(w,Is.EqualTo(wait).Within(1e-9));
            double e=PointReactionPose.End(w,ritual?RivalServeRitual.Start(w):double.PositiveInfinity);
            Assert.That(e,Is.LessThanOrEqualTo(w-PointReactionPose.NeutralBeforeServe+1e-9),"stops before the serve");
            if(ritual)Assert.That(e,Is.LessThanOrEqualTo(RivalServeRitual.Start(w)+1e-9),"stops before the ritual");
            float max=0;bool lastChecked=false;
            while(rally.Phase==RallyPhase.PointOver)
            {
                max=Mathf.Max(max,poses[0].Weight,poses[1].Weight);
                if(rally.PauseElapsed>=e)AssertNeutral("elapsed "+rally.PauseElapsed+" >= end "+e);
                lastChecked=rally.Phase==RallyPhase.PointOver;
                Step();
            }
            Assert.That(max,Is.GreaterThanOrEqualTo(.99f),"it did react in this pause");Assert.That(lastChecked,Is.True);
        }
        [Test] public void NaturalEnd_MatchPause_RivalServes(){StartMatchAuto(16);// seed 16: a rival serve comes under the rival stack too (B1, PO yes of 15 dec)
            CheckNaturalEnd(()=>rally.RivalServePause,2.5,true);}
        [Test] public void NaturalEnd_MatchPause_HumanServes(){StartMatchAuto();CheckNaturalEnd(()=>rally.HumanServePause,3,false);}
        [Test] public void NaturalEnd_RallyWithoutMatch(){StartRallyAuto();CheckNaturalEnd(()=>true,1.6,false);}
        [Test] public void LastFrameBeforeTheServe_IsNeutral()
        {
            StartMatchAuto();Assert.That(NextPointOver(),Is.True);
            double lastElapsed=0;float[] lastWeight={1,1};
            while(rally.Phase==RallyPhase.PointOver){Step();if(rally.Phase!=RallyPhase.PointOver)break;lastElapsed=rally.PauseElapsed;lastWeight=new[]{poses[0].Weight,poses[1].Weight};}
            Assert.That(lastElapsed,Is.GreaterThan(0));Assert.That(lastWeight,Is.EqualTo(new[]{0f,0f}),"weights in the last frame of the pause");
        }
        [Test] public void Skip_CutsTheReactionAtOnce_AndStaysNeutral()
        {
            StartMatchAuto();Assert.That(NextPointOver(),Is.True);Assert.That(UntilFullWeight(),Is.True,"a figure reached full weight");
            rally.SkipWait();Frame();AssertNeutral("same frame as SkipWait, before the next Tick");
            Step();Assert.That(rally.Phase,Is.Not.EqualTo(RallyPhase.PointOver));AssertNeutral("after the next Tick");
        }
        [Test] public void ServeTouch_CutsTheReactionAtOnce_AndStaysNeutral()
        {
            StartMatchAuto();Assert.That(NextPointOver(()=>rally.HumanServePause),Is.True);Assert.That(UntilFullWeight(),Is.True);
            Assert.That(rally.ChooseHumanServe(Touch(3.5f,"serve-touch")),Is.True);Frame();AssertNeutral("same frame as the serve touch");
        }
        [Test] public void ClockPause_CancelsThisPointsReaction_AndTheNextPointReactsAgain()
        {
            StartMatchAuto();Assert.That(NextPointOver(),Is.True);Assert.That(UntilFullWeight(),Is.True);
            app.Clock.Paused=true;Frame();AssertNeutral("clock paused");
            app.Clock.Paused=false;
            while(rally.Phase==RallyPhase.PointOver){Step();if(rally.Phase!=RallyPhase.PointOver)break;AssertNeutral("after resuming, until the pause ends");}
            Assert.That(NextPointOver(),Is.True);Assert.That(UntilFullWeight(),Is.True,"the next point reacts again");
        }
        [Test] public void Menu_StopsTheReaction_AtOnce()
        {
            StartMatchAuto();Assert.That(NextPointOver(),Is.True);Assert.That(UntilFullWeight(),Is.True);
            flow.OpenMenu();Frame();AssertNeutral("menu opened");
        }

        // ---- (e) does not move bodies ----
        [Test] public void AtFullWeight_PlaceAndTheFigureOffsetAreUntouched()
        {
            StartMatchAuto();Assert.That(NextPointOver(),Is.True);Assert.That(UntilFullWeight(),Is.True);
            var a=new Vector2(1.5f,2.5f);var b=new Vector2(4.5f,6.5f);
            app.Players.Place(a,b);
            Assert.That(app.Players.Human.localPosition,Is.EqualTo(new Vector3(a.x,.9f,a.y)));Assert.That(app.Players.Rival.localPosition,Is.EqualTo(new Vector3(b.x,.9f,b.y)));
            Assert.That(views[0].transform.localPosition,Is.EqualTo(new Vector3(0,-.9f,0)));Assert.That(views[1].transform.localPosition,Is.EqualTo(new Vector3(0,-.9f,0)));
        }

        // ---- (f) winner and loser, in the four cases ----
        private static Transform Part(CharacterView v,string name){var p=v.transform.Find(name);Assert.That(p,Is.Not.Null,name);return p;}
        private static Transform RacketForearm(CharacterView v)
        {
            var racket=Part(v,"Racket");var l=Part(v,"ForearmL");var r=Part(v,"ForearmR");
            var grip=racket.position;return Vector3.Distance(l.TransformPoint(Vector3.up),grip)<Vector3.Distance(r.TransformPoint(Vector3.up),grip)?l:r; // the wrist is the far end of the +Y bone
        }
        private struct Reading{public float RacketY,HeadFrontY;public Vector3 RacketInForearm;public Quaternion RacketRotInForearm;}
        private Reading Read(int i)
        {
            var v=views[i];var racket=Part(v,"Racket");var head=Part(v,"Head");var fore=RacketForearm(v);
            return new Reading{RacketY=racket.position.y,HeadFrontY=(-head.forward).y,RacketInForearm=fore.InverseTransformPoint(racket.position),RacketRotInForearm=Quaternion.Inverse(fore.rotation)*racket.rotation};
        }
        private void CheckCase(PlayerId winner,PointEndCause cause,bool tin)
        {
            for(int attempt=0;attempt<12;attempt++)
            {
                Assert.That(NextPointOver(),Is.True);
                var result=new PointResult(winner,cause,5,null,tin);
                foreach(var p in poses)p.OnPointEnded(result); // the same step in which the real point closed
                bool swung=false,reached=false;Reading[] before=new Reading[2],after=new Reading[2];
                while(rally.Phase==RallyPhase.PointOver&&!reached)
                {
                    Step();
                    if(rally.Phase!=RallyPhase.PointOver)break;
                    if(!PointEndFreeze.Active&&(views[0].Swinging||views[1].Swinging))swung=true;
                    if(poses[0].Weight>=.99f&&poses[1].Weight>=.99f)
                    {
                        reached=true;
                        for(int i=0;i<2;i++){after[i]=Read(i);}
                    }
                }
                if(swung)continue; // a real swing at F: this point does not qualify (spec 4f), try the next one
                Assert.That(reached,Is.True,"both figures reached full weight");
                for(int i=0;i<2;i++)
                {
                    var expected=PointReactionPose.RoleFor(winner,i==0);
                    Assert.That(poses[i].Current,Is.EqualTo(expected),"role of figure "+i);
                    // The neutral pose of this frame, restored by hand to measure against it.
                    var parts=PartPoses.Names;var kept=new Dictionary<string,(Vector3,Quaternion)>();
                    for(int k=0;k<parts.Length;k++)kept[parts[k]]=(drawn[i][k].P,drawn[i][k].Q);
                    for(int k=0;k<parts.Length;k++){var tr=views[i].transform.Find(parts[k]);tr.localPosition=neutral[i][k].P;tr.localRotation=neutral[i][k].Q;}
                    before[i]=Read(i);
                    for(int k=0;k<parts.Length;k++){var tr=views[i].transform.Find(parts[k]);tr.localPosition=kept[parts[k]].Item1;tr.localRotation=kept[parts[k]].Item2;}
                    var a=after[i];var b=before[i];
                    if(expected==PointReactionPose.Role.Winner)
                    {
                        Assert.That(a.RacketY,Is.GreaterThan(b.RacketY),"winner: racket higher (figure "+i+")");
                        Assert.That(a.HeadFrontY,Is.EqualTo(b.HeadFrontY).Within(1e-6f),"winner: head unchanged");
                    }
                    else
                    {
                        Assert.That(a.RacketY,Is.LessThan(b.RacketY),"loser: racket lower (figure "+i+")");
                        Assert.That(a.HeadFrontY,Is.LessThan(b.HeadFrontY),"loser: head looks lower");
                    }
                    Assert.That(Vector3.Distance(a.RacketInForearm,b.RacketInForearm),Is.LessThanOrEqualTo(1e-4f),"the hand does not let go of the racket");
                    Assert.That(Quaternion.Angle(a.RacketRotInForearm,b.RacketRotInForearm),Is.LessThanOrEqualTo(.01f),"racket keeps its angle in the forearm frame");
                }
                return;
            }
            Assert.Fail("no point without a swing at F in 12 points");
        }
        [Test] public void Case_HumanWins_ByTin(){StartMatchAuto();CheckCase(PlayerId.Human,PointEndCause.Tin,true);}
        [Test] public void Case_HumanWins_ByWinner(){StartMatchAuto();CheckCase(PlayerId.Human,PointEndCause.DoubleBounce,false);}
        [Test] public void Case_RivalWins_ByTin(){StartMatchAuto();CheckCase(PlayerId.Rival,PointEndCause.Tin,true);}
        [Test] public void Case_RivalWins_ByWinner(){StartMatchAuto();CheckCase(PlayerId.Rival,PointEndCause.DoubleBounce,false);}
        [Test] public void NoWinner_NobodyReacts()
        {
            StartMatchAuto();Assert.That(NextPointOver(),Is.True);
            foreach(var p in poses)p.OnPointEnded(new PointResult(null,PointEndCause.None,4,null));
            while(rally.Phase==RallyPhase.PointOver){Step();if(rally.Phase!=RallyPhase.PointOver)break;AssertNeutral("a point with no winner");}
        }

        // ---- (g) a swinging figure keeps CharacterView's pose; the reaction comes in after the swing ----
        [Test] public void ASwingingFigure_IsNeutral_AndReactsOnlyAfterTheSwing()
        {
            StartMatchAuto();Assert.That(NextPointOver(),Is.True);
            var clock=typeof(CharacterView).GetField("swingClock",BindingFlags.Instance|BindingFlags.NonPublic);Assert.That(clock,Is.Not.Null);
            clock.SetValue(views[1],.3f); // the rival's follow-through is still running when the freeze ends
            Assert.That(views[1].Swinging,Is.True);
            bool swingEnded=false,reactedAfter=false;
            while(rally.Phase==RallyPhase.PointOver)
            {
                Step();if(rally.Phase!=RallyPhase.PointOver)break;
                if(views[1].Swinging){Assert.That(poses[1].Weight,Is.EqualTo(0f),"no weight while swinging");Assert.That(IsNeutral(1),Is.True);}
                else{if(!swingEnded)swingEnded=true;if(poses[1].Weight>0)reactedAfter=true;}
                if(rally.PauseElapsed>=PointReactionPose.End(rally.WaitBetweenPoints,rally.RivalServePause?RivalServeRitual.Start(rally.WaitBetweenPoints):double.PositiveInfinity))AssertNeutral("past the end");
            }
            Assert.That(swingEnded,Is.True,"the swing ended inside the pause");Assert.That(reactedAfter,Is.True,"the reaction came in after the swing");
        }
    }

    // View only: the simulation, the pause, the next point, the metrics and the roles with the reaction on and off (spec 4 d, e, f, g).
    public sealed class ZPointReactionPoseSimulationTests
    {
        private AppBootstrap app;private ShotController controller;private RallyDirector rally;private double now;
        private CharacterView[] views;private PointReactionPose[] poses;private SwingView swingView;
        private double StepReal=>1d/app.Config.Physics.StepHz/app.Config.Tempo;
        // What one boot leaves in PlayerPrefs (records, hints, first-run flags) must not shape the next boot: both runs start from the same state.
        private static void ClearPrefs(){foreach(var key in new[]{"sc.firstRun.tutorialSeen","sc.firstRun.sound","sc.firstRun.level","sc.firstRun.rivalMatches"})PlayerPrefs.DeleteKey(key);foreach(var key in PersonalRecords.AllKeys())PlayerPrefs.DeleteKey(key);foreach(var key in FirstMatchHints.AllKeys())PlayerPrefs.DeleteKey(key);}
        // The harness owns the launch instant. The host anchors every launch at Time.realtimeSinceStartupAsDouble, so two runs never launched at the same instants and a stroke whose ideal contact falls halfway
        // between two doubles moved DeltaMs by one ULP. Here each launch is moved, before any other Launched handler plans from it, to a fixed base plus the harness's own elapsed time: the same bits in every run.
        // The base lies ahead of the real clock, which still dates the presentation of each plan: a plan must be presented before the release that uses it. WaitForBinHeadroom and AssertSameBins are left as they were.
        private const double LaunchBaseSeconds=16384;
        private void OwnLaunchInstant()
        {
            now=1000;
            var launched=typeof(BallSimulationHost).GetField(nameof(BallSimulationHost.Launched),BindingFlags.Instance|BindingFlags.NonPublic);Assert.That(launched,Is.Not.Null,"event backing field");
            Action<EffectiveConfig> first=_=>AnchorLaunch();
            launched.SetValue(app.Host,Delegate.Combine(first,(Action<EffectiveConfig>)launched.GetValue(app.Host)));
        }
        // Same rebase as ShotRollbackTests.HostAtRealTime: instant, clock map and first history frame on one epoch.
        private void AnchorLaunch()
        {
            var host=app.Host;double at=LaunchBaseSeconds+(now-1000);
            Assert.That(at,Is.GreaterThan(Time.realtimeSinceStartupAsDouble),"environment: the harness launch instant must lie ahead of the real clock");
            typeof(BallSimulationHost).GetProperty(nameof(host.LaunchRealTime)).SetValue(host,at);
            typeof(BallSimulationHost).GetProperty(nameof(host.ObservedRealTime)).SetValue(host,at);
            host.ClockMap.Begin(host.LaunchId,at,host.Current.Step,host.Clock.Tempo,host.Clock.DebugSlowMotion,host.Clock.StepHz);
            if(host.Clock.Paused)host.ClockMap.Mark(at,host.Current.Step,0,host.Clock.Tempo,host.Clock.DebugSlowMotion,true);
            typeof(BallSimulationHost).GetMethod("RecordHistorical",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(host,new object[]{host.Current});
        }
        private IEnumerator Boot()
        {
            ClearPrefs();
            yield return PlayModeTestWorld.ClearApp();yield return SceneManager.LoadSceneAsync("Main");yield return null;yield return null;
            app=AppBootstrap.Instance;app.GetComponent<ResumeOverlay>().Continue();app.Clock.Paused=false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults,"Reaction fixture",app.Build.Label),new List<string>());
            app.Tuning.Set("fatigue.enabled",0);app.Tuning.Set("launcher.repeatSeconds",0);
            controller=app.GetComponent<ShotController>();rally=app.Rally;OwnLaunchInstant();app.LaunchCurrent();
            app.Host.enabled=app.enabled=controller.enabled=rally.enabled=false;if(app.Scape!=null)app.Scape.enabled=false;
            views=new[]{app.Players.Human.GetComponentInChildren<CharacterView>(true),app.Players.Rival.GetComponentInChildren<CharacterView>(true)};
            poses=new[]{app.Players.Human.GetComponentInChildren<PointReactionPose>(true),app.Players.Rival.GetComponentInChildren<PointReactionPose>(true)};
            Assert.That(poses[0],Is.Not.Null);Assert.That(poses[1],Is.Not.Null);
            swingView=UnityEngine.Object.FindFirstObjectByType<SwingView>();Assert.That(swingView,Is.Not.Null);
            foreach(var v in views)v.enabled=false;
            PointEndFreeze.Reset();now=1000;PointEndFreeze.Now=()=>now;
        }
        [UnityTearDown] public IEnumerator Cleanup(){PointEndFreeze.Reset();RivalServeRitual.Reset();PointReactionPose.Enabled=true;ClearPrefs();return PlayModeTestWorld.ClearApp();}
        [Serializable] private sealed class Line {public string kind,payload;}
        private static string Mask(string payload)=>System.Text.RegularExpressions.Regex.Replace(payload,"\"(matchId|[A-Za-z]*CostMs|[A-Za-z]*Real[A-Za-z]*)\":(\"[^\"]*\"|[-0-9.eE+]+)","\"$1\":-");
        // match-end's durationSeconds is wall clock (UserMetrics reads Time.realtimeSinceStartupAsDouble), so it differs between two real runs; every other field, and every other kind's durationSeconds, stays compared.
        private static string MaskKind(string kind,string payload)
        {
            var masked=Mask(payload);
            return kind=="match-end"?System.Text.RegularExpressions.Regex.Replace(masked,"\"durationSeconds\":[-0-9.eE+]+","\"durationSeconds\":-"):masked;
        }
        private sealed class Result
        {
            public readonly List<string> Trace=new List<string>(),Starts=new List<string>(),Ends=new List<string>(),Metrics=new List<string>(),MatchEnds=new List<string>();
            public readonly bool[] FullSame=new bool[2]; // [winner: human, rival]: both figures at full weight within one and the same point that winner took
            public readonly bool[] PointFull=new bool[2]; // [figure] within the point in course
            public int Points,RoleMismatch,NotNeutral;
            public readonly List<string> Bins=new List<string>(); // "step:exponent" at every change of RealtimeExponent(Host.ObservedRealTime), the power-of-two bin whose rounding shapes the clock arithmetic
            public readonly List<string> Anchors=new List<string>(); // "step:exponent" for the initial launch anchor and for every relaunch (new LaunchId): the bin of Host.LaunchRealTime, where ClockMap.Begin fixes the clock origin
            public long LastLaunchId=long.MinValue;
            public int LastBin=int.MinValue;public double RealStart;
        }
        private RallyPhase prevPhase;
        // One step of the harness, shared by the match and the rally: advance, animate and draw both figures (as the game does, respecting the freeze), check neutrality and roles, and record the whole trace line.
        private void RecordAnchor(Result res,long steps)
        {
            long id=app.Host.LaunchId;
            if(id==res.LastLaunchId)return;
            res.LastLaunchId=id;res.Anchors.Add(steps+":"+RealtimeExponent(app.Host.LaunchRealTime));
        }
        private void StepOnce(Result res,long steps,PlayerId? winner)
        {
            RecordAnchor(res,steps-1); // the anchor in force before the first Advance (and any relaunch since the previous step)
            app.Host.Advance(StepReal);{int bin=RealtimeExponent(app.Host.ObservedRealTime);if(bin!=res.LastBin){res.Bins.Add(steps+":"+bin);res.LastBin=bin;}}controller.ProcessPending();rally.Tick();if(app.Scape!=null)app.Scape.Tick((float)StepReal);swingView.Tick(StepReal);now+=StepReal;
            RecordAnchor(res,steps); // a relaunch made by this step's Tick
            for(int k=0;k<2;k++)
            {
                if(!PointEndFreeze.Active)views[k].Animate(app.Clock.Paused?0:(float)StepReal);
                var neutral=PartPoses.Snap(views[k].transform);poses[k].Apply();var drawn=PartPoses.Snap(views[k].transform);
                bool same=PartPoses.Same(neutral,drawn);
                if((rally.Phase!=RallyPhase.PointOver||views[k].Swinging)&&!same)res.NotNeutral++;
                if(poses[k].Weight>0)
                {
                    if(poses[k].Current!=PointReactionPose.RoleFor(winner,k==0))res.RoleMismatch++;
                    if(poses[k].Weight>=.99f&&winner.HasValue)res.PointFull[k]=true;
                }
            }
            if(prevPhase==RallyPhase.PointOver&&rally.Phase!=RallyPhase.PointOver){if(winner.HasValue&&res.PointFull[0]&&res.PointFull[1])res.FullSame[winner.Value==PlayerId.Human?0:1]=true;res.PointFull[0]=res.PointFull[1]=false;}
            prevPhase=rally.Phase;
            var h=rally.Human.Position;var r2=rally.Rival.Position;
            res.Trace.Add(app.Host.Current.Step+"|"+app.Host.LaunchId+"|"+rally.Phase+"|"+h.x.ToString("R")+","+h.y.ToString("R")+"|"+r2.x.ToString("R")+","+r2.y.ToString("R")+"|"
                +rally.HumanPoints+"-"+rally.RivalPoints+"|"+app.Clock.Paused+"|"+Time.timeScale+"|"+Time.fixedDeltaTime.ToString("R"));
        }
        // The runtime clock starts each launch at Time.realtimeSinceStartupAsDouble, and floating-point rounding of its differences changes at every power of two (RallyDirector.Tick, ClockMap). Both runs must live in the same bin, so wait for the next power of two if the pair does not fit in what is left of this one.
        private const double PairBudgetSeconds=60;
        // IEEE-754 exponent of a finite positive double (same as Math.ILogB for normals; Math.ILogB is not in this profile). Math.Log(t,2) is avoided on purpose: its rounding is what this harness isolates.
        private static int RealtimeExponent(double t)
        {
            long bits=BitConverter.DoubleToInt64Bits(t);
            int raw=(int)((bits>>52)&0x7FFL);
            return raw-1023;
        }
        private static IEnumerator WaitForBinHeadroom()
        {
            // Repeat until the current bin has at least PairBudgetSeconds left (bins of 64 s or more always do at their start).
            while(true)
            {
                double t=Time.realtimeSinceStartupAsDouble;double next=Math.Pow(2,RealtimeExponent(t)+1);
                if(next-t>=PairBudgetSeconds)yield break;
                while(Time.realtimeSinceStartupAsDouble<next)yield return null;
            }
        }
        private static void AssertSameBins(Result on,Result off)
            =>Assert.That(on.Anchors.Concat(new[]{"|"}).Concat(on.Bins),Is.EqualTo(off.Anchors.Concat(new[]{"|"}).Concat(off.Bins)),"the two runs must see the same real-time exponent bins at every launch anchor (LaunchRealTime) and every ObservedRealTime sample (environment: the pair straddled a power of two of Time.realtimeSinceStartup) | on started at "+on.RealStart.ToString("R")+" s: anchors ["+string.Join(",",on.Anchors)+"] samples ["+string.Join(",",on.Bins)+"] | off started at "+off.RealStart.ToString("R")+" s: anchors ["+string.Join(",",off.Anchors)+"] samples ["+string.Join(",",off.Bins)+"]");
        private Result Run(bool on)
        {
            PointReactionPose.Enabled=on;var res=new Result{RealStart=Time.realtimeSinceStartupAsDouble};long steps=0;PlayerId? winner=null;
            int before=File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=25;rally.Level=AiLevel.Easy;rally.Seed=3;rally.AutoRestart=true;rally.RandomStyles=false;rally.StyleOverride=RivalStyleId.Fondista; // as ZFirstMatchHintsTests.NoAddedTime_*: no unseeded style draw
            Action<PointResult> ended=r=>{winner=r.Winner;res.Points++;res.Ends.Add(steps+"/"+rally.WaitBetweenPoints.ToString("R")+"/"+r.Winner+"/"+r.Cause+"/"+r.Shots);};
            Action started=()=>res.Starts.Add(steps+"/"+rally.LastServeType+"/"+rally.Match.Server);
            rally.PointEnded+=ended;rally.RallyStarted+=started;
            Assert.That(rally.StartMatch(),Is.True);prevPhase=rally.Phase;
            int after=-1;
            for(int i=0;i<700000;i++)
            {
                StepOnce(res,++steps,winner);
                if(rally.Phase==RallyPhase.MatchOver&&after<0)after=0;
                if(after>=0&&++after>240)break;
            }
            rally.PointEnded-=ended;rally.RallyStarted-=started;
            Assert.That(after,Is.GreaterThan(240),"the match ended and ran 240 more steps");
            res.Metrics.AddRange(File.ReadAllLines(app.Metrics.CurrentFilePath).Skip(before).Select(JsonUtility.FromJson<Line>).Select(l=>l.kind+"|"+MaskKind(l.kind,l.payload)));
            res.MatchEnds.AddRange(res.Metrics.Where(m=>m.StartsWith("match-end|")));
            return res;
        }
        // One launch as the game sees it once every Launched handler has run: the instant, the observed time, the ideal contact planned from it and whether the launch frame is still in the shot history.
        private static string ExactTime(double t)=>t.ToString("R")+"#"+BitConverter.DoubleToInt64Bits(t).ToString("x");
        private string LaunchLine()
        {
            var host=app.Host;bool shown=controller.Presented.TryVisibleAt(double.MaxValue,out _,out double target)&&target>host.LaunchRealTime;
            return host.LaunchId+"|"+ExactTime(host.LaunchRealTime)+"|"+ExactTime(host.ObservedRealTime)+"|"+(shown?"target "+ExactTime(target):"no target")+"|"+host.TryGetHistoricalState(host.Current.Step,out _);
        }
        // The comparison below is exact, and the last bit of the launch instant decides the last bit of DeltaMs (evidence 2026-12-21-pase-pro-3d-show-court/root-cause): two runs must launch at the same instants, bit for bit.
        [UnityTest] public IEnumerator EveryLaunchInstant_AndTheContactPlannedFromIt_AreBitIdentical_InTwoBoots()
        {
            List<string> Launches()
            {
                var lines=new List<string>{LaunchLine()};app.Host.Launched+=_=>lines.Add(LaunchLine());
                rally.Autopilot=true;rally.AutopilotTimingSigmaMs=25;rally.Level=AiLevel.Easy;rally.Seed=3;rally.AutoRestart=true;rally.RandomStyles=false;rally.StyleOverride=RivalStyleId.Fondista;
                Assert.That(rally.StartMatch(),Is.True);prevPhase=rally.Phase;var res=new Result();
                for(int i=1;i<60000&&lines.Count<12;i++)StepOnce(res,i,null);
                return lines;
            }
            yield return Boot();var first=Launches();
            yield return Boot();var second=Launches();
            Assert.That(first.Count,Is.GreaterThanOrEqualTo(12),"not vacuous: the boot launch and the first launches of the match");
            Assert.That(first.Count(l=>l.Contains("|target ")),Is.GreaterThanOrEqualTo(3),"not vacuous: launches with a planned contact");
            Assert.That(first.All(l=>l.EndsWith("|True")),Is.True,"the launch frame stays in the shot history");
            Assert.That(second,Is.EqualTo(first),"launch instants and planned contacts, bit for bit");
        }
        [UnityTest] public IEnumerator Simulation_Metrics_Roles_AndNeutralOutsideTheWindow_AreCorrect_WithTheReactionOnAndOff()
        {
            yield return WaitForBinHeadroom();
            yield return Boot();var on=Run(true);
            yield return Boot();var off=Run(false);
            AssertSameBins(on,off);
            Assert.That(on.Points,Is.GreaterThanOrEqualTo(6),"a whole match is enough points");
            Assert.That(on.FullSame[0],Is.True,"not vacuous: both figures reached full weight within one same point the human won");
            Assert.That(on.FullSame[1],Is.True,"not vacuous: both figures reached full weight within one same point the rival won");
            Assert.That(on.RoleMismatch,Is.EqualTo(0),"every figure's role matches RoleFor(winner)");
            Assert.That(on.NotNeutral,Is.EqualTo(0),"outside PointOver and while swinging the pose is CharacterView's");Assert.That(off.NotNeutral,Is.EqualTo(0));
            Assert.That(off.FullSame[0]||off.FullSame[1]||off.PointFull[0]||off.PointFull[1],Is.False,"switched off, it never reacts");
            Assert.That(on.Points,Is.EqualTo(off.Points));
            for(int i=0;i<Math.Min(on.Trace.Count,off.Trace.Count);i++)Assert.That(on.Trace[i],Is.EqualTo(off.Trace[i]),"step "+i+" | first PointEnded (on): "+(on.Ends.Count>0?on.Ends[0]:"none")+" | on: "+on.Trace[i]+" | off: "+off.Trace[i]);
            Assert.That(on.Trace.Count,Is.EqualTo(off.Trace.Count),"same number of steps");
            Assert.That(on.Ends,Is.EqualTo(off.Ends),"the step and WaitBetweenPoints of every PointEnded");
            Assert.That(on.Starts,Is.EqualTo(off.Starts),"the step at which each point began, and its serve");
            Assert.That(on.Metrics,Is.Not.Empty);Assert.That(on.Metrics,Is.EqualTo(off.Metrics),"same metrics kind+payload");
            Assert.That(on.MatchEnds,Is.Not.Empty,"at least one match-end");Assert.That(on.MatchEnds,Is.EqualTo(off.MatchEnds),"match-end identical (points, result and every field) except the wall-clock durationSeconds and matchId");
        }
        [UnityTest] public IEnumerator Rally_NoMatch_SimulationIsIdentical_WithTheReactionOnAndOff()
        {
            Result RunRally(bool on)
            {
                PointReactionPose.Enabled=on;var res=new Result{RealStart=Time.realtimeSinceStartupAsDouble};long steps=0;PlayerId? winner=null;
                rally.Autopilot=true;rally.AutopilotTimingSigmaMs=25;rally.Level=AiLevel.Easy;rally.Seed=5;rally.AutoRestart=true;rally.RandomStyles=false;rally.StyleOverride=RivalStyleId.Fondista;
                var seen=new bool[2]; // the run goes on until each side has won a point: the stop depends on the simulation, never on the reaction
                Action<PointResult> ended=r=>{winner=r.Winner;res.Points++;if(r.Winner.HasValue)seen[r.Winner.Value==PlayerId.Human?0:1]=true;res.Ends.Add(steps+"/"+rally.WaitBetweenPoints.ToString("R")+"/"+r.Winner+"/"+r.Cause+"/"+r.Shots);};
                Action started=()=>res.Starts.Add(steps+"/"+rally.LastServeType);
                rally.PointEnded+=ended;rally.RallyStarted+=started;rally.StartMode();prevPhase=rally.Phase;
                int after=-1;
                for(int i=0;i<700000;i++)
                {
                    StepOnce(res,++steps,winner);
                    // past the third pause: the point-over phase of the third point is left and the relaunch (RestartSeconds) has run
                    if(after<0&&res.Points>=3&&seen[0]&&seen[1]&&rally.Phase!=RallyPhase.PointOver)after=0;
                    if(after>=0&&++after>(int)(2/StepReal))break;
                }
                rally.PointEnded-=ended;rally.RallyStarted-=started;
                Assert.That(after,Is.GreaterThan((int)(2/StepReal)),"three points ended and the third pause was left, plus 2 s");Assert.That(res.Points,Is.GreaterThanOrEqualTo(3));
                return res;
            }
            yield return WaitForBinHeadroom();
            yield return Boot();var on=RunRally(true);
            yield return Boot();var off=RunRally(false);
            AssertSameBins(on,off);
            Assert.That(on.FullSame[0],Is.True,"not vacuous: both figures at full weight within one same point the human won");Assert.That(on.FullSame[1],Is.True,"not vacuous: both figures at full weight within one same point the rival won");
            Assert.That(off.FullSame[0]||off.FullSame[1]||off.PointFull[0]||off.PointFull[1],Is.False,"switched off, it never reacts");
            Assert.That(on.RoleMismatch,Is.EqualTo(0));
            Assert.That(on.NotNeutral,Is.EqualTo(0),"outside PointOver and while swinging the pose is CharacterView's, every step of the rally");Assert.That(off.NotNeutral,Is.EqualTo(0));
            Assert.That(on.Points,Is.EqualTo(off.Points));
            for(int i=0;i<Math.Min(on.Trace.Count,off.Trace.Count);i++)Assert.That(on.Trace[i],Is.EqualTo(off.Trace[i]),"step "+i+" | on: "+on.Trace[i]+" | off: "+off.Trace[i]);
            Assert.That(on.Trace.Count,Is.EqualTo(off.Trace.Count),"same number of steps");
            Assert.That(on.Ends,Is.EqualTo(off.Ends),"the step and WaitBetweenPoints of every PointEnded");
            Assert.That(on.Starts,Is.EqualTo(off.Starts),"the step at which each rally began");
        }
    }
}
