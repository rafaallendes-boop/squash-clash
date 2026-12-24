using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Audio;
using SquashClash.Runtime.Visual;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // The English audit reports overflows on the SE. Require the actual available width *and* height
    // in the public flow, including the longest rival name, across all six device profiles.
    public sealed class ZCobreEnglishLayoutTests : ZDeviceFixture
    {
        private const string ReviewKey = "sc.review.progress";
        private Language previousLanguage;
        private Func<double> previousTime;
        private bool previousPlate, previousSound, previousHand;
        private float previousVolume;
        private string previousReview;
        private double time;

        private static void UseEnglish(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Main") return;
            Loc.Current = Language.English;
            AppBootstrap.Instance.DevTools = false;
        }

        [SetUp]
        public void Prepare()
        {
            previousSound = AudioScape.SoundOn;
            previousVolume = AudioListener.volume;
            previousHand = Handedness.Left;
            ZCareerPrefs.SaveAndClear();
            previousLanguage = Loc.Current;
            previousTime = VsPlate.Now;
            previousPlate = RallyHud.VsPlateOn;
            previousReview = PlayerPrefs.HasKey(ReviewKey) ? PlayerPrefs.GetString(ReviewKey) : null;
            time = 1000;
            VsPlate.Now = () => time;
            RallyHud.VsPlateOn = true;
            PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.ReferenceId);
            SceneManager.sceneLoaded += UseEnglish;
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            SceneManager.sceneLoaded -= UseEnglish;
            Loc.Current = previousLanguage;
            VsPlate.Now = previousTime;
            RallyHud.VsPlateOn = previousPlate;
            if (previousReview == null) PlayerPrefs.DeleteKey(ReviewKey);
            else PlayerPrefs.SetString(ReviewKey, previousReview);
            yield return Shutdown();
            AudioScape.SoundOn = previousSound;
            AudioListener.volume = previousVolume;
            Handedness.Left = previousHand;
            ZCareerPrefs.Restore();
        }

        [OneTimeTearDown] public void Restore() => ZCareerPrefs.Restore();

        private IEnumerator Check(string layer)
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
            AssertFits(layer, phone + " EN");
            foreach (var text in Find(layer).Query<TextElement>().ToList().Where(Shown))
            {
                if (string.IsNullOrWhiteSpace(text.text)) continue;
                var size = text.contentRect.size;
                var width = text.resolvedStyle.whiteSpace == WhiteSpace.Normal
                    ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined;
                var needed = text.MeasureTextSize(text.text, size.x, width, 0, VisualElement.MeasureMode.Undefined);
                string where = $"{phone} {layer}/{text.name} '{text.text}' needs {needed}, has {size}";
                Assert.That(needed.x, Is.LessThanOrEqualTo(size.x + 1.5f), where);
                Assert.That(needed.y, Is.LessThanOrEqualTo(size.y + 1.5f), where);
            }
        }

        [UnityTest]
        public IEnumerator PublicMatchFitsInEnglish([ValueSource(nameof(Phones))] PhoneScreen device)
        {
            yield return Boot(device, true);
            Assert.That(Loc.Current, Is.EqualTo(Language.English));
            Assert.That(app.DevTools, Is.False);
            yield return Check("menu-layer");
            Assert.That(Find<Button>("menu-player").text, Is.EqualTo("Your player"));

            Click("menu-settings");
            Click("settings-credits");
            yield return Check("credits-layer");
            Click("credits-back");
            Click("settings-back");
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            rally.SetNewServe(true);
            rally.Seed = 9;
            rally.StyleOverride = RivalStyleId.Completo;
            Click("menu-play");
            time += RallyText.VsInSeconds;
            yield return Check("boot-header");
            yield return Check("vs-plate-layer");
            foreach (string name in new[] { "vs-plate-style", "rally-rival-style" })
            {
                var label = Find<Label>(name);
                Assert.That(Shown(label), Is.True, name);
                Assert.That(label.text, Is.EqualTo(Loc.Get("style.completo", Language.English)));
                Assert.That(label.worldBound.xMin, Is.GreaterThanOrEqualTo(label.parent.worldBound.xMin - .5f), name);
                Assert.That(label.worldBound.xMax, Is.LessThanOrEqualTo(label.parent.worldBound.xMax + .5f), name);
            }
            time += 2;
            Refresh();
            Click("rally-pause");
            yield return Check("pause-layer");
            yield return Check("boot-header");
            Click("pause-continue");

            // Exercise the complete result card, using the same public score setup as the reviewer walkthrough.
            var match = rally.Match;
            while (match.Rival < match.Target - 1) Assert.That(match.PointWon(PlayerId.Rival), Is.True);
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 180), Is.True);
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Check("match-result");
            Assert.That(Shown(Find("match-result-rematch")), Is.True);
        }
    }
}
