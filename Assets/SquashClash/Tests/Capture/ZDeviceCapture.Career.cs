using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace SquashClash.Capture
{
    // «Camino a Los Ángeles» (13 dic): the stage list (with progress, and with the restart question open), the result card after winning a stage
    // («Siguiente etapa») and the champion's card, at 375x667 (SE) and 402x874 (16 Pro), in Spanish and English.
    // Run with SQUASH_CAPTURE_SET=<sha> scripts/capture.sh <sha> <dir> ZDeviceCapture.CareerShots.
    public sealed partial class ZDeviceCapture
    {
        private static readonly Phone[] CareerPhones=
        {
            new Phone("se-375x667",750,1334,0,0,1,false),
            new Phone("pro-402x874",1206,2622,177,102,2,true)
        };
#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator CareerHighlights()
        {
            phone = CareerPhones[1];
            Assert.That((phone.Width / phone.Scale, phone.Height / phone.Scale), Is.EqualTo((1206, 2622)));
            yield return CaptureHighlights();
            Assert.That(written.Count, Is.EqualTo(5));
            foreach (var file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
            Assert.That(new FileInfo(Path.Combine(directory, "career.mp4")).Length, Is.GreaterThan(2000));
        }

        private IEnumerator CaptureHighlights() { yield break; }
#endif
        private Language careerLanguage;
        private void SelectCareerLanguage(Scene scene,LoadSceneMode mode){if(scene.name=="Main")Loc.Current=careerLanguage;}
        private static string[] CareerKeys()=>new[]{CareerProgress.Key,FirstRunFlow.ReceivingPracticeSeenKey,FirstRunFlow.RivalMatchesKey,FirstRunFlow.LevelKey,FirstRunFlow.TutorialSeenKey,"sc.firstRun.sound","sc.music","sc.hand"}
            .Concat(PersonalRecords.AllKeys()).Concat(FirstMatchHints.AllKeys()).Distinct().ToArray();
        private void FinishMatchForHuman()
        {
            for(int i=0;i<rally.Match.Target;i++)rally.Match.PointWon(SquashClash.Core.Rally.PlayerId.Human);
            int limit=(int)(600/StepReal);
            for(int i=0;i<limit&&rally.Phase!=RallyPhase.MatchOver;i++)Step(1);
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.MatchOver),"the match must end");
            hud.Tick(RallyHud.ResultInSeconds);
        }
        [UnityTest] public IEnumerator CareerShots()
        {
            Application.targetFrameRate=60;
            string set=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET");if(string.IsNullOrEmpty(set))set="scratch";
            string dir=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR");
            if(string.IsNullOrEmpty(dir))dir=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Logs","capture");
            directory=Path.Combine(dir,set);Directory.CreateDirectory(directory);
            var keys=CareerKeys();
            // PlayerPrefs has no typed "exists" read: keep each key's raw value through its own type.
            var savedInt=keys.ToDictionary(k=>k,k=>PlayerPrefs.GetInt(k,int.MinValue));
            var savedFloat=keys.ToDictionary(k=>k,k=>PlayerPrefs.GetFloat(k,float.NaN));
            var savedText=keys.ToDictionary(k=>k,k=>k==CareerProgress.Key?PlayerPrefs.GetString(k,""):"");
            var existed=keys.ToDictionary(k=>k,k=>PlayerPrefs.HasKey(k));
            string player=PlayerPrefs.GetString(SquashClash.Runtime.Players.PlayerSelection.PublicPreferenceKey,"");
            SceneManager.sceneLoaded+=SelectCareerLanguage;
            var previousLanguage=Loc.Current;
            try
            {
                PlayerPrefs.SetString(SquashClash.Runtime.Players.PlayerSelection.PublicPreferenceKey,SquashClash.Core.Players.PlayerCatalog.ReferenceId);
                foreach(var each in CareerPhones)
                foreach(var language in new[]{Language.Spanish,Language.English})
                {
                    phone=each;careerLanguage=language;index=0;
                    string tag=each.Name+"-"+(language==Language.English?"en":"es");
                    // 1. The list with progress (4 stages won), then with the restart question open.
                    foreach(var key in keys)PlayerPrefs.DeleteKey(key);
                    PlayerPrefs.SetString(CareerProgress.Key,CareerLadder.Version+":4");PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
                    yield return Boot();
                    Click("menu-career");yield return Frames(6);yield return Shoot(tag+"-list");
                    Click("career-restart");yield return Frames(6);yield return Shoot(tag+"-list-restart-question");
                    yield return Shutdown();
                    // 2. A stage won, with the next one open: «Siguiente etapa» on the card.
                    foreach(var key in keys)PlayerPrefs.DeleteKey(key);
                    PlayerPrefs.SetString(CareerProgress.Key,CareerLadder.Version+":3");PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
                    yield return Boot();rally.SetNewServe(false);
                    Click("menu-career");yield return Frames(4);Click("career-stage-4");yield return Frames(10);
                    Assert.That(flow.CareerStagePlaying,Is.EqualTo(3));
                    FinishMatchForHuman();yield return Frames(24);yield return Shoot(tag+"-card-next-stage");
                    yield return Shutdown();
                    // 3. The final won: the champion's card.
                    foreach(var key in keys)PlayerPrefs.DeleteKey(key);
                    PlayerPrefs.SetString(CareerProgress.Key,CareerLadder.Version+":7");PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
                    yield return Boot();rally.SetNewServe(false);
                    Click("menu-career");yield return Frames(4);Click("career-stage-8");yield return Frames(10);
                    Assert.That(flow.CareerStagePlaying,Is.EqualTo(7));
                    FinishMatchForHuman();yield return Frames(24);yield return Shoot(tag+"-card-champion");
                    yield return Shutdown();
                }
            }
            finally
            {
                SceneManager.sceneLoaded-=SelectCareerLanguage;Loc.Current=previousLanguage;
                foreach(var key in keys)
                {
                    PlayerPrefs.DeleteKey(key);
                    if(!existed[key])continue;
                    if(key==CareerProgress.Key)PlayerPrefs.SetString(key,savedText[key]);
                    else if(!float.IsNaN(savedFloat[key])&&savedInt[key]==int.MinValue)PlayerPrefs.SetFloat(key,savedFloat[key]);
                    else PlayerPrefs.SetInt(key,savedInt[key]);
                }
                if(player.Length==0)PlayerPrefs.DeleteKey(SquashClash.Runtime.Players.PlayerSelection.PublicPreferenceKey);
                else PlayerPrefs.SetString(SquashClash.Runtime.Players.PlayerSelection.PublicPreferenceKey,player);
                PlayerPrefs.Save();
            }
            Assert.That(written.Count,Is.EqualTo(CareerPhones.Length*2*4));
            foreach(var path in written)Assert.That(new FileInfo(path).Length,Is.GreaterThan(2000),path);
            Debug.Log("[SquashClash] career capture set="+set+" files="+written.Count+" dir="+directory);
        }
    }
}
