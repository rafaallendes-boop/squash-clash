using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using SquashClash.Runtime.Audio;
namespace SquashClash.Runtime.Tests
{
    // Replay PR 6 (spec 2026-12-07-repeticion-pr6-camara-lenta-automatica, section 6, "PlayMode, con el HUD"). b13a uses the harness of ZReplayButtonTests (copied, not edited): a real
    // match with seed 9 whose best point is the longest rally.
    // b10, b11 and b12 need a "Mejor punto" with a stroke of the human, and the HUD hides the replay button for the autopilot (spec original 8.6), so they use REFLECTION (decision of SC-PM,
    // 7 Dec, path (a); no seam is added to the game, P13): the autopilot plays the human in a real match (ReplayRecorder.IncludeAutopilot, the same existing switch b13b uses), and
    // when the match is over the test sets rally.Autopilot=false and clears the private field RallyHud.autopilotSeen by reflection (OpenPilotResult). From there the HUD is the real one.
    // Limit of that harness (round 3): clearing the field is what lets the button appear, so these tests cannot show how the HUD behaves in a match the autopilot played. That exclusion is guarded
    // twice: here, with the button still hidden when the pilot is off and the field is still true (OpenPilotResult), and by the existing ZReplayButtonTests. The consultation P13 asks for
    // (reflection is not a seam in the code, but it is a way around the HUD's own rule) is a decision of SC-PM that Rafael has not been asked about.
    public sealed class ZReplayAutoSlowHudTests : ZDeviceFixture
    {
        private const float Frame=1f/60f;
        private ReplayRecorder rec;private ReplayPlayer player;private RacketGreetingPose[] poses;private CharacterView[] views;private SwingView swingView;
        private double now;private float acc;
        private readonly List<(PlayerId? winner,int shots)> ends=new List<(PlayerId?,int)>();private readonly List<bool> lastRivalContact=new List<bool>();private bool rivalContact;
        [UnityTearDown] public IEnumerator Cleanup(){if(player!=null)player.Cut();ReplayRecorder.Reset();PointEndFreeze.Reset();RacketGreetingPose.Enabled=true;return Shutdown();}
        private IEnumerator Settle(){Refresh();yield return null;yield return null;Refresh();yield return null;}
        private void StepMatch()
        {
            app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();scape.Tick((float)StepReal);swingView.Tick(StepReal);now+=StepReal;
            if(!PointEndFreeze.Active)foreach(var view in views)view.Animate((float)StepReal);
            Refresh();
            acc+=(float)StepReal;if(acc>=Frame){rec.Capture(acc);acc=0;}
        }
        private bool Until(Func<bool> done,double maxSeconds=1500)
        {
            int limit=(int)(maxSeconds/StepReal);
            for(int i=0;i<limit;i++){if(done())return true;StepMatch();}
            return done();
        }
        private IEnumerator OpenResult()
        {
            ReplayRecorder.Reset();ReplayRecorder.Enabled=true;
            yield return Boot(Phones[2],true);rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            ends.Clear();lastRivalContact.Clear();rivalContact=false;
            rally.RivalSwing+=(side,contact)=>rivalContact=contact;
            rally.PointEnded+=point=>{ends.Add((point.Winner,point.Shots));lastRivalContact.Add(rivalContact);rivalContact=false;};
            rec=app.GetComponent<ReplayRecorder>();player=app.GetComponent<ReplayPlayer>();
            rec.enabled=false;player.enabled=false;now=1000;acc=0;ReplayRecorder.Now=()=>now;PointEndFreeze.Reset();PointEndFreeze.Now=()=>now;
            poses=new[]{app.Players.Human.GetComponentInChildren<RacketGreetingPose>(true),app.Players.Rival.GetComponentInChildren<RacketGreetingPose>(true)};
            foreach(var pose in poses)pose.enabled=false;
            views=new[]{app.Players.Human.GetComponentInChildren<CharacterView>(true),app.Players.Rival.GetComponentInChildren<CharacterView>(true)};
            foreach(var view in views)view.enabled=false;
            swingView=UnityEngine.Object.FindFirstObjectByType<SwingView>();Assert.That(swingView,Is.Not.Null);
            rally.Autopilot=false;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;rally.StyleOverride=null;
            Click("menu-play");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null,"the match must start");
            Assert.That(Until(()=>rally.Phase==RallyPhase.MatchOver),Is.True,"the match must finish");
            Assert.That(Until(()=>rally.Human.Phase==BodyPhase.Waiting&&rally.Rival.Phase==BodyPhase.Waiting,30),Is.True,"both bodies end up waiting");
            Assert.That(Until(()=>!rec.Recording,5),Is.True,"the last point's tail is closed");
            hud.Tick(RallyHud.ResultInSeconds);app.DevTools=false;Find("dev-toggle").style.display=UnityEngine.UIElements.DisplayStyle.None;
            yield return Settle();
        }
        private void FinishTheGreeting(){foreach(var view in views)view.Animate(0f);foreach(var pose in poses)pose.Apply(0f);Refresh();foreach(var view in views)view.Animate(0f);foreach(var pose in poses)pose.Apply((float)RacketGreetingPose.Seconds+.1f);Refresh();}

