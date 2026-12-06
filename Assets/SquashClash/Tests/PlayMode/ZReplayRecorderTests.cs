using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // Best-point replay, PR 3 (spec 2026-12-04-repeticion-mejor-punto, section 5.3): the recorder is view only. The loop is driven by hand,
    // as ZPointReactionPoseSimulationTests does (its harness, lines 402-444, is the model of Run): the views and the recorder are called
    // after each host step, the way LateUpdate calls them in the game, one capture per 1/60 s of simulated time.
    public sealed class ZReplayRecorderTests
    {
        private const float Frame=1f/60f;
        private AppBootstrap app;private ShotController controller;private RallyDirector rally;private ReplayRecorder rec;private BallView ball;
        private CharacterView[] views;private PointReactionPose[] poses;private SwingView swingView;
        private double now;private float acc;
        private double StepReal=>1d/app.Config.Physics.StepHz/app.Config.Tempo;
        // What one boot leaves in PlayerPrefs (records, hints, first-run flags) must not shape the next boot: every run starts from the same state.
        private static void ClearPrefs(){foreach(var key in new[]{"sc.firstRun.tutorialSeen","sc.firstRun.sound","sc.firstRun.level","sc.firstRun.rivalMatches"})PlayerPrefs.DeleteKey(key);foreach(var key in PersonalRecords.AllKeys())PlayerPrefs.DeleteKey(key);foreach(var key in FirstMatchHints.AllKeys())PlayerPrefs.DeleteKey(key);}
        private IEnumerator Boot()
        {
            ClearPrefs();ReplayRecorder.Reset();
            yield return PlayModeTestWorld.ClearApp();yield return SceneManager.LoadSceneAsync("Main");yield return null;yield return null;
            app=AppBootstrap.Instance;app.GetComponent<ResumeOverlay>().Continue();app.Clock.Paused=false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults,"Replay recorder fixture",app.Build.Label),new List<string>());
            app.Tuning.Set("fatigue.enabled",0);app.Tuning.Set("launcher.repeatSeconds",0);
            controller=app.GetComponent<ShotController>();rally=app.Rally;app.LaunchCurrent();
            rec=app.GetComponent<ReplayRecorder>();Assert.That(rec,Is.Not.Null,"the app has a ReplayRecorder");
            ball=UnityEngine.Object.FindFirstObjectByType<BallView>();Assert.That(ball,Is.Not.Null);
            app.Host.enabled=app.enabled=controller.enabled=rally.enabled=rec.enabled=false;if(app.Scape!=null)app.Scape.enabled=false;
            views=new[]{app.Players.Human.GetComponentInChildren<CharacterView>(true),app.Players.Rival.GetComponentInChildren<CharacterView>(true)};
            poses=new[]{app.Players.Human.GetComponentInChildren<PointReactionPose>(true),app.Players.Rival.GetComponentInChildren<PointReactionPose>(true)};
            swingView=UnityEngine.Object.FindFirstObjectByType<SwingView>();Assert.That(swingView,Is.Not.Null);
            foreach(var v in views)v.enabled=false;
            PointEndFreeze.Reset();now=1000;PointEndFreeze.Now=()=>now;ReplayRecorder.Now=()=>now;acc=0;
        }
        [UnityTearDown] public IEnumerator Cleanup(){ReplayRecorder.Reset();PointEndFreeze.Reset();RivalServeRitual.Reset();PointReactionPose.Enabled=true;ClearPrefs();return PlayModeTestWorld.ClearApp();}

        // ---- harness ----
        // One host step and the draw that follows it. True when the recorder captured a frame on it.
        private void SimStep()
        {
            app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();if(app.Scape!=null)app.Scape.Tick((float)StepReal);swingView.Tick(StepReal);now+=StepReal;
            if(!PointEndFreeze.Active)ball.transform.position=app.Host.RenderPosition; // what BallView.LateUpdate does
            for(int k=0;k<2;k++){if(!PointEndFreeze.Active)views[k].Animate(app.Clock.Paused?0:(float)StepReal);poses[k].Apply();}
        }
        private bool Step()
        {
            SimStep();
            acc+=(float)StepReal;
            if(acc<Frame)return false;
            rec.Capture(acc);acc=0;return true;
        }
        private bool Until(Func<bool> done,int guard=2000000){for(int i=0;i<guard;i++){if(done())return true;Step();}return done();}
        private void StepSeconds(double seconds){int n=(int)(seconds/StepReal);for(int i=0;i<n;i++)Step();}
        private void StartMatchAuto(int seed=3)
        {
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=25;rally.Level=AiLevel.Easy;rally.Seed=seed;rally.AutoRestart=true;rally.RandomStyles=false;rally.StyleOverride=RivalStyleId.Fondista;
            Assert.That(rally.StartMatch(),Is.True);
        }
        // A match the human plays without touching the screen: it is not the autopilot, so the recorder takes it with no test seam, and the human wins nothing.
        private void StartMatchHuman(int seed=3)
        {
            rally.Autopilot=false;rally.Level=AiLevel.Easy;rally.Seed=seed;rally.AutoRestart=true;rally.RandomStyles=false;rally.StyleOverride=RivalStyleId.Fondista;
            Assert.That(rally.StartMatch(),Is.True);
        }
        private static int Frames(ReplayBuffer b)=>b==null?0:b.Count;
        private static int Events(ReplayBuffer b,ReplayEventKind kind,int flag=0){int n=0;if(b==null)return 0;for(int i=0;i<b.EventCount;i++)if(b.EventKind(i)==kind&&(flag==0||(b.EventFlags(i)&flag)!=0))n++;return n;}

        // ---- the live pose, read the way the recorder reads it ----
        private LineRenderer TrailOf(int fig)=>views[fig].transform.Find("Racket trail").GetComponent<LineRenderer>();
        private readonly Vector3[] trailTmp=new Vector3[ReplayBuffer.TrailPoints];
        private void AssertLive(ReplayPose pose,string why)
        {
            Assert.That(Vector3.Distance(pose.Ball,ball.transform.position),Is.LessThan(1e-5f),why+": ball position");
            Assert.That(pose.BallHidden,Is.EqualTo(ball.Hidden),why+": ball hidden");
            for(int fig=0;fig<ReplayBuffer.Figures;fig++)
            {
                var f=views[fig].transform;
                Assert.That(f.childCount,Is.EqualTo(ReplayBuffer.Parts),"the figure is made of "+ReplayBuffer.Parts+" pieces");
                Assert.That(Vector3.Distance(pose.RootPos[fig],f.position),Is.LessThan(1e-5f),why+": root position "+fig);
                Assert.That(Quaternion.Angle(pose.RootRot[fig],f.rotation),Is.LessThan(.01f),why+": root rotation "+fig);
                for(int p=0;p<ReplayBuffer.Parts;p++)
                {
                    var c=f.GetChild(p);int i=fig*ReplayBuffer.Parts+p;
                    Assert.That(Vector3.Distance(pose.PartPos[i],c.localPosition),Is.LessThan(1e-5f),why+": part "+c.name+" position, figure "+fig);
                    Assert.That(Quaternion.Angle(pose.PartRot[i],c.localRotation),Is.LessThan(.01f),why+": part "+c.name+" rotation, figure "+fig);
                    Assert.That(Vector3.Distance(pose.PartScale[i],c.localScale),Is.LessThan(1e-5f),why+": part "+c.name+" scale, figure "+fig);
                }
                var trail=TrailOf(fig);trail.GetPositions(trailTmp);
                Assert.That(pose.TrailOn[fig],Is.EqualTo(trail.enabled),why+": trail on, figure "+fig);
                Assert.That(pose.TrailAlpha[fig],Is.EqualTo(trail.endColor.a).Within(1e-5f),why+": trail alpha, figure "+fig);
                for(int t=0;t<ReplayBuffer.TrailPoints;t++)Assert.That(Vector3.Distance(pose.TrailPoints[fig*ReplayBuffer.TrailPoints+t],trailTmp[t]),Is.LessThan(1e-5f),why+": trail point "+t+", figure "+fig);
            }
        }
        // Every piece, the root, the trail and the ball move with k, so a field the recorder forgets to write shows as the previous occupant of its slot.
        // distinctTrail: the trail flag and alpha follow periods (7 and 13) that do not divide CapacityFrames, so the frame k and the frame k-Capacity that used
        // the same slot never share both of them (with the default pattern, periods 2 and 10, they do: review of #158, finding 4).
        private bool distinctTrail;
        private static bool TrailFlag(int k,bool distinct)=>distinct?k%7<3:k%2==0;
        private static float TrailAlphaOf(int k,bool distinct)=>distinct?k%13/13f:k%10/10f;
        private void Mutate(int k)
        {
            ball.transform.position=new Vector3(k*.01f%6,k*.02f%3,-k*.003f%9);ball.SetHidden(k%3==0);
            for(int fig=0;fig<ReplayBuffer.Figures;fig++)
            {
                var f=views[fig].transform;
                f.localPosition=new Vector3(k*.001f+fig,-.9f,k*.002f%5);f.localRotation=Quaternion.Euler(0,k%360,fig*7);
                for(int p=0;p<ReplayBuffer.Parts;p++)
                {
                    var c=f.GetChild(p);
                    c.localPosition=new Vector3(k*.01f%2+p,p*.1f,fig+k*.003f%1);c.localRotation=Quaternion.Euler(k*.5f%360+p,p*3,fig*11);c.localScale=new Vector3(1+k%7*.1f,1+p*.01f,1+fig*.1f+k%5*.02f);
                }
                var trail=TrailOf(fig);
                trail.enabled=TrailFlag(k,distinctTrail);trail.endColor=new Color(1,1,1,TrailAlphaOf(k,distinctTrail));
                for(int t=0;t<ReplayBuffer.TrailPoints;t++)trailTmp[t]=new Vector3(k*.01f%4+t,t*.2f+fig,k*.004f%3);
                trail.SetPositions(trailTmp);
            }
        }

        // ---- an independent observer: it counts the points from the rally's own events, never through BestPoint or the recorder ----
        private sealed class PointStat
        {
            public int Number,Shots;public bool HumanWon;public double Wait;public float Seconds;
            public readonly List<(bool Perfect,bool Volley,bool Boast)> Strokes=new List<(bool,bool,bool)>();
            public readonly List<float> StrokeTimes=new List<float>(); // seconds since RallyStarted, one per stroke
            // The buffer keeps the last 40 s (spec 6: a point of more than 40 s loses its beginning), the tail of one second included.
            public float Tail=>(float)Math.Min(1.0,Wait);
            public float WindowStart=>Math.Max(0f,Seconds+Tail-ReplayRecorder.MaxSeconds);
            // How many strokes the window must hold: at least those clearly inside it, at most those not clearly outside (two frames of slack at its edge).
            public int StrokesInWindow(Func<int,bool> pick,bool strict){int n=0;for(int i=0;i<Strokes.Count;i++)if(pick(i)&&StrokeTimes[i]>=WindowStart+(strict?2:-2)*Frame)n++;return n;}
            public int Perfects=>Strokes.Count(s=>s.Perfect);public int Volleys=>Strokes.Count(s=>s.Volley);
            // A two-wall winner: the human won the point and its last resolved stroke was an applied two-wall one (a later stroke that was not applied cancels it).
            public bool LastWasBoast;
            public bool BoastWinner=>HumanWon&&LastWasBoast;
        }
        private sealed class Observer
        {
            public readonly List<PointStat> Points=new List<PointStat>();
            private PointStat cur=new PointStat();private float seconds;
            private readonly RallyDirector rally;private readonly ShotController controller;
            public Observer(RallyDirector rally,ShotController controller)
            {
                this.rally=rally;this.controller=controller;
                rally.RallyStarted+=()=>seconds=0;
                rally.PointEnded+=OnEnd;controller.ShotResolved+=OnStroke;
            }
            public void Tick(double dt){if(rally.Active&&rally.Phase!=RallyPhase.PointOver&&rally.Phase!=RallyPhase.MatchOver)seconds+=(float)dt;}
            private void OnStroke(ShotRecord record)
            {
                if(!(rally.Active&&rally.Match!=null&&rally.Phase==RallyPhase.HumanReception))return;
                bool perfect=record.Applied&&record.Result==nameof(ShotResult.Perfect),valid=record.Applied&&record.Result==nameof(ShotResult.Valid);
                if(!(perfect||valid)){cur.LastWasBoast=false;return;} // not applied: counts nothing and leaves nothing pending
                cur.Strokes.Add((perfect,controller.LastOpportunity==Opportunity.Volley,controller.LastStrokeBoast));cur.StrokeTimes.Add(seconds);cur.LastWasBoast=controller.LastStrokeBoast;
            }
            private void OnEnd(PointResult result)
            {
                if(rally.Match==null)return;
                cur.Number=Points.Count+1;cur.Shots=result.Shots;cur.HumanWon=result.Winner==PlayerId.Human;cur.Wait=rally.WaitBetweenPoints;cur.Seconds=seconds;
                Points.Add(cur);cur=new PointStat();
            }
            // The point the replay must show: the human's wins ranked by Perfects, two-wall winner, volleys, shots and then the later one;
            // with no human win, the longest rally (the later on a tie).
            public PointStat Expected()
            {
                var wins=Points.Where(p=>p.HumanWon).ToList();
                if(wins.Count>0)return wins.OrderByDescending(p=>p.Perfects).ThenByDescending(p=>p.BoastWinner?1:0).ThenByDescending(p=>p.Volleys).ThenByDescending(p=>p.Shots).ThenByDescending(p=>p.Number).First();
                return Points.OrderByDescending(p=>p.Shots).ThenByDescending(p=>p.Number).First();
            }
        }

        // ---- (b) a recorded frame is the live pose ----
        [UnityTest] public IEnumerator RecordedFrame_IsTheLivePose_DuringAMatch()
        {
            yield return Boot();ReplayRecorder.IncludeAutopilot=true;StartMatchAuto();
            Assert.That(rec.Recording,Is.True,"a match the recorder takes is being recorded from RallyStarted");
            Assert.That(rec.Current,Is.Not.Null,"the buffers are reserved when the first point starts");
            var pose=new ReplayPose();int checkedFrames=0;bool trailSeen=false,movedSeen=false;Vector3 first=Vector3.zero;
            for(int i=0;i<4000&&checkedFrames<600;i++)
            {
                if(!Step()||!rec.Recording)continue;
                Assert.That(rec.Current.Sample(rec.Current.Duration,pose),Is.True,"there is a frame to sample");
                AssertLive(pose,"frame "+checkedFrames);
                if(checkedFrames==0)first=pose.Ball;else if(pose.Ball!=first)movedSeen=true;
                trailSeen|=pose.TrailOn[0]||pose.TrailOn[1];checkedFrames++;
            }
            Assert.That(checkedFrames,Is.GreaterThanOrEqualTo(300),"not vacuous: frames were compared");
            Assert.That(movedSeen,Is.True,"not vacuous: the ball moved between the frames compared");
            Assert.That(trailSeen,Is.True,"not vacuous: a racket trail was on in some frame compared");
        }
        // L3 of the PR 2 review: with the ring wrapped, a slot is reused, and a field the recorder did not write in every frame shows the previous one.
        [UnityTest] public IEnumerator RecordedFrame_AfterTheRingWrapped_IsTheLivePose_WithNoStaleData()
        {
            yield return Boot();ReplayRecorder.IncludeAutopilot=true;StartMatchAuto();
            Assert.That(rec.Recording,Is.True);Assert.That(rec.Current,Is.Not.Null);
            int total=rec.Current.Capacity+300;var pose=new ReplayPose();
            for(int k=0;k<total;k++){Mutate(k);rec.Capture(Frame);}
            Assert.That(rec.Current.Count,Is.GreaterThan(2000),"the buffer holds the last frames");
            Assert.That(rec.Current.Sample(rec.Current.Duration,pose),Is.True);AssertLive(pose,"newest frame after the wrap");
            Mutate(total);rec.Capture(Frame);
            Assert.That(rec.Current.Sample(rec.Current.Duration,pose),Is.True);AssertLive(pose,"the next frame, in a slot that held another one");
        }

        // Review of #158, finding 4: the trail flag and alpha of a reused slot must be the live ones, not the previous occupant's.
        [UnityTest] public IEnumerator RecordedTrailFlagAndAlpha_AfterTheRingWrapped_AreTheLiveOnes_NotTheSlotsPreviousOccupant()
        {
            yield return Boot();ReplayRecorder.IncludeAutopilot=true;StartMatchAuto();distinctTrail=true;
            Assert.That(rec.Recording,Is.True);Assert.That(rec.Current,Is.Not.Null);
            int capacity=rec.Current.Capacity,total=capacity+300;var pose=new ReplayPose();int differing=0;
            for(int k=0;k<total;k++)
            {
                Mutate(k);rec.Capture(Frame);
                if(k<capacity+100)continue; // from the slots' second use on, every frame is compared
                Assert.That(rec.Current.Sample(rec.Current.Duration,pose),Is.True);
                // LineRenderer keeps the alpha in 8 bits, so the live value is what it reports, not the formula; AssertLive compares the trail flag and alpha (and the rest) with it.
                for(int fig=0;fig<ReplayBuffer.Figures;fig++)Assert.That(TrailOf(fig).enabled,Is.EqualTo(TrailFlag(k,true)),"frame "+k+": the live trail flag is the pattern's");
                AssertLive(pose,"frame "+k);
                if(TrailAlphaOf(k,true)!=TrailAlphaOf(k-capacity,true)||TrailFlag(k,true)!=TrailFlag(k-capacity,true))differing++;
            }
            Assert.That(differing,Is.EqualTo(200),"not vacuous: in every frame compared, the slot's previous occupant had a different flag or alpha");
        }

        // ---- (a) isolation ----
        private const double PairBudgetSeconds=60;
        private static int RealtimeExponent(double t){long bits=BitConverter.DoubleToInt64Bits(t);return (int)((bits>>52)&0x7FFL)-1023;}
        // Both runs must live in the same bin of the real-time clock (see ZPointReactionPoseSimulationTests): wait for the next power of two if the pair does not fit.
        private static IEnumerator WaitForBinHeadroom()
        {
            while(true)
            {
                double t=Time.realtimeSinceStartupAsDouble;double next=Math.Pow(2,RealtimeExponent(t)+1);
                if(next-t>=PairBudgetSeconds)yield break;
                while(Time.realtimeSinceStartupAsDouble<next)yield return null;
            }
        }
        [Serializable] private sealed class Line {public string kind,payload;}
        private static string Mask(string payload)=>System.Text.RegularExpressions.Regex.Replace(payload,"\"(matchId|[A-Za-z]*CostMs|[A-Za-z]*Real[A-Za-z]*)\":(\"[^\"]*\"|[-0-9.eE+]+)","\"$1\":-");
        private static string MaskKind(string kind,string payload)
        {
            var masked=Mask(payload);
            return kind=="match-end"?System.Text.RegularExpressions.Regex.Replace(masked,"\"durationSeconds\":[-0-9.eE+]+","\"durationSeconds\":-"):masked;
        }
        private sealed class Result
        {
            public readonly List<string> Trace=new List<string>(),Starts=new List<string>(),Ends=new List<string>(),Metrics=new List<string>(),MatchEnds=new List<string>(),Anchors=new List<string>(),Bins=new List<string>();
            public int Points,BestFrames,BestPointNumber;public bool HadBest;public ReplayBuffer Recorded;
            public Observer Observer;public double RealStart;public long LastLaunchId=long.MinValue;public int LastBin=int.MinValue;
        }
        private void RecordAnchor(Result res,long steps){long id=app.Host.LaunchId;if(id==res.LastLaunchId)return;res.LastLaunchId=id;res.Anchors.Add(steps+":"+RealtimeExponent(app.Host.LaunchRealTime));}
        private Result Run(bool recorderOn)
        {
            ReplayRecorder.Enabled=recorderOn;ReplayRecorder.IncludeAutopilot=true;
            var res=new Result{RealStart=Time.realtimeSinceStartupAsDouble};long steps=0;
            int before=File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
            res.Observer=new Observer(rally,controller);
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=25;rally.Level=AiLevel.Easy;rally.Seed=3;rally.AutoRestart=true;rally.RandomStyles=false;rally.StyleOverride=RivalStyleId.Fondista; // as ZFirstMatchHintsTests.NoAddedTime_*: no unseeded style draw
            Action<PointResult> ended=r=>{res.Points++;res.Ends.Add(steps+"/"+rally.WaitBetweenPoints.ToString("R")+"/"+r.Winner+"/"+r.Cause+"/"+r.Shots);};
            Action started=()=>res.Starts.Add(steps+"/"+rally.LastServeType+"/"+rally.Match.Server);
            rally.PointEnded+=ended;rally.RallyStarted+=started;
            Assert.That(rally.StartMatch(),Is.True);
            int after=-1,afterSteps=(int)(3.0/StepReal);
            for(int i=0;i<700000;i++)
            {
                steps++;RecordAnchor(res,steps-1);
                app.Host.Advance(StepReal);{int bin=RealtimeExponent(app.Host.ObservedRealTime);if(bin!=res.LastBin){res.Bins.Add(steps+":"+bin);res.LastBin=bin;}}
                controller.ProcessPending();rally.Tick();if(app.Scape!=null)app.Scape.Tick((float)StepReal);swingView.Tick(StepReal);now+=StepReal;res.Observer.Tick(StepReal);
                RecordAnchor(res,steps);
                if(!PointEndFreeze.Active)ball.transform.position=app.Host.RenderPosition;
                for(int k=0;k<2;k++){if(!PointEndFreeze.Active)views[k].Animate(app.Clock.Paused?0:(float)StepReal);poses[k].Apply();}
                acc+=(float)StepReal;if(acc>=Frame){rec.Capture(acc);acc=0;}
                var h=rally.Human.Position;var r2=rally.Rival.Position;
                res.Trace.Add(app.Host.Current.Step+"|"+app.Host.LaunchId+"|"+rally.Phase+"|"+h.x.ToString("R")+","+h.y.ToString("R")+"|"+r2.x.ToString("R")+","+r2.y.ToString("R")+"|"+rally.HumanPoints+"-"+rally.RivalPoints+"|"+app.Clock.Paused+"|"+Time.timeScale+"|"+Time.fixedDeltaTime.ToString("R"));
                if(rally.Phase==RallyPhase.MatchOver&&after<0)after=0;
                if(after>=0&&++after>afterSteps)break;
            }
            rally.PointEnded-=ended;rally.RallyStarted-=started;
            Assert.That(after,Is.GreaterThan(afterSteps),"the match ended and ran 3 s more");
            res.Metrics.AddRange(File.ReadAllLines(app.Metrics.CurrentFilePath).Skip(before).Select(JsonUtility.FromJson<Line>).Select(l=>l.kind+"|"+MaskKind(l.kind,l.payload)));
            res.MatchEnds.AddRange(res.Metrics.Where(m=>m.StartsWith("match-end|")));
            res.HadBest=rec.Tally.HasSelection;res.BestPointNumber=rec.Tally.PointNumber;res.BestFrames=Frames(rec.Best);res.Recorded=rec.Best;
            return res;
        }
        [UnityTest] public IEnumerator Simulation_Starts_Ends_AndMetrics_AreIdentical_WithTheRecorderOnAndOff()
        {
            yield return WaitForBinHeadroom();
            yield return Boot();var on=Run(true);
            yield return Boot();var off=Run(false);
            Assert.That(on.Anchors.Concat(new[]{"|"}).Concat(on.Bins),Is.EqualTo(off.Anchors.Concat(new[]{"|"}).Concat(off.Bins)),"the two runs must see the same real-time exponent bins (environment: the pair straddled a power of two of Time.realtimeSinceStartup)");
            Assert.That(on.Points,Is.GreaterThanOrEqualTo(6),"a whole match is enough points");
            Assert.That(on.HadBest,Is.True,"not vacuous: with the recorder on, a best point was chosen");Assert.That(on.BestFrames,Is.GreaterThan(60),"not vacuous: the best point has frames");
            Assert.That(off.HadBest,Is.False,"switched off, it chooses nothing");Assert.That(off.BestFrames,Is.EqualTo(0),"switched off, it records nothing");
            Assert.That(on.Points,Is.EqualTo(off.Points));
            for(int i=0;i<Math.Min(on.Trace.Count,off.Trace.Count);i++)Assert.That(on.Trace[i],Is.EqualTo(off.Trace[i]),"step "+i+" | first PointEnded (on): "+(on.Ends.Count>0?on.Ends[0]:"none")+" | on: "+on.Trace[i]+" | off: "+off.Trace[i]);
            Assert.That(on.Trace.Count,Is.EqualTo(off.Trace.Count),"same number of steps");
            Assert.That(on.Ends,Is.EqualTo(off.Ends),"the step and WaitBetweenPoints of every PointEnded");
            Assert.That(on.Starts,Is.EqualTo(off.Starts),"the step at which each point began, and its serve");
            Assert.That(on.Metrics,Is.Not.Empty);Assert.That(on.Metrics,Is.EqualTo(off.Metrics),"same metrics kind+payload");
            Assert.That(on.MatchEnds,Is.Not.Empty,"at least one match-end");Assert.That(on.MatchEnds,Is.EqualTo(off.MatchEnds),"match-end identical except the wall-clock durationSeconds and matchId");
        }

        // ---- (c) the best point is the one an independent observer picks ----
        private void AssertBestIsWhatTheObserverPicks(Observer observer,string why)
        {
            Assert.That(observer.Points.Count,Is.GreaterThanOrEqualTo(6),why+": a whole match is enough points");
            var expected=observer.Expected();
            Assert.That(rec.Tally.HasSelection,Is.True,why);
            Assert.That(rec.Tally.PointNumber,Is.EqualTo(expected.Number),why+": the point number");
            Assert.That(rec.Tally.Kind,Is.EqualTo(expected.HumanWon?BestPointKind.HumanWon:BestPointKind.LongestRally),why+": the kind");
            Assert.That(rec.Tally.Shots,Is.EqualTo(expected.Shots),why+": shots");
            var best=rec.Best;Assert.That(best,Is.Not.Null,why+": the chosen point's buffer is kept");
            Assert.That(best.Count,Is.GreaterThan(30),why+": the chosen point has frames");
            Assert.That(Events(best,ReplayEventKind.PointEnd),Is.EqualTo(1),why+": exactly one point end in the buffer (the point it holds, not the next one)");
            Assert.That(Events(best,ReplayEventKind.Contact),Is.GreaterThan(0),why+": contacts were recorded");
            // The buffer holds the strokes of the last 40 s of the point: those clearly inside the window are all there, none clearly outside it is.
            void AssertCount(int actual,Func<int,bool> pick,string what)
                =>Assert.That(actual,Is.InRange(expected.StrokesInWindow(pick,true),expected.StrokesInWindow(pick,false)),why+": "+what+" | point "+expected.Number+" of "+observer.Points.Count+", "+expected.Shots+" shots, "+expected.Seconds.ToString("R")+" s seen by the observer, window from "+expected.WindowStart.ToString("R")+" s, buffer "+best.Duration.ToString("R")+" s, "+best.Count+" frames");
            AssertCount(Events(best,ReplayEventKind.HumanStroke),i=>true,"human strokes");
            AssertCount(Events(best,ReplayEventKind.HumanStroke,ReplayBuffer.StrokePerfect),i=>expected.Strokes[i].Perfect,"perfect strokes");
            AssertCount(Events(best,ReplayEventKind.HumanStroke,ReplayBuffer.StrokeVolley),i=>expected.Strokes[i].Volley,"volleys");
            if(expected.Shots>=2)Assert.That(Events(best,ReplayEventKind.RivalSwing),Is.GreaterThan(0),why+": the rival swung in a point of "+expected.Shots+" shots");
            // From RallyStarted to at most one second after PointEnded.
            float endAt=float.NaN;for(int i=0;i<best.EventCount;i++)if(best.EventKind(i)==ReplayEventKind.PointEnd)endAt=best.EventTime(i);
            Assert.That(best.Duration,Is.GreaterThanOrEqualTo(Math.Min(expected.Seconds,ReplayRecorder.MaxSeconds-expected.Tail)-3*Frame),why+": the whole point is held, or its last 40 s (spec 6)");
            Assert.That(best.Duration,Is.LessThanOrEqualTo(ReplayRecorder.MaxSeconds),why+": never more than the 40 s cap");
            Assert.That(best.Duration-endAt,Is.LessThanOrEqualTo(1f+2*Frame),why+": at most one second after the end");
            Assert.That(best.Duration-endAt,Is.GreaterThanOrEqualTo((float)Math.Min(1.0,expected.Wait)-3*Frame),why+": the freeze and the reaction after the end are held");
        }
        [UnityTest] public IEnumerator BestPoint_IsTheOneAnIndependentObserverPicks_WhenTheHumanWinsPoints()
        {
            yield return Boot();var res=Run(true);
            Assert.That(res.Observer.Points.Count(p=>p.HumanWon),Is.GreaterThanOrEqualTo(2),"not vacuous: the human won several points to rank");
            Assert.That(res.Observer.Points.Select(p=>p.Perfects).Distinct().Count()+res.Observer.Points.Select(p=>p.Shots).Distinct().Count(),Is.GreaterThan(2),"not vacuous: the points differ");
            AssertBestIsWhatTheObserverPicks(res.Observer,"human won");
        }
        [UnityTest] public IEnumerator BestPoint_IsTheLongestRally_WhenTheHumanWinsNothing_WithoutTheAutopilot()
        {
            yield return Boot();
            var observer=new Observer(rally,controller);StartMatchHuman();
            Assert.That(rec.Recording,Is.True,"a human match is recorded, with no test seam");
            Assert.That(Until(()=>rally.Phase==RallyPhase.MatchOver),Is.True);StepSeconds(3);
            Assert.That(observer.Points.Count(p=>p.HumanWon),Is.EqualTo(0),"not vacuous: the human did not win a point");
            AssertBestIsWhatTheObserverPicks(observer,"longest rally");
            Assert.That(rec.Tally.Kind,Is.EqualTo(BestPointKind.LongestRally));
        }

        // ---- (d) restarts, practice, the autopilot, the switch ----
        private void StepUntilBestIsKept(){Assert.That(Until(()=>Frames(rec.Best)>0&&rec.Tally.HasSelection),Is.True,"a point was chosen and its buffer kept");}
        private void AssertStartedOver(string why)
        {
            Assert.That(rec.Tally.HasSelection,Is.False,why+": no best point yet");
            Assert.That(Frames(rec.Best),Is.EqualTo(0),why+": the old best buffer is gone");
            Assert.That(rec.Recording,Is.True,why+": the new point is being recorded");
            Assert.That(Frames(rec.Current),Is.EqualTo(0),why+": from an empty buffer");
        }
        [UnityTest] public IEnumerator Rematch_StartsTheTallyAndTheBuffersOver()
        {
            yield return Boot();StartMatchHuman();StepUntilBestIsKept();
            rally.Rematch();AssertStartedOver("rematch");
        }
        [UnityTest] public IEnumerator ANewMatch_StartsTheTallyAndTheBuffersOver()
        {
            yield return Boot();StartMatchHuman();StepUntilBestIsKept();
            Assert.That(rally.StartMatch(),Is.True);AssertStartedOver("new match");
        }
        [UnityTest] public IEnumerator StopMode_StopsRecording_AndForgetsTheMatch()
        {
            yield return Boot();StartMatchHuman();StepUntilBestIsKept();
            rally.StopMode();
            Assert.That(rec.Recording,Is.False,"no recording outside the mode");Assert.That(rec.Tally.HasSelection,Is.False);
            Assert.That(Frames(rec.Best),Is.EqualTo(0));Assert.That(Frames(rec.Current),Is.EqualTo(0));
            for(int i=0;i<300;i++)Step();
            Assert.That(Frames(rec.Current),Is.EqualTo(0),"practice after StopMode records nothing");
        }
        [UnityTest] public IEnumerator Practice_AndARallyWithNoMatch_AreNeverRecorded()
        {
            yield return Boot();
            Assert.That(rally.Active,Is.False,"practice");
            for(int i=0;i<600;i++)Step();
            Assert.That(rec.Recording,Is.False);Assert.That(Frames(rec.Current),Is.EqualTo(0),"practice: nothing recorded");
            rally.Autopilot=false;rally.Level=AiLevel.Easy;rally.Seed=5;Assert.That(rally.StartMode(),Is.True);Assert.That(rally.Match,Is.Null,"a rally without a match");
            for(int i=0;i<2000;i++)Step();
            Assert.That(rec.Recording,Is.False);Assert.That(Frames(rec.Current),Is.EqualTo(0),"a rally with no match: nothing recorded");
            rally.StopMode();StartMatchHuman();
            Assert.That(rec.Recording,Is.True,"not vacuous: the same recorder does record a match");
            StepSeconds(2);Assert.That(Frames(rec.Current),Is.GreaterThan(30),"not vacuous: frames of the match");
        }
        // Spec 7.6 and 8.6, review of #158 finding 1: a match the autopilot (Demo) played any part of leaves no recording and no selection, as the HUD
        // remembers it (autopilotSeen). The autopilot is read at every frame, so the button in the middle of a match counts.
        private void AssertNothingKept(string why)
        {
            Assert.That(rec.Recording,Is.False,why+": not recording");Assert.That(rec.Tally.HasSelection,Is.False,why+": no selection");
            Assert.That(Frames(rec.Current),Is.EqualTo(0),why+": no frames in Current");Assert.That(Frames(rec.Best),Is.EqualTo(0),why+": no frames in Best");
        }
        [UnityTest] public IEnumerator TheAutopilotAndDemo_AreNotRecorded_FromTheStartOfAMatch()
        {
            yield return Boot();StartMatchAuto();
            Assert.That(rec.Recording,Is.False,"spec 8.6: the autopilot does not record");
            Assert.That(Until(()=>rally.PointsPlayed>=2),Is.True);AssertNothingKept("autopilot from the start");
            Assert.That(Until(()=>rally.Phase==RallyPhase.MatchOver),Is.True);StepSeconds(3);AssertNothingKept("autopilot to the end");
            rally.Autopilot=false;Assert.That(rally.StartMatch(),Is.True);
            Assert.That(rec.Recording,Is.True,"not vacuous: a new match with the autopilot off is recorded");
        }
        [UnityTest] public IEnumerator Demo_SwitchedOnDuringAHumanPoint_DropsThatPoint_AndTheMatchLeavesNoSelection()
        {
            yield return Boot();StartMatchHuman();
            Assert.That(Until(()=>rec.Recording&&Frames(rec.Current)>30,200000),Is.True,"a human point is being recorded");
            Assert.That(rec.Tally.HasSelection,Is.False,"mid first point");
            rally.Autopilot=true; // the Demo button
            int guard=0;while(!Step()&&++guard<100){}
            AssertNothingKept("Demo switched on mid-point");
            Assert.That(Until(()=>rally.Phase==RallyPhase.MatchOver),Is.True);StepSeconds(3);AssertNothingKept("Demo to the end of the match");
        }
        [UnityTest] public IEnumerator Demo_SwitchedOnAfterAPointWasKept_DropsTheSelection()
        {
            yield return Boot();StartMatchHuman();StepUntilBestIsKept();
            rally.Autopilot=true;
            int guard=0;while(!Step()&&++guard<100){}
            AssertNothingKept("Demo switched on after a point was kept");
            Assert.That(Until(()=>rally.Phase==RallyPhase.MatchOver),Is.True);StepSeconds(3);AssertNothingKept("Demo to the end of the match");
        }
        [UnityTest] public IEnumerator Demo_SwitchedOff_InAMatchStartedWithIt_DoesNotEnableRecording()
        {
            yield return Boot();StartMatchAuto();
            Assert.That(Until(()=>rally.PointsPlayed>=2),Is.True);AssertNothingKept("autopilot");
            rally.Autopilot=false;
            Assert.That(Until(()=>rally.Phase==RallyPhase.MatchOver),Is.True,"the match goes on, the human playing");StepSeconds(3);
            AssertNothingKept("autopilot switched off in a match that used it");
            Assert.That(rally.PointsPlayed,Is.GreaterThan(2),"not vacuous: points were played after the switch-off");
            rally.Rematch(); // a new match, as for the HUD (it forgets what the autopilot did when the score starts over)
            Assert.That(rec.Recording,Is.True,"not vacuous: a rematch with the autopilot off is recorded");
        }
        // ---- finding 2 of the review of #158: the tail is one REAL second after PointEnded, whatever the frame delta the ring stores ----
        [UnityTest] public IEnumerator TheTail_NeverRecordsPastOneRealSecond_EvenAfterAFrameJump()
        {
            yield return Boot();StartMatchHuman();
            Assert.That(Until(()=>rally.Phase==RallyPhase.PointOver||rally.Phase==RallyPhase.MatchOver,2000000),Is.True,"a point ended");
            Assert.That(rec.Recording,Is.True,"inside its tail");
            var point=rec.Current;Assert.That(point,Is.Not.Null);
            now+=.9;rec.Tick(.9f); // a long frame, still inside the second: it is recorded (its stored delta is capped, its real time is not)
            Assert.That(rec.Recording,Is.True,"0.9 s after the end is still inside the tail");int frames=point.Count;
            now+=.3;rec.Tick(.3f); // 1.2 s after the end: outside what spec 2 records, and the game is running
            Assert.That(rec.Recording,Is.False,"the tail closes at one real second");
            Assert.That(point.Count,Is.EqualTo(frames),"no frame is recorded past one real second after PointEnded");
            now+=.016;rec.Tick(.016f);Assert.That(point.Count,Is.EqualTo(frames),"and nothing more once it is closed");
        }
        [UnityTest] public IEnumerator TheTail_ClosesOnABigJumpRightAfterTheEnd()
        {
            yield return Boot();StartMatchHuman();
            Assert.That(Until(()=>rally.Phase==RallyPhase.PointOver||rally.Phase==RallyPhase.MatchOver,2000000),Is.True);
            Assert.That(rec.Recording,Is.True);var point=rec.Current;int frames=point.Count;
            now+=1.2;rec.Tick(1.2f); // 1.2 s of real time pass before the next frame
            Assert.That(rec.Recording,Is.False,"a 1.2 s jump closes the tail");Assert.That(point.Count,Is.EqualTo(frames),"the frame after 1.2 s is not recorded");
        }
        // ---- round 3 of the review of #158, blocker 1: Demo touched AFTER the match ended must not erase a legitimate replay ----
        private void StepCaptures(int n){int got=0,guard=0;while(got<n&&++guard<10000)if(Step())got++;}
        private void FinishAHumanMatch(){Assert.That(Until(()=>rally.Phase==RallyPhase.MatchOver),Is.True,"the match ended");StepSeconds(3);}
        [UnityTest] public IEnumerator Demo_SwitchedOnAfterTheMatchEnded_KeepsTheReplayOfAHumanMatch()
        {
            yield return Boot();StartMatchHuman();FinishAHumanMatch();
            Assert.That(rec.Tally.HasSelection,Is.True,"the finished human match has a selection");Assert.That(Frames(rec.Best),Is.GreaterThan(30),"and its buffer");
            int frames=rec.Best.Count,point=rec.Tally.PointNumber;float duration=rec.Best.Duration;
            rally.Autopilot=true; // the Demo button, still on the result screen: the autopilot could not have played this match
            StepCaptures(10);
            Assert.That(rec.Tally.HasSelection,Is.True,"the selection of a match already closed is kept");Assert.That(rec.Tally.PointNumber,Is.EqualTo(point));
            Assert.That(rec.Best.Count,Is.EqualTo(frames),"its frames are kept");Assert.That(rec.Best.Duration,Is.EqualTo(duration),"as they were");
            rally.Autopilot=false;StepCaptures(10);
            Assert.That(rec.Tally.HasSelection,Is.True,"and switching it off again changes nothing");Assert.That(rec.Best.Count,Is.EqualTo(frames));
        }
        [UnityTest] public IEnumerator AfterAHumanMatchEnded_ARematchAndANewMatch_FollowTheNewStateOfDemo()
        {
            yield return Boot();StartMatchHuman();FinishAHumanMatch();
            Assert.That(rec.Tally.HasSelection,Is.True);
            rally.Autopilot=true;StepCaptures(5);Assert.That(rec.Tally.HasSelection,Is.True,"the closed match keeps its replay");
            rally.Rematch();AssertNothingKept("a rematch with Demo on: the pilot plays it, so it leaves nothing");
            rally.Autopilot=false;Assert.That(rally.StartMatch(),Is.True);
            Assert.That(rec.Recording,Is.True,"not vacuous: a new match with Demo off is recorded");
        }

        // ---- blocker 2: the one second after PointEnded is measured from the event in real time ----
        [UnityTest] public IEnumerator TheTail_ClosesWhenOneRealSecondPassesDuringAPause_AndNothingIsRecordedAfterwards()
        {
            yield return Boot();StartMatchHuman();
            Assert.That(Until(()=>rally.Phase==RallyPhase.PointOver||rally.Phase==RallyPhase.MatchOver,2000000),Is.True,"a point ended");
            Assert.That(rec.Recording,Is.True,"inside its tail");var point=rec.Current;int frames=point.Count;
            app.Clock.Paused=true; // the header's pause
            now+=2;rec.Tick(.016f); // two real seconds pass paused
            Assert.That(rec.Recording,Is.False,"the tail does not stay open through a pause: it closed one real second after the event");
            app.Clock.Paused=false;now+=.016;rec.Tick(.016f);
            Assert.That(point.Count,Is.EqualTo(frames),"the first frame after the pause is more than one second after the event: not recorded");
        }
        [UnityTest] public IEnumerator TheTail_IsNotChargedTheFrameDeltaThatPrecedesTheEvent()
        {
            yield return Boot();StartMatchHuman();
            int guard=0;while(rally.Phase!=RallyPhase.PointOver&&rally.Phase!=RallyPhase.MatchOver&&++guard<2000000)SimStep(); // PointEnded fires inside Update, before this frame's LateUpdate
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.PointOver).Or.EqualTo(RallyPhase.MatchOver),"the point just ended (the loop guard did not run out)");
            Assert.That(Events(rec.Current,ReplayEventKind.PointEnd),Is.EqualTo(1),"and PointEnded was emitted and recorded");Assert.That(rec.Recording,Is.True,"its tail is open");
            var point=rec.Current;int frames=point.Count;
            rec.Tick(1.2f); // this frame took 1.2 s in all, but the event is in its beginning: the frame is inside the second after the event
            Assert.That(rec.Recording,Is.True,"a hitch before the event does not close the tail in the same frame");
            Assert.That(point.Count,Is.EqualTo(frames+1),"and the reaction frame is recorded");
        }
        // ---- round 4, blocker: ContactRaised arrives in Update, before LateUpdate; the host may keep simulating after PointEnded ----
        private void RaiseContact(SquashClash.Core.Court.SurfaceId surface)
        {
            // The host's event can only be raised from inside it: invoke its delegate as BallSimulationHost does (BallSimulationHost.cs:103).
            var field=typeof(BallSimulationHost).GetField("ContactRaised",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            Assert.That(field,Is.Not.Null,"the event's delegate");var handler=(Action<SquashClash.Core.Simulation.ContactEvent>)field.GetValue(app.Host);Assert.That(handler,Is.Not.Null,"the recorder is subscribed");
            handler(new SquashClash.Core.Simulation.ContactEvent(surface,Vector3.zero,Vector2.zero,Vector3.up,0,0f,SquashClash.Core.Simulation.ContactTiming.Exact,new Vector3(0,-5,0),false));
        }
        [UnityTest] public IEnumerator AContact_InsideTheTail_IsRecorded_ButNotOnePastTheOneSecondDeadline_EvenBeforeLateUpdate()
        {
            yield return Boot();StartMatchHuman();
            int guard=0;while(rally.Phase!=RallyPhase.PointOver&&rally.Phase!=RallyPhase.MatchOver&&++guard<2000000)SimStep();
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.PointOver).Or.EqualTo(RallyPhase.MatchOver),"the point just ended");Assert.That(Events(rec.Current,ReplayEventKind.PointEnd),Is.EqualTo(1));Assert.That(rec.Recording,Is.True,"its tail is open");
            var point=rec.Current;int events=point.EventCount;
            now+=.4;RaiseContact(SquashClash.Core.Court.SurfaceId.Floor); // 0.4 s after the event: inside the tail (positive control: contacts do get stored)
            Assert.That(point.EventCount,Is.EqualTo(events+1),"a contact inside the second is recorded");events=point.EventCount;
            now+=1.2;RaiseContact(SquashClash.Core.Court.SurfaceId.Floor); // 1.6 s after the event, in Update, before this frame's LateUpdate has closed the tail
            Assert.That(point.EventCount,Is.EqualTo(events),"a contact past the one-second deadline is not stored, although Capture has not run yet");
            now+=.016;rec.Tick(.016f);Assert.That(rec.Recording,Is.False,"and Capture then closes the point");
        }
        [UnityTest] public IEnumerator TheSwitch_StopsRecording()
        {
            yield return Boot();ReplayRecorder.Enabled=false;StartMatchHuman();
            Assert.That(rec.Recording,Is.False,"switched off");
            StepSeconds(5);Assert.That(Frames(rec.Current),Is.EqualTo(0));Assert.That(rec.Tally.HasSelection,Is.False);
            ReplayRecorder.Enabled=true;
            Assert.That(Until(()=>rec.Recording,200000),Is.True,"not vacuous: switched on, the next point is recorded");
        }

        // ---- N2 of the PR 2 review: every point starts from a clean buffer, so the clock of the ring never grows ----
        [UnityTest] public IEnumerator EveryPoint_StartsFromACleanBuffer()
        {
            yield return Boot();bool started=false;int points=0,checkedStarts=0;int bestSwaps=0;ReplayBuffer lastBest=null;
            rally.RallyStarted+=()=>started=true;rally.PointEnded+=_=>points++;
            StartMatchHuman();started=true;
            for(int i=0;i<3000000&&rally.Phase!=RallyPhase.MatchOver;i++)
            {
                if(!Step())continue;
                if(!rec.Recording)continue;
                if(lastBest==null)lastBest=rec.Best;
                else if(!ReferenceEquals(rec.Best,lastBest)){bestSwaps++;lastBest=rec.Best;} // the two buffers are reserved together: a different Best is a real swap
                if(started)
                {
                    started=false;checkedStarts++;
                    Assert.That(rec.Current.Count,Is.EqualTo(1),"point "+points+": the first frame of a point is alone in its buffer");
                    Assert.That(rec.Current.Duration,Is.EqualTo(0f),"point "+points+": the clock of the ring starts at zero");
                }
            }
            Assert.That(checkedStarts,Is.GreaterThanOrEqualTo(6),"not vacuous: several points began");
            Assert.That(bestSwaps,Is.GreaterThanOrEqualTo(1),"not vacuous: the buffer of an earlier point was swapped in and then reused");
        }

        // ---- (e) no garbage per frame ----
        [UnityTest] public IEnumerator Capture_AllocatesNothing_PerFrame()
        {
            yield return Boot();StartMatchHuman();
            Assert.That(rec.Recording,Is.True);Assert.That(rec.Current,Is.Not.Null);
            for(int k=0;k<120;k++){Mutate(k);rec.Capture(Frame);} // warm-up: the first frames may pay for lazy initialisation
            // Positive control: the counter sees a deliberate 4 MB allocation (Unity's GC.GetAllocatedBytesForCurrentThread reads 0 in the editor, see the PR 2 report).
            long c0=GC.GetTotalMemory(true);var junk=new byte[4*1024*1024];long c1=GC.GetTotalMemory(false);GC.KeepAlive(junk);
            Assert.That(c1-c0,Is.GreaterThanOrEqualTo(3*1024*1024),"control: the counter sees a 4 MB allocation");
            junk=null;GC.GetTotalMemory(true);
            long before=GC.GetTotalMemory(false);
            for(int k=0;k<1200;k++)rec.Capture(Frame);
            long after=GC.GetTotalMemory(false);
            Assert.That(after-before,Is.EqualTo(0),"1200 frames captured with no allocation");
            Assert.That(rec.Current.Count,Is.GreaterThan(1000),"not vacuous: the frames were really captured");
        }
    }
}
