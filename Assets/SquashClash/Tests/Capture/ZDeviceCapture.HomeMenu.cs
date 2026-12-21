using System;
using System.Collections;
using System.IO;
using SquashClash.Core.Localization;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SquashClash.Capture
{
    // Start menu cleanup (spec 2026-12-20-start-menu-cleanup.md): the player's start menu in Spanish and English, on the
    // iPhone SE and the iPhone Pro, for a first-time player (Práctica guiada) and for one who finished it (Repetir tutorial).
    // The same fixture runs on the revision before and after the cleanup.
    // Run: scripts/capture.sh <set> <dir> ZDeviceCapture.HomeMenu
    public sealed partial class ZDeviceCapture
    {
        private const string GuidedKey = "sc.firstRun.guidedRally";

        [UnityTest]
        public IEnumerator HomeMenu()
        {
            Application.targetFrameRate = 60;
            string set = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET");
            if (string.IsNullOrEmpty(set)) set = "home-menu";
            string dir = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "capture");
            directory = Path.Combine(dir, set);
            Directory.CreateDirectory(directory);
            int? guided = PlayerPrefs.HasKey(GuidedKey) ? PlayerPrefs.GetInt(GuidedKey) : (int?)null;
            bool seen = PlayerPrefs.GetInt(FirstRunFlow.TutorialSeenKey, 0) == 1;
            var oldLanguage = Loc.Current;
            Language language = Language.Spanish;
            void PlayerView(Scene scene, LoadSceneMode mode)
            {
                if (scene.name != "Main") return;
                Loc.Current = language;
                AppBootstrap.Instance.DevTools = false;
            }
            SceneManager.sceneLoaded += PlayerView;
            try
            {
                foreach (var each in new[] { Phones[0], new Phone("pro-402x874", 1206, 2622, 186, 102, 2, true) })
                foreach (var lang in new[] { Language.Spanish, Language.English })
                {
                    language = lang;
                    phone = each;
                    phone.Name = (lang == Language.English ? "en-" : "es-") + each.Name;
                    index = 0;
                    PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
                    foreach (int state in new[] { 2, 0 })
                    {
                        PlayerPrefs.SetInt(GuidedKey, state);
                        yield return Boot();
                        app.DevTools = false;
                        yield return null;
                        yield return null;
                        yield return Shoot(state == 0 ? "menu-first-time" : "menu");
                        yield return Shutdown();
                    }
                }
            }
            finally
            {
                SceneManager.sceneLoaded -= PlayerView;
                Loc.Current = oldLanguage;
                if (guided.HasValue) PlayerPrefs.SetInt(GuidedKey, guided.Value); else PlayerPrefs.DeleteKey(GuidedKey);
                PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, seen ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
