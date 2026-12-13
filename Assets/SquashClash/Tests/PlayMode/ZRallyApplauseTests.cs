using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Audio;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // A club applause after a point with a winner, after the
    // end-of-point jingle and never while the ball is in play. Like the rest of the court sound these check what is asked for, not
    // what comes out of the speaker. The applause is ticked by hand (DriveWithApplause), as the fixture does with the scape.
    public sealed class ZRallyApplauseTests : ZFirstRunFixture
    {
        private RallyApplause applause;
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return Boot(true);
            RallyApplause.On=true;RallyApplause.Level=1;AudioScape.SoundOn=true;
            applause=app.GetComponent<RallyApplause>();
            Assert.That(applause,Is.Not.Null,"the applause is created with the app");
            applause.enabled=false;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            RallyApplause.On=true;RallyApplause.Level=1;if(applause!=null)applause.ReplayProbe=null;
            return Shutdown();
        }
        private IEnumerator StartMatch()
        {
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
            Click("menu-play");Refresh();yield return null;
            Assert.That(rally.Match,Is.Not.Null,"the match must start");
        }
        private bool Closed=>rally.Phase==RallyPhase.PointOver||rally.Phase==RallyPhase.MatchOver;
        private IEnumerator ToPointOver()
        {
            yield return StartMatch();
            Assert.That(Drive(()=>Closed,300),Is.True,"a point must close");
        }
        // The same sequence as ZFirstRunFixture.Drive, plus the applause.
        private bool DriveWithApplause(Func<bool> until,double maxRealSeconds,Action eachStep=null)
        {
            int limit=(int)(maxRealSeconds/StepReal);
            for(int i=0;i<limit;i++)
            {
                if(until())return true;
                app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();scape.Tick((float)StepReal);applause.Tick((float)StepReal);Refresh();
                eachStep?.Invoke();
            }
            return until();
        }
        private void TickFor(float seconds){for(float t=0;t<seconds;t+=.02f)applause.Tick(.02f);}
        private static PointResult Long(PlayerId winner=PlayerId.Human)=>new PointResult(winner,PointEndCause.DoubleBounce,LongRally.ApplauseShots,null);
        private void SoundIt()
        {
            applause.PointClosed(Long());TickFor(RallyApplause.Delay+.05f);
            Assert.That(applause.Sounding,Is.True,"the applause is sounding");
        }
        private static float Peak(AudioClip clip)
        {
            Assert.That(clip,Is.Not.Null);clip.LoadAudioData();Assert.That(clip.loadState,Is.EqualTo(AudioDataLoadState.Loaded),clip.name);
            var data=new float[clip.samples*clip.channels];Assert.That(clip.GetData(data,0),Is.True,clip.name);
            float peak=0;foreach(float v in data)peak=Mathf.Max(peak,Mathf.Abs(v));return peak;
        }
        // (b)
        [UnityTest] public IEnumerator LongRally_AsksOneApplause_OnlyAfterTheJingleHasEnded()
        {
            yield return ToPointOver();
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.PointOver));
            int before=applause.Requests;
            applause.PointClosed(Long());
            Assert.That(applause.Pending,Is.True,"a closed long rally leaves the applause pending");
            for(float t=0;t<RallyApplause.Delay-.03f;t+=.02f){applause.Tick(.02f);Assert.That(applause.Requests,Is.EqualTo(before),"nothing before Delay, at "+t+" s");}
            TickFor(.1f);
            Assert.That(applause.Requests,Is.EqualTo(before+1),"exactly one applause once Delay has passed");
            Assert.That(applause.LastVolume,Is.EqualTo(applause.Volume));
            Assert.That(applause.Sounding,Is.True);
            TickFor(3f);
            Assert.That(applause.Requests,Is.EqualTo(before+1),"no other applause until the next point");
            Assert.That(applause.Sounding,Is.False,"it ends with its clip");
        }
        // (c) and (d)
        [UnityTest] public IEnumerator InADemoMatch_EveryPointWithAWinnerApplauds_AndNeverDuringPlay()
        {
            var failures=new List<string>();
            int atEnd=-1,longChecked=0,shortChecked=0,playSteps=0;bool expect=false,shortWithWinner=false;string last="";
            rally.PointEnded+=p=>
            {
                expect=p.Winner.HasValue;shortWithWinner=expect&&p.Shots<12;atEnd=applause.Requests;last=$"winner {p.Winner}, {p.Shots} strokes";
            };
            rally.RallyStarted+=()=>
            {
                if(atEnd<0)return;
                int grew=applause.Requests-atEnd;
                if(grew!=(expect?1:0))failures.Add($"point ({last}): {grew} applause asked, expected {(expect?1:0)}");
                if(applause.Sounding||applause.Pending)failures.Add($"point ({last}): still sounding or pending when the next rally starts");
                // The budget counts only points with a winner: a «Sin punto» (no winner) is neither long nor short (Codex review of #179, P3).
                if(shortWithWinner)shortChecked++;else if(expect)longChecked++;
                atEnd=-1;
            };
            yield return StartMatch();
            Assert.That(rally.Level,Is.EqualTo(AiLevel.Medium));
            int limit=(int)(600/StepReal);
            for(int i=0;i<limit&&(longChecked==0||shortChecked==0);i++)
            {
                if(rally.Phase==RallyPhase.MatchOver)
                {
                    for(float t=0;t<RallyApplause.Delay+.05f;t+=(float)StepReal){scape.Tick((float)StepReal);applause.Tick((float)StepReal);}
                    rally.Rematch();continue;
                }
                app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();scape.Tick((float)StepReal);applause.Tick((float)StepReal);Refresh();
                if(rally.Phase==RallyPhase.HumanReception||rally.Phase==RallyPhase.RivalReception)
                {
                    playSteps++;
                    if(applause.Sounding||applause.Pending)failures.Add($"step {i}: applause sounding or pending during play ({rally.Phase})");
                }
            }
            Assert.That(failures,Is.Empty,string.Join("\n",failures));
            Assert.That(longChecked,Is.GreaterThanOrEqualTo(1),"budget: a point of 12 strokes or more with a winner was checked");
            Assert.That(shortChecked,Is.GreaterThanOrEqualTo(1),"budget: a point under 12 strokes with a winner was checked");
            Assert.That(playSteps,Is.GreaterThan(0));
        }
        [UnityTest] public IEnumerator TheClipFollowsTheStrokeBands_AndTheFinalPointGetsTheOvation()
        {
            yield return ToPointOver();
            var source=app.transform.Find("Applause").GetComponent<AudioSource>();
            float previousPitch=0;
            foreach(var winner in new[]{PlayerId.Human,PlayerId.Rival})
            {
                foreach(var (shots,clip) in new[]{
                    (0,"scape-applause-light"),(3,"scape-applause-light"),(4,"scape-applause-medium"),
                    (11,"scape-applause-medium"),(12,"scape-applause"),(200,"scape-applause")})
                {
                    applause.Cut();
                    applause.PointClosed(new PointResult(winner,PointEndCause.DoubleBounce,shots,null));
                    TickFor(RallyApplause.Delay+.05f);
                    Assert.That(applause.Sounding,Is.True,$"{winner} with {shots} strokes");
                    Assert.That(source.clip.name,Is.EqualTo(clip),$"{winner} with {shots} strokes");
                    Assert.That(source.pitch,Is.InRange(.965f,1.035f));
                    Assert.That(source.pitch,Is.Not.EqualTo(previousPitch),"successive requests vary slightly");
                    previousPitch=source.pitch;
                }
            }
            applause.Cut();
            applause.PointClosed(new PointResult(null,PointEndCause.DoubleBounce,200,null));
            Assert.That(applause.Pending,Is.False,"no applause without a winner");
            Assert.That(Drive(()=>rally.Phase==RallyPhase.MatchOver,1500),Is.True,"the Demo match must finish");
            TickFor(RallyApplause.Delay+.05f);
            Assert.That(applause.Sounding,Is.True);
            Assert.That(source.clip.name,Is.EqualTo("scape-applause-ovation"));
        }
        // (d)
        [UnityTest] public IEnumerator NextPoint_CutsASoundingApplause_AndDropsAPendingOne()
        {
            yield return ToPointOver();
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.PointOver));
            SoundIt();int cuts=applause.Cuts;
            rally.SkipWait();rally.Tick();
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.HumanReception).Or.EqualTo(RallyPhase.RivalReception),"the next rally started");
            Assert.That(applause.Sounding,Is.False,"cut in the same call that starts the next point");
            Assert.That(applause.Cuts,Is.EqualTo(cuts+1));
            Assert.That(DriveWithApplause(()=>Closed,300),Is.True,"a second point must close");
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.PointOver));
            applause.PointClosed(Long());Assert.That(applause.Pending,Is.True);
            int asked=applause.Requests;
            rally.SkipWait();rally.Tick();
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.HumanReception).Or.EqualTo(RallyPhase.RivalReception));
            Assert.That(applause.Pending,Is.False,"the pending applause is dropped");
            TickFor(2f);
            Assert.That(applause.Requests,Is.EqualTo(asked),"nothing in the 2 s after the next rally started");
            Assert.That(applause.Sounding,Is.False);
        }
        // (e)
        [UnityTest] public IEnumerator Timing_NoOverlapWithTheJingle_AndEndsInsideTheMatchPause()
        {
            var won=scape.ClipOf(ScapeSound.PointWon);var lost=scape.ClipOf(ScapeSound.PointLost);
            Assert.That(won,Is.Not.Null);Assert.That(lost,Is.Not.Null);
            float jingleEnd=AudioScape.JingleDelay+Mathf.Max(won.length,lost.length);
            Assert.That(RallyApplause.Delay,Is.GreaterThanOrEqualTo(jingleEnd+.04f),"the jingle has ended, with air, when the applause starts");
            var clip=applause.Clip;
            Assert.That(clip,Is.Not.Null,"scape-applause is loaded");
            Assert.That(clip.length,Is.InRange(1.0f,1.5f),"a short applause");
            Assert.That(RallyApplause.Delay+clip.length,Is.LessThanOrEqualTo((float)(new RallyParams().MatchPauseSeconds-.3)),"it ends inside the shortest match pause");
            yield return null;
        }
        // (f)
        [UnityTest] public IEnumerator Rematch_LeavingAndReplay_CutIt()
        {
            yield return ToPointOver();
            SoundIt();int cuts=applause.Cuts;
            rally.Rematch();
            Assert.That(applause.Sounding,Is.False,"«Revancha» cuts it");Assert.That(applause.Cuts,Is.EqualTo(cuts+1));Assert.That(applause.Pending,Is.False);
            Assert.That(Drive(()=>Closed,300),Is.True);
            SoundIt();cuts=applause.Cuts;
            rally.StopMode();
            Assert.That(rally.Active,Is.False);
            Assert.That(applause.Sounding,Is.False,"leaving the match cuts it");Assert.That(applause.Cuts,Is.EqualTo(cuts+1));Assert.That(applause.Pending,Is.False);
            Assert.That(rally.StartMatch(),Is.True);
            Assert.That(Drive(()=>Closed,300),Is.True);
            applause.PointClosed(Long());Assert.That(applause.Pending,Is.True);
            rally.StopMode();
            Assert.That(applause.Pending,Is.False,"leaving the match drops a pending applause");
            int asked=applause.Requests;TickFor(2f);Assert.That(applause.Requests,Is.EqualTo(asked));
            Assert.That(rally.StartMatch(),Is.True);
            Assert.That(Drive(()=>Closed,300),Is.True);
            applause.ReplayProbe=()=>true;
            applause.PointClosed(Long());asked=applause.Requests;
            TickFor(RallyApplause.Delay+.05f);
            Assert.That(applause.Requests,Is.EqualTo(asked),"a pending applause does not start over the replay");
            Assert.That(applause.Sounding,Is.False);Assert.That(applause.Pending,Is.False);
            applause.ReplayProbe=null;
            SoundIt();cuts=applause.Cuts;
            applause.ReplayProbe=()=>true;applause.Tick(.02f);
            Assert.That(applause.Sounding,Is.False,"the replay cuts a sounding applause");Assert.That(applause.Cuts,Is.EqualTo(cuts+1));
        }
        // (f), spec §3.2: a replay opened and skipped while the applause is still pending drops it on the first tick it is active,
        // so the applause does not start once the replay is skipped (Codex review of #179, P2).
        [UnityTest] public IEnumerator Replay_OpenedAndSkippedDuringTheWait_DropsThePendingApplause()
        {
            yield return ToPointOver();
            // Start clean: the real point that just closed may itself have been long and left an applause pending.
            applause.Cut();
            applause.PointClosed(Long());int asked=applause.Requests;
            Assert.That(applause.Pending,Is.True,"a closed long rally leaves the applause pending");
            applause.Tick(.02f);
            bool replaying=true;applause.ReplayProbe=()=>replaying;
            applause.Tick(.02f);
            Assert.That(applause.Pending,Is.False,"the first tick with the replay active drops the pending applause");
            TickFor(.2f);
            replaying=false;
            TickFor(RallyApplause.Delay+.05f);
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.PointOver),"the same point is still over");
            Assert.That(applause.Requests,Is.EqualTo(asked),"no applause after the replay is skipped");
            Assert.That(applause.Sounding,Is.False);
        }
        // (g)
        [UnityTest] public IEnumerator Pause_HoldsThePendingApplause_AndCutsASoundingOne()
        {
            yield return ToPointOver();
            applause.PointClosed(Long());int asked=applause.Requests;
            app.Clock.Paused=true;
            TickFor(3f);
            Assert.That(applause.Requests,Is.EqualTo(asked),"nothing starts during the pause");
            Assert.That(applause.Pending,Is.True,"the pending applause is held, like the jingle");
            app.Clock.Paused=false;
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.PointOver));
            TickFor(RallyApplause.Delay+.05f);
            Assert.That(applause.Requests,Is.EqualTo(asked+1),"on resume it starts once");Assert.That(applause.Sounding,Is.True);
            int cuts=applause.Cuts;
            app.Clock.Paused=true;applause.Tick(.02f);
            Assert.That(applause.Sounding,Is.False,"the pause cuts a sounding applause");Assert.That(applause.Cuts,Is.EqualTo(cuts+1));
            TickFor(1f);
            app.Clock.Paused=false;TickFor(2f);
            Assert.That(applause.Requests,Is.EqualTo(asked+1),"it does not come back on resume");Assert.That(applause.Sounding,Is.False);
        }
        // (h)
        [UnityTest] public IEnumerator Mix_EveryLevelStaysUnderTheContactAndUnderTheJingle()
        {
            Assert.That(applause.Clip,Is.Not.Null,"scape-applause is loaded");
            float peak=Peak(applause.Clip);
            float contact=Mathf.Min(Peak(Resources.Load<AudioClip>("Audio/impact-perfect")),Peak(Resources.Load<AudioClip>("Audio/impact-valid")));
            Assert.That(contact,Is.GreaterThan(.1f));
            float jingle=Mathf.Min(Peak(scape.ClipOf(ScapeSound.PointWon))*AudioScape.TopVolume(ScapeSound.PointWon),Peak(scape.ClipOf(ScapeSound.PointLost))*AudioScape.TopVolume(ScapeSound.PointLost));
            Assert.That(RallyApplause.Levels.Count,Is.EqualTo(3),"low, medium, high");
            Assert.That(RallyApplause.Level,Is.EqualTo(1),"medium by default");Assert.That(applause.Volume,Is.EqualTo(.09f).Within(1e-6f));
            for(int i=0;i<RallyApplause.Levels.Count;i++)
            {
                float level=RallyApplause.Levels[i],loudest=peak*level;
                Assert.That(level,Is.LessThanOrEqualTo(AudioScape.MaxVolume),"(m3) level "+i);
                Assert.That(loudest,Is.LessThanOrEqualTo(contact*.5f),$"(m1) level {i}: peaks at {loudest} against a contact of {contact}");
                Assert.That(loudest,Is.LessThanOrEqualTo(jingle*.75f),$"(m2) level {i}: peaks at {loudest} against the quietest jingle at {jingle}");
            }
            yield return null;
        }
        // (i)
        [UnityTest] public IEnumerator NewApplauseClips_StayWithinTheExistingMixCeilings()
        {
            float contact=Mathf.Min(Peak(Resources.Load<AudioClip>("Audio/impact-perfect")),Peak(Resources.Load<AudioClip>("Audio/impact-valid")));
            float jingle=Mathf.Min(Peak(scape.ClipOf(ScapeSound.PointWon))*AudioScape.TopVolume(ScapeSound.PointWon),Peak(scape.ClipOf(ScapeSound.PointLost))*AudioScape.TopVolume(ScapeSound.PointLost));
            float previousLength=0;
            foreach(var name in new[]{"scape-applause-light","scape-applause-medium","scape-applause","scape-applause-ovation"})
            {
                var clip=Resources.Load<AudioClip>("Audio/"+name);
                Assert.That(clip,Is.Not.Null,name);
                Assert.That(clip.loadState,Is.EqualTo(AudioDataLoadState.Loaded),name);
                Assert.That(clip.length,Is.GreaterThan(previousLength),name);
                previousLength=clip.length;
                float peak=Peak(clip);
                foreach(float volume in RallyApplause.Levels)
                {
                    Assert.That(volume,Is.LessThanOrEqualTo(AudioScape.MaxVolume),name);
                    Assert.That(peak*volume,Is.LessThanOrEqualTo(contact*.5f),name);
                    Assert.That(peak*volume,Is.LessThanOrEqualTo(jingle*.75f),name);
                }
            }
            yield return null;
        }
        // (i)
        [UnityTest] public IEnumerator SoundOrDevSwitchOff_AsksNothing_AndTheDevButtonsWork()
        {
            yield return ToPointOver();
            // Start clean: the real point that just closed may itself have been long and left an applause pending.
            applause.Cut();Assert.That(applause.Pending,Is.False);
            int asked=applause.Requests;
            AudioScape.SoundOn=false;
            applause.PointClosed(Long());Assert.That(applause.Pending,Is.False,"«Sonido» off: nothing asked");
            TickFor(RallyApplause.Delay+.05f);Assert.That(applause.Requests,Is.EqualTo(asked));
            AudioScape.SoundOn=true;RallyApplause.On=false;
            applause.PointClosed(Long());Assert.That(applause.Pending,Is.False,"DEV switch off: nothing asked");
            TickFor(RallyApplause.Delay+.05f);Assert.That(applause.Requests,Is.EqualTo(asked));
            RallyApplause.On=true;
            applause.PointClosed(Long());TickFor(RallyApplause.Delay+.05f);
            Assert.That(applause.Requests,Is.EqualTo(asked+1),"control: both on, it asks");
            for(int i=0;i<4;i++){Refresh();yield return null;}
            var toggle=root.Q<Button>("audio-applause-toggle");Assert.That(toggle,Is.Not.Null,"DEV panel has the applause toggle");
            Assert.That(toggle.text,Does.Contain("Aplauso del público").And.Contain("sí"));
            Click("audio-applause-toggle");Assert.That(RallyApplause.On,Is.False);Assert.That(toggle.text,Does.Contain("no"));
            Click("audio-applause-toggle");Assert.That(RallyApplause.On,Is.True);Assert.That(toggle.text,Does.Contain("sí"));
            var volume=root.Q<Button>("audio-applause-volume");Assert.That(volume,Is.Not.Null,"DEV panel has the applause volume");
            Assert.That(volume.text,Does.Contain("Volumen del aplauso").And.Contain("medio"));
            Click("audio-applause-volume");Assert.That(RallyApplause.Level,Is.EqualTo(2));Assert.That(volume.text,Does.Contain("alto"));Assert.That(applause.Volume,Is.EqualTo(.11f).Within(1e-6f));
            Click("audio-applause-volume");Assert.That(RallyApplause.Level,Is.EqualTo(0));Assert.That(volume.text,Does.Contain("bajo"));Assert.That(applause.Volume,Is.EqualTo(.07f).Within(1e-6f));
            Click("audio-applause-volume");Assert.That(RallyApplause.Level,Is.EqualTo(1));Assert.That(volume.text,Does.Contain("medio"));
        }
        // (i)
        [UnityTest] public IEnumerator Clip_IsLoaded_OneOwnSource_NothingPlaysInBatch_NoAllocation()
        {
            Assert.That(Resources.Load<AudioClip>("Audio/scape-applause"),Is.Not.Null,"scape-applause is in Resources/Audio");
            var clip=applause.Clip;Assert.That(clip,Is.Not.Null);Assert.That(clip.loadState,Is.EqualTo(AudioDataLoadState.Loaded),"preloaded");
            var holder=app.transform.Find("Applause");Assert.That(holder,Is.Not.Null,"its own child object");
            var sources=holder.GetComponents<AudioSource>();Assert.That(sources.Length,Is.EqualTo(1),"one own source");
            var source=sources[0];
            Assert.That(source.clip,Is.EqualTo(clip));Assert.That(source.playOnAwake,Is.False);Assert.That(source.loop,Is.False);
            Assert.That(source.spatialBlend,Is.EqualTo(0f));Assert.That(source.ignoreListenerVolume,Is.False,"«Sonido» off mutes it with the court");
            int total=app.GetComponentsInChildren<AudioSource>(true).Length;
            yield return ToPointOver();
            SoundIt();
            Assert.That(app.GetComponentsInChildren<AudioSource>(true).Length,Is.EqualTo(total),"no source is created per applause");
            if(Application.isBatchMode){Assert.That(source.isPlaying,Is.False,"batch mode asks but plays nothing");Assert.That(applause.Played,Is.EqualTo(0));}
            for(int i=0;i<200;i++){applause.Tick(.016f);if(i%100==0)applause.PointClosed(Long());}
            int requests=applause.Requests;
            long before=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<2000;i++){applause.Tick(.016f);if(i%200==0)applause.PointClosed(Long());}
            long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
            Assert.That(bytes,Is.EqualTo(0),"bytes allocated by 2000 ticks with applause");
            Assert.That(applause.Requests,Is.GreaterThan(requests),"the loop did start applause");
        }
    }
}
