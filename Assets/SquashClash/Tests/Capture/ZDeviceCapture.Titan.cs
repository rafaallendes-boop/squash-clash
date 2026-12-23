using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Titan;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Titan;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Capture
{
    // My Titan (spec 2026-12-22-my-titan): its sheet in use and not, the creator's four tabs and its first opening, the picker with its
    // new button and the Titan on court, at 375x667 and 402x874 in both languages. Not a regression test:
    // scripts/capture.sh my-titan Logs/captures SquashClash.Capture.ZDeviceCapture.TitanScreens (never versioned).
    public sealed partial class ZDeviceCapture
    {
        private static TitanSave CapturedTitan(bool active)
        {
            var save = new TitanSave
            {
                Name = "Nico", Active = active, Xp = 304, CoinsEarned = 120, Matches = 7, Wins = 4, Drills = 2,
                Look = TitanLook.Default.With(TitanSlot.Hair, "curls").With(TitanSlot.Shirt, "violet").With(TitanSlot.Shorts, "wine")
            };
            var points = new[] { 110, 70, 140, 190, 60, 40, 230, 25 };
            for (int i = 0; i < points.Length; i++) save.AddPoints(TitanSave.Attributes[i], points[i]);
            return save;
        }

        [UnityTest]
        public IEnumerator TitanScreens()
        {
            string baseDir = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR") ?? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "captures");
            directory = Path.Combine(baseDir, Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET") ?? "my-titan");
            Directory.CreateDirectory(directory);
            var intKeys = new[] { FirstRunFlow.TutorialSeenKey, FirstRunFlow.RivalMatchesKey, FirstRunFlow.ReceivingPracticeSeenKey,
                LanguageSettings.Key, "sc.firstRun.guidedRally" }.Concat(FirstMatchHints.AllKeys()).ToArray();
            var previous = Array.ConvertAll(intKeys, key => PlayerPrefs.HasKey(key) ? (int?)PlayerPrefs.GetInt(key) : null);
            var textKeys = new[] { PlayerSelection.PublicPreferenceKey, CourtChoice.Key, TitanProfile.Key, TitanProfile.BrokenKey };
            var previousText = Array.ConvertAll(textKeys, key => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null);
            var oldLanguage = Loc.Current;
            try
            {
                foreach (var each in new[] { new Phone("375x667", 750, 1334, 0, 0, 1, false), new Phone("402x874", 1206, 2622, 186, 102, 2, true) })
                    foreach (var language in new[] { Language.Spanish, Language.English })
                    {
                        phone = each;
                        phone.Name = each.Name + (language == Language.English ? "-en" : "-es");
                        index = 0;
                        PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
                        PlayerPrefs.SetInt("sc.firstRun.guidedRally", 2);
                        PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.ReferenceId);
                        PlayerPrefs.DeleteKey(TitanProfile.Key);
                        CourtChoice.Set(CourtThemeId.Cobre);
                        yield return Boot();
                        Click("menu-settings");
                        Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
                        yield return Frames(30);
                        Click("settings-back");
                        yield return Frames(2);

                        Click("menu-player");
                        yield return Frames(30);
                        yield return Shoot("picker");
                        Click("picker-titan");
                        yield return Frames(30);
                        yield return Shoot("creator-new");
                        Click("titan-editor-cancel");
                        yield return Frames(5);

                        PlayerPrefs.SetString(TitanProfile.Key, CapturedTitan(false).Serialize());
                        Click("picker-titan");
                        yield return Frames(30);
                        yield return Shoot("sheet-not-in-use");
                        Click("titan-use");
                        yield return Frames(30);
                        yield return Shoot("sheet");
                        Click("titan-edit");
                        yield return Frames(30);
                        foreach (var tab in new[] { "body", "hair", "kit", "style" })
                        {
                            Click("titan-tab-" + tab);
                            yield return Frames(10);
                            yield return Shoot("editor-" + tab);
                        }
                        Click("titan-editor-cancel");
                        yield return Frames(5);
                        Click("titan-back");
                        yield return Frames(5);
                        Click("menu-play");
                        yield return Frames(90);
                        Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
                        yield return Shoot("match");
                        yield return Shutdown();
                    }
                foreach (string file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
            }
            finally
            {
                FirstRunFlow.ResetOpenAtBoot();
                SafeAreaLayout.StopSimulating();
                Loc.Current = oldLanguage;
                for (int i = 0; i < intKeys.Length; i++)
                {
                    if (previous[i].HasValue) PlayerPrefs.SetInt(intKeys[i], previous[i].Value);
                    else PlayerPrefs.DeleteKey(intKeys[i]);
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
