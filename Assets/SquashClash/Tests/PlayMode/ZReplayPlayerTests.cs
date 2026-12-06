using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Audio;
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
    // Best-point replay, PR 4 (spec 2026-12-04-repeticion-mejor-punto, sections 4, 5.4 and 6): ReplayStage and ReplayPlayer. The loop is driven by
    // hand, as ZReplayRecorderTests does: the player is ticked with the real time it would get from Update, and the live views and the recorder
    // are called after each host step. The criteria 1 to 7 of the brief are the tests below, in that order.
    public sealed class ZReplayPlayerTests
    {
        private const float Frame=1f/60f;
        private AppBootstrap app;private ShotController controller;private RallyDirector rally;private ReplayRecorder rec;private ReplayPlayer player;private BallView ball;
        private CharacterView[] views;private PointReactionPose[] poses;private SwingView swingView;
        private double now;private float acc;
        private double StepReal=>1d/app.Config.Physics.StepHz/app.Config.Tempo;
        private static void ClearPrefs(){foreach(var key in new[]{"sc.firstRun.tutorialSeen","sc.firstRun.sound","sc.firstRun.level","sc.firstRun.rivalMatches"})PlayerPrefs.DeleteKey(key);foreach(var key in PersonalRecords.AllKeys())PlayerPrefs.DeleteKey(key);foreach(var key in FirstMatchHints.AllKeys())PlayerPrefs.DeleteKey(key);}
        private IEnumerator Boot()
        {
            ClearPrefs();ReplayRecorder.Reset();
            yield return PlayModeTestWorld.ClearApp();yield return SceneManager.LoadSceneAsync("Main");yield return null;yield return null;
            app=AppBootstrap.Instance;app.GetComponent<ResumeOverlay>().Continue();app.Clock.Paused=false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults,"Replay player fixture",app.Build.Label),new List<string>());
            app.Tuning.Set("fatigue.enabled",0);app.Tuning.Set("launcher.repeatSeconds",0);
            controller=app.GetComponent<ShotController>();rally=app.Rally;app.LaunchCurrent();
            rec=app.GetComponent<ReplayRecorder>();Assert.That(rec,Is.Not.Null,"the app has a ReplayRecorder");
            player=app.GetComponent<ReplayPlayer>();Assert.That(player,Is.Not.Null,"the app has a ReplayPlayer");
            ball=UnityEngine.Object.FindFirstObjectByType<BallView>();Assert.That(ball,Is.Not.Null);
            app.Host.enabled=app.enabled=controller.enabled=rally.enabled=rec.enabled=player.enabled=false;if(app.Scape!=null)app.Scape.enabled=false;
            var ritual=UnityEngine.Object.FindFirstObjectByType<RivalServeRitualView>();if(ritual!=null)ritual.enabled=false;
            views=new[]{app.Players.Human.GetComponentInChildren<CharacterView>(true),app.Players.Rival.GetComponentInChildren<CharacterView>(true)};
            poses=new[]{app.Players.Human.GetComponentInChildren<PointReactionPose>(true),app.Players.Rival.GetComponentInChildren<PointReactionPose>(true)};
            swingView=UnityEngine.Object.FindFirstObjectByType<SwingView>();Assert.That(swingView,Is.Not.Null);
            foreach(var v in views)v.enabled=false;
            PointEndFreeze.Reset();now=1000;PointEndFreeze.Now=()=>now;ReplayRecorder.Now=()=>now;acc=0;
        }
        [UnityTearDown] public IEnumerator Cleanup(){if(player!=null)player.Cut();ReplayRecorder.Reset();PointEndFreeze.Reset();RivalServeRitual.Reset();PointReactionPose.Enabled=true;AudioScape.SoundOn=true;ClearPrefs();return PlayModeTestWorld.ClearApp();}

        // ---- a recorded point, made by hand: every field of frame k is a known function of k ----
        private static Vector3 BallAt(int k)=>new Vector3(1+k*.01f,.5f+k%7*.1f,3+k*.02f);
        private static bool BallHiddenAt(int k)=>k%5==4;
        private static Vector3 RootPosAt(int f,int k)=>new Vector3(f*2+k*.005f,.9f,2+k*.01f+f);
        private static Quaternion RootRotAt(int f,int k)=>Quaternion.Euler(0,(k*3+f*90)%360,0);
        private static Vector3 PartPosAt(int f,int p,int k)=>new Vector3(p*.1f+k*.001f,p*.05f,f*.2f);
        private static Quaternion PartRotAt(int f,int p,int k)=>Quaternion.Euler(p*2+k%30,k%45,f*5);
        private static Vector3 PartScaleAt(int f,int p,int k)=>new Vector3(1+p*.01f,1+k*.001f,1+f*.1f);
        private static bool TrailOnAt(int f,int k)=>(k+f)%2==0;
        // A multiple of 1/255: the LineRenderer gradient keeps its alpha in 8 bits, so any other value would come back rounded (the first GREEN run showed 0.1 as 26/255).
        private static float TrailAlphaAt(int f,int k)=>k%10*25/255f;
        private static Vector3 TrailPointAt(int f,int t,int k)=>new Vector3(t*.1f+k*.01f,t*.05f+f,k*.02f);
        private static ReplayBuffer MakeBuffer(int frames,bool withContacts=false)
        {
            var b=new ReplayBuffer(frames+8,40f,64);
            for(int k=0;k<frames;k++)
            {
                b.Append(Frame,BallAt(k),BallHiddenAt(k));
                for(int f=0;f<ReplayBuffer.Figures;f++)
                {
                    b.SetRoot(f,RootPosAt(f,k),RootRotAt(f,k));
                    for(int p=0;p<ReplayBuffer.Parts;p++)b.SetPart(f,p,PartPosAt(f,p,k),PartRotAt(f,p,k),PartScaleAt(f,p,k));
                    b.SetTrail(f,TrailOnAt(f,k),TrailAlphaAt(f,k));
                    for(int t=0;t<ReplayBuffer.TrailPoints;t++)b.SetTrailPoint(f,t,TrailPointAt(f,t,k));
                }
                if(withContacts&&(k==10||k==30||k==50))b.AddContact((int)SurfaceId.Floor,6f);
            }
            return b;
        }
        private static void AssertStageShowsFrame(ReplayStage stage,int k,string why)
        {
            Assert.That(stage,Is.Not.Null,why+": there is a stage");Assert.That(stage.Root,Is.Not.Null,why+": the stage has a root");
            Assert.That(stage.Ball,Is.Not.Null,why+": the stage has a ball");
            Assert.That(stage.BallShown,Is.EqualTo(!BallHiddenAt(k)),why+": the copy of the ball follows the recorded hidden flag");
            Assert.That(stage.Ball.gameObject.activeSelf,Is.EqualTo(!BallHiddenAt(k)),why+": the copy of the ball is drawn only when it was");
            Assert.That(Vector3.Distance(stage.BallPosition,BallAt(k)),Is.LessThan(1e-3f),why+": ball position");
            for(int f=0;f<ReplayBuffer.Figures;f++)
            {
                var fig=stage.Figure(f);Assert.That(fig,Is.Not.Null,why+": figure "+f);
                Assert.That(fig.childCount,Is.EqualTo(ReplayBuffer.Parts),why+": the figure is made of "+ReplayBuffer.Parts+" pieces");
                Assert.That(Vector3.Distance(fig.position,RootPosAt(f,k)),Is.LessThan(1e-3f),why+": root position "+f);
                Assert.That(Quaternion.Angle(fig.rotation,RootRotAt(f,k)),Is.LessThan(.05f),why+": root rotation "+f);
                for(int p=0;p<ReplayBuffer.Parts;p++)
                {
                    var c=fig.GetChild(p);
                    Assert.That(Vector3.Distance(c.localPosition,PartPosAt(f,p,k)),Is.LessThan(1e-3f),why+": "+c.name+" position, figure "+f);
                    Assert.That(Quaternion.Angle(c.localRotation,PartRotAt(f,p,k)),Is.LessThan(.05f),why+": "+c.name+" rotation, figure "+f);
                    Assert.That(Vector3.Distance(c.localScale,PartScaleAt(f,p,k)),Is.LessThan(1e-3f),why+": "+c.name+" scale, figure "+f);
                }
                var trail=fig.Find("Racket trail").GetComponent<LineRenderer>();var pts=new Vector3[ReplayBuffer.TrailPoints];trail.GetPositions(pts);
                Assert.That(trail.enabled,Is.EqualTo(TrailOnAt(f,k)),why+": trail on, figure "+f);
                Assert.That(trail.endColor.a,Is.EqualTo(TrailAlphaAt(f,k)).Within(1e-3f),why+": trail alpha, figure "+f);
                for(int t=0;t<ReplayBuffer.TrailPoints;t++)Assert.That(Vector3.Distance(pts[t],TrailPointAt(f,t,k)),Is.LessThan(1e-3f),why+": trail point "+t+", figure "+f);
            }
        }

        // ---- the live views, read the way the player must leave them ----
        private IEnumerable<Renderer> LiveFigureRenderers()
        {
            foreach(var root in new[]{app.Players.Human,app.Players.Rival})
            {
                var capsule=root.GetComponent<MeshRenderer>();
                foreach(var r in root.GetComponentsInChildren<Renderer>(true))if(r!=capsule)yield return r;
            }
        }
        private IEnumerable<Renderer> LiveBallRenderers(){yield return ball.GetComponent<MeshRenderer>();var halo=ball.transform.Find("Halo");if(halo!=null)yield return halo.GetComponent<MeshRenderer>();}
        private void AssertLiveViews(bool hidden,string why)
        {
            var figs=LiveFigureRenderers().ToList();Assert.That(figs.Count,Is.GreaterThan(20),why+": the live figures have their pieces");
            foreach(var r in figs)Assert.That(r.forceRenderingOff,Is.EqualTo(hidden),why+": live figure piece "+r.name);
            foreach(var r in LiveBallRenderers())Assert.That(r.forceRenderingOff,Is.EqualTo(hidden),why+": live ball renderer "+r.name);
            Assert.That(ball.Hidden,Is.EqualTo(hidden),why+": BallView.Hidden");
        }
        private void TickSeconds(float seconds,float dt=Frame){int n=Mathf.CeilToInt(seconds/dt);for(int i=0;i<n&&player.Playing;i++)player.Tick(dt);}

        // ---- criterion 1: frame k of the dummy is frame k of the recording ----
        [UnityTest] public IEnumerator Stage_Frame_K_IsTheRecorded_Frame_K()
        {
            yield return Boot();
            var buffer=MakeBuffer(120);
            Assert.That(player.Play(buffer),Is.True,"a recorded point plays");Assert.That(player.Playing,Is.True);
            AssertStageShowsFrame(player.Stage,0,"frame 0, shown as soon as it starts");
            int k=0;
            foreach(int target in new[]{1,2,3,4,5,17,40,63,64,99,119})
            {
                while(k<target){player.Tick(Frame);k++;if(!player.Playing)break;}
                if(!player.Playing)break;
                AssertStageShowsFrame(player.Stage,k,"frame "+k);
            }
            Assert.That(k,Is.EqualTo(119),"it reached the last frame while still playing");
        }
        // The real thing: the best point of a match the recorder took, replayed frame by frame.
        [UnityTest] public IEnumerator PlayBest_ShowsTheFramesTheRecorderKept()
        {
            yield return Boot();
            RecordABestPoint();
            var best=rec.Best;var expected=new ReplayPose();
            Assert.That(player.PlayBest(),Is.True,"the best point plays");
            int guard=0;float head=0;
            while(player.Playing&&guard++<5000)
            {
                best.Sample(player.Head,expected);var stage=player.Stage;
                Assert.That(Vector3.Distance(stage.BallPosition,expected.Ball),Is.LessThan(1e-3f),"ball at "+player.Head);
                Assert.That(stage.BallShown,Is.EqualTo(!expected.BallHidden),"ball shown at "+player.Head);
                for(int f=0;f<ReplayBuffer.Figures;f++)
                {
                    var fig=stage.Figure(f);
                    Assert.That(Vector3.Distance(fig.position,expected.RootPos[f]),Is.LessThan(1e-3f),"root "+f+" at "+player.Head);
                    for(int p=0;p<ReplayBuffer.Parts;p++)
                    {
                        var c=fig.GetChild(p);int i=f*ReplayBuffer.Parts+p;
                        Assert.That(Vector3.Distance(c.localPosition,expected.PartPos[i]),Is.LessThan(1e-3f),c.name+" "+f+" at "+player.Head);
                        Assert.That(Quaternion.Angle(c.localRotation,expected.PartRot[i]),Is.LessThan(.05f),c.name+" rotation "+f+" at "+player.Head);
                    }
                }
                head=player.Head;player.Tick(Frame);
            }
            Assert.That(guard,Is.GreaterThan(30),"it played several frames");Assert.That(head,Is.GreaterThan(best.Duration-.1f),"it went through the whole point");
            Assert.That(player.Playing,Is.False,"and ended");
        }

        // ---- criterion 2: the live views hide while it plays and come back when it ends or is cut, ritual included ----
        [UnityTest] public IEnumerator LiveViews_AreHiddenWhilePlaying_AndRestoredWhenItEnds()
        {
            yield return Boot();
            AssertLiveViews(false,"before");
            Assert.That(player.Play(MakeBuffer(60)),Is.True);
            player.Tick(Frame);AssertLiveViews(true,"while playing");
            TickSeconds(.5f);AssertLiveViews(true,"in the middle");
            TickSeconds(5f);Assert.That(player.Playing,Is.False,"it ended by itself");
            AssertLiveViews(false,"after it ended");
        }
        [UnityTest] public IEnumerator LiveViews_AreRestoredWhenCut()
        {
            yield return Boot();
            Assert.That(player.Play(MakeBuffer(60)),Is.True);player.Tick(Frame);AssertLiveViews(true,"while playing");
            bool ended=false,completed=true;player.Ended+=c=>{ended=true;completed=c;};
            player.Cut();
            Assert.That(player.Playing,Is.False);AssertLiveViews(false,"after the cut");
            Assert.That(ended,Is.True,"the end is announced");Assert.That(completed,Is.False,"and says it was cut, not seen to the end");
            player.Cut(); // cutting twice is harmless
            AssertLiveViews(false,"after cutting twice");
        }
        [UnityTest] public IEnumerator TheServeRitual_AndTheReplay_DoNotUndoEachOther()
        {
            yield return Boot();
            var ritual=UnityEngine.Object.FindFirstObjectByType<RivalServeRitualView>();Assert.That(ritual,Is.Not.Null);
            // The ritual's own call, every frame (RivalServeRitualView.cs:37), with no ritual showing: it must not bring the ball back during the replay.
            Assert.That(player.Play(MakeBuffer(60)),Is.True);
            for(int i=0;i<5;i++){player.Tick(Frame);ritual.Refresh();AssertLiveViews(true,"the ritual refreshes with the replay on, frame "+i);}
            player.Cut();AssertLiveViews(false,"the replay is cut, no ritual: everything is back");
            // A ritual that is showing when the replay starts and ends: the replay hides it, the end of the replay leaves it as the ritual had it.
            ball.SetHidden(BallHideReason.ServeRitual,true);Assert.That(ball.Hidden,Is.True);
            Assert.That(player.Play(MakeBuffer(60)),Is.True);player.Tick(Frame);
            ball.SetHidden(BallHideReason.ServeRitual,false);Assert.That(ball.Hidden,Is.True,"the ritual stopped but the replay is still on");
            ball.SetHidden(BallHideReason.ServeRitual,true);
            player.Cut();Assert.That(ball.Hidden,Is.True,"the replay is over and the ritual is showing: the live ball stays hidden by the ritual");
            foreach(var r in LiveBallRenderers())Assert.That(r.forceRenderingOff,Is.True,"ritual hides the live ball renderer "+r.name);
            foreach(var r in LiveFigureRenderers())Assert.That(r.forceRenderingOff,Is.False,"the figures are back");
            ball.SetHidden(BallHideReason.ServeRitual,false);AssertLiveViews(false,"the ritual is over too");
        }
        // ---- review of #159, round 1 ----
        // Finding 1: the component goes (the scene does not) while it plays: the live views and the shadow come back.
        [UnityTest] public IEnumerator DestroyingThePlayer_WhileItPlays_GivesTheLiveViewsBack()
        {
            yield return Boot();
            var aids=app.GetComponent<LegibilityAids>();Assert.That(aids,Is.Not.Null);
            // The stand-in the ritual installed, which the player chained to and must give back (read from the player: it is private state, and the test is about it).
            var previous=(Func<Vector3?>)typeof(ReplayPlayer).GetField("previousStandIn",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(player);
            Assert.That(previous,Is.Not.Null,"control: the ritual installed a stand-in before the player chained to it");
            Assert.That(aids.StandIn,Is.Not.SameAs(previous),"control: the player's own stand-in is installed");
            Assert.That(aids.StandIn?.Invoke().HasValue??false,Is.False,"control: no stand-in for the shadow before");
            Assert.That(player.Play(MakeBuffer(60)),Is.True);player.Tick(Frame);
            AssertLiveViews(true,"control: hidden while it plays");Assert.That(aids.StandIn().HasValue,Is.True,"control: the shadow follows the copy while it plays");
            var stageRoot=player.Stage.Root.gameObject;Assert.That(stageRoot==null,Is.False,"control: the stage exists");
            UnityEngine.Object.Destroy(player);yield return null;
            Assert.That(app,Is.Not.Null,"the scene is alive");
            AssertLiveViews(false,"the component is gone, the live views are back");
            Assert.That(aids.StandIn,Is.SameAs(previous),"the shadow's stand-in is the very delegate the ritual installed");
            Assert.That(stageRoot==null,Is.True,"and the stage root was destroyed, not just deactivated");
            Assert.That(GameObject.Find("Replay stage"),Is.Null);
        }
        // Finding 2: with the rival's serve ritual on, the replay shows one ball, its own; the ritual comes back as it was when the replay ends or is cut.
        private IEnumerable<string> BallsDrawn(RivalServeRitualView ritual)
        {
            var live=ball.GetComponent<MeshRenderer>();if(live.gameObject.activeInHierarchy&&live.enabled&&!live.forceRenderingOff)yield return "live ball";
            var liveHalo=ball.transform.Find("Halo")?.GetComponent<MeshRenderer>();if(liveHalo!=null&&liveHalo.gameObject.activeInHierarchy&&!liveHalo.forceRenderingOff)yield return "live halo";
            if(ritual.Ball.gameObject.activeInHierarchy)yield return "ritual ball";
            var ritualHalo=ritual.Ball.Find("Halo");if(ritualHalo!=null&&ritualHalo.gameObject.activeInHierarchy)yield return "ritual halo";
        }
        [UnityTest] public IEnumerator WithTheServeRitualOn_TheReplayShowsNoSecondBall_AndTheRitualComesBack()
        {
            yield return Boot();
            var ritual=UnityEngine.Object.FindFirstObjectByType<RivalServeRitualView>();Assert.That(ritual,Is.Not.Null);
            RecordABestPoint();
            Assert.That(Until(()=>{ritual.Refresh();return ritual.Showing&&!rec.Recording&&rec.Best!=null&&rec.Best.Count>30;}),Is.True,"the rival's ritual is on in the pause, and the recorder is idle");
            void AssertRitualAsItWas(string why)
            {
                Assert.That(ritual.Showing,Is.True,why+": the ritual itself goes on");
                Assert.That(BallsDrawn(ritual).ToArray(),Is.EqualTo(new[]{"ritual ball","ritual halo"}),why+": only the ritual's ball and halo are drawn");
                Assert.That(ball.Hidden,Is.True,why+": the live ball hides behind the ritual's");
            }
            AssertRitualAsItWas("control, before the replay");
            for(int round=0;round<2;round++)
            {
                Assert.That(player.PlayBest(),Is.True,"round "+round);
                for(int i=0;i<5;i++)
                {
                    player.Tick(Frame);ritual.Refresh();
                    Assert.That(ritual.Showing,Is.True,"round "+round+": control, the ritual is still showing");
                    Assert.That(BallsDrawn(ritual).ToArray(),Is.Empty,"round "+round+", frame "+i+": the live ball and the ritual's ball and halo are not drawn during the replay");
                    Assert.That(player.Stage.BallShown,Is.True,"round "+round+": the replay's own ball is the one drawn");
                }
                if(round==0)player.Cut();else TickSeconds(60f);
                Assert.That(player.Playing,Is.False,"round "+round);
                AssertRitualAsItWas("round "+round+", after the replay "+(round==0?"was cut":"ended"));
            }
        }
        // Finding 3: the last frame is drawn before the stage goes.
        [UnityTest] public IEnumerator TheLastFrame_IsDrawn_BeforeTheStageGoes()
        {
            yield return Boot();
            var buffer=MakeBuffer(60);bool ended=false,completed=false;player.Ended+=c=>{ended=true;completed=c;};
            Assert.That(player.Play(buffer),Is.True);
            int g=0;while(player.Head<player.Duration&&g++<1000){Assert.That(player.Playing,Is.True);player.Tick(Frame);}
            Assert.That(player.Head,Is.EqualTo(player.Duration),"the head reached the end");
            Assert.That(player.Playing,Is.True,"it has not ended in the same frame that drew the last frame");
            Assert.That(player.Stage,Is.Not.Null);Assert.That(player.Stage.Root.gameObject.activeInHierarchy,Is.True,"the stage is still there to be rendered");
            AssertStageShowsFrame(player.Stage,59,"the last frame, on a visible stage");AssertLiveViews(true,"the live views are still hidden meanwhile");Assert.That(ended,Is.False);
            player.Tick(Frame);
            Assert.That(player.Playing,Is.False,"and the next frame ends it");Assert.That(ended,Is.True);Assert.That(completed,Is.True,"seen to the end");AssertLiveViews(false,"views back");
            Assert.That(player.Stage,Is.Null);
        }
        // Finding 5: Demo switched on under an open replay makes the recorder forget the point: the replay is cut, it does not freeze on a stale pose.
        [UnityTest] public IEnumerator DemoSwitchedOnUnderAnOpenReplay_CutsIt()
        {
            yield return Boot();
            RecordABestPoint();
            bool ended=false,completed=true;player.Ended+=c=>{ended=true;completed=c;};
            Assert.That(player.PlayBest(),Is.True);player.Tick(Frame);player.Tick(Frame);AssertLiveViews(true,"control: playing");
            rally.Autopilot=true;rec.Capture(Frame); // the recorder watches the pilot at every frame
            Assert.That(rec.Best.Count,Is.EqualTo(0),"control: the recorder forgot the point, as AGENTS and spec 8.6 want");
            player.Tick(Frame);
            Assert.That(player.Playing,Is.False,"the replay of a point that no longer exists is cut");Assert.That(ended,Is.True);Assert.That(completed,Is.False);
            Assert.That(player.Stage,Is.Null);AssertLiveViews(false,"and the live views are back");
        }
        // Round 2, finding 1: the same, with the replay PAUSED (the DEV bar writes the clock directly) and with it showing its last frame.
        [UnityTest] public IEnumerator DemoSwitchedOn_UnderAPausedReplay_CutsIt()
        {
            yield return Boot();
            RecordABestPoint();
            bool ended=false,completed=true;player.Ended+=c=>{ended=true;completed=c;};
            Assert.That(player.PlayBest(),Is.True);player.Tick(Frame);player.Tick(Frame);AssertLiveViews(true,"control: playing");
            app.Clock.Paused=true;float head=player.Head;player.Tick(Frame);Assert.That(player.Head,Is.EqualTo(head),"control: paused, the head holds");Assert.That(player.Playing,Is.True);
            rally.Autopilot=true;rec.Capture(Frame);
            Assert.That(rec.Best.Count,Is.EqualTo(0),"control: the recorder forgot the point");
            player.Tick(Frame);
            Assert.That(player.Playing,Is.False,"the replay of a point that no longer exists is cut even while paused");Assert.That(ended,Is.True);Assert.That(completed,Is.False);
            Assert.That(player.Stage,Is.Null);AssertLiveViews(false,"views back");
        }
        [UnityTest] public IEnumerator DemoSwitchedOn_OnTheLastFrame_CutsIt_NotAFinishedReplay()
        {
            yield return Boot();
            RecordABestPoint();
            bool ended=false,completed=true;player.Ended+=c=>{ended=true;completed=c;};
            Assert.That(player.PlayBest(),Is.True);
            int g=0;while(player.Head<player.Duration&&g++<5000)player.Tick(Frame);
            Assert.That(player.Playing,Is.True,"control: showing the last frame");Assert.That(player.Head,Is.EqualTo(player.Duration));Assert.That(ended,Is.False);
            rally.Autopilot=true;rec.Capture(Frame);
            Assert.That(rec.Best.Count,Is.EqualTo(0),"control: the recorder forgot the point");
            player.Tick(Frame);
            Assert.That(ended,Is.True);Assert.That(completed,Is.False,"it was cut, not seen to the end: the point it showed no longer exists");
            Assert.That(player.Playing,Is.False);Assert.That(player.Stage,Is.Null);AssertLiveViews(false,"views back");
        }
        // The checklist of the review: a mode that changes, and a rematch, under an open replay.
        [UnityTest] public IEnumerator AModeChange_AndARematch_CutAnOpenReplay()
        {
            yield return Boot();
            RecordABestPoint();
            Assert.That(player.PlayBest(),Is.True);player.Tick(Frame);AssertLiveViews(true,"control: playing");
            rally.StopMode();Assert.That(player.Playing,Is.False,"StopMode cuts it");AssertLiveViews(false,"StopMode: views back");
            RecordABestPoint();
            Assert.That(player.PlayBest(),Is.True);player.Tick(Frame);AssertLiveViews(true,"control: playing again");
            rally.Rematch();Assert.That(player.Playing,Is.False,"a rematch cuts it");AssertLiveViews(false,"rematch: views back");
        }

        [UnityTest] public IEnumerator BallView_HidingReasons_AreIndependent()
        {
            yield return Boot();
            ball.SetHidden(BallHideReason.Replay,true);Assert.That(ball.Hidden,Is.True);
            ball.SetHidden(BallHideReason.ServeRitual,false);Assert.That(ball.Hidden,Is.True,"the ritual lifting its hiding does not lift the replay's");
            ball.SetHidden(BallHideReason.ServeRitual,true);ball.SetHidden(BallHideReason.Replay,false);Assert.That(ball.Hidden,Is.True,"the replay lifting its hiding does not lift the ritual's");
            ball.SetHidden(BallHideReason.ServeRitual,false);Assert.That(ball.Hidden,Is.False);AssertLiveViews(false,"no reason left");
            ball.SetHidden(true);Assert.That(ball.Hidden,Is.True,"the plain call is still the ritual's, as before");ball.SetHidden(false);Assert.That(ball.Hidden,Is.False);
        }
        [UnityTest] public IEnumerator Players_SetHidden_HidesTheFigures_AndKeepsTheCapsuleOff()
        {
            yield return Boot();
            var capsules=new[]{app.Players.Human.GetComponent<MeshRenderer>(),app.Players.Rival.GetComponent<MeshRenderer>()};
            foreach(var c in capsules)Assert.That(c.forceRenderingOff,Is.True,"the reference capsule is never drawn");
            app.Players.SetHidden(true);
            foreach(var r in LiveFigureRenderers())Assert.That(r.forceRenderingOff,Is.True,r.name);
            app.Players.SetHidden(false);
            foreach(var r in LiveFigureRenderers())Assert.That(r.forceRenderingOff,Is.False,r.name);
            foreach(var c in capsules)Assert.That(c.forceRenderingOff,Is.True,"and the capsule is still off");
        }

        // ---- criterion 3: playing changes nothing in the game ----
        [UnityTest] public IEnumerator Playing_ChangesNeitherThePhase_NorTheMatch_NorTheLaunch_NorTheBall_NorTheMetrics()
        {
            yield return Boot();
            RecordABestPoint();
            var cam=UnityEngine.Camera.main;Assert.That(cam,Is.Not.Null);
            var phase=rally.Phase;var match=rally.Match;long launch=app.Host.LaunchId;var current=app.Host.Current;var render=app.Host.RenderPosition;
            int humanPts=rally.HumanPoints,rivalPts=rally.RivalPoints;var best=rec.Best;int bestFrames=best.Count;int point=rec.Tally.PointNumber;
            var camPos=cam.transform.position;var camRot=cam.transform.rotation;var metrics=File.ReadAllLines(app.Metrics.CurrentFilePath);
            Assert.That(match,Is.Not.Null,"a match is on");
            Assert.That(player.PlayBest(),Is.True);
            int n=0;while(player.Playing&&n++<5000){player.Tick(Frame);AssertSame();}
            Assert.That(n,Is.GreaterThan(30),"it played");Assert.That(player.Playing,Is.False);AssertSame();
            Assert.That(player.PlayBest(ReplayPlayer.SlowSpeed),Is.True);player.Tick(Frame);player.Tick(Frame);player.Cut();AssertSame();
            void AssertSame()
            {
                Assert.That(rally.Phase,Is.EqualTo(phase),"Phase");Assert.That(rally.Match,Is.SameAs(match),"Match");Assert.That(app.Host.LaunchId,Is.EqualTo(launch),"LaunchId");
                Assert.That(app.Host.Current.Step,Is.EqualTo(current.Step),"host.Current.Step");Assert.That(app.Host.Current.Position,Is.EqualTo(current.Position),"host.Current.Position");Assert.That(app.Host.Current.Velocity,Is.EqualTo(current.Velocity),"host.Current.Velocity");
                Assert.That(app.Host.RenderPosition,Is.EqualTo(render),"host.RenderPosition");
                Assert.That(rally.HumanPoints,Is.EqualTo(humanPts));Assert.That(rally.RivalPoints,Is.EqualTo(rivalPts));
                Assert.That(rec.Best,Is.SameAs(best),"the recorder keeps its best point");Assert.That(best.Count,Is.EqualTo(bestFrames),"and does not touch it");Assert.That(rec.Tally.PointNumber,Is.EqualTo(point));
                Assert.That(cam.transform.position,Is.EqualTo(camPos),"the main camera does not move");Assert.That(cam.transform.rotation,Is.EqualTo(camRot));
                Assert.That(File.ReadAllLines(app.Metrics.CurrentFilePath),Is.EqualTo(metrics),"no metrics line is written");
            }
        }

        // ---- criterion 4: half speed lasts twice as long ----
        [UnityTest] public IEnumerator HalfSpeed_LastsTwiceAsLong()
        {
            yield return Boot();
            var buffer=MakeBuffer(181);
            float Run(float speed){Assert.That(player.Play(buffer,speed),Is.True);Assert.That(player.Speed,Is.EqualTo(speed));float t=0;int g=0;while(player.Playing&&g++<5000){player.Tick(Frame);t+=Frame;}Assert.That(player.Playing,Is.False,"it ended");return t;}
            float normal=Run(ReplayPlayer.NormalSpeed),slow=Run(ReplayPlayer.SlowSpeed);
            Assert.That(buffer.Duration,Is.EqualTo(3f).Within(1e-3f));
            Assert.That(normal,Is.EqualTo(buffer.Duration).Within(Frame*1.5f),"1x lasts what was recorded");
            Assert.That(slow,Is.EqualTo(2*normal).Within(Frame*2.5f),"0.5x lasts twice as long");
            // Only 1x and 0.5x are offered (spec 4): anything else is not a speed.
            Assert.That(player.Play(buffer,3f),Is.False,"3x is refused");Assert.That(player.Play(buffer,0f),Is.False,"a speed of zero is refused");Assert.That(player.Playing,Is.False);
        }

        // The API PR 5 will use for «Cámara lenta»: it turns on and off during the replay, and the head does not jump.
        [UnityTest] public IEnumerator SetSpeed_ChangesTheSpeedInTheMiddle_WithoutJumpingTheHead()
        {
            yield return Boot();
            Assert.That(player.SetSpeed(ReplayPlayer.SlowSpeed),Is.False,"nothing is playing: there is no speed to change");
            Assert.That(player.Play(MakeBuffer(120)),Is.True);for(int i=0;i<30;i++)player.Tick(Frame);float head=player.Head;
            Assert.That(head,Is.EqualTo(.5f).Within(Frame),"half a second in");
            Assert.That(player.SetSpeed(ReplayPlayer.SlowSpeed),Is.True);Assert.That(player.Speed,Is.EqualTo(ReplayPlayer.SlowSpeed));Assert.That(player.Head,Is.EqualTo(head),"the head stays where it was");
            player.Tick(Frame);Assert.That(player.Head-head,Is.EqualTo(Frame*.5f).Within(1e-4f),"and now advances at half speed");
            head=player.Head;Assert.That(player.SetSpeed(ReplayPlayer.NormalSpeed),Is.True);player.Tick(Frame);Assert.That(player.Head-head,Is.EqualTo(Frame).Within(1e-4f),"back to normal speed");
            Assert.That(player.SetSpeed(3f),Is.False,"only 1x and 0.5x");Assert.That(player.SetSpeed(0f),Is.False);Assert.That(player.Speed,Is.EqualTo(ReplayPlayer.NormalSpeed),"a refused speed changes nothing");
        }

        // ---- criterion 5: no colliders and no game components on the stage ----
        [UnityTest] public IEnumerator Stage_HasNoColliders_NorGameComponents()
        {
            yield return Boot();
            Assert.That(player.Play(MakeBuffer(30)),Is.True);player.Tick(Frame);
            var root=player.Stage.Root;Assert.That(root,Is.Not.Null);
            var all=root.GetComponentsInChildren<Component>(true);Assert.That(all.Length,Is.GreaterThan(20),"the stage has what it needs to be drawn");
            Assert.That(root.GetComponentsInChildren<Collider>(true),Is.Empty,"no colliders");Assert.That(root.GetComponentsInChildren<Rigidbody>(true),Is.Empty,"no rigid bodies");
            Assert.That(root.GetComponentsInChildren<MonoBehaviour>(true),Is.Empty,"no scripts: no CharacterView, no PointReactionPose, no RacketGreetingPose");
            Assert.That(root.GetComponentsInChildren<Animator>(true),Is.Empty);
            foreach(var c in all)Assert.That(c is Transform||c is MeshFilter||c is MeshRenderer||c is LineRenderer,Is.True,"only what draws: "+c.GetType().Name+" on "+c.name);
            Assert.That(root.gameObject.activeInHierarchy,Is.True,"and the stage is live while it plays");
        }

        // ---- criterion 6: no loose meshes or materials, before and after playing and destroying ----
        private static (int meshes,int materials,int objects) Census()=>(Resources.FindObjectsOfTypeAll<Mesh>().Length,Resources.FindObjectsOfTypeAll<Material>().Length,UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length);
        [UnityTest] public IEnumerator Stage_LeavesNoLooseMeshesNorMaterials()
        {
            yield return Boot();
            yield return null;var before=Census();
            for(int round=0;round<3;round++)
            {
                Assert.That(player.Play(MakeBuffer(40)),Is.True);player.Tick(Frame);player.Tick(Frame);yield return null;
                var during=Census();
                Assert.That(during.meshes,Is.EqualTo(before.meshes),"round "+round+": the stage shares the meshes of the live figures and ball");
                Assert.That(during.materials,Is.EqualTo(before.materials),"round "+round+": and their materials");
                Assert.That(during.objects,Is.GreaterThan(before.objects+20),"round "+round+": not vacuous: the stage has objects while it plays");
                if(round%2==0)TickSeconds(5f);else player.Cut();
                Assert.That(player.Playing,Is.False);yield return null;yield return null;
                var after=Census();
                Assert.That(after,Is.EqualTo(before),"round "+round+": after playing and destroying the stage, nothing is left (meshes, materials, transforms)");
                Assert.That(player.Stage,Is.Null,"round "+round+": the stage is gone");
            }
        }

        // ---- contacts sound through AudioScape.BallContact, once each ----
        [UnityTest] public IEnumerator Contacts_Sound_ThroughTheScape_OnceEach_AtAnySpeed()
        {
            yield return Boot();
            var scape=app.Scape;Assert.That(scape,Is.Not.Null);
            foreach(float speed in new[]{ReplayPlayer.NormalSpeed,ReplayPlayer.SlowSpeed})
            {
                int before=scape.Requests(ScapeSound.BounceFloor);
                Assert.That(player.Play(MakeBuffer(70,true),speed),Is.True);
                TickSeconds(10f);Assert.That(player.Playing,Is.False);
                Assert.That(scape.Requests(ScapeSound.BounceFloor)-before,Is.EqualTo(3),"three floor contacts were recorded and each sounds once at "+speed+"x");
            }
        }

        // ---- my own guards, from spec section 6: the live game under the replay ----
        [UnityTest] public IEnumerator APausedClock_HoldsTheHead()
        {
            yield return Boot();
            Assert.That(player.Play(MakeBuffer(120)),Is.True);player.Tick(Frame);float head=player.Head;
            app.Clock.Paused=true;for(int i=0;i<30;i++)player.Tick(Frame);Assert.That(player.Head,Is.EqualTo(head),"the app went to the background or the clock is paused: the replay waits");
            app.Clock.Paused=false;player.Tick(Frame);Assert.That(player.Head,Is.GreaterThan(head));
        }
        [UnityTest] public IEnumerator AHitch_DoesNotSkipTheReplay()
        {
            yield return Boot();
            Assert.That(player.Play(MakeBuffer(120)),Is.True);player.Tick(Frame);float head=player.Head;
            player.Tick(30f);Assert.That(player.Head-head,Is.LessThanOrEqualTo(ReplayRecorder.MaxFrameSeconds+1e-4f),"a long frame advances the head by at most what the recorder keeps of a frame");Assert.That(player.Playing,Is.True);
        }
        [UnityTest] public IEnumerator Play_IsRefused_WhileAPointIsBeingRecorded_AndANewPointCutsIt()
        {
            yield return Boot();
            Assert.That(player.Play(null),Is.False,"no buffer, nothing to play");Assert.That(player.Play(new ReplayBuffer(8,10f,4)),Is.False,"an empty buffer, nothing to play");Assert.That(player.PlayBest(),Is.False,"no best point yet");
            AssertLiveViews(false,"a refused play hides nothing");
            RecordABestPoint();
            // A long replay is on when the next point begins under it (DEV use mid-match): the replay is cut, so the recorder never records the replay's hiding.
            var buffer=MakeBuffer(60*30);bool ended=false,completed=true;player.Ended+=c=>{ended=true;completed=c;};
            Assert.That(player.Play(buffer),Is.True);
            Assert.That(Until(()=>rec.Recording,100000),Is.True,"the next point began");
            Assert.That(player.Playing,Is.False,"a point that begins cuts the replay");Assert.That(player.Head,Is.LessThan(buffer.Duration-1f),"it was cut, it did not finish");
            Assert.That(ended,Is.True);Assert.That(completed,Is.False);AssertLiveViews(false,"and the live views are back");
            Assert.That(player.PlayBest(),Is.False,"and while a point is being recorded, no replay");
        }

        // ---- the harness of the recorder tests: a match played with no touch, driven by hand ----
        private void SimStep()
        {
            app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();if(app.Scape!=null)app.Scape.Tick((float)StepReal);swingView.Tick(StepReal);now+=StepReal;
            if(!PointEndFreeze.Active)ball.transform.position=app.Host.RenderPosition;
            for(int k=0;k<2;k++){if(!PointEndFreeze.Active)views[k].Animate(app.Clock.Paused?0:(float)StepReal);poses[k].Apply();}
            if(player.Playing)player.Tick((float)StepReal);
        }
        private bool Step()
        {
            SimStep();acc+=(float)StepReal;if(acc<Frame)return false;rec.Capture(acc);acc=0;return true;
        }
        private bool Until(Func<bool> done,int guard=2000000){for(int i=0;i<guard;i++){if(done())return true;Step();}return done();}
        // Plays a human match until a point is chosen and closed; stops in the pause that follows, with the recorder idle and the point kept in Best.
        private void RecordABestPoint()
        {
            rally.Autopilot=false;rally.Level=AiLevel.Easy;rally.Seed=3;rally.AutoRestart=true;rally.RandomStyles=false;rally.StyleOverride=RivalStyleId.Fondista;
            Assert.That(rally.StartMatch(),Is.True);
            Assert.That(Until(()=>rec.Tally.HasSelection&&!rec.Recording&&rec.Best!=null&&rec.Best.Count>30),Is.True,"a best point was recorded and closed");
            Assert.That(rec.Best.Count,Is.GreaterThan(30));
        }
    }
}
