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
#if UNITY_EDITOR
using SquashClash.Core.Players;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Players;
using UnityEditor.Media;
using UnityEngine.UIElements;
using PlayerId = SquashClash.Core.Rally.PlayerId;
#endif
namespace SquashClash.Capture
{
    // «Camino a Los Ángeles» (RAL-209): the sixteen-stage list where it opens (start, chapter III, final, champion), the restart question and the
    // posters of chapter III, at 375x667 (SE) and 402x874 (16 Pro), in Spanish and English.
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
            phone.Scale = 1;
            index = 0;
            written.Clear();
            Assert.That((phone.Width / phone.Scale, phone.Height / phone.Scale), Is.EqualTo((1206, 2622)));
            yield return CaptureHighlights();
            Assert.That(written.Count, Is.EqualTo(20));
            foreach (var file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
            Assert.That(new FileInfo(Path.Combine(directory, "career.mp4")).Length, Is.GreaterThan(2000));
        }

        // scripts/capture.sh camino-carrera-r3 "$PWD/Recordings" ZDeviceCapture.CareerHighlights
        private IEnumerator CaptureHighlights()
        {
            directory = Path.Combine(Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR") ?? "Recordings",
                Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET") ?? "camino-carrera");
            Directory.CreateDirectory(directory);
            var strings = new[] { CareerProgress.Key, PlayerSelection.PublicPreferenceKey, "sc.review.progress" }
                .ToDictionary(k => k, k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : null);
            var integers = FirstMatchHints.AllKeys().Concat(new[] { FirstRunFlow.TutorialSeenKey, FirstRunFlow.LevelKey,
                FirstRunFlow.RivalMatchesKey, FirstRunFlow.ReceivingPracticeSeenKey, "sc.firstRun.guidedRally", MatchSetup.Key })
                .ToDictionary(k => k, k => PlayerPrefs.HasKey(k) ? (int?)PlayerPrefs.GetInt(k) : null);
            var language = Loc.Current;
            var records = PersonalRecords.Enabled;
            var delta = Time.captureDeltaTime;
            const int fps = 30, width = 804, height = 1748;
            var video = new VideoTrackAttributes
            {
                width = width, height = height, frameRate = new MediaRational(fps), includeAlpha = false
            };
            using var writer = new MediaEncoder(Path.Combine(directory, "career.mp4"), video);
            var pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var small = RenderTexture.GetTemporary(width, height);
            IEnumerator Clip(int frames, bool play = false)
            {
                foreach (var id in new[] { "capture-island", "capture-home" }) root.Q(id)?.BringToFront();
                double elapsed = 0;
                for (int i = 0; i < frames; i++)
                {
                    if (play)
                    {
                        elapsed += 1d / fps;
                        while (elapsed >= StepReal) { Step(1); elapsed -= StepReal; }
                    }
                    yield return null;
                    var previous = RenderTexture.active;
                    Graphics.Blit(target, small);
                    RenderTexture.active = small;
                    pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    RenderTexture.active = previous;
                    Assert.That(writer.AddFrame(pixels), Is.True);
                }
            }

            SceneManager.sceneLoaded += SelectCareerLanguage;
            try
            {
                PersonalRecords.Enabled = false;
                Time.captureDeltaTime = 1f / fps;
                foreach (var key in integers.Keys) PlayerPrefs.DeleteKey(key);
                PlayerPrefs.DeleteKey("sc.review.progress");
                PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.ReferenceId);
                PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
                GuidedRallyProgress.Complete(null);
                PlayerPrefs.SetInt(FirstMatchHints.WindowKey, 8);
                foreach (var locale in new[] { Language.English, Language.Spanish })
                foreach (int n in new[] { 3, 4, 7, 8, 11, 12, 15, 16 })
                {
                    careerLanguage = locale;
                    string tag = locale == Language.Spanish ? "es" : "en";
                    var stage = CareerLadder.Stages[n - 1];
                    // Open bosses and the semifinal from old saves (spec 2026-12-21-camino-los-angeles-expansion, §4), the rest from a current run.
                    string save = n == 4 ? "1:2" : n == 8 ? "2:11111000" : n == 15 ? "3:11111111100" : n == 16 ? "2:11111110"
                        : "4:" + new string('1', n - 1).PadRight(16, '0');
                    PlayerPrefs.SetString(CareerProgress.Key, save);
                    yield return Boot();
                    Click("menu-career");
                    yield return Frames(4);
                    Assert.That(Loc.Current, Is.EqualTo(locale));
                    Assert.That(CareerProgress.Load().NextStage, Is.EqualTo(n - 1));
                    Assert.That(PlayerPrefs.GetString(CareerProgress.Key), Is.EqualTo(save));
                    if (n == 7) yield return Shoot(tag + "-list");
                    Click("career-stage-" + n);
                    yield return null;
                    if (locale == Language.Spanish) yield return Clip(stage.IsMiniBoss ? 30 : 60);
                    else yield return Frames(30);
                    Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.CareerPoster));
                    Assert.That(root.Q<Label>("career-boss-name").text, Is.EqualTo(stage.Rival));
                    Assert.That(root.Q<Label>("career-quote").text, Is.EqualTo(Loc.Get("career.quote." + n, locale)));
                    yield return Shoot(tag + "-stage-" + n);
                    if (stage.IsMiniBoss)
                    {
                        for (int i = 0; i < 2 * fps && flow.Screen == FirstRunScreen.CareerPoster; i++) yield return null;
                        Assert.That(flow.CareerStagePlaying, Is.EqualTo(n - 1));
                        Assert.That(rally.Match.BestOfThree, Is.False);
                    }
                    if (n != 16 || locale == Language.English) yield return Shutdown();
                }

