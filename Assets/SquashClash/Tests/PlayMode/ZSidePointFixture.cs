using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // Shared harness of the «Puntos por lado» tests (spec 2026-12-15-puntos-por-lado): a real match on a simulated phone, driven by hand and recounted by SideOracle.
    public abstract class ZSidePointFixture : ZDeviceFixture
    {
        protected const string RowName = "match-result-sides", LabelName = "match-result-sides-label", ForehandName = "match-result-sides-forehand",
            SeparatorName = "match-result-sides-separator", BackhandName = "match-result-sides-backhand", StrongClass = "sc-result-side--strong";
        protected const string LongestSummary = "Tus puntos: 10 largos · 10 cortos · 10 errores del rival";
        protected const string LongestStroke = "Golpe del partido: 99 dos paredes ganadores";
        protected const string OneRecord = "¡Nuevo récord! Rally más largo: 23 golpes";
        protected const string FourRecords = "¡Nuevo récord! Rally más largo: 23 golpes · Mejor racha: 1 victoria · Mayor diferencia: 7 puntos · Victoria más rápida: 4:12";
        protected const string FiveRecords = "¡Nuevo récord! Rally más largo: 23 golpes · Mejor racha: 2 victorias · Mayor diferencia: 7 puntos · Victoria más rápida: 4:12 · Racha de puntos: 12 seguidos";
        protected static readonly RivalStyleId[] Styles = { RivalStyleId.Fondista, RivalStyleId.Definidor, RivalStyleId.Completo };

        internal SideOracle oracle;
        protected bool booted;
        private bool previousExtendedCardOn, previousLeftHand, previousRecords;
        private Language previousLanguage, testLanguage;
        private Action<string> previousCopy;

        [SetUp]
        public void SaveSidePointState()
        {
            previousExtendedCardOn = RallyHud.ExtendedCardOn;
            previousLeftHand = Handedness.Left;
            previousRecords = PersonalRecords.Enabled;
            previousLanguage = Loc.Current;
            previousCopy = ChallengeShare.Copy;
            testLanguage = previousLanguage;
            RallyHud.ExtendedCardOn = true;
            ChallengeShare.Copy = _ => { };
            ZCareerPrefs.SaveAndClear();
        }

        [OneTimeTearDown]
        public void RestoreSidePointPrefs() => ZCareerPrefs.Restore();

        [UnityTearDown]
        public IEnumerator CleanupSidePoints()
        {
            SceneManager.sceneLoaded -= SelectLanguage;
            oracle?.Dispose();
            oracle = null;
            BeforeShutdown();
            RallyHud.ExtendedCardOn = previousExtendedCardOn;
            PersonalRecords.Enabled = previousRecords;
            ChallengeShare.Copy = previousCopy;
            Loc.Current = previousLanguage;
            try
            {
                if (booted) { booted = false; yield return Shutdown(); }
            }
            finally
            {
                Handedness.Left = previousLeftHand;
                ZCareerPrefs.Restore();
            }
        }

        protected virtual void BeforeShutdown() { }

        private void SelectLanguage(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Main") Loc.Current = testLanguage;
        }

        protected IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        // Boots the menu in the given language, with the oracle listening before any match exists.
        protected IEnumerator OpenMenu(PhoneScreen screen, Language language)
        {
            testLanguage = language;
            SceneManager.sceneLoaded += SelectLanguage;
            booted = true;
            yield return Boot(screen, true);
            SceneManager.sceneLoaded -= SelectLanguage;
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            PlayerPrefs.SetInt(FirstRunFlow.RivalMatchesKey, 0);
            Handedness.Left = false;
            rally.SetNewServe(false);
            oracle = new SideOracle(app);
            yield return Settle();
            Assert.That(Loc.Current, Is.EqualTo(language));
        }

        protected void SetLevel(string level)
        {
            Click("menu-settings");
            Click("settings-difficulty");
            Click("difficulty-level-" + level);
            Click("difficulty-back");
            Click("settings-back");
        }

        // The same seeded Demo as ZPointSummaryTests: seed 9, Medium, autopilot with 30 ms of timing noise.
        protected IEnumerator StartDemo(PhoneScreen screen, RivalStyleId style = RivalStyleId.Fondista, Action beforePlay = null)
        {
            yield return OpenMenu(screen, Language.Spanish);
            rally.Autopilot = true;
            rally.AutopilotTimingSigmaMs = 30;
            rally.Seed = 9;
            rally.StyleOverride = style;
            SetLevel("medium");
            beforePlay?.Invoke();
            Click("menu-play");
            yield return Settle();
            Assert.That(rally.Match, Is.Not.Null, "the Demo match starts");
        }

        // For scenarios that advance the host without Tick before a human contact is solved: with fatigue on, the director reads the energy
        // at the contact step, and it can only bring the energy one second (120 steps) past the last Tick. Same switch as ZVolleyV2Tests and ZBoastTests.
        protected void FatigueOff() => app.Tuning.Set("fatigue.enabled", 0);

        // For scenarios that need a rival error when the seeded Demo has none: only the Medium rival's aim and power noise grow. Read at the next point.
        protected void NoisyRival()
        {
            var p = rally.Params.Clone();
            p.MediumAimSigma = .6;
            p.MediumPowerSigma = .4;
            rally.SetParams(p);
        }

        // One frame of ZDeviceFixture.Drive without the views: advance, process, tick (numbered and recorded by the oracle).
        protected void Step()
        {
            app.Host.Advance(StepReal);
            oracle.Advances++;
            controller.ProcessPending();
            oracle.Tick();
        }

        protected bool Run(Func<bool> until, double maxRealSeconds = 1500)
        {
            int limit = (int)(maxRealSeconds / StepReal);
            for (int i = 0; i < limit; i++)
            {
                if (until()) return true;
                Step();
            }
            return until();
        }

        protected IEnumerator OpenCard()
        {
            Refresh();
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Settle();
        }

        protected IEnumerator FinishDemo()
        {
            Assert.That(Run(() => rally.Phase == RallyPhase.MatchOver), Is.True, "the Demo match finishes");
            yield return OpenCard();
        }

        protected void WaitForBodies()
        {
            Assert.That(Drive(() => rally.Human.Phase == BodyPhase.Waiting && rally.Rival.Phase == BodyPhase.Waiting, 30), Is.True, "both bodies end up waiting");
        }

        protected void AssertOracleClean()
            => Assert.That(oracle.Failures, Is.Empty, "independent recount: " + string.Join("\n", oracle.Failures) + "\n" + oracle.Report());

        // ---- the row ----
        protected static string VisibleText(VisualElement element)
            => string.Join(" ", element.Query<TextElement>().ToList().Where(e => Shown(e) && !string.IsNullOrEmpty(e.text)).Select(e => e.text));

        protected static string ExpectedLine(int forehand, int backhand, Language language)
        {
            int f = (int)Math.Floor(100d * forehand / (forehand + backhand) + .5), b = 100 - f;
            string fore = Loc.Get("trait.forehand", language), back = Loc.Get("trait.backhand", language);
            return language == Language.Spanish
                ? "Por lado: " + fore + " " + f + " % · " + back + " " + b + " %"
                : "By side: " + fore + " " + f + "% · " + back + " " + b + "%";
        }

        // Layout tests show the row with its longest text, as ZChallengeTests does for the stroke and the record.
        protected VisualElement ForceRow(Language language)
        {
            var row = Find(RowName);
            row.style.display = DisplayStyle.Flex;
            bool spanish = language == Language.Spanish;
            Find<TextElement>(LabelName).text = spanish ? "Por lado:" : "By side:";
            Find<TextElement>(ForehandName).text = Loc.Get("trait.forehand", language) + (spanish ? " 100 %" : " 100%");
            Find<TextElement>(SeparatorName).text = "·";
            Find<TextElement>(BackhandName).text = Loc.Get("trait.backhand", language) + (spanish ? " 0 %" : " 0%");
            foreach (var text in row.Query<TextElement>().ToList()) text.style.display = DisplayStyle.Flex;
            return row;
        }

        protected void AssertRowIsOneLine(string context)
        {
            var row = Find(RowName);
            Assert.That(Shown(row), Is.True, context + ": the row is shown");
            var texts = new[] { LabelName, ForehandName, SeparatorName, BackhandName }.Select(name => Find<TextElement>(name)).ToArray();
            float middle = texts[0].worldBound.center.y;
            foreach (var text in texts)
            {
                Assert.That(Shown(text), Is.True, context + ": " + text.name + " is shown");
                Assert.That(text.worldBound.center.y, Is.EqualTo(middle).Within(3f), context + ": " + text.name + " is on the row's one line");
                Assert.That(text.worldBound.height, Is.LessThanOrEqualTo(text.resolvedStyle.fontSize * 1.9f + text.resolvedStyle.paddingTop + text.resolvedStyle.paddingBottom), context + ": " + text.name + " does not wrap");
                var need = text.MeasureTextSize(text.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                Assert.That(need.x, Is.LessThanOrEqualTo(text.contentRect.width + 1.5f), context + ": " + text.name + " is read in full");
            }
        }

        // The 0.5 tolerance of ZDeviceFixture.AssertFits between buttons: up to half a unit of crossing.
        protected static bool Apart(Rect a, Rect b)
            => a.xMax <= b.xMin + .5f || b.xMax <= a.xMin + .5f || a.yMax <= b.yMin + .5f || b.yMax <= a.yMin + .5f;

        protected Rect ProjectBox(IEnumerable<MeshRenderer> parts)
        {
            var camera = UnityEngine.Camera.main;
            var viewport = camera.rect;
            var panel = root.worldBound;
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            int count = 0;
            foreach (var part in parts)
            {
                count++;
                var bounds = part.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var signs = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                    var p = camera.WorldToViewportPoint(bounds.center + Vector3.Scale(bounds.extents, signs));
                    var projected = new Vector2(panel.xMin + (viewport.x + p.x * viewport.width) * panel.width,
                        panel.yMin + (1 - viewport.y - p.y * viewport.height) * panel.height);
                    min = Vector2.Min(min, projected);
                    max = Vector2.Max(max, projected);
                }
            }
            Assert.That(count, Is.Positive, "the figure has the meshes under measurement");
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // The boxes #144 measures: the whole body except the shadow, or torso, head and racket for the five-part record.
        protected List<(string name, Rect box)> FigureBoxes(bool upperBodyOnly)
        {
            var boxes = new List<(string, Rect)>();
            foreach (var player in new[] { app.Players.Human, app.Players.Rival })
            {
                var parts = player.GetComponentInChildren<CharacterView>(true).GetComponentsInChildren<MeshRenderer>();
                if (upperBodyOnly)
                    foreach (string part in new[] { "Torso", "Head", "Racket" })
                        boxes.Add((player.name + " " + part, ProjectBox(parts.Where(p => p.name == part))));
                else
                    boxes.Add((player.name + " body", ProjectBox(parts.Where(p => p.name != "Contact shadow"))));
            }
            return boxes;
        }

        protected void AssertRowClearOfFigures(bool upperBodyOnly, string context)
        {
            var row = Find(RowName).worldBound;
            foreach (var (name, box) in FigureBoxes(upperBodyOnly))
                Assert.That(row.Overlaps(box), Is.False, context + ": the row " + row + " covers " + name + " " + box);
        }

        protected void AssertFiguresClearOfCard(bool upperBodyOnly, string context)
        {
            var card = Find("match-result-card").worldBound;
            var header = Find("boot-header").worldBound;
            foreach (var (name, box) in FigureBoxes(upperBodyOnly))
            {
                Assert.That(box.Overlaps(card), Is.False, context + ": " + name + " " + box + " crosses card " + card);
                Assert.That(box.Overlaps(header), Is.False, context + ": " + name + " " + box + " crosses header " + header);
            }
        }

        protected void SetVisibleText(string name, string text)
        {
            var label = Find<Label>(name);
            label.text = text;
            label.style.display = DisplayStyle.Flex;
        }
    }
}
