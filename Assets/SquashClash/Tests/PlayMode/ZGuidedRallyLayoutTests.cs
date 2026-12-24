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

            // Start menu with the Titan at the front (spec 2026-12-24-menu-titan-al-frente.md): the first time «Entrena tu golpe» is
            // the way in; once seen, the replay is a button of its chooser, right over «Volver».
            AssertFits("menu-layer", language + " " + phone);
            string entry = "menu-drill";
            if (state != 0)
            {
                PressCenter("menu-drill");
                yield return Settle();
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills));
                entry = ZGuidedRallyDriver.Entry;
                var guided = Find<Button>(entry);
                var back = Find<Button>("drills-back");
                Assert.That(guided.text, Is.EqualTo(Loc.Get("guidedRally.replay")));
                Assert.That(guided.parent, Is.SameAs(back.parent));
                Assert.That(guided.parent.IndexOf(guided), Is.EqualTo(guided.parent.IndexOf(back) - 1));
                Assert.That(guided.worldBound.yMax, Is.LessThanOrEqualTo(back.worldBound.yMin + .5f));
                AssertFits("drills-layer", language + " " + phone);
                foreach (var button in Find("drills-layer").Query<Button>().ToList().Where(Shown))
                    Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(43.5f), button.name);
            }

            using var run = new ZGuidedRallyDriver(app, Refresh);
            PressCenter(entry);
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
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills), "it goes back to the chooser it came from");
            Assert.That(PlayerPrefs.GetInt(ZGuidedRallyDriver.Key), Is.EqualTo(state == 0 ? 2 : state));
        }
    }
}
