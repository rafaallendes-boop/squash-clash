// The stand-in below is an editor-only seam of the runtime (GameCenterService.UseForTests).
#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SquashClash.Capture
{
    // The card that asks about Game Center and Ajustes with its switch (spec 2026-12-24-aviso-game-center.md), in Spanish and English on the
    // iPhone SE and the iPhone Pro. Game Center itself is a stand-in: nothing signs in or is sent.
    // Run: scripts/capture.sh aviso-game-center <dir> ZDeviceCapture.GameCenterAsk
    public sealed partial class ZDeviceCapture
    {
        private sealed class NoGameCenter : IGameCenterApi
        {
            public bool SignedIn => false;
            public void SignIn(Action<bool> done) { }
            public void SendScore(LeaderboardScore score) { }
            public void SendProgress(string id, Action<bool> done) { }
            public void OpenAchievements() { }
        }

        [UnityTest]
        public IEnumerator GameCenterAsk()
        {
            Application.targetFrameRate = 60;
            string set = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET");
            if (string.IsNullOrEmpty(set)) set = "aviso-game-center";
            string dir = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "capture");
            directory = Path.Combine(dir, set);
            Directory.CreateDirectory(directory);
            int? guided = PlayerPrefs.HasKey(GuidedKey) ? PlayerPrefs.GetInt(GuidedKey) : (int?)null;
            int? answer = PlayerPrefs.HasKey(GameCenterConsent.Key) ? PlayerPrefs.GetInt(GameCenterConsent.Key) : (int?)null;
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
                    PlayerPrefs.SetInt(GuidedKey, 2);
                    PlayerPrefs.DeleteKey(GameCenterConsent.Key);
                    GameCenterService.UseForTests(new NoGameCenter());
                    yield return Boot();
                    GameCenterService.Report(new AchievementReport(new string[0], new LeaderboardScore[0]));
                    flow.OpenMenu();
                    yield return null;
                    yield return null;
                    yield return Shoot("game-center-card");
                    flow.AnswerGameCenter(true);
                    flow.OpenSettings();
                    yield return null;
                    yield return null;
                    yield return Shoot("settings-game-center");
                    yield return Shutdown();
                }
            }
            finally
            {
                SceneManager.sceneLoaded -= PlayerView;
                Loc.Current = oldLanguage;
                GameCenterService.UseForTests(null);
                if (guided.HasValue) PlayerPrefs.SetInt(GuidedKey, guided.Value); else PlayerPrefs.DeleteKey(GuidedKey);
                if (answer.HasValue) PlayerPrefs.SetInt(GameCenterConsent.Key, answer.Value); else PlayerPrefs.DeleteKey(GameCenterConsent.Key);
                PlayerPrefs.Save();
            }
        }
    }
}
#endif
