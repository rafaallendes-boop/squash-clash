using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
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
namespace SquashClash.Capture
{
    // The match intro (spec 2026-12-21-match-intro-vs-psa §12.1) at 402x874 and 375x667 in both languages: the classic intro at
    // 0.40, 1.20 and 2.10 s against each of the three rival styles, and a left-handed player.
    // Not a regression test: scripts/capture.sh match-intro-<sha> Logs/art SquashClash.Capture.ZDeviceCapture.MatchIntroScreens (never versioned).
    public sealed partial class ZDeviceCapture
    {
        private const float IntroFrame = 1f / 60f;

        private void IntroTo(ref float time, float until)
        {
            while (time < until - IntroFrame / 2) { flow.TickMatchIntro(IntroFrame); time += IntroFrame; }
        }

        private int CounterFor(RivalStyleId style)
        {
            for (int i = 0; i < 200; i++)
                if (RivalStyle.FromSeed(RallyDirector.SeedFor(rally.Seed, i)) == style) return i;
            Assert.Fail("no counter for " + style);
            return 0;
        }

        // The career (§3.2): a sub-boss's «VS», and a boss's poster and «VS».
        // scripts/capture.sh match-career-<sha> Logs/art SquashClash.Capture.ZDeviceCapture.MatchIntroCareerScreens
        [UnityTest]
        public IEnumerator MatchIntroCareerScreens()
        {
            string baseDir = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR") ?? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "art");
            directory = Path.Combine(baseDir, Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET") ?? "match-career");
            Directory.CreateDirectory(directory);
            string[] intKeys = { FirstRunFlow.TutorialSeenKey, LanguageSettings.Key, FirstRunFlow.RivalMatchesKey, "sc.firstRun.guidedRally" };
            var previous = Array.ConvertAll(intKeys, key => PlayerPrefs.HasKey(key) ? (int?)PlayerPrefs.GetInt(key) : null);
            string career = PlayerPrefs.HasKey(CareerProgress.Key) ? PlayerPrefs.GetString(CareerProgress.Key) : null;
            var oldLanguage = Loc.Current;
            bool was = MatchIntroView.On;
            MatchIntroView.On = true;
            try
            {
                foreach (var each in new[] { new Phone("402x874", 1206, 2622, 186, 102, 1, true), new Phone("375x667", 1125, 2001, 0, 0, 1, false) })
                    foreach (var language in new[] { Language.Spanish, Language.English })
                    {
                        phone = each;
                        phone.Name = each.Name + (language == Language.English ? "-en" : "-es");
                        index = 0;
                        PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
                        PlayerPrefs.SetInt("sc.firstRun.guidedRally", 2);
                        var ladder = new CareerLadder();
                        for (int i = 0; i < CareerLadder.Stages.Count; i++) ladder.Record(i, true);
                        CareerProgress.Save(ladder);
                        yield return Boot();
                        Click("menu-settings");
                        Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
                        Click("settings-back");
                        flow.enabled = false;
                        foreach (int number in new[] { 3, 4, 15, 16 })
                        {
                            flow.OpenMenu(); flow.Refresh(); yield return Frames(5);
                            Click("menu-career"); flow.Refresh(); yield return Frames(5);
                            Click("career-stage-" + number); flow.Refresh(); yield return null;
                            if (flow.Screen == FirstRunScreen.CareerPoster)
                            {
                                for (int i = 0; i < 60; i++) flow.TickCareerPoster(IntroFrame);
                                yield return null;
                                yield return Shoot("etapa" + number + "-cartel");
                                for (int i = 0; i < 60; i++) flow.TickCareerPoster(IntroFrame);
                            }
                            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro));
                            yield return null; yield return null;
                            float time = 0;
                            IntroTo(ref time, 1.20f);
                            yield return null;
                            yield return Shoot("etapa" + number + "-120");
                        }
                        flow.OpenMenu(); flow.Refresh();
                        yield return Shutdown();
                    }
                foreach (string file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
            }
            finally
            {
                MatchIntroView.On = was;
                FirstRunFlow.ResetOpenAtBoot();
                SafeAreaLayout.StopSimulating();
                Loc.Current = oldLanguage;
                for (int i = 0; i < intKeys.Length; i++)
                {
                    if (previous[i].HasValue) PlayerPrefs.SetInt(intKeys[i], previous[i].Value);
                    else PlayerPrefs.DeleteKey(intKeys[i]);
                }
                if (career == null) PlayerPrefs.DeleteKey(CareerProgress.Key);
                else PlayerPrefs.SetString(CareerProgress.Key, career);
                PlayerPrefs.Save();
            }
        }

