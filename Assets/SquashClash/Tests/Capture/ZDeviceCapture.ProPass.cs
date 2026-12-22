using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Capture
{
    // «Pase Pro 3D» + Show Court (spec 2026-12-21-pase-pro-3d-show-court, sections 5 and 6), at 375x667 (SE) and 402x874 (16 Pro): serve, rally, the finish of a
    // forehand and of a backhand, the point-end reaction and the court-level replay on the Show Court, and the same rally frame on the other three courts.
    // The views are ticked by hand with the fixed step of the simulation (never the real time of the machine), so the set taken before a change and the one
    // taken after it show the same frames. Not a regression test:
    // scripts/capture.sh <set> <dir> SquashClash.Capture.ZDeviceCapture.ProPassLooks   (writes <dir>/<set>/*.png)
    public sealed partial class ZDeviceCapture
    {
        private static Action proPassRestore;
        // Runs after every ZDeviceCapture test and acts only when ProPassLooks left its settings to put back.
        [TearDown]
        public void RestoreProPassLooks()
        {
            var restore=proPassRestore;proPassRestore=null;
            restore?.Invoke();
        }

        private SwingView proSwing;private StrokeFx proFx;private CharacterView[] proViews;private PointReactionPose[] proPoses;private ReplayRecorder proRecorder;
        private double proNow;private int proPerFrame;
        // One drawn frame at 60 fps of simulated time: the game steps, then the views, in the order the app runs them.
        private void ProFrame()
        {
            float dt=(float)(proPerFrame*StepReal);
            Step(proPerFrame);proNow+=dt;
            proSwing.Tick(dt);proFx.Tick(dt);
            if(!PointEndFreeze.Active)foreach(var view in proViews)view.Animate(dt);
            foreach(var pose in proPoses)pose.Apply();
            proRecorder.Tick(dt);
        }
        private IEnumerator ProUntil(Func<bool> done,int frames,string what)
        {
            bool found=false;
            for(int i=0;i<frames&&!found;i++){ProFrame();found=done();if(found||i%4==0)yield return null;}
            Assert.That(found,Is.True,what);
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator ProPassLooks()
        {
            string baseDir=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR")??Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Logs","art");
            directory=Path.Combine(baseDir,Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET")??"pro-pass");
            Directory.CreateDirectory(directory);
            written.Clear();
            var keys=new List<string>(FirstMatchHints.AllKeys()){
                FirstRunFlow.TutorialSeenKey,FirstRunFlow.LevelKey,FirstRunFlow.RivalMatchesKey,FirstRunFlow.ReceivingPracticeSeenKey,
                LanguageSettings.Key,"sc.firstRun.guidedRally",MatchSetup.Key
            };
            var previous=keys.ConvertAll(key=>PlayerPrefs.HasKey(key)?(int?)PlayerPrefs.GetInt(key):null);
            var textKeys=new[]{PlayerSelection.PublicPreferenceKey,CareerProgress.Key,CourtChoice.Key};
            var previousText=Array.ConvertAll(textKeys,key=>PlayerPrefs.HasKey(key)?PlayerPrefs.GetString(key):null);
            var oldVs=VsPlate.Now;var oldLanguage=Loc.Current;bool records=PersonalRecords.Enabled;float oldDelta=Time.captureDeltaTime;
            bool oldGreeting=RacketGreetingPose.Enabled,oldRecorder=ReplayRecorder.Enabled,oldPilot=ReplayRecorder.IncludeAutopilot;var oldReplayNow=ReplayRecorder.Now;
            // The editor's PlayerPrefs are shared by every worktree of the project: they come back in the TearDown even when an assertion fails.
            proPassRestore=()=>
            {
                setupOn=false;
                Time.captureDeltaTime=oldDelta;PointEndFreeze.Reset();
                FirstRunFlow.ResetOpenAtBoot();SafeAreaLayout.StopSimulating();
                Loc.Current=oldLanguage;VsPlate.Now=oldVs;PersonalRecords.Enabled=records;
                RacketGreetingPose.Enabled=oldGreeting;ReplayRecorder.Enabled=oldRecorder;ReplayRecorder.IncludeAutopilot=oldPilot;ReplayRecorder.Now=oldReplayNow;
                for(int i=0;i<keys.Count;i++){if(previous[i].HasValue)PlayerPrefs.SetInt(keys[i],previous[i].Value);else PlayerPrefs.DeleteKey(keys[i]);}
                for(int i=0;i<textKeys.Length;i++){if(previousText[i]==null)PlayerPrefs.DeleteKey(textKeys[i]);else PlayerPrefs.SetString(textKeys[i],previousText[i]);}
                PlayerPrefs.Save();
            };
            PersonalRecords.Enabled=false;
            try
            {
                Time.captureDeltaTime=1f/60f;
                foreach(var each in ShowPhones)
                {
                    phone=each;index=0;
                    foreach(string key in keys)PlayerPrefs.DeleteKey(key);
                    PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey,1);GuidedRallyProgress.Skip(null);
                    PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey,PlayerCatalog.ReferenceId);
                    CareerProgress.Save(new CareerLadder());CourtChoice.Set(CourtThemeId.Show);
                    double vs=0;VsPlate.Now=()=>vs;
                    RacketGreetingPose.Enabled=false;ReplayRecorder.Enabled=true;ReplayRecorder.IncludeAutopilot=true;
                    setupOn=false;yield return Boot();
                    Loc.Current=Language.Spanish;
                    proSwing=app.GetComponent<SwingView>();proFx=app.GetComponent<StrokeFx>();proRecorder=app.GetComponent<ReplayRecorder>();
                    proViews=new[]{app.Players.Human.GetComponentInChildren<CharacterView>(true),app.Players.Rival.GetComponentInChildren<CharacterView>(true)};
                    proPoses=new[]{app.Players.Human.GetComponentInChildren<PointReactionPose>(true),app.Players.Rival.GetComponentInChildren<PointReactionPose>(true)};
                    proSwing.enabled=proFx.enabled=proRecorder.enabled=false;
                    foreach(var view in proViews)view.enabled=false;
                    foreach(var pose in proPoses)pose.enabled=false;
                    proPerFrame=Mathf.Max(1,Mathf.RoundToInt(1f/60f/(float)StepReal));
                    proNow=1000;PointEndFreeze.Now=()=>proNow;ReplayRecorder.Now=()=>proNow;
                    rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
                    Click("menu-play");vs+=RallyText.VsInSeconds+.01;hud.CloseVsPlateByTouch(root.worldBound.center);
                    Assert.That(app.ActiveCourtTheme,Is.EqualTo(CourtThemeId.Show));
                    var human=proViews[0];
                    for(int i=0;i<16;i++)ProFrame();
                    yield return Shoot("saque");
                    for(int i=0;i<60;i++)ProFrame();
                    yield return Shoot("peloteo");
                    // The same frame on the other courts.
                    foreach(var other in new[]{CourtThemeId.Barrio,CourtThemeId.Cobre,CourtThemeId.Noche})
                    {
                        app.SetCourtTheme(other);yield return null;
                        yield return Shoot("peloteo-"+CourtThemes.Key(other));
                    }
                    app.SetCourtTheme(CourtThemeId.Show);yield return null;
                    // 0.35 s after a delivered contact: the end of the follow-through, on each side of the body.
                    bool forehand=false,backhand=false;float since=-1;var phaseBefore=proSwing.Phase;
                    for(int i=0;i<18000&&!(forehand&&backhand);i++)
                    {
                        ProFrame();
                        float dt=(float)(proPerFrame*StepReal);
                        if(proSwing.Phase==SwingPhase.Impact&&phaseBefore!=SwingPhase.Impact)since=0;else if(since>=0)since+=dt;
                        phaseBefore=proSwing.Phase;
                        if(since>=.35f&&proSwing.Phase==SwingPhase.Impact&&human.StrokePower>.4f)
                        {
                            // The reference player is right-handed: a contact on -x is a forehand (AX-1).
                            bool own=human.RacketSign<0;since=-1;
                            if(own?forehand:backhand)continue;
                            if(own)forehand=true;else backhand=true;
                            Debug.Log($"PRO-PASS {(own?"forehand":"backhand")} twist {human.Follow.Twist:F2} power {human.StrokePower:F2} shape {human.Shape}");
                            yield return Shoot(own?"remate-derecha":"remate-reves");
                        }
                        if(i%8==0)yield return null;
                    }
                    Assert.That(forehand&&backhand,Is.True,"a full stroke on each side of the body");
                    // Both players in the middle of the point-end reaction.
                    yield return ProUntil(()=>rally.Phase==RallyPhase.PointOver&&proPoses[0].Weight>=.99f&&proPoses[1].Weight>=.99f,36000,"both figures react to the end of a point");
                    yield return Shoot("celebracion");
                    // The court-level seat of the replay: the first kept point that has one.
                    var player=app.GetComponent<ReplayPlayer>();bool level=false;
                    for(int point=0;point<12&&!level;point++)
                    {
                        yield return ProUntil(()=>rally.Phase==RallyPhase.PointOver&&!proRecorder.Recording&&proRecorder.Best!=null&&proRecorder.Best.Count>1,36000,"a kept point");
                        player.enabled=false;
                        Assert.That(player.PlayBest(),Is.True,"the replay plays");
                        var plan=player.Director.Plan;
                        for(int i=0;i<plan.Count&&!level;i++)
                        {
                            var shot=plan.Shot(i);
                            if(shot.Angle!=ReplayAngle.CourtLevel)continue;
                            float at=(shot.From+shot.To)*.5f;
                            for(int k=0;k<20000&&player.Playing&&player.Head<at;k++)player.Tick(1f/60f);
                            Assert.That(player.Playing,Is.True,"the replay is still playing at "+at);
                            for(int k=0;k<14;k++)yield return null;
                            yield return Shoot("repeticion-a-ras");
                            level=true;
                        }
                        player.Cut();yield return null;
                        if(!level)yield return ProUntil(()=>rally.Phase!=RallyPhase.PointOver,3600,"the next point begins");
                    }
                    Assert.That(level,Is.True,"a kept point with a court-level shot");
                    yield return Shutdown();
                }
                Assert.That(written.Count,Is.EqualTo(ShowPhones.Length*9));
                foreach(string file in written)Assert.That(new FileInfo(file).Length,Is.GreaterThan(2000),file);
            }
            finally{RestoreProPassLooks();}
        }
    }
}
