using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // RAL-211 (spec docs/superpowers/specs/2026-12-22-touch-targets-44pt.md, T1 to T5): on the iPhone SE every button of the player's view takes a
    // touch over 44 x 44 pt (88 px), measured with panel.Pick as a real touch is, and no zone covers another button's painted area.
    // The screens are listed in §4 of the spec. Each test collects every short control and asserts once, at the end.
    public sealed partial class ZTouchTargetTests : ZDeviceFixture
    {
        private const int Need = 88, Reach = 120;
        // Developer-only controls (spec §1, out of scope), and the replay pill's touch shield, which has no action.
        private static readonly HashSet<string> Excluded = new HashSet<string>
        {
            "dev-toggle", "menu-practice", "rally-toggle", "rally-match", "rally-rematch", "rally-demo", "match-result-leave", "match-result-replay-hit"
        };

        private readonly List<string> failures = new List<string>();
        private Language previousLanguage, testLanguage;
        private bool languagePending;

        [SetUp]
        public void SavePrefs()
        {
            failures.Clear();
            ZCareerPrefs.SaveAndClear();
            SaveClipPrefs();
        }
        [OneTimeTearDown] public void RestoreAll() { RestoreLanguage(); ZCareerPrefs.Restore(); }
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            CleanupClip();
            try { yield return Shutdown(); }
            finally { RestoreClipPrefs(); RestoreLanguage(); ZCareerPrefs.Restore(); }
        }

        // ---- harness ----
        private void SelectLanguage(Scene scene, LoadSceneMode mode) { if (scene.name == "Main") Loc.Current = testLanguage; }
        private void RestoreLanguage()
        {
            SceneManager.sceneLoaded -= SelectLanguage;
            if (!languagePending) return;
            Loc.Current = previousLanguage; languagePending = false;
        }
        private void UseLanguage(Language language)
        {
            if (!languagePending) { previousLanguage = Loc.Current; languagePending = true; }
            testLanguage = language;
            SceneManager.sceneLoaded -= SelectLanguage; SceneManager.sceneLoaded += SelectLanguage;
        }
        private IEnumerator BootSe(Language language, int? guidedState = 2, bool openAtBoot = true)
        {
            UseLanguage(language);
            yield return Boot(Phones[0], openAtBoot, guidedState);
            app.DevTools = false;
            yield return Settle();
            Assert.That(Loc.Current, Is.EqualTo(language), "the screens were built in the language under test");
        }
        private IEnumerator Settle()
        {
            Refresh(); HideDev(); yield return null; yield return null; Refresh(); HideDev(); yield return null;
        }
        private void HideDev()
        {
            var toggle = root.Q("dev-toggle");
            if (toggle != null) toggle.style.display = DisplayStyle.None;
        }
        private IEnumerator Tap(string name) { Click(name); yield return Settle(); }
        private string Where(string screen) => "se " + (testLanguage == Language.Spanish ? "es" : "en") + " " + screen;
        private void AssertNone() =>
            Assert.That(failures.Count, Is.Zero, failures.Count + " failure(s):\n" + string.Join("\n", failures));

        // ---- measuring ----
        private float PixelsPerUnit => phone.Height / root.worldBound.height;
        private Vector2 PanelAt(float px, float py) => new Vector2(root.worldBound.xMin + px / PixelsPerUnit, root.worldBound.yMin + py / PixelsPerUnit);
        private static bool Owns(Button button, VisualElement picked)
        {
            for (var e = picked; e != null; e = e.parent) if (e == button) return true;
            return false;
        }
        // Sampled at the pixel's centre.
        private bool Resolves(Button button, int i, int j) => Owns(button, root.panel.Pick(PanelAt(i + .5f, j + .5f)));
        private int Run(Button button, int i, int j, int dx, int dy)
        {
            int n = 0;
            while (n < Reach && Resolves(button, i + (n + 1) * dx, j + (n + 1) * dy)) n++;
            return n;
        }
        private static string Describe(VisualElement element) =>
            element == null ? "nothing" : element.GetType().Name + (string.IsNullOrEmpty(element.name) ? "" : " '" + element.name + "'");
        private static bool WhollyVisible(VisualElement element)
        {
            var a = element.worldBound; var b = Visible(element);
            return Mathf.Abs(a.xMin - b.xMin) < .5f && Mathf.Abs(a.xMax - b.xMax) < .5f && Mathf.Abs(a.yMin - b.yMin) < .5f && Mathf.Abs(a.yMax - b.yMax) < .5f;
        }

        // T1 (the zone) and T2 (nothing covers the painted button).
        private void Judge(Button button, string context)
        {
            string label = string.IsNullOrEmpty(button.name) ? "'" + button.text + "'" : button.name;
            string parent = button.parent != null && !string.IsNullOrEmpty(button.parent.name) ? button.parent.name + "/" : "";
            string what = context + " " + parent + label;
            float s = PixelsPerUnit;
            var centre = Visible(button).center - root.worldBound.min;
            int i = Mathf.FloorToInt(centre.x * s), j = Mathf.FloorToInt(centre.y * s);
            if (!Resolves(button, i, j))
                failures.Add(what + ": its centre resolves to " + Describe(root.panel.Pick(PanelAt(i + .5f, j + .5f))));
            else
            {
                int left = Run(button, i, j, -1, 0), right = Run(button, i, j, 1, 0), up = Run(button, i, j, 0, -1), down = Run(button, i, j, 0, 1);
                int width = left + right + 1, height = up + down + 1;
                if (width < Need || height < Need)
                    failures.Add(what + ": zone " + width + "x" + height + " px (" + (width / 2f).ToString("0.0") + "x" + (height / 2f).ToString("0.0") + " pt)");
                else
                {
                    int x0 = Mathf.Clamp(i - Need / 2, i - left, i + right - (Need - 1)), y0 = Mathf.Clamp(j - Need / 2, j - up, j + down - (Need - 1));
                    int missed = 0;
                    for (int a = 0; a < 9; a++)
                        for (int b = 0; b < 9; b++)
                            if (!Resolves(button, x0 + Mathf.RoundToInt(a * (Need - 1) / 8f), y0 + Mathf.RoundToInt(b * (Need - 1) / 8f))) missed++;
                    if (missed > 0) failures.Add(what + ": " + missed + " of 81 points of the 88 px square do not resolve to it");
                }
            }
            var box = button.worldBound;
            float l = (box.xMin - root.worldBound.xMin) * s, t = (box.yMin - root.worldBound.yMin) * s;
            float r = (box.xMax - root.worldBound.xMin) * s, u = (box.yMax - root.worldBound.yMin) * s;
            int first = Mathf.CeilToInt(l) + 1, last = Mathf.FloorToInt(r) - 2, top = Mathf.CeilToInt(t) + 1, bottom = Mathf.FloorToInt(u) - 2;
            var covered = new List<string>();
            for (int a = 0; a < 9; a++)
                for (int b = 0; b < 5; b++)
                {
                    int x = Mathf.RoundToInt(Mathf.Lerp(first, last, a / 8f)), y = Mathf.RoundToInt(Mathf.Lerp(top, bottom, b / 4f));
                    if (!Resolves(button, x, y)) covered.Add(Describe(root.panel.Pick(PanelAt(x + .5f, y + .5f))));
                }
            if (covered.Count > 0)
                failures.Add(what + ": " + covered.Count + " of 45 painted points resolve elsewhere (" + string.Join(", ", covered.Distinct()) + ")");
        }

        private static bool InDevUi(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent) if (e.name == "dev-panel" || e.name == "dev-bar") return true;
            return false;
        }

        // Every shown button under the layer. The expected names guard against passing on a screen that shows nothing.
        private void Audit(string layer, string screen, params string[] expected)
        {
            string context = Where(screen);
            var scope = root.Q(layer);
            if (scope == null || !Shown(scope)) { failures.Add(context + ": " + layer + " is not shown"); return; }
            var seen = new HashSet<string>();
            int judged = 0;
            foreach (var button in scope.Query<Button>().ToList())
            {
                if (!Shown(button) || Excluded.Contains(button.name) || InDevUi(button) || !WhollyVisible(button)) continue;
                judged++; seen.Add(button.name);
                Judge(button, context);
            }
            if (judged == 0) failures.Add(context + ": no button was audited in " + layer);
            foreach (var name in expected)
                if (!seen.Contains(name)) failures.Add(context + ": " + layer + "/" + name + " is missing, hidden or cut");
        }

        // ---- 1. Menu ----
        [UnityTest]
        public IEnumerator Menu([Values(Language.Spanish, Language.English)] Language language, [Values(0, 2)] int guidedState)
        {
            yield return BootSe(language, guidedState);
            Audit("menu-layer", "menu guided " + guidedState,
                "menu-titan", "menu-settings", "menu-play", "menu-player", "menu-next", "menu-career", "menu-drill", "menu-daily", "menu-howto",
                "menu-records", "menu-challenge");
            AssertNone();
        }

        // ---- 2. The tutorial's six steps ----
        [UnityTest]
        public IEnumerator Tutorial([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return BootSe(language);
            yield return Tap("menu-howto");
            int steps = 0;
            while (flow.Screen == FirstRunScreen.Tutorial && steps < 10)
            {
                steps++;
                Audit("tutorial-layer", "tutorial step " + steps, "tutorial-skip", "tutorial-next");
                yield return Tap("tutorial-next");
            }
            Assert.That(steps, Is.EqualTo(6), "the six steps");
            AssertNone();
        }

        // ---- 3. Screens opened from the menu ----
        [UnityTest]
        public IEnumerator Screens_CreditsRecordsSettingsDifficulty([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return BootSe(language);
            yield return Tap("menu-records");
            Audit("records-layer", "records", "records-back");
            yield return Tap("records-back");
            yield return Tap("menu-settings");
            Audit("settings-layer", "settings",
                "settings-sound", "settings-music", "settings-vibration", "settings-hand", "settings-court", "settings-assisted-shot",
                "settings-difficulty", "settings-match-setup", "settings-language-automatic", "settings-language-spanish",
                "settings-language-english", "settings-credits", "settings-privacy", "settings-support", "settings-feedback",
                "settings-back");
            yield return Tap("settings-credits");
            Audit("credits-layer", "credits", "credits-back", "credits-privacy", "credits-support");
            yield return Tap("credits-back");
            yield return Tap("settings-difficulty");
            Audit("difficulty-layer", "difficulty",
                "difficulty-level-easy", "difficulty-level-medium", "difficulty-level-hard", "difficulty-back");
            AssertNone();
        }

        [UnityTest]
        public IEnumerator Screens_ChallengeAndDaily([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return BootSe(language);
            yield return Tap("menu-challenge");
            Audit("challenge-layer", "challenge", "challenge-play", "challenge-back");
            yield return Tap("challenge-play");
            Audit("challenge-layer", "challenge with error", "challenge-play", "challenge-back");
            yield return Tap("challenge-back");
            yield return Tap("menu-daily");
            Audit("daily-layer", "daily", "daily-play", "daily-back");
            AssertNone();
        }

        private static readonly string[] DrillButtons = { "drills-item-drive", "drills-item-volley", "drills-item-serve", "drills-start", "drills-guided-rally", "drills-back" };

        [UnityTest]
        public IEnumerator Screens_Drills([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return BootSe(language);
            yield return Tap("menu-drill");
            foreach (var drill in new[] { "drive", "volley", "serve" })
            {
                yield return Tap("drills-item-" + drill);
                Audit("drills-layer", "drills " + drill, DrillButtons);
            }
            app.Tuning.Set("practice.enabled", 0);
            yield return Tap("drills-start");
            Assert.That(Shown(Find("drills-error")), Is.True, "fixture: the start was refused");
            Audit("drills-layer", "drills error", DrillButtons);
            app.Tuning.Set("practice.enabled", 1);
            AssertNone();
        }

        [UnityTest]
        public IEnumerator Screens_MatchSetup([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return BootSe(language);
            PlayerPrefs.DeleteKey(MatchSetup.Key);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            yield return Tap("menu-play");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchSetup));
            string[] levels = { "match-setup-level-easy", "match-setup-level-medium", "match-setup-level-hard" };
            string[] courts = { "match-setup-court-barrio", "match-setup-court-cobre", "match-setup-court-noche", "match-setup-court-show" };
            var names = new[] { "match-setup-prev", "match-setup-next", "match-setup-format-0", "match-setup-format-1", "match-setup-format-2",
                "match-setup-show", "match-setup-play", "match-setup-skip", "match-setup-back" }.Concat(levels).Concat(courts).ToArray();
            foreach (var chosen in levels.Concat(courts))
            {
                yield return Tap(chosen);
                Audit("match-setup-layer", "match setup " + chosen, names);
            }
            AssertNone();
        }

        [UnityTest]
        public IEnumerator Screens_PlayerPicker([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return BootSe(language);
            yield return Tap("menu-player");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
            Audit("picker-layer", "player picker", "picker-back", "picker-prev", "picker-next", "picker-confirm");
            AssertNone();
        }

        // ---- 4. Camino a Los Angeles: every plate is judged scrolled into view, then the foot, then the question ----
        [UnityTest]
        public IEnumerator Career([Values(Language.Spanish, Language.English)] Language language)
        {
            ZCareerPrefs.Seed(4);
            yield return BootSe(language);
            yield return Tap("menu-career");
            var scroll = root.Q<ScrollView>("career-scroll");
            Assert.That(scroll, Is.Not.Null);
            for (int i = 1; i <= CareerLadder.Stages.Count; i++)
            {
                var plate = Find<Button>("career-stage-" + i);
                scroll.ScrollTo(plate);
                yield return Settle();
                string where = Where("career stage " + i);
                if (!Shown(plate) || !WhollyVisible(plate)) failures.Add(where + ": career-stage-" + i + " is not wholly shown after scrolling to it");
                else Judge(plate, where);
            }
            foreach (var name in new[] { "career-back", "career-restart" })
            {
                var button = Find<Button>(name);
                if (!Shown(button)) failures.Add(Where("career foot") + ": " + name + " is not shown");
                else Judge(button, Where("career foot"));
            }
            yield return Tap("career-restart");
            foreach (var name in new[] { "career-restart-yes", "career-restart-no" })
            {
                var button = Find<Button>(name);
                if (!Shown(button)) failures.Add(Where("career asking") + ": " + name + " is not shown");
                else Judge(button, Where("career asking"));
            }
            AssertNone();
        }

        // ---- 5. Guided tutorial ----
        // Disposed in the teardown (CleanupClip), whatever fails on the way.
        private ZGuidedRallyDriver guidedDriver;
        private IEnumerator OpenGuided(Language language)
        {
            yield return BootSe(language);
            guidedDriver = new ZGuidedRallyDriver(app, Refresh);
            // The guide was seen (BootSe's default), so its way in is the button of the chooser.
            yield return Tap("menu-drill");
            yield return Tap(ZGuidedRallyDriver.Entry);
            guidedDriver.Frame(0);
            yield return Settle();
            ZGuidedRallyDriver.AssertGuidedLayer(root);
        }

        [UnityTest]
        public IEnumerator Guided_LessonErrorAndSuspended([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return OpenGuided(language);
            Audit(ZGuidedRallyDriver.Layer, "guided lesson", ZGuidedRallyDriver.Skip, "guided-rally-to-menu");
            // The error state has no cheap public way in: the private Fail is what every failure path calls.
            typeof(GuidedTutorial).GetMethod("Fail", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(guidedDriver.Guide, new object[] { "test-error" });
            guidedDriver.Frame(0);
            yield return Settle();
            Audit(ZGuidedRallyDriver.Layer, "guided error", ZGuidedRallyDriver.Skip, "guided-rally-to-menu", "guided-rally-retry");
            yield return Tap("guided-rally-to-menu");
            yield return Tap("menu-drill");
            yield return Tap(ZGuidedRallyDriver.Entry);
            guidedDriver.Guide.Suspend();
            guidedDriver.Frame(0);
            yield return Settle();
            Audit(ZGuidedRallyDriver.Layer, "guided suspended", ZGuidedRallyDriver.Skip, "guided-rally-to-menu", "guided-rally-continue");
            AssertNone();
        }

        [UnityTest]
        public IEnumerator Guided_Summary([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return OpenGuided(language);
            guidedDriver.CompleteWithFourFailedSwings();
            yield return Settle();
            Audit(ZGuidedRallyDriver.Layer, "guided summary", "guided-rally-again", ZGuidedRallyDriver.GoToMatch, "guided-rally-back");
            AssertNone();
        }
    }
}
