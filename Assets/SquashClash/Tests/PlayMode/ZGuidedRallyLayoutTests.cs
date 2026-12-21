using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZGuidedRallyLayoutTests : ZDeviceFixture
    {
        private static readonly PhoneScreen[] TargetPhones = Phones
            .Where(p => p.Name == "SE-375x667" || p.Name == "ProMax-440x956").ToArray();

        private Language priorLanguage;
        private int? priorChoice;

        [SetUp]
        public void SaveLanguage()
        {
            priorLanguage = Loc.Current;
            priorChoice = PlayerPrefs.HasKey(LanguageSettings.Key) ? PlayerPrefs.GetInt(LanguageSettings.Key) : (int?)null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return Shutdown();
            Loc.Current = priorLanguage;
            if (priorChoice.HasValue) PlayerPrefs.SetInt(LanguageSettings.Key, priorChoice.Value);
            else PlayerPrefs.DeleteKey(LanguageSettings.Key);
        }

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
        }

        private void PressCenter(string name)
        {
            var button = Find<Button>(name);
            Assert.That(Shown(button), Is.True, name);
            var hit = button.panel.Pick(button.worldBound.center);
            Assert.That(hit == button || hit != null && button.Contains(hit), Is.True, name + " is reachable at its center");
            Click(name);
        }

        [UnityTest]
        public IEnumerator GuidedEntryAndReplaysFitTheSafeAreaAndOpenInOneTouch(
            [ValueSource(nameof(TargetPhones))] PhoneScreen screen,
            [Values(Language.Spanish, Language.English)] Language language,
            [Values(0, 1, 2)] int state)
        {
            yield return Boot(screen, true, guidedState: state);
            app.DevTools = false;
            Click("menu-settings");
            Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
            Click("settings-back");
            yield return Settle();

            // Start menu cleanup (spec 2026-12-20-start-menu-cleanup.md): the guided entry sits in the help row under the tin,
            // right after «¿Cómo se juega?».
            var links = Find("menu-links");
            var howto = Find("menu-howto");
            var guided = Find<Button>(ZGuidedRallyDriver.Entry);
            Assert.That(guided.text, Is.EqualTo(state == 0 ? Loc.Get("guidedRally.start") : Loc.Get("guidedRally.replay")));
            Assert.That(guided.parent, Is.SameAs(links));
            Assert.That(links.IndexOf(guided), Is.EqualTo(links.IndexOf(howto) + 1));
            Assert.That(guided.worldBound.yMin, Is.EqualTo(howto.worldBound.yMin).Within(.5f));
            Assert.That(guided.worldBound.xMin, Is.GreaterThanOrEqualTo(howto.worldBound.xMax - .5f));
            Assert.That(guided.worldBound.yMin, Is.GreaterThanOrEqualTo(Find("menu-tin").worldBound.yMax - .5f));
            Assert.That(root.Q("menu-layer").Query<ScrollView>().ToList().Any(Shown), Is.False);
            AssertFits("menu-layer", language + " " + phone);
            foreach (var button in Find("menu-layer").Query<Button>().ToList().Where(Shown))
                Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(43.5f), button.name);

            using var run = new ZGuidedRallyDriver(app, Refresh);
            PressCenter(ZGuidedRallyDriver.Entry);
            yield return Settle();
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            Assert.That(run.Guide.Reception, Is.EqualTo(1));
            Assert.That(rally.Match, Is.Null);
            run.Until(() => run.Guide.Step == GuidedStep.Aim, "the indicated front wall target is ready");
            var target = run.Guide.AimTargetPx;
            var ball = UnityEngine.Camera.main.WorldToScreenPoint(run.Guide.PresentedBall);
            var ballEdge = UnityEngine.Camera.main.WorldToScreenPoint(run.Guide.PresentedBall + UnityEngine.Camera.main.transform.right * app.Host.ActiveConfig.Physics.BallRadius);
            Assert.That(Vector2.Distance(target, ball), Is.GreaterThan(Vector2.Distance(ball, ballEdge)));
            var bounds = root.worldBound;
            Vector2 Panel(Vector2 pos) => new Vector2(bounds.xMin + pos.x / Screen.width * bounds.width,
                bounds.yMax - pos.y / Screen.height * bounds.height);
            var prompt = Find<Label>(ZGuidedRallyDriver.Instruction);
            var skip = Find<Button>(ZGuidedRallyDriver.Skip);
            Assert.That(prompt.pickingMode, Is.EqualTo(PickingMode.Ignore));
            var start = Panel(target);
            var end = Panel(run.PullPoint(target));
            var path = Rect.MinMaxRect(Mathf.Min(start.x, end.x), Mathf.Min(start.y, end.y),
                Mathf.Max(start.x, end.x), Mathf.Max(start.y, end.y));
            Assert.That(prompt.worldBound.Overlaps(path) || skip.worldBound.Overlaps(path), Is.False);
            AssertFits(ZGuidedRallyDriver.Layer, language + " " + phone);
            run.Send(Phase.Began, target);
            Assert.That(run.Guide.Step, Is.EqualTo(GuidedStep.Pull));
            PressCenter(ZGuidedRallyDriver.Skip);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu), "manual replay has no saved destination");
            Assert.That(PlayerPrefs.GetInt(ZGuidedRallyDriver.Key), Is.EqualTo(state == 0 ? 2 : state));
        }
    }
}