                // Let the real poster expire. Stage a deciding game via the same score API as CareerShots.
                for (int i = 0; i < 3 * fps && flow.Screen == FirstRunScreen.CareerPoster; i++) yield return null;
                Assert.That(flow.CareerStagePlaying, Is.EqualTo(15));
                var score = rally.Match;
                Assert.That(score.BestOfThree, Is.True);
                foreach (var winner in new[] { PlayerId.Rival, PlayerId.Human })
                    for (int i = 0; i < score.Target; i++) score.PointWon(winner);
                for (int i = 0; i < 2; i++) score.PointWon(PlayerId.Rival);
                for (int i = 0; i < 3; i++) score.PointWon(PlayerId.Human);
                yield return Clip(24, true);
                Assert.That(root.Q<Label>("career-series-score").text, Is.EqualTo(Loc.Format("career.series", 1, 1)));
                yield return Shoot("final");
                yield return Clip(21, true);
                FinishMatchForHuman();
                yield return null;
                yield return Clip(75);
                Assert.That((score.HumanGames, score.RivalGames), Is.EqualTo((2, 1)));
                Assert.That(CareerProgress.Load().Won, Is.EqualTo(16));
                Assert.That(PlayerPrefs.GetString(CareerProgress.Key), Is.EqualTo("4:1111111111111111"));
                Assert.That(root.Q("career-trophy"), Is.Not.Null);
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.CareerPoster));
                yield return Shoot("copa");
                yield return Shutdown();
            }
            finally
            {
                SceneManager.sceneLoaded -= SelectCareerLanguage;
                Time.captureDeltaTime = delta;
                RenderTexture.ReleaseTemporary(small);
                UnityEngine.Object.Destroy(pixels);
                FirstRunFlow.ResetOpenAtBoot();
                SafeAreaLayout.StopSimulating();
                Loc.Current = language;
                PersonalRecords.Enabled = records;
                foreach (var pair in strings)
                    if (pair.Value == null) PlayerPrefs.DeleteKey(pair.Key); else PlayerPrefs.SetString(pair.Key, pair.Value);
                foreach (var pair in integers)
                    if (!pair.Value.HasValue) PlayerPrefs.DeleteKey(pair.Key); else PlayerPrefs.SetInt(pair.Key, pair.Value.Value);
                PlayerPrefs.Save();
            }
        }
