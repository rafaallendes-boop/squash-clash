using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Capture
{
    // The three camera angles of the best-point replay (spec 2026-12-21-psa-replay-angles, sections 5 and 6), at 375x667 (SE) and 402x874 (16 Pro) on the Show Court:
    // an autopilot match is recorded (the recorder is told to keep it), the replay of its best point is opened from the result card and seeked to the middle of
    // the first shot of each angle. Every PNG carries the replay's tag with the camera line. Not a regression test:
    // scripts/capture.sh replay-angles <dir> SquashClash.Capture.ZDeviceCapture.ReplayAngleLooks   (writes <dir>/replay-angles/*.png)
    public sealed partial class ZDeviceCapture
    {
        private static Action replayAnglesRestore;
        // Runs after every ZDeviceCapture test and acts only when ReplayAngleLooks left its settings to put back.
        [TearDown]
        public void RestoreReplayAngleLooks()
        {
            var restore=replayAnglesRestore;replayAnglesRestore=null;
            restore?.Invoke();
        }

        // Two autopilot matches are played frame by frame: far more than NUnit's default 180 s.
        [UnityTest, Timeout(2400000)]
        public IEnumerator ReplayAngleLooks()
        {
            string baseDir=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR")??Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Logs","art");
            directory=Path.Combine(baseDir,Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET")??"replay-angles");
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
            bool oldGreeting=RacketGreetingPose.Enabled,oldRecorder=ReplayRecorder.Enabled,oldPilot=ReplayRecorder.IncludeAutopilot;
            var oldNow=ReplayRecorder.Now;
            // The editor's PlayerPrefs are shared by every worktree of the project: they come back in the TearDown even when an assertion fails.
            replayAnglesRestore=()=>
            {
                setupOn=false;
                Time.captureDeltaTime=oldDelta;
                FirstRunFlow.ResetOpenAtBoot();SafeAreaLayout.StopSimulating();
                Loc.Current=oldLanguage;VsPlate.Now=oldVs;PersonalRecords.Enabled=records;
                RacketGreetingPose.Enabled=oldGreeting;ReplayRecorder.Enabled=oldRecorder;ReplayRecorder.IncludeAutopilot=oldPilot;ReplayRecorder.Now=oldNow;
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
                    // The autopilot plays the match and the recorder keeps its best point (a test seam of the editor); no racket greeting to wait for.
                    RacketGreetingPose.Enabled=false;ReplayRecorder.Enabled=true;ReplayRecorder.IncludeAutopilot=true;
                    setupOn=false;yield return Boot();
                    Loc.Current=Language.Spanish;
                    var recorder=app.GetComponent<ReplayRecorder>();var player=app.GetComponent<ReplayPlayer>();
                    rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
                    Click("menu-play");vs+=RallyText.VsInSeconds+.01;hud.CloseVsPlateByTouch(root.worldBound.center);
                    int perFrame=Mathf.Max(1,Mathf.RoundToInt(1f/60f/(float)StepReal));
                    for(int i=0;i<40000&&rally.Phase!=RallyPhase.MatchOver;i++){Step(perFrame);yield return null;}
                    Assert.That(rally.Phase,Is.EqualTo(RallyPhase.MatchOver),"the autopilot's match ends");
                    for(int i=0;i<300&&recorder.Recording;i++){Step(1);yield return null;}
                    Assert.That(recorder.Recording,Is.False,"the last point's tail is closed");
                    Assert.That(recorder.Best,Is.Not.Null,"the recorder kept a best point");
                    Debug.Log("[SquashClash] replay-angles best point: "+recorder.Best.Count+" frames, "+recorder.Best.Duration+" s, "+recorder.Best.EventCount+" events");
                    // The Demo is switched off for the result card and the HUD forgets it, so the card offers the replay (the autopilot's own matches never do).
                    rally.Autopilot=false;
                    typeof(RallyHud).GetField("autopilotSeen",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(hud,false);
                    hud.Tick(RallyHud.ResultInSeconds);
                    yield return null;yield return null;yield return null;
                    var open=root.Q<Button>("match-result-replay");
                    Assert.That(open,Is.Not.Null,"the card has the replay button");Assert.That(open.enabledSelf,Is.True,"the button is ready");
                    player.enabled=false;
                    Click("match-result-replay");yield return null;yield return null;
                    Assert.That(player.Playing,Is.True,"the replay plays");
                    var plan=player.Director.Plan;
                    var log=new List<string>();
                    for(int i=0;i<plan.Count;i++)log.Add(plan.Shot(i).Angle+" ["+plan.Shot(i).From.ToString("0.00")+","+plan.Shot(i).To.ToString("0.00")+")");
                    Debug.Log("[SquashClash] replay-angles plan on "+phone.Name+": "+string.Join("; ",log));
                    var captured=new HashSet<ReplayAngle>();
                    for(int i=0;i<plan.Count;i++)
                    {
                        var shot=plan.Shot(i);
                        if(!captured.Add(shot.Angle))continue;
                        float at=(shot.From+shot.To)*.5f;
                        for(int k=0;k<20000&&player.Playing&&player.Head<at;k++){player.Tick(1f/60f);yield return null;}
                        Assert.That(player.Playing,Is.True,"the replay is still playing at "+at);
                        Assert.That(player.Angle,Is.EqualTo(shot.Angle),"the angle on the air");
                        for(int k=0;k<14;k++)yield return null; // the camera name fades in over 0.18 s
                        yield return Shoot("replay-"+shot.Angle.ToString().ToLowerInvariant());
                    }
                    Assert.That(captured.Count,Is.EqualTo(3),"the best point has all three angles (got "+string.Join(", ",captured)+")");
                    player.Cut();yield return null;
                    yield return Shutdown();
                }
                Assert.That(written.Count,Is.EqualTo(ShowPhones.Length*3));
                foreach(string file in written)Assert.That(new FileInfo(file).Length,Is.GreaterThan(2000),file);
            }
            finally{RestoreReplayAngleLooks();}
        }
    }
}