        // The celebration (§9) at 0.45, 1.20 and 2.40 s, for a win and a loss.
        // scripts/capture.sh match-celebration-<sha> Logs/art SquashClash.Capture.ZDeviceCapture.MatchCelebrationScreens
        [UnityTest]
        public IEnumerator MatchCelebrationScreens()
        {
            string baseDir = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR") ?? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "art");
            directory = Path.Combine(baseDir, Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET") ?? "match-celebration");
            Directory.CreateDirectory(directory);
            string[] intKeys = { FirstRunFlow.TutorialSeenKey, LanguageSettings.Key, FirstRunFlow.RivalMatchesKey, "sc.firstRun.guidedRally" };
            var previous = Array.ConvertAll(intKeys, key => PlayerPrefs.HasKey(key) ? (int?)PlayerPrefs.GetInt(key) : null);
            var oldLanguage = Loc.Current;
            bool was = MatchCelebrationPose.On;
            MatchCelebrationPose.On = true;
            try
            {
                foreach (var each in new[] { new Phone("402x874", 1206, 2622, 186, 102, 1, true), new Phone("375x667", 1125, 2001, 0, 0, 1, false) })
                    foreach (var language in new[] { Language.Spanish, Language.English })
                    {
                        phone = each;
                        phone.Name = each.Name + (language == Language.English ? "-en" : "-es");
                        index = 0;
                        PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
                        PlayerPrefs.SetInt("sc.firstRun.guidedRally", 2);
                        yield return Boot();
                        Click("menu-settings");
                        Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
                        Click("settings-back");
                        var celebration = app.GetComponent<MatchCelebrationPose>();
                        foreach (var winner in new[] { PlayerId.Human, PlayerId.Rival })
                        {
                            string tag = winner == PlayerId.Human ? "gana" : "pierde";
                            Click("menu-play"); flow.Refresh();
                            yield return Frames(30);
                            for (int i = 0; i < rally.Match.Target; i++) rally.Match.PointWon(winner);
                            for (int i = 0; i < 2000 && !celebration.Active; i++) yield return Frames(1);
                            Assert.That(celebration.Active, Is.True, "celebrating");
                            foreach (float at in new[] { .45f, 1.2f, 2f })
                            {
                                for (int i = 0; i < 2000 && celebration.Elapsed < at; i++) yield return Frames(1);
                                if (at >= 2f) yield return Frames(60);
                                yield return Shoot(tag + "-" + Mathf.RoundToInt(at * 100).ToString("000"));
                            }
                            flow.OpenMenu(); flow.Refresh();
                            yield return Frames(10);
                        }
                        yield return Shutdown();
                    }
                foreach (string file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
            }
            finally
            {
                MatchCelebrationPose.On = was;
                FirstRunFlow.ResetOpenAtBoot();
                SafeAreaLayout.StopSimulating();
                Loc.Current = oldLanguage;
                for (int i = 0; i < intKeys.Length; i++)
                {
                    if (previous[i].HasValue) PlayerPrefs.SetInt(intKeys[i], previous[i].Value);
                    else PlayerPrefs.DeleteKey(intKeys[i]);
                }
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator MatchIntroScreens()
        {
            string baseDir = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR") ?? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "art");
            directory = Path.Combine(baseDir, Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET") ?? "match-intro");
            Directory.CreateDirectory(directory);
            string[] intKeys = { FirstRunFlow.TutorialSeenKey, LanguageSettings.Key, FirstRunFlow.RivalMatchesKey, "sc.firstRun.guidedRally" };
            var previous = Array.ConvertAll(intKeys, key => PlayerPrefs.HasKey(key) ? (int?)PlayerPrefs.GetInt(key) : null);
            string profile = PlayerPrefs.HasKey(PlayerSelection.PublicPreferenceKey) ? PlayerPrefs.GetString(PlayerSelection.PublicPreferenceKey) : null;
            var oldLanguage = Loc.Current;
            bool wasOn = MatchIntroView.On, wasLeft = Handedness.Left;
            MatchIntroView.On = true;
            try
            {
                foreach (var each in new[] { new Phone("402x874", 1206, 2622, 186, 102, 1, true), new Phone("375x667", 1125, 2001, 0, 0, 1, false) })
                    foreach (var language in new[] { Language.Spanish, Language.English })
                    {
                        phone = each;
                        phone.Name = each.Name + (language == Language.English ? "-en" : "-es");
                        index = 0;
                        PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
                        PlayerPrefs.SetInt("sc.firstRun.guidedRally", 2);
                        PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.ReferenceId);
                        yield return Boot();
                        Click("menu-settings");
                        Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
                        Click("settings-back");
                        flow.enabled = false;
                        yield return Frames(10);
                        foreach (var (style, left) in new[] { (RivalStyleId.Completo, false), (RivalStyleId.Definidor, false),
                            (RivalStyleId.Fondista, false), (RivalStyleId.Definidor, true) })
                        {
                            Handedness.Left = left;
                            PlayerPrefs.SetInt(FirstRunFlow.RivalMatchesKey, CounterFor(style));
                            string tag = style.ToString().ToLowerInvariant() + (left ? "-zurdo" : "");
                            Click("menu-play"); flow.Refresh();
                            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro));
                            yield return null; yield return null;
                            float time = 0;
                            IntroTo(ref time, .40f);
                            yield return null;
                            yield return Shoot(tag + "-040");
                            IntroTo(ref time, 1.20f);
                            yield return Shoot(tag + "-120");
                            IntroTo(ref time, 2.00f);
                            Assert.That(rally.Active, Is.True, "launched");
                            Step(20); hud.Refresh();
                            IntroTo(ref time, 2.10f);
                            yield return Shoot(tag + "-210");
                            flow.OpenMenu(); flow.Refresh();
                            yield return Frames(10);
                        }
                        Handedness.Left = wasLeft;
                        yield return Shutdown();
                    }
                foreach (string file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
            }
            finally
            {
                MatchIntroView.On = wasOn;
                Handedness.Left = wasLeft;
                FirstRunFlow.ResetOpenAtBoot();
                SafeAreaLayout.StopSimulating();
                Loc.Current = oldLanguage;
                for (int i = 0; i < intKeys.Length; i++)
                {
                    if (previous[i].HasValue) PlayerPrefs.SetInt(intKeys[i], previous[i].Value);
                    else PlayerPrefs.DeleteKey(intKeys[i]);
                }
                if (profile == null) PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
                else PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, profile);
                PlayerPrefs.Save();
            }
        }
    }
}
