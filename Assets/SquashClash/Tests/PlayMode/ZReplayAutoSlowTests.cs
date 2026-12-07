using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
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
    // Replay PR 6 (spec 2026-12-07-repeticion-pr6-camara-lenta-automatica, section 6, "PlayMode, solo el reproductor"): the automatic slow motion on the final stroke.
    // The loop is driven by hand, as ZReplayPlayerTests does. New behavior (N) is marked in each test: RED by assertion with the neutral members; guards (G) may pass in the RED.
    // Tolerances are the ones ZReplayPlayerTests already uses: 1e-4 for the advance of one frame and Frame*1.5 for a duration at 1x (no new tolerance).
    public sealed class ZReplayAutoSlowTests
    {
        private const float Frame=1f/60f,Advance=1e-4f,Duration15=Frame*1.5f;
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
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults,"Replay auto slow fixture",app.Build.Label),new List<string>());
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

        // ---- synthetic point: frame k is the k-th 1/60 s; events sit on frames, in the order given ----
        private enum K {Stroke,End,Contact,SoftContact}
        private static ReplayBuffer Make(int frames,params (int frame,K kind)[] events)
        {
            var b=new ReplayBuffer(frames+8,40f,64);int e=0;
            for(int k=0;k<frames;k++)
            {
                b.Append(Frame,new Vector3(1+k*.01f,.5f,3+k*.02f),false);
                for(int f=0;f<ReplayBuffer.Figures;f++)
                {
                    b.SetRoot(f,new Vector3(f*2+k*.005f,.9f,2+f),Quaternion.identity);
                    for(int p=0;p<ReplayBuffer.Parts;p++)b.SetPart(f,p,new Vector3(p*.1f,p*.05f,f*.2f),Quaternion.identity,Vector3.one);
                    b.SetTrail(f,false,0f);for(int t=0;t<ReplayBuffer.TrailPoints;t++)b.SetTrailPoint(f,t,new Vector3(t*.1f,f,k*.02f));
                }
                while(e<events.Length&&events[e].frame==k)
                {
                    switch(events[e].kind)
                    {
                        case K.Stroke:b.AddHumanStroke(true,false,false);break;
                        case K.End:b.AddPointEnd();break;
                        case K.Contact:b.AddContact((int)SurfaceId.Floor,6f);break;
                        default:b.AddContact((int)SurfaceId.Floor,.5f);break;
                    }
                    e++;
                }
            }
            Assert.That(e,Is.EqualTo(events.Length),"fixture: every event sits on a frame that exists");
            return b;
        }
        // 300 frames (about 4.98 s); the human's last stroke at frame 120 (2.0 s) and the point end at frame 150 (2.5 s): the window is about [1.5 s, 2.5 s).
        private static ReplayBuffer Standard()=>Make(300,(120,K.Stroke),(150,K.End));
        // The expected window, read from the buffer's events by index and NOT through ReplaySlowWindow: anchor = last stroke before the first end.
        private static void Expected(ReplayBuffer b,out float from,out float to)
        {
            int iEnd=-1;for(int i=0;i<b.EventCount&&iEnd<0;i++)if(b.EventKind(i)==ReplayEventKind.PointEnd)iEnd=i;
            int iAnchor=-1;for(int i=0;i<iEnd;i++)if(b.EventKind(i)==ReplayEventKind.HumanStroke)iAnchor=i;
            Assert.That(iAnchor,Is.GreaterThanOrEqualTo(0),"fixture: there is a stroke before the end");
            from=Mathf.Max(0f,b.EventTime(iAnchor)-ReplayPlayer.AutoSlowBefore);
            to=Mathf.Min(b.EventTime(iEnd),Mathf.Min(b.EventTime(iAnchor)+ReplayPlayer.AutoSlowMaxAfter,b.Duration));
        }
        private float Step1(){float h0=player.Head;player.Tick(Frame);return player.Head-h0;}
        private void TickUntilHead(float head){int g=0;while(player.Playing&&player.Head<head&&g++<20000)player.Tick(Frame);}
        // Ticks until the head is past target and asserts the advance of every whole frame is expected*Frame. Returns how many frames were checked.
        private int AssertAdvanceUntil(float target,float expectedFactor,string why)
        {
            int n=0,g=0;
            while(player.Playing&&player.Head<target&&g++<20000)
            {
                float h0=player.Head;player.Tick(Frame);float dh=player.Head-h0;
                if(player.Head>=player.Duration)break;
                Assert.That(dh,Is.EqualTo(Frame*expectedFactor).Within(Advance),why+" at head "+h0);n++;
            }
            return n;
        }

        // ---- b1 (N) ----
        [UnityTest] public IEnumerator Speed_IsHalf_InsideTheWindow_AndNormalOutside()
        {
            yield return Boot();
            var buffer=Standard();Expected(buffer,out float from,out float to);
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed,true),Is.True);
            Assert.That(player.AutoSlowActive,Is.True,"the automatic slow motion is active on a buffer with a final stroke");
            Assert.That(player.SlowFrom,Is.EqualTo(from).Within(Advance));Assert.That(player.SlowTo,Is.EqualTo(to).Within(Advance));
            int before=0,inside=0,after=0,g=0;
            while(player.Playing&&g++<20000)
            {
                float h0=player.Head;player.Tick(Frame);float h1=player.Head;if(h1>=player.Duration)break;float dh=h1-h0;
                if(h1<=from){before++;Assert.That(dh,Is.EqualTo(Frame).Within(Advance),"before the window, head "+h0);}
                else if(h0>=from&&h1<=to){inside++;Assert.That(dh,Is.EqualTo(Frame*.5f).Within(Advance),"inside the window, head "+h0);}
                else if(h0>=to){after++;Assert.That(dh,Is.EqualTo(Frame).Within(Advance),"after the window, head "+h0);}
            }
            Assert.That(before,Is.GreaterThan(30),"not vacuous: frames before");Assert.That(inside,Is.GreaterThan(60),"not vacuous: frames inside");Assert.That(after,Is.GreaterThan(30),"not vacuous: frames after");
            Assert.That(player.Speed,Is.EqualTo(ReplayPlayer.NormalSpeed),"Speed keeps meaning the chosen speed: still 1x");
        }
        [UnityTest] public IEnumerator EffectiveSpeed_FollowsTheHead()
        {
            yield return Boot();
            var buffer=Standard();Expected(buffer,out float from,out float to);
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed,true),Is.True);Assert.That(player.AutoSlowActive,Is.True);
            Assert.That(player.EffectiveSpeed,Is.EqualTo(ReplayPlayer.NormalSpeed),"head 0: before the window");
            TickUntilHead(from+.2f);Assert.That(player.EffectiveSpeed,Is.EqualTo(ReplayPlayer.SlowSpeed),"inside");
            TickUntilHead(to+.2f);Assert.That(player.EffectiveSpeed,Is.EqualTo(ReplayPlayer.NormalSpeed),"after");
        }

        // ---- b2 (N) ----
        [UnityTest] public IEnumerator RealDuration_IsDurationPlusTheWindow_AndTheLastFrameAndEndComeAfter()
        {
            yield return Boot();
            var buffer=Standard();Expected(buffer,out float from,out float to);float w=to-from;
            bool ended=false,completed=false;player.Ended+=c=>{ended=true;completed=c;};
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed,true),Is.True);
            int n=0;while(player.Head<player.Duration&&n++<20000){Assert.That(player.Playing,Is.True);player.Tick(Frame);}
            Assert.That(n*Frame,Is.EqualTo(buffer.Duration+w).Within(Duration15),"real time to reach the end is Duration + w ("+w+" s)");
            // Apart: in that frame it still plays and shows the last frame; the next Tick ends it (as ZReplayPlayerTests.TheLastFrame_IsDrawn_BeforeTheStageGoes).
            Assert.That(player.Playing,Is.True,"still playing in the frame that shows the last frame");Assert.That(ended,Is.False);
            var pose=new ReplayPose();buffer.Sample(buffer.Duration,pose);Assert.That(Vector3.Distance(player.Stage.BallPosition,pose.Ball),Is.LessThan(1e-3f),"the last frame is shown");
            player.Tick(Frame);Assert.That(ended,Is.True);Assert.That(completed,Is.True);Assert.That(player.Playing,Is.False);
            // Without a window: Duration.
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed),Is.True);
            n=0;while(player.Head<player.Duration&&n++<20000)player.Tick(Frame);
            Assert.That(n*Frame,Is.EqualTo(buffer.Duration).Within(Duration15),"no automatic slow motion: Duration");
        }

        // ---- b3 (N) ----
        [UnityTest] public IEnumerator AFrame_ThatCrossesTheEdgeOfTheWindow_IsSplit()
        {
            yield return Boot();
            var buffer=Standard();Expected(buffer,out float from,out float to);
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed,true),Is.True);Assert.That(player.AutoSlowActive,Is.True);
            // Up to .004 s before the window's start, then a whole frame across it.
            while(player.Head+Frame<from-.004f)player.Tick(Frame);
            player.Tick(from-.004f-player.Head);
            float h=player.Head,toEdge=from-h;Assert.That(toEdge,Is.InRange(.003f,.005f),"fixture: the frame starts just before the window");
            float h0=player.Head;player.Tick(Frame);
            Assert.That(player.Head-h0,Is.EqualTo(toEdge+.5f*(Frame-toEdge)).Within(Advance),"crossing from: (from - h) at 1x, the rest at half speed");
            // The same at the end of the window.
            while(to-player.Head>.05f)player.Tick(Frame);
            player.Tick(2f*(to-player.Head-.004f));
            h=player.Head;float inWindow=2f*(to-h);Assert.That(to-h,Is.InRange(.003f,.005f),"fixture: the frame starts just before the end of the window");
            h0=player.Head;player.Tick(Frame);
            Assert.That(player.Head-h0,Is.EqualTo((to-h)+(Frame-inWindow)).Within(Advance),"crossing to: 2*(to - h) real seconds in the window, the rest at 1x");
        }

        // ---- b4 (N), by the API, following spec 4.1 ----
        [UnityTest] public IEnumerator Button_BeforeTheWindow_KeepsHalfSpeedToTheEnd_AlsoAfterTo()
        {
            yield return Boot();
            var buffer=Standard();Expected(buffer,out float from,out float to);
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed,true),Is.True);Assert.That(player.AutoSlowActive,Is.True);
            for(int i=0;i<30;i++)player.Tick(Frame);Assert.That(player.Head,Is.LessThan(from-.1f),"fixture: still before the window");
            Assert.That(player.SetSpeed(ReplayPlayer.SlowSpeed),Is.True);Assert.That(player.AutoSlowActive,Is.False,"the first touch turns the automatic one off");
            int n=AssertAdvanceUntil(to+.3f,.5f,"half speed from the touch to past the window");
            Assert.That(n,Is.GreaterThan(100),"not vacuous: frames after the touch");Assert.That(player.Head,Is.GreaterThan(to),"it went past the window's end");
        }
        [UnityTest] public IEnumerator Button_InsideTheWindow_ChangesNothingNow_AndKeepsHalfSpeedAfterTo()
        {
            yield return Boot();
            var buffer=Standard();Expected(buffer,out float from,out float to);
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed,true),Is.True);Assert.That(player.AutoSlowActive,Is.True);
            TickUntilHead(from+.2f);Assert.That(player.Head,Is.InRange(from,to-.3f),"fixture: inside the window");
            Assert.That(Step1(),Is.EqualTo(Frame*.5f).Within(Advance),"before the touch: half speed (automatic)");
            Assert.That(player.SetSpeed(ReplayPlayer.SlowSpeed),Is.True);Assert.That(player.AutoSlowActive,Is.False);
            Assert.That(Step1(),Is.EqualTo(Frame*.5f).Within(Advance),"the touch inside the window changes nothing in that frame");
            AssertAdvanceUntil(to+.3f,.5f,"and half speed goes on after the window's end");Assert.That(player.Head,Is.GreaterThan(to));
        }
        [UnityTest] public IEnumerator SecondTouch_GivesNormalSpeed_EvenInsideTheWindow()
        {
            yield return Boot();
            var buffer=Standard();Expected(buffer,out float from,out float to);
            // Both touches before the window: 1x through it.
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed,true),Is.True);Assert.That(player.AutoSlowActive,Is.True);
            for(int i=0;i<10;i++)player.Tick(Frame);
            Assert.That(player.SetSpeed(ReplayPlayer.SlowSpeed),Is.True);Assert.That(player.SetSpeed(ReplayPlayer.NormalSpeed),Is.True);Assert.That(player.AutoSlowActive,Is.False,"the automatic one does not come back");
            AssertAdvanceUntil(to+.3f,1f,"1x all the way, the window included");
            // The second touch inside the window.
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed,true),Is.True);Assert.That(player.AutoSlowActive,Is.True);
            TickUntilHead(from+.2f);Assert.That(player.SetSpeed(ReplayPlayer.SlowSpeed),Is.True);Step1();Step1();
            Assert.That(player.SetSpeed(ReplayPlayer.NormalSpeed),Is.True);
            AssertAdvanceUntil(to+.3f,1f,"1x from the second touch, inside the window and after it");
        }
        [UnityTest] public IEnumerator ANewReplay_StartsWithTheAutomaticOneActive()
        {
            yield return Boot();
            var buffer=Standard();
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed,true),Is.True);Assert.That(player.AutoSlowActive,Is.True,"on Play");
            Assert.That(player.SetSpeed(ReplayPlayer.SlowSpeed),Is.True);Assert.That(player.AutoSlowActive,Is.False);
            player.Cut();
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed,true),Is.True);
            Assert.That(player.AutoSlowActive,Is.True,"a new replay starts with it active again");Assert.That(player.Speed,Is.EqualTo(ReplayPlayer.NormalSpeed));
            player.Cut();
            // A buffer with no final stroke: nothing to activate.
            Assert.That(player.Play(Make(120,(60,K.End)),ReplayPlayer.NormalSpeed,true),Is.True);Assert.That(player.AutoSlowActive,Is.False,"no anchor, no window");
            Assert.That(float.IsNaN(player.SlowFrom)&&float.IsNaN(player.SlowTo),Is.True,"SlowFrom and SlowTo are NaN without a window");
        }

        // ---- b5 (G): the paths without autoSlow (the DEV buttons) keep the fixed speed all the time, on a buffer that has a window ----
        private static void AssertHasAFinalStroke(ReplayBuffer b)
        {
            int iEnd=-1;for(int i=0;i<b.EventCount&&iEnd<0;i++)if(b.EventKind(i)==ReplayEventKind.PointEnd)iEnd=i;
            bool stroke=false;for(int i=0;i<iEnd;i++)if(b.EventKind(i)==ReplayEventKind.HumanStroke)stroke=true;
            Assert.That(stroke,Is.True,"precondition: the buffer has a human stroke before its point end (it has a window)");
        }
        [UnityTest] public IEnumerator Play_WithoutAutoSlow_KeepsTheFixedSpeed_OnABufferWithAWindow()
        {
            yield return Boot();
            var buffer=Standard();AssertHasAFinalStroke(buffer);
            foreach(float speed in new[]{ReplayPlayer.NormalSpeed,ReplayPlayer.SlowSpeed})
            {
                Assert.That(player.Play(buffer,speed),Is.True);Assert.That(player.AutoSlowActive,Is.False);
                int n=AssertAdvanceUntil(buffer.Duration-.2f,speed,"fixed speed "+speed+"x all the time");Assert.That(n,Is.GreaterThan(100),"not vacuous");
                Assert.That(player.EffectiveSpeed,Is.EqualTo(speed));player.Cut();
                Assert.That(player.Play(buffer,speed,false),Is.True);Assert.That(player.AutoSlowActive,Is.False,"an explicit false is the same");player.Cut();
            }
        }
        [UnityTest] public IEnumerator PlayBest_WithoutAutoSlow_KeepsTheFixedSpeed_OnARealBestPointWithAWindow()
        {
            yield return Boot();
            RecordAutopilotBestPoint(out _);
            AssertHasAFinalStroke(rec.Best);
            foreach(float speed in new[]{ReplayPlayer.NormalSpeed,ReplayPlayer.SlowSpeed})
            {
                Assert.That(player.PlayBest(speed),Is.True);Assert.That(player.AutoSlowActive,Is.False,"the DEV path asks for no automatic slow motion");
                AssertAdvanceUntil(rec.Best.Duration-.2f,speed,"PlayBest("+speed+") keeps its speed all the time");player.Cut();
            }
        }

        // ---- b6 (G, precondition N): isolation with the window active, accionando solo el reproductor ----
        [UnityTest] public IEnumerator PlayingWithTheWindowActive_ChangesNeitherThePhase_NorTheMatch_NorTheBall_NorTheMetrics()
        {
            yield return Boot();
            RecordABestPoint();
            var cam=UnityEngine.Camera.main;Assert.That(cam,Is.Not.Null);
            var phase=rally.Phase;var match=rally.Match;long launch=app.Host.LaunchId;var current=app.Host.Current;var render=app.Host.RenderPosition;
            int humanPts=rally.HumanPoints,rivalPts=rally.RivalPoints;var best=rec.Best;int bestFrames=best.Count;int point=rec.Tally.PointNumber;
            var camPos=cam.transform.position;var camRot=cam.transform.rotation;var metrics=File.ReadAllLines(app.Metrics.CurrentFilePath);
            Assert.That(match,Is.Not.Null,"a match is on");
            var buffer=Standard();Expected(buffer,out float from,out float to);
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed,true),Is.True);
            Assert.That(player.AutoSlowActive,Is.True,"precondition: the window is active");
            bool insideSeen=false;int n=0;
            while(player.Playing&&n++<5000){player.Tick(Frame);if(player.Head>=from&&player.Head<to)insideSeen=true;AssertSame();}
            Assert.That(insideSeen,Is.True,"precondition: the head went through the window");Assert.That(n,Is.GreaterThan(100),"it played");Assert.That(player.Playing,Is.False);AssertSame();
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

        // ---- b7 (G, precondition N): contacts sound once each, the soft one never, with one inside the window ----
        [UnityTest] public IEnumerator Contacts_InsideTheWindow_SoundOnce_AndTheSoftOneNever()
        {
            yield return Boot();
            var scape=app.Scape;Assert.That(scape,Is.Not.Null);
            // audible at 1.0 s (before), 2.1667 s (inside), 3.33 s (after the window); soft at 2.25 s (inside).
            var buffer=Make(300,(60,K.Contact),(120,K.Stroke),(130,K.Contact),(135,K.SoftContact),(150,K.End),(200,K.Contact));
            Expected(buffer,out float from,out float to);
            Assert.That(buffer.EventTime(2),Is.InRange(from,to-1e-4f),"fixture: an audible contact sits inside the window");Assert.That(buffer.EventSpeed(3),Is.LessThan(AudioScape.QuietSpeed),"fixture: the soft contact is below QuietSpeed");
            int before=scape.Requests(ScapeSound.BounceFloor);
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed,true),Is.True);
            Assert.That(player.AutoSlowActive,Is.True,"precondition: the window is active");
            Assert.That(player.SlowFrom,Is.LessThanOrEqualTo(buffer.EventTime(2)),"precondition: the contact is in [SlowFrom, SlowTo)");Assert.That(player.SlowTo,Is.GreaterThan(buffer.EventTime(2)));
            TickSeconds(30f);Assert.That(player.Playing,Is.False);
            Assert.That(scape.Requests(ScapeSound.BounceFloor)-before,Is.EqualTo(3),"each audible contact asks the scape exactly once and the soft one never");
        }

        // ---- b8 (G, precondition N): a paused clock inside the window holds the head ----
        [UnityTest] public IEnumerator APausedClock_InsideTheWindow_HoldsTheHead()
        {
            yield return Boot();
            var buffer=Standard();Expected(buffer,out float from,out float to);
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed,true),Is.True);
            Assert.That(player.AutoSlowActive,Is.True,"precondition: the window is active");
            TickUntilHead(from+.2f);Assert.That(player.Head,Is.InRange(from,to-.1f),"precondition: the head is inside the window");
            float head=player.Head;app.Clock.Paused=true;for(int i=0;i<30;i++)player.Tick(Frame);
            Assert.That(player.Head,Is.EqualTo(head),"paused inside the window: the head does not move");
            app.Clock.Paused=false;Assert.That(Step1(),Is.EqualTo(Frame*.5f).Within(Advance),"and it goes on at half speed");
        }

        // ---- b9 (G): no garbage per Tick, inside and outside the window (GC.GetTotalMemory(false) with a positive control, as #154 and a5) ----
        [UnityTest] public IEnumerator Tick_AllocatesNothing_InsideAndOutsideTheWindow()
        {
            yield return Boot();
            var buffer=Make(1200,(200,K.Contact),(300,K.Stroke),(420,K.End));  // 20 s; window about [4.5 s, 7.0 s)
            Expected(buffer,out float from,out float to);
            Assert.That(player.Play(buffer,ReplayPlayer.NormalSpeed,true),Is.True);
            for(int i=0;i<60;i++)player.Tick(Frame); // warm-up
            long c0=GC.GetTotalMemory(true);var junk=new byte[4*1024*1024];long c1=GC.GetTotalMemory(false);GC.KeepAlive(junk);
            Assert.That(c1-c0,Is.GreaterThanOrEqualTo(3*1024*1024),"control: the counter sees a 4 MB allocation");
            junk=null;GC.GetTotalMemory(true);
            long b0=GC.GetTotalMemory(false);int outside=0;
            for(int i=0;i<60&&player.Head<from-.05f;i++){player.Tick(Frame);outside++;}
            long b1=GC.GetTotalMemory(false);
            TickUntilHead(from+.05f);long b2=GC.GetTotalMemory(false);int inside=0;
            for(int i=0;i<120&&player.Head<to-.05f;i++){player.Tick(Frame);inside++;}
            long b3=GC.GetTotalMemory(false);
            Assert.That(outside,Is.GreaterThan(30),"not vacuous: frames outside");Assert.That(inside,Is.GreaterThan(60),"not vacuous: frames inside the window");
            Assert.That(b1-b0,Is.EqualTo(0L),"no allocation per Tick before the window");Assert.That(b3-b2,Is.EqualTo(0L),"no allocation per Tick inside the window");
        }
        private void TickSeconds(float seconds){int n=Mathf.CeilToInt(seconds/Frame);for(int i=0;i<n&&player.Playing;i++)player.Tick(Frame);}

        // ---- b13b (N): a real match with a best point of the human, the anchor checked against an independent observer ----
        private sealed class Seen
        {
            public int Number,Applied;public bool HumanWon;public float Seconds;public float LastStrokeAt=float.NaN;
        }
        private sealed class Observer
        {
            public readonly List<Seen> Points=new List<Seen>();
            private Seen cur=new Seen();private float seconds;private readonly RallyDirector rally;private readonly ShotController controller;
            public bool LastRivalSwingWasContact;public readonly List<bool> RivalContactAtEnd=new List<bool>();
            public Observer(RallyDirector rally,ShotController controller)
            {
                this.rally=rally;this.controller=controller;
                rally.RallyStarted+=()=>seconds=0;rally.PointEnded+=OnEnd;controller.ShotResolved+=OnStroke;rally.RivalSwing+=(side,contact)=>LastRivalSwingWasContact=contact;
            }
            public void Tick(double dt){if(rally.Active&&rally.Phase!=RallyPhase.PointOver&&rally.Phase!=RallyPhase.MatchOver)seconds+=(float)dt;}
            private void OnStroke(ShotRecord record)
            {
                if(!(rally.Active&&rally.Match!=null&&rally.Phase==RallyPhase.HumanReception))return;
                bool applied=record.Applied&&(record.Result==nameof(ShotResult.Perfect)||record.Result==nameof(ShotResult.Valid));
                if(applied){cur.Applied++;cur.LastStrokeAt=seconds;}
            }
            private void OnEnd(PointResult result)
            {
                if(rally.Match==null)return;
                cur.Number=Points.Count+1;cur.HumanWon=result.Winner==PlayerId.Human;cur.Seconds=seconds;RivalContactAtEnd.Add(LastRivalSwingWasContact);
                Points.Add(cur);cur=new Seen();LastRivalSwingWasContact=false;
            }
        }
        private void SimStep()
        {
            app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();if(app.Scape!=null)app.Scape.Tick((float)StepReal);swingView.Tick(StepReal);now+=StepReal;obs?.Tick(StepReal);
            if(!PointEndFreeze.Active)ball.transform.position=app.Host.RenderPosition;
            for(int k=0;k<2;k++){if(!PointEndFreeze.Active)views[k].Animate(app.Clock.Paused?0:(float)StepReal);poses[k].Apply();}
            if(player.Playing)player.Tick((float)StepReal);
        }
        private Observer obs;
        private bool Step(){SimStep();acc+=(float)StepReal;if(acc<Frame)return false;rec.Capture(acc);acc=0;return true;}
        private bool Until(Func<bool> done,int guard=2000000){for(int i=0;i<guard;i++){if(done())return true;Step();}return done();}
        private void StepSeconds(double seconds){int n=(int)(seconds/StepReal);for(int i=0;i<n;i++)Step();}
        // The same real match as ZReplayRecorderTests.BestPoint_IsTheOneAnIndependentObserverPicks_WhenTheHumanWinsPoints: the autopilot plays the human and the recorder takes it
        // with its own existing switch (ReplayRecorder.IncludeAutopilot). No seam is added to the game.
        private void RecordAutopilotBestPoint(out Observer observer)
        {
            ReplayRecorder.Enabled=true;ReplayRecorder.IncludeAutopilot=true;
            observer=obs=new Observer(rally,controller);
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=25;rally.Level=AiLevel.Easy;rally.Seed=3;rally.AutoRestart=true;rally.RandomStyles=false;rally.StyleOverride=RivalStyleId.Fondista;
            Assert.That(rally.StartMatch(),Is.True);
            Assert.That(Until(()=>rally.Phase==RallyPhase.MatchOver),Is.True,"the match ended");StepSeconds(3);
            Assert.That(rec.Recording,Is.False,"the recorder is idle");Assert.That(rec.Tally.HasSelection,Is.True,"a best point was chosen");
            Assert.That(rec.Tally.Kind,Is.EqualTo(BestPointKind.HumanWon),"P13: the harness gets a real best point the human won ('Mejor punto')");
        }
        // A human match with no touch: the best point is the longest rally (no stroke of the human).
        private void RecordABestPoint()
        {
            rally.Autopilot=false;rally.Level=AiLevel.Easy;rally.Seed=3;rally.AutoRestart=true;rally.RandomStyles=false;rally.StyleOverride=RivalStyleId.Fondista;
            Assert.That(rally.StartMatch(),Is.True);
            Assert.That(Until(()=>rec.Tally.HasSelection&&!rec.Recording&&rec.Best!=null&&rec.Best.Count>30),Is.True,"a best point was recorded and closed");
        }
        [UnityTest] public IEnumerator RealMatch_BestPoint_HasAWindow_AnchoredOnTheHumansLastAppliedStroke()
        {
            yield return Boot();
            RecordAutopilotBestPoint(out var observer);
            var best=rec.Best;var chosen=observer.Points[rec.Tally.PointNumber-1];
            Assert.That(chosen.HumanWon,Is.True,"the observer saw the human win the chosen point");Assert.That(chosen.Applied,Is.GreaterThan(0),"and at least one applied stroke in it");
            int iEnd=-1;for(int i=0;i<best.EventCount&&iEnd<0;i++)if(best.EventKind(i)==ReplayEventKind.PointEnd)iEnd=i;
            int strokes=0,iAnchor=-1;for(int i=0;i<iEnd;i++)if(best.EventKind(i)==ReplayEventKind.HumanStroke){strokes++;iAnchor=i;}
            bool truncated=chosen.Seconds+Mathf.Min(1f,(float)rally.WaitBetweenPoints)>ReplayRecorder.MaxSeconds-1f;
            if(!truncated)Assert.That(strokes,Is.EqualTo(chosen.Applied),"the HumanStroke events of the buffer are the applied strokes the observer saw in that point");
            else Assert.That(strokes,Is.InRange(1,chosen.Applied),"the point is near the 40 s the buffer keeps: at most the observed strokes");
            Assert.That(iAnchor,Is.GreaterThanOrEqualTo(0));
            Assert.That(player.PlayBest(ReplayPlayer.NormalSpeed,true),Is.True);
            Assert.That(player.AutoSlowActive,Is.True,"a real 'Mejor punto' has a window");
            Expected(best,out float from,out float to);float w=to-from;
            Assert.That(player.SlowFrom,Is.EqualTo(from).Within(Advance));Assert.That(player.SlowTo,Is.EqualTo(to).Within(Advance));Assert.That(w,Is.GreaterThan(0f));
            // Observations (not criteria): w, anchor to point end, and the offset between the anchor and the frame where the drawn ball changes direction the most.
            float anchor=best.EventTime(iAnchor),end=best.EventTime(iEnd);
            var pose=new ReplayPose();Vector3 prev=Vector3.zero,vPrev=Vector3.zero;float bestAngle=-1,turnAt=float.NaN;bool have=false,haveV=false;
            for(float t=Mathf.Max(0f,anchor-1f);t<=Mathf.Min(best.Duration,anchor+1f);t+=Frame)
            {
                best.Sample(t,pose);
                if(have){var v=pose.Ball-prev;if(haveV&&v.sqrMagnitude>1e-10f&&vPrev.sqrMagnitude>1e-10f){float a=Vector3.Angle(vPrev,v);if(a>bestAngle){bestAngle=a;turnAt=t;}}vPrev=v;haveV=true;}
                prev=pose.Ball;have=true;
            }
            TestContext.Out.WriteLine("[b13b] point "+chosen.Number+": applied strokes "+chosen.Applied+", HumanStroke events before the end "+strokes+" (truncated="+truncated+"); w="+w.ToString("F3")+" s; anchor->PointEnd="+(end-anchor).ToString("F3")+" s; anchor at "+anchor.ToString("F3")+" s; ball turn (max angle "+bestAngle.ToString("F1")+" deg) at "+turnAt.ToString("F3")+" s, offset "+(turnAt-anchor).ToString("F3")+" s");
            int n=0;while(player.Head<player.Duration&&n++<20000)player.Tick(Frame);
            Assert.That(n*Frame,Is.EqualTo(best.Duration+w).Within(Duration15),"in the real point too: real time = Duration + w");
        }
    }
}
