using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZRivalStyleLayoutTests : ZDeviceFixture
    {
        private Language language, previousLanguage;
        private Func<double> previousVsNow;
        private bool previousPlate;

        private void SelectPlayerProfile(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Main") return;
            Loc.Current = language;
            AppBootstrap.Instance.DevTools = false;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            SceneManager.sceneLoaded -= SelectPlayerProfile;
            Loc.Current = previousLanguage;
            VsPlate.Now = previousVsNow;
            RallyHud.VsPlateOn = previousPlate;
            yield return Shutdown();
            ZCareerPrefs.Restore();
        }

        [OneTimeTearDown]
        public void RestorePrefs() => ZCareerPrefs.Restore();

        [UnityTest]
        public IEnumerator EveryRivalStyleFitsThePlateAndScoreboard(
            [ValueSource(nameof(Phones))] PhoneScreen screen, [Values(Language.English, Language.Spanish)] Language selected)
        {
            ZCareerPrefs.SaveAndClear();
            previousLanguage = Loc.Current;
            previousVsNow = VsPlate.Now;
            previousPlate = RallyHud.VsPlateOn;
            language = selected;
            double now = 0;
            VsPlate.Now = () => now;
            RallyHud.VsPlateOn = true;
            SceneManager.sceneLoaded += SelectPlayerProfile;
            yield return Boot(screen, true);
            SceneManager.sceneLoaded -= SelectPlayerProfile;
            Assert.That(Loc.Current, Is.EqualTo(selected));
            Assert.That(app.DevTools, Is.False);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            rally.SetNewServe(true);
            rally.Seed = 9;

            var overflows = new List<string>();
            foreach (RivalStyleId style in Enum.GetValues(typeof(RivalStyleId)))
            {
                rally.StyleOverride = style;
                Click("menu-play");
                Assert.That(rally.Style, Is.EqualTo(style));
                now += RallyText.VsInSeconds;
                yield return Settle();

                string name = RivalStyle.DisplayName(style);
                AssertFitsWidth("vs-plate-style", name, 34f, overflows);

                hud.CloseVsPlateByTouch(root.worldBound.center);
                yield return Settle();
                AssertFitsWidth("rally-rival-style", name, 11f, overflows);
                flow.OpenMenu();
            }

            Assert.That(overflows, Is.Empty, string.Join(Environment.NewLine, overflows));
        }

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        private void AssertFitsWidth(string id, string expectedName, float fontSize, List<string> overflows)
        {
            var label = Find<Label>(id);
            string context = $"{phone} / {language} / {id} / {expectedName}";
            Assert.That(Shown(label), Is.True, context);
            Assert.That(label.text, Is.EqualTo(expectedName), context);
            Assert.That(label.resolvedStyle.fontSize, Is.EqualTo(fontSize), context);
            Assert.That(label.resolvedStyle.textOverflow, Is.Not.EqualTo(TextOverflow.Ellipsis), context);

            var available = label.contentRect.width;
            var preferred = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined,
                0, VisualElement.MeasureMode.Undefined).x;
            var parentContent = label.parent.LocalToWorld(label.parent.contentRect);
            if (preferred > available + 1.5f || label.worldBound.xMin < parentContent.xMin - 1.5f ||
                label.worldBound.xMax > parentContent.xMax + 1.5f)
                overflows.Add($"{context}: {preferred:F1} px of text in {available:F1} px (label {label.worldBound.width:F1} px, parent {parentContent.width:F1} px)");
        }
    }
}