#endif
        private Language careerLanguage;
        private void SelectCareerLanguage(Scene scene,LoadSceneMode mode){if(scene.name=="Main")Loc.Current=careerLanguage;}
        private static string[] CareerKeys()=>new[]{CareerProgress.Key,"sc.firstRun.guidedRally",FirstRunFlow.ReceivingPracticeSeenKey,FirstRunFlow.RivalMatchesKey,FirstRunFlow.LevelKey,FirstRunFlow.TutorialSeenKey,"sc.firstRun.sound","sc.music","sc.hand"}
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
            var extra = new[] { "sc.review.progress", SquashClash.Runtime.Titan.TitanProfile.Key, SquashClash.Runtime.Titan.TitanProfile.BrokenKey }
                .ToDictionary(k => k, k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : null);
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
                foreach(var k in extra.Keys) PlayerPrefs.DeleteKey(k);
                foreach(var each in CareerPhones)
                foreach(var language in new[]{Language.Spanish,Language.English})
                {
                    phone=each;careerLanguage=language;index=0;
                    string tag=language==Language.English?"en":"es";
                    // RAL-209 (spec 2026-12-21-camino-los-angeles-expansion, §6 criterion 10). 1. The list where it opens: the start, chapter III
                    // open, the final open and the champion; then the restart question.
                    foreach(var (won,shot) in new[]{(0,"list-start"),(8,"list-california"),(15,"list-final"),(16,"list-champion")})
                    {
                        foreach(var key in keys)PlayerPrefs.DeleteKey(key);
                        GuidedRallyProgress.Complete(null);
                        if(won>0)PlayerPrefs.SetString(CareerProgress.Key,"4:"+new string('1',won).PadRight(16,'0'));
                        PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
                        yield return Boot();
                        Click("menu-career");yield return Frames(6);
                        Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Career));
                        Assert.That(root.Q<Label>("career-progress").text,Is.EqualTo(won+"/"+(WorldTourCatalog.Default.Stages.Count*3)));
                        yield return Shoot(tag+"-"+shot);
                        if(won==0)
                        {
                            rally.SetNewServe(false);
                            Click("career-stage-1");
                            yield return Frames(5);
                            Assert.That(flow.CareerStagePlaying, Is.Zero);
                            // Stage the score and its tracked run together. Leave the technical cup to chase.
                            for (int point = 0; point < rally.Match.Target; point++)
                                hud.PointStreak.OnPoint(PlayerId.Human);
                            FinishMatchForHuman();
                            yield return Frames(15);
                            yield return Shoot(tag+"-result");
                        }
                        if(won==8){Click("career-restart");yield return Frames(6);yield return Shoot(tag+"-missing-cups");}
                        yield return Shutdown();
                    }
                    // 2. The posters of chapter III's mini-boss and boss.
                    foreach(int n in new[]{11,12})
                    {
                        foreach(var key in keys)PlayerPrefs.DeleteKey(key);
                        PlayerPrefs.SetString(CareerProgress.Key,"4:"+new string('1',n-1).PadRight(16,'0'));PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
                        GuidedRallyProgress.Complete(null);
                        yield return Boot();rally.SetNewServe(false);
                        Click("menu-career");yield return Frames(4);Click("career-stage-"+n);yield return Frames(24);
                        Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.CareerPoster));
                        Assert.That(root.Q<Label>("career-boss-name").text,Is.EqualTo(CareerLadder.Stages[n-1].Rival));
                        yield return Shoot(tag+"-poster-"+n);
                        yield return Shutdown();
                    }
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
                foreach (var pair in extra)
                    if(pair.Value==null) PlayerPrefs.DeleteKey(pair.Key); else PlayerPrefs.SetString(pair.Key,pair.Value);
                if(player.Length==0)PlayerPrefs.DeleteKey(SquashClash.Runtime.Players.PlayerSelection.PublicPreferenceKey);
                else PlayerPrefs.SetString(SquashClash.Runtime.Players.PlayerSelection.PublicPreferenceKey,player);
                PlayerPrefs.Save();
            }
            Assert.That(written.Count,Is.EqualTo(CareerPhones.Length*2*8));
            foreach(var path in written)Assert.That(new FileInfo(path).Length,Is.GreaterThan(2000),path);
            Debug.Log("[SquashClash] career capture set="+set+" files="+written.Count+" dir="+directory);
        }
    }
}
