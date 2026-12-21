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
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Capture
{
    // The Show Court, the white ball trail, the racket trail and the players' blob shadow (spec 2026-12-21-show-court-trails-shadows, section 7),
    // at 375x667 (SE) and 402x874 (16 Pro): a rally, a fast swing, the grand final, the Barrio court for the trail on a light wall, «Cancha» in
    // Ajustes in both languages and the fourth card of «Prepara el partido». Not a regression test:
    // scripts/capture.sh show-court <dir> SquashClash.Capture.ZDeviceCapture.ShowCourtLooks   (writes <dir>/show-court/*.png)
    public sealed partial class ZDeviceCapture
    {
        private static readonly Phone[] ShowPhones=
        {
            new Phone("se-375x667",750,1334,0,0,1,false),
            new Phone("pro-402x874",1206,2622,186,102,1,true)
        };

        // Plays on until the ball's trail is long on screen (more than a sixteenth of its height; its duration is aids.trailSeconds, untouched), so the capture shows it whole and not foreshortened.
        private IEnumerator UntilTheTrailIsLong()
        {
            LineRenderer trail=null;
            foreach(var line in UnityEngine.Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None))if(line.name=="Ball trail")trail=line;
            Assert.That(trail,Is.Not.Null,"the ball trail");
            float Length()
            {
                float sum=0;
                for(int k=1;k<trail.positionCount;k++)sum+=Vector2.Distance(camera.WorldToScreenPoint(trail.GetPosition(k)),camera.WorldToScreenPoint(trail.GetPosition(k-1)));
                return sum;
            }
            bool found=false;float longest=0;
            for(int i=0;i<6000&&!found;i++)
            {
                Step(1);yield return null;
                float length=trail.enabled&&trail.positionCount>3?Length():0;longest=Mathf.Max(longest,length);
                found=length>phone.Height/16f;
            }
            Debug.Log("[SquashClash] show-court trail on screen: longest="+longest+"px of "+phone.Height);
            Assert.That(found,Is.True,"a long ball trail on screen");
        }

        private static Action showCourtRestore;
        // Runs after every ZDeviceCapture test and acts only when ShowCourtLooks left its PlayerPrefs to put back.
        [TearDown]
        public void RestoreShowCourtLooks()
        {
            var restore=showCourtRestore;showCourtRestore=null;
            restore?.Invoke();
        }

        [UnityTest]
        public IEnumerator ShowCourtLooks()
        {
            string baseDir=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR")??Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Logs","art");
            directory=Path.Combine(baseDir,Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET")??"show-court");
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
            // The editor's PlayerPrefs are shared by every worktree of the project, so they must come back even when an assertion fails inside a
            // nested iterator, where the finally below may never run (see ZCareerPrefs): RestoreShowCourtLooks puts them back in the TearDown.
            showCourtRestore=()=>
            {
                setupOn=false;
                Time.captureDeltaTime=oldDelta;
                FirstRunFlow.ResetOpenAtBoot();SafeAreaLayout.StopSimulating();
                Loc.Current=oldLanguage;VsPlate.Now=oldVs;PersonalRecords.Enabled=records;
                for(int i=0;i<keys.Count;i++){if(previous[i].HasValue)PlayerPrefs.SetInt(keys[i],previous[i].Value);else PlayerPrefs.DeleteKey(keys[i]);}
                for(int i=0;i<textKeys.Length;i++){if(previousText[i]==null)PlayerPrefs.DeleteKey(textKeys[i]);else PlayerPrefs.SetString(textKeys[i],previousText[i]);}
                PlayerPrefs.Save();
            };
            PersonalRecords.Enabled=false;
            void Fresh(int won,CourtThemeId court)
            {
                foreach(string key in keys)PlayerPrefs.DeleteKey(key);
                PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey,1);GuidedRallyProgress.Skip(null);
                PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey,PlayerCatalog.ReferenceId);
                var ladder=new CareerLadder();for(int i=0;i<won;i++)ladder.Record(i,true);CareerProgress.Save(ladder);
                CourtChoice.Set(court);
            }
            try
            {
                Time.captureDeltaTime=1f/60f;
                foreach(var each in ShowPhones)
                {
                    phone=each;index=0;
                    // A rally on the Show Court under the autopilot: serve, ball in play with its trail, then a fast swing.
                    Fresh(0,CourtThemeId.Show);
                    double vs=0;VsPlate.Now=()=>vs;
                    setupOn=false;yield return Boot();
                    Click("menu-settings");Click("settings-language-spanish");Click("settings-back");
                    rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
                    Click("menu-play");vs+=RallyText.VsInSeconds+.01;hud.CloseVsPlateByTouch(root.worldBound.center);
                    yield return Frames(16);
                    Assert.That(app.ActiveCourtTheme,Is.EqualTo(CourtThemeId.Show));
                    yield return Shoot("show-serve");
                    yield return Frames(30);
                    yield return Shoot("show-rally");
                    yield return UntilTheTrailIsLong();
                    yield return Shoot("show-trail");
                    var trails=new[]{app.Players.Human.Find("Figure/Racket trail").GetComponent<LineRenderer>(),app.Players.Rival.Find("Figure/Racket trail").GetComponent<LineRenderer>()};
                    bool swing=false;
                    for(int i=0;i<1800&&!swing;i++)
                    {
                        Step(1);if(i%2==0)yield return null;
                        foreach(var t in trails)if(t.enabled&&t.endColor.a>.3f)swing=true;
                    }
                    Assert.That(swing,Is.True,"a fast swing shows the racket trail");
                    yield return Shoot("show-swing");
                    yield return Shutdown();

                    // The grand final: stage 11 on the Show Court.
                    Fresh(10,CourtThemeId.Barrio);vs=0;
                    yield return Boot();
                    rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
                    Click("menu-career");yield return null;
                    Click("career-stage-11");yield return null;
                    if(flow.Screen==FirstRunScreen.CareerPoster)
                    {
                        var poster=root.Q("career-presentation");
                        using(var tap=ClickEvent.GetPooled()){tap.target=poster;poster.SendEvent(tap);}
                        yield return null;
                    }
                    Assert.That(flow.CareerStagePlaying,Is.EqualTo(10),"the grand final started");
                    Assert.That(app.ActiveCourtTheme,Is.EqualTo(CourtThemeId.Show));
                    vs+=RallyText.VsInSeconds+.01;hud.CloseVsPlateByTouch(root.worldBound.center);
                    yield return Frames(60);
                    yield return Shoot("final");
                    yield return Shutdown();

                    // The white trail on a light wall.
                    Fresh(0,CourtThemeId.Barrio);vs=0;
                    yield return Boot();
                    rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
                    Click("menu-play");vs+=RallyText.VsInSeconds+.01;hud.CloseVsPlateByTouch(root.worldBound.center);
                    yield return Frames(16);
                    Assert.That(app.ActiveCourtTheme,Is.EqualTo(CourtThemeId.Barrio));
                    yield return UntilTheTrailIsLong();
                    yield return Shoot("barrio-trail");
                    yield return Shutdown();

                    // «Cancha» in Ajustes, both languages, and the fourth card of «Prepara el partido».
                    Fresh(0,CourtThemeId.Show);
                    yield return Boot();
                    Click("menu-settings");Click("settings-language-spanish");yield return Frames(3);
                    yield return Shoot("settings-es");
                    Click("settings-language-english");yield return Frames(3);
                    yield return Shoot("settings-en");
                    Click("settings-language-spanish");Click("settings-back");
                    yield return Shutdown();
                    Fresh(0,CourtThemeId.Show);
                    setupOn=true;yield return Boot();
                    Click("menu-settings");Click("settings-language-spanish");Click("settings-back");
                    Click("menu-play");yield return Frames(3);
                    Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.MatchSetup));
                    yield return Shoot("setup-es");
                    setupOn=false;
                    yield return Shutdown();
                }
                Assert.That(written.Count,Is.EqualTo(ShowPhones.Length*9));
                foreach(string file in written)Assert.That(new FileInfo(file).Length,Is.GreaterThan(2000),file);
            }
            finally{RestoreShowCourtLooks();}
        }
    }
}
