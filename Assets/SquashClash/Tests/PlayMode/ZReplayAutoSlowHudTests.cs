using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // Replay PR 6 (spec 2026-12-07-repeticion-pr6-camara-lenta-automatica, section 6, "PlayMode, con el HUD", b13a): the harness of ZReplayButtonTests (copied, not edited):
    // a real match with seed 9 whose best point is the longest rally. The HUD tests that need a "Mejor punto" with a stroke of the human (b10, b11, b12) are NOT here:
    // the harness cannot give one (the human does not strike, and the HUD hides the button for the autopilot), so spec P13 stops there and asks.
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
    }
}
