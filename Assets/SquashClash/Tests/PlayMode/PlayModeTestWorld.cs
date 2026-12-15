using System.Collections;
using System.Linq;
using NUnit.Framework;
#if UNITY_EDITOR || SQUASH_DEV
using NUnit.Framework.Interfaces;
using SquashClash.Core.Players;
using SquashClash.Runtime.Players;
using UnityEngine.TestRunner;
#endif
using SquashClash.Runtime.App;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR || SQUASH_DEV
[assembly: TestRunCallback(typeof(SquashClash.Runtime.Tests.PlayModeTestWorld.MobilityPreferenceIsolation))]
#endif
namespace SquashClash.Runtime.Tests {
    internal static class PlayModeTestWorld {
        internal static IEnumerator ClearApp() {
            string metrics=AppBootstrap.Instance?.Metrics?.CurrentFilePath;
            if(AppBootstrap.Instance!=null) Object.Destroy(AppBootstrap.Instance.gameObject);
            yield return null;
            if(metrics!=null&&System.IO.File.Exists(metrics))System.IO.File.Delete(metrics);
            for(int i=0;i<120 && HasPhysicsScenes();i++) yield return null;
            Assert.That(HasPhysicsScenes(),Is.False,"Previous app-owned physics scenes must unload.");
        }
        private static bool HasPhysicsScenes()=>Enumerable.Range(0,SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(s=>s.name.StartsWith("P1-PhysX-"));

#if UNITY_EDITOR || SQUASH_DEV
        // The runner brackets each case, including its setup and teardown and any assertion failure.
        [UnityEngine.Scripting.Preserve]
        public sealed class MobilityPreferenceIsolation : ITestRunCallback
        {
            private string testId;
            private int? enabled;
            private string labProfile, publicProfile, reviewProgress;

            public void RunStarted(ITest testsToRun) { }
            public void RunFinished(ITestResult testResults) => Restore();

            public void TestStarted(ITest test)
            {
                if (test.IsSuite || test.TypeInfo?.Type.Assembly != typeof(PlayModeTestWorld).Assembly) return;
                testId = test.Id;
                enabled = ReadEnabled();
                labProfile = ReadProfile(PlayerSelection.PreferenceKey);
                publicProfile = ReadProfile(PlayerSelection.PublicPreferenceKey);
                reviewProgress = ReadProfile(ZPrefsBackup.ReviewProgressKey);
                if (enabled.GetValueOrDefault() != 0) PlayerPrefs.SetInt(MatchPlayerMobility.EnabledKey, 0);
            }

            public void TestFinished(ITestResult result)
            {
                if (result.Test.Id == testId) Restore();
            }

            private void Restore()
            {
                if (testId == null) return;
                bool restoreEnabled = ReadEnabled() != enabled;
                if (restoreEnabled)
                {
                    if (enabled.HasValue) PlayerPrefs.SetInt(MatchPlayerMobility.EnabledKey, enabled.Value);
                    else PlayerPrefs.DeleteKey(MatchPlayerMobility.EnabledKey);
                }
                bool restoredLab = RestoreProfile(PlayerSelection.PreferenceKey, labProfile);
                bool restoredPublic = RestoreProfile(PlayerSelection.PublicPreferenceKey, publicProfile);
                // A match played under SQUASH_DEV writes the review progress; the next test must not inherit it.
                bool restoredReview = RestoreProfile(ZPrefsBackup.ReviewProgressKey, reviewProgress);
                if (restoreEnabled || restoredLab || restoredPublic || restoredReview) PlayerPrefs.Save();
                testId = null;
            }

            private static int? ReadEnabled() => PlayerPrefs.HasKey(MatchPlayerMobility.EnabledKey)
                ? PlayerPrefs.GetInt(MatchPlayerMobility.EnabledKey) : (int?)null;

            private static string ReadProfile(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;

            private static bool RestoreProfile(string key, string saved)
            {
                if (ReadProfile(key) == saved) return false;
                if (saved != null) PlayerPrefs.SetString(key, saved);
                else PlayerPrefs.DeleteKey(key);
                return true;
            }
        }
#endif
    }
}
