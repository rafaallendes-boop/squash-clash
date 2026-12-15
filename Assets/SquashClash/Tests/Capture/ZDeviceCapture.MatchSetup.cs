using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Capture
{
    // «Prepara el partido» with each court selected (and the level row, brief W 14 Dec), the menu without the difficulty button, and Ajustes with its entry, at 402x874 and 375x667 in both languages (brief 2026-12-13-t).
    // Not a regression test: scripts/capture.sh match-setup-<sha> Logs/art SquashClash.Capture.ZDeviceCapture.MatchSetupScreens (never versioned).
    public sealed partial class ZDeviceCapture
    {
        [UnityTest]
        public IEnumerator MatchSetupScreens()
        {
            string baseDir = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR") ?? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "art");
            directory = Path.Combine(baseDir, Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET") ?? "match-setup");
            Directory.CreateDirectory(directory);
            string[] intKeys = { FirstRunFlow.TutorialSeenKey, LanguageSettings.Key };
            var previous = Array.ConvertAll(intKeys, key => PlayerPrefs.HasKey(key) ? (int?)PlayerPrefs.GetInt(key) : null);
            var textKeys = new[] { PlayerSelection.PublicPreferenceKey, CourtChoice.Key };
            var previousText = Array.ConvertAll(textKeys, key => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null);
            var oldLanguage = Loc.Current;
            setupOn = true;
            try
            {
                foreach (var each in new[] { new Phone("402x874", 1206, 2622, 186, 102, 1, true), new Phone("375x667", 1125, 2001, 0, 0, 1, false) })
                {
                    foreach (var language in new[] { Language.Spanish, Language.English })
                    {
                        phone = each;
                        phone.Name = each.Name + (language == Language.English ? "-en" : "-es");
                        index = 0;
                        PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
                        PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.ReferenceId);
                        CourtChoice.Set(CourtThemeId.Cobre);
                        yield return Boot();
                        Click("menu-settings");
                        Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
                        yield return Frames(30);
                        yield return Shoot("settings");
                        Click("settings-back");
                        yield return Frames(30);
                        yield return Shoot("menu");
                        Click("menu-play");
                        yield return Frames(30);
                        Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchSetup));
                        foreach (var theme in new[] { CourtThemeId.Barrio, CourtThemeId.Cobre, CourtThemeId.Noche })
                        {
                            Click("match-setup-court-" + CourtThemes.Key(theme));
                            yield return Frames(30);
                            yield return Shoot("setup-" + CourtThemes.Key(theme));
                        }
                        yield return Shutdown();
                    }
                }
                foreach (string file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
            }
            finally
            {
                setupOn = false;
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