        // b13a (N in the spec; with the neutral body it cannot fail: see the report). A real match, seed 9: the selection is "Rally más largo", so there is no window and the replay
        // lasts exactly its Duration. The observer reports, as an observation, the winner of the chosen point and whether the last rival swing was a contact.
        [UnityTest] public IEnumerator RealMatch_LongestRally_HasNoWindow_AndLastsItsDuration()
        {
            yield return OpenResult();
            Assert.That(rec.Tally.HasSelection,Is.True);Assert.That(rec.Tally.Kind,Is.EqualTo(BestPointKind.LongestRally),"seed 9: the human wins nothing, the best point is the longest rally");
            int idx=rec.Tally.PointNumber-1;Assert.That(idx,Is.InRange(0,ends.Count-1));
            TestContext.Out.WriteLine("[b13a] chosen point "+rec.Tally.PointNumber+": Winner="+(ends[idx].winner.HasValue?ends[idx].winner.ToString():"none")+", shots "+ends[idx].shots+", last rival swing was a contact: "+lastRivalContact[idx]);
            FinishTheGreeting();yield return Settle();
            Click("match-result-replay");yield return Settle();
            Assert.That(player.Playing,Is.True,"the replay plays");
            Assert.That(player.AutoSlowActive,Is.False,"no window in a longest rally");Assert.That(float.IsNaN(player.SlowFrom)&&float.IsNaN(player.SlowTo),Is.True);
            int n=0;while(player.Head<player.Duration&&n++<20000){player.Tick(Frame);scape.Tick(Frame);Refresh();}
            Assert.That(n*Frame,Is.EqualTo(player.Duration).Within(Frame*1.5f),"real time to the end is Duration");
            Click("match-replay-skip");yield return Settle();Assert.That(player.Playing,Is.False);
            // The player's own rule, asked directly: PlayBest with autoSlow on a LongestRally selection activates nothing.
            Assert.That(player.PlayBest(ReplayPlayer.NormalSpeed,true),Is.True);Assert.That(player.AutoSlowActive,Is.False,"PlayBest only activates the window for HumanWon");
            player.Cut();
        }
        // ---- b10, b11, b12: the real HUD over a real "Mejor punto" that the human won (the autopilot played it; see the header) ----
        [Serializable] private sealed class Line {public string kind,payload;}
        [Serializable] private sealed class ReplayPayload {public string matchId,kind;public int point,shots;public bool opened,skipped,slow;}
        private static readonly FieldInfo AutopilotSeen=typeof(RallyHud).GetField("autopilotSeen",BindingFlags.NonPublic|BindingFlags.Instance);
        private Line[] ReadLines()=>File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<Line>).ToArray();
        private ReplayPayload[] ReplayLines()=>ReadLines().Where(l=>l.kind=="replay").Select(l=>JsonUtility.FromJson<ReplayPayload>(l.payload)).ToArray();
        private Button Slow=>Find<Button>("match-replay-slow");
        private MusicPlayer music;
        private IEnumerator OpenPilotResult()
        {
            ReplayRecorder.Reset();ReplayRecorder.Enabled=true;ReplayRecorder.IncludeAutopilot=true;
            yield return Boot(Phones[2],false);app.Clock.Paused=false;rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            rec=app.GetComponent<ReplayRecorder>();player=app.GetComponent<ReplayPlayer>();music=app.Music;
            rec.enabled=false;player.enabled=false;now=1000;acc=0;ReplayRecorder.Now=()=>now;PointEndFreeze.Reset();PointEndFreeze.Now=()=>now;
            poses=new[]{app.Players.Human.GetComponentInChildren<RacketGreetingPose>(true),app.Players.Rival.GetComponentInChildren<RacketGreetingPose>(true)};
            foreach(var pose in poses)pose.enabled=false;
            views=new[]{app.Players.Human.GetComponentInChildren<CharacterView>(true),app.Players.Rival.GetComponentInChildren<CharacterView>(true)};
            foreach(var view in views)view.enabled=false;
            swingView=UnityEngine.Object.FindFirstObjectByType<SwingView>();Assert.That(swingView,Is.Not.Null);
            // The same real match as b13b (ZReplayAutoSlowTests): seed 3, Easy, Fondista, the autopilot plays the human.
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=25;rally.Level=AiLevel.Easy;rally.Seed=3;rally.AutoRestart=true;rally.RandomStyles=false;rally.StyleOverride=RivalStyleId.Fondista;
            Assert.That(rally.StartMatch(),Is.True,"the match must start");
            Assert.That(Until(()=>rally.Phase==RallyPhase.MatchOver),Is.True,"the match must finish");
            Assert.That(Until(()=>rally.Human.Phase==BodyPhase.Waiting&&rally.Rival.Phase==BodyPhase.Waiting,30),Is.True,"both bodies end up waiting");
            Assert.That(Until(()=>!rec.Recording,5),Is.True,"the last point's tail is closed");
            Assert.That(rec.Tally.HasSelection,Is.True);Assert.That(rec.Tally.Kind,Is.EqualTo(BestPointKind.HumanWon),"a real 'Mejor punto' the human won");
            // The reflection: from here on the HUD sees a match nobody piloted. autopilotSeen is private and only the HUD writes it; nothing in production is changed for this.
            Assert.That(AutopilotSeen,Is.Not.Null,"RallyHud.autopilotSeen exists (the reflection must not be vacuous)");
            Assert.That((bool)AutopilotSeen.GetValue(hud),Is.True,"not vacuous: the HUD had remembered the autopilot");
            // Round 3 (finding 3): with the pilot off and the field still true the HUD must keep hiding the replay. Only then is the field cleared.
            rally.Autopilot=false;
            hud.Tick(RallyHud.ResultInSeconds);app.DevTools=false;Find("dev-toggle").style.display=DisplayStyle.None;
            yield return Settle();FinishTheGreeting();yield return Settle();
            Assert.That(Find("match-result-replay-row").resolvedStyle.display,Is.EqualTo(DisplayStyle.None),"autopilot off but autopilotSeen still true: the replay row stays hidden");
            Assert.That(Shown(Find("match-result-replay")),Is.False,"and so does the button");
            AutopilotSeen.SetValue(hud,false);
            yield return Settle();
            Assert.That(Find("match-result-replay-row").resolvedStyle.display,Is.Not.EqualTo(DisplayStyle.None),"with the field cleared the row shows");
            Assert.That(Find<Button>("match-result-replay").enabledSelf,Is.True,"the HUD offers the replay of the best point");
        }
        private float Step1(){float h0=player.Head;player.Tick(Frame);scape.Tick(Frame);Refresh();return player.Head-h0;}
        private void TickUntilHead(float head){int g=0;while(player.Playing&&player.Head<head&&g++<20000){player.Tick(Frame);scape.Tick(Frame);Refresh();}}
        private void WatchToTheEnd(){for(int i=0;i<20000&&player.Playing;i++){player.Tick(Frame);scape.Tick(Frame);Refresh();}Assert.That(player.Playing,Is.False,"the replay ended");}
        private IEnumerator OpenTheReplay(){Click("match-result-replay");yield return Settle();Assert.That(player.Playing,Is.True,"the replay plays");}
        private float Settled(){for(int i=0;i<40;i++)music.Tick(.1f);return music.Volume(MusicTrack.Match);}

        // b10 (N): the sequence of 4.1 with real clicks on match-replay-slow, over a real best point with a window.
        [UnityTest] public IEnumerator Sequence_OfTheSlowButton_AgainstTheAutomaticOne()
        {
            yield return OpenPilotResult();
            yield return OpenTheReplay();
            Assert.That(player.AutoSlowActive,Is.True,"1. opens with the automatic one active (a real 'Mejor punto' has a window)");
            Assert.That(Slow.ClassListContains("sc-replay-slow--on"),Is.False,"1. and the button off");Assert.That(player.Speed,Is.EqualTo(ReplayPlayer.NormalSpeed));
            float from=player.SlowFrom,to=player.SlowTo;Assert.That(to,Is.GreaterThan(from));
            Click("match-replay-slow");yield return Settle();
            Assert.That(Slow.ClassListContains("sc-replay-slow--on"),Is.True,"2. first touch: the button on");Assert.That(player.Speed,Is.EqualTo(ReplayPlayer.SlowSpeed));Assert.That(player.AutoSlowActive,Is.False,"2. and the automatic one off");
            TickUntilHead(to+.2f);Assert.That(player.Head,Is.GreaterThanOrEqualTo(to),"the head went past the window");
            Assert.That(Step1(),Is.EqualTo(Frame*ReplayPlayer.SlowSpeed).Within(1e-4f),"2. still at half speed after the end of the window");
            Click("match-replay-slow");yield return Settle();
            Assert.That(Slow.ClassListContains("sc-replay-slow--on"),Is.False,"3. second touch: the button off");Assert.That(player.Speed,Is.EqualTo(ReplayPlayer.NormalSpeed));
            // Skip and reopen: the automatic one is back. Then the second touch INSIDE the window gives normal speed there.
            Click("match-replay-skip");yield return Settle();Assert.That(player.Playing,Is.False);
            yield return OpenTheReplay();
            Assert.That(Slow.ClassListContains("sc-replay-slow--on"),Is.False,"5. a new replay starts with the button off");Assert.That(player.AutoSlowActive,Is.True,"5. and the automatic one acting again");
            Assert.That(player.SlowFrom,Is.EqualTo(from).Within(1e-4f));
            // Round 3 (finding 3): before touching the button, the automatic one acts again, measured with Head, with the button still off.
            TickUntilHead(from+.2f);Assert.That(player.Head,Is.InRange(from,to-.3f),"5. inside the window of the new replay");
            Assert.That(Step1(),Is.EqualTo(Frame*ReplayPlayer.SlowSpeed).Within(1e-4f),"5. the automatic one takes the head at half speed, untouched");
            Assert.That(Slow.ClassListContains("sc-replay-slow--on"),Is.False,"5. and the button is still off while it does");Assert.That(player.Speed,Is.EqualTo(ReplayPlayer.NormalSpeed));
            Click("match-replay-slow");yield return Settle();Assert.That(player.Head,Is.LessThan(to),"inside the window");
            Assert.That(Step1(),Is.EqualTo(Frame*ReplayPlayer.SlowSpeed).Within(1e-4f),"2. inside the window at half speed (first touch, before it)");
            Click("match-replay-slow");yield return Settle();
            Assert.That(Step1(),Is.EqualTo(Frame*ReplayPlayer.NormalSpeed).Within(1e-4f),"3. second touch inside the window: normal speed even there");
            Assert.That(player.AutoSlowActive,Is.False,"and the automatic one does not come back in this replay");
            WatchToTheEnd();
        }

        // b11 (G, precondition N): the metric. The precondition (the head crossed the window at half speed) fails before the HUD is wired; the rest holds today.
        [UnityTest] public IEnumerator Metric_SlowIsOnlyTheButton_AndTheCloseAddsExactlyOneLine()
        {
            yield return OpenPilotResult();
            Assert.That(ReplayLines().Length,Is.EqualTo(0),"no replay line before opening");
            yield return OpenTheReplay();
            float from=player.SlowFrom,to=player.SlowTo;Assert.That(float.IsNaN(from)||float.IsNaN(to),Is.False,"precondition: the replay of the HUD has a window");
            TickUntilHead(from+.1f);Assert.That(Step1(),Is.EqualTo(Frame*ReplayPlayer.SlowSpeed).Within(1e-4f),"precondition: inside the window at half speed");
            TickUntilHead(to+.1f);Assert.That(player.Head,Is.GreaterThanOrEqualTo(to),"precondition: the head crossed the window");
            Assert.That(ReplayLines().Length,Is.EqualTo(0),"without touching the button there is no line before the close");
            WatchToTheEnd();yield return Settle();
            var raw=ReadLines().Where(l=>l.kind=="replay").ToArray();Assert.That(raw.Length,Is.EqualTo(1),"the close adds exactly one line");
            // Round 3 (finding 4): the whole payload, with its seven keys in their order, and the match id the line points at (the last match-start of the metrics).
            var all=ReadLines();int start=Array.FindLastIndex(all,l=>l.kind=="match-start");Assert.That(start,Is.GreaterThanOrEqualTo(0),"precondition: the metrics hold the match's start line");
            string matchId=JsonUtility.FromJson<ReplayPayload>(all[start].payload).matchId;Assert.That(matchId,Is.Not.Empty);
            string expected="{\"matchId\":\""+matchId+"\",\"kind\":\"best\",\"point\":"+rec.Tally.PointNumber+",\"shots\":"+rec.Tally.Shots+",\"opened\":true,\"skipped\":false,\"slow\":false}";
            Assert.That(raw[0].payload,Is.EqualTo(expected),"seen to the end, button never touched: the same seven keys as today, slow=false although the automatic one acted");
            yield return OpenTheReplay();Click("match-replay-slow");yield return Settle();WatchToTheEnd();yield return Settle();
            raw=ReadLines().Where(l=>l.kind=="replay").ToArray();Assert.That(raw.Length,Is.EqualTo(2));
            Assert.That(raw[1].payload,Is.EqualTo(expected.Replace("\"slow\":false","\"slow\":true")),"touching the button: slow=true, nothing else changes");
        }

        // b12 (G, precondition N): the music. Same precondition as b11. Round 3 (finding 4): measured before the window too, and with the music and the head moving together across both edges, so
        // a dip that only lasts a few frames would show; the settled values are read with the head still, as before.
        private float lowest,highest;
        private void TickBoth(){player.Tick(Frame);scape.Tick(Frame);music.Tick(Frame);Refresh();float v=music.Volume(MusicTrack.Match);if(v<lowest)lowest=v;if(v>highest)highest=v;}
        private void BothUntilHead(float head){int g=0;while(player.Playing&&player.Head<head&&g++<20000)TickBoth();}
        [UnityTest] public IEnumerator Music_StaysAtTheReplayDuck_AcrossTheWindow_AndComesBack()
        {
            yield return OpenPilotResult();
            float full=Settled();Assert.That(music.Sounding(MusicTrack.Match),Is.True,"not vacuous: the match music is playing under the result");Assert.That(full,Is.GreaterThan(0f));
            yield return OpenTheReplay();
            float from=player.SlowFrom,to=player.SlowTo;Assert.That(float.IsNaN(from)||float.IsNaN(to),Is.False,"precondition: the replay of the HUD has a window");
            float duck=full*MusicPlayer.ReplayDuck;
            float beforeWindow=Settled();Assert.That(beforeWindow,Is.EqualTo(duck).Within(1e-3f),"before the window, with the head still, the music is already at ReplayDuck");
            lowest=float.MaxValue;highest=float.MinValue;
            BothUntilHead(from-.3f);Assert.That(player.Head,Is.LessThan(from),"the head is just before the window");
            BothUntilHead(from+.1f);
            float h0=player.Head;TickBoth();Assert.That(player.Head-h0,Is.EqualTo(Frame*ReplayPlayer.SlowSpeed).Within(1e-4f),"precondition: inside the window at half speed");
            float inside=Settled();
            BothUntilHead(to+.1f);Assert.That(player.Head,Is.GreaterThanOrEqualTo(to),"precondition: the head crossed the window");
            Assert.That(lowest,Is.GreaterThanOrEqualTo(duck-1e-3f),"no dip below ReplayDuck while the music and the head cross both edges");Assert.That(highest,Is.LessThanOrEqualTo(duck+1e-3f),"and no rise either");
            float after=Settled();
            Assert.That(inside,Is.EqualTo(duck).Within(1e-3f),"inside the window the music is at ReplayDuck");
            Assert.That(after,Is.EqualTo(inside).Within(1e-3f),"crossing the window does not lower it further");
            WatchToTheEnd();yield return Settle();
            Assert.That(Settled(),Is.EqualTo(full).Within(1e-3f),"back to where it was when the replay ends");
        }
    }
}
