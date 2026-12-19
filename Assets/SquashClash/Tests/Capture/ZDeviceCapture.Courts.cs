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
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Capture
{
    // The three court looks from the gameplay camera, plus «Cancha» in Ajustes (spec 2026-12-13-canchas, section 6). Not a regression test:
    // scripts/capture.sh courts <dir> SquashClash.Capture.ZDeviceCapture.CourtLooks   (writes <dir>/courts/*.png, never versioned)
    public sealed partial class ZDeviceCapture
    {
        [UnityTest]
        public IEnumerator CourtLooks()
        {
            const string guidedRallyKey = "sc.firstRun.guidedRally";
            string baseDir = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR") ?? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "art");
            directory = Path.Combine(baseDir, Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET") ?? "courts");
            Directory.CreateDirectory(directory);
            var keys = new List<string>(FirstMatchHints.AllKeys()) {
                FirstRunFlow.TutorialSeenKey, FirstRunFlow.LevelKey, FirstRunFlow.RivalMatchesKey, FirstRunFlow.ReceivingPracticeSeenKey,
                LanguageSettings.Key, guidedRallyKey, MatchSetup.Key
            };
            var previous = keys.ConvertAll(key => PlayerPrefs.HasKey(key) ? (int?)PlayerPrefs.GetInt(key) : null);
            var textKeys = new[] { PlayerSelection.PublicPreferenceKey, CareerProgress.Key, CourtChoice.Key };
            var previousText = Array.ConvertAll(textKeys, key => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null);
            var oldVs = VsPlate.Now;
            var oldLanguage = Loc.Current;
            bool records = PersonalRecords.Enabled;
            float oldDelta = Time.captureDeltaTime;
            PersonalRecords.Enabled = false;
            try
            {
                Time.captureDeltaTime = 1f / 60f;
                foreach (var each in new[] { new Phone("402x874", 1206, 2622, 186, 102, 1, true), new Phone("375x667", 1125, 2001, 0, 0, 1, false) })
                {
                    foreach (var theme in new[] { CourtThemeId.Barrio, CourtThemeId.Cobre, CourtThemeId.Noche })
                    {
                        phone = each;
                        phone.Name = each.Name + "-" + CourtThemes.Key(theme);
                        index = 0;
                        foreach (string key in keys) PlayerPrefs.DeleteKey(key);
                        PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
                        // Play checks guided practice separately from the legacy tutorial cards.
                        GuidedRallyProgress.Skip(null);
                        PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.ReferenceId);
                        PlayerPrefs.SetString(CareerProgress.Key, CareerLadder.Version + ":7");
                        CourtChoice.Set(theme);
                        double vs = 0;
                        VsPlate.Now = () => vs;
                        // First a rally under the autopilot (a ball in play, for legibility), which has no replay of its own.
                        yield return Boot();
                        rally.Autopilot = true;
                        rally.AutopilotTimingSigmaMs = 30;
                        rally.Seed = 9;
                        Click("menu-play");
                        vs += RallyText.VsInSeconds + .01;
                        hud.CloseVsPlateByTouch(root.worldBound.center);
                        yield return Frames(16);
                        Assert.That(app.ActiveCourtTheme, Is.EqualTo(theme));
                        yield return Shoot("serve");
                        yield return Frames(30);
                        yield return Shoot("rally");
                        yield return Shutdown();
                        // Then a match played by hand (nobody returns), as ZDeviceCapture.Identity does: a point, the result card and its replay.
                        yield return Boot();
                        rally.Seed = 9;
                        rally.StyleOverride = RivalStyleId.Completo;
                        Click("menu-play");
                        vs += RallyText.VsInSeconds + 1;
                        hud.CloseVsPlateByTouch(root.worldBound.center);
                        for (int i = 0; i < 6000 && rally.Phase != RallyPhase.PointOver; ++i) { Step(2); if (i % 3 == 0) yield return null; }
                        yield return Frames(12);
                        yield return Shoot("point");
                        for (int i = 0; i < 4800 && rally.Phase != RallyPhase.MatchOver; ++i) { Step(6); yield return null; }
                        Assert.That(rally.Phase, Is.EqualTo(RallyPhase.MatchOver));
                        var greeting = app.Players.Human.GetComponentInChildren<RacketGreetingPose>(true);
                        for (int i = 0; i < 600 && greeting.RacketWeight < .9f; ++i) { Step(3); yield return null; }
                        var button = root.Q<Button>("match-result-replay");
                        for (int i = 0; i < 600 && !button.enabledInHierarchy; ++i) { Step(2); yield return null; }
                        Assert.That(button.enabledInHierarchy, Is.True, "replay unlocks after the greeting");
                        Click("match-result-replay");
                        var replay = app.GetComponent<ReplayPlayer>();
                        for (int i = 0; i < 200 && replay.Head < replay.Duration * .32f; ++i) yield return null;
                        yield return Shoot("replay");
                        if (hud.ReplayOpen) Click("match-replay-skip");
                        yield return null;
                        yield return Shutdown();
                    }
                    // «Cancha» in Ajustes, both languages, with every court reached.
                    phone = each;
                    phone.Name = each.Name + "-settings";
                    index = 0;
                    foreach (string key in keys) PlayerPrefs.DeleteKey(key);
                    PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
                    PlayerPrefs.SetString(CareerProgress.Key, CareerLadder.Version + ":7");
                    CourtChoice.Set(CourtThemeId.Noche);
                    yield return Boot();
                    Click("menu-settings");
                    Click("settings-language-spanish");
                    yield return Frames(3);
                    yield return Shoot("es");
                    Click("settings-language-english");
                    yield return Frames(3);
                    yield return Shoot("en");
                    yield return Shutdown();
                }
                foreach (string file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
            }
            finally
            {
                Time.captureDeltaTime = oldDelta;
                FirstRunFlow.ResetOpenAtBoot();
                SafeAreaLayout.StopSimulating();
                Loc.Current = oldLanguage;
                VsPlate.Now = oldVs;
                PersonalRecords.Enabled = records;
                for (int i = 0; i < keys.Count; i++)
                {
                    if (previous[i].HasValue) PlayerPrefs.SetInt(keys[i], previous[i].Value);
                    else PlayerPrefs.DeleteKey(keys[i]);
                }
                for (int i = 0; i < textKeys.Length; i++)
                {
                    if (previousText[i] == null) PlayerPrefs.DeleteKey(textKeys[i]);
                    else PlayerPrefs.SetString(textKeys[i], previousText[i]);
                }
                PlayerPrefs.Save();
            }
        }
    }
}
