using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZPointSummaryTests : ZDeviceFixture
    {
        private const string SummaryName = "match-result-summary";
        private const string LongestSummary = "Tus puntos: 10 largos · 10 cortos · 10 errores del rival";
        private const string LongestStroke = "Golpe del partido: 99 dos paredes ganadores";
        private const string FourRecords = "¡Nuevo récord! Rally más largo: 23 golpes · Mejor racha: 1 victoria · Mayor diferencia: 7 puntos · Victoria más rápida: 4:12";
        private const string FiveRecords = "¡Nuevo récord! Rally más largo: 23 golpes · Mejor racha: 2 victorias · Mayor diferencia: 7 puntos · Victoria más rápida: 4:12 · Racha de puntos: 12 seguidos";
        private const double ClockDerivedToleranceMs = 1e-6;
        // Millisecond values obtained by subtracting wall-clock times, inside the escaped payload.
        private static readonly Regex ClockDerived =
            new Regex(@"(\\""(?:DeltaMs|OrderAgeMs|QuantizationErrorMsSigned)\\"":)([-+0-9.eE]+)");
        private static readonly RivalStyleId[] Styles = { RivalStyleId.Fondista, RivalStyleId.Definidor, RivalStyleId.Completo };
        private bool previousExtendedCardOn;
        private bool previousLeftHand;
        private bool booted;
        private int previousRivalMatches, previousLevel;

        [Serializable]
        private sealed class Metric
        {
            public string kind, payload, ts;
        }

        [Serializable]
        private sealed class PointMetric
        {
            public string matchId, winner, cause, bounce;
            public int point;
        }

        [Serializable]
        private sealed class MenuMetric
        {
            public string screen, action;
        }

        [SetUp]
        public void SaveOptions()
        {
            previousExtendedCardOn = RallyHud.ExtendedCardOn;
            previousLeftHand = Handedness.Left;
            previousRivalMatches = PlayerPrefs.GetInt(FirstRunFlow.RivalMatchesKey, -1);
            previousLevel = PlayerPrefs.GetInt("sc.firstRun.level", -1);
            RallyHud.ExtendedCardOn = true;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            RallyHud.ExtendedCardOn = previousExtendedCardOn;
            if (booted)
                yield return Shutdown();
            Handedness.Left = previousLeftHand;
            RestorePreference(FirstRunFlow.RivalMatchesKey, previousRivalMatches);
            RestorePreference("sc.firstRun.level", previousLevel);
        }

        private static void RestorePreference(string key, int value)
        {
            if (value < 0) PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetInt(key, value);
        }

        // The same seeded Demo and simulated screens as the compact card tests.
        private IEnumerator StartDemo(PhoneScreen screen, RivalStyleId style = RivalStyleId.Fondista)
        {
            booted = true;
            yield return Boot(screen, true);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
            PlayerPrefs.SetInt(FirstRunFlow.RivalMatchesKey, 0);
            Handedness.Left = false;
            rally.SetNewServe(false);
            rally.Autopilot = true;
            rally.AutopilotTimingSigmaMs = 30;
            rally.Seed = 9;
            rally.StyleOverride = style;
            Click("menu-settings");Click("settings-difficulty");Click("difficulty-level-medium");Click("difficulty-back");Click("settings-back");
            Click("menu-play");
            yield return Settle();
            Assert.That(rally.Match, Is.Not.Null, "the Demo match starts");
        }

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        private IEnumerator FinishDemo()
        {
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 1500), Is.True, "the Demo match finishes");
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Settle();
        }

        private string[] MetricLines() => File.ReadAllLines(app.Metrics.CurrentFilePath);

        private Metric[] Events() => MetricLines().Select(JsonUtility.FromJson<Metric>).ToArray();

        // Interpret the recorded rows independently of the Core counter and the point classification helpers.
        private void AssertMatchesCurrentScore(Label label)
        {
            var events = Events();
            var matchId = JsonUtility.FromJson<PointMetric>(events.Last(e => e.kind == "match-start").payload).matchId;
            var points = events.Where(e => e.kind == "point-end")
                .Select(e => JsonUtility.FromJson<PointMetric>(e.payload))
                .Where(p => p.matchId == matchId).ToArray();
            Assert.That(points.Select(p => p.point), Is.EqualTo(Enumerable.Range(1, rally.PointsPlayed)));
            var human = points.Where(p => p.winner == "human").ToArray();
            var strokes = human.Where(p => p.cause == "winner" || p.cause == "unreachable").ToArray();
            var longs = strokes.Count(p => p.bounce == "long");
            var shorts = strokes.Count(p => p.bounce == "short");
            var errors = human.Count(p => p.cause == "error" || p.cause == "tin");
            Assert.That(longs + shorts + errors, Is.EqualTo(rally.Match.Human), "all player points are classified");
            var expected = new List<string>();
            if (longs > 0) expected.Add(longs == 1 ? "1 largo" : longs + " largos");
            if (shorts > 0) expected.Add(shorts == 1 ? "1 corto" : shorts + " cortos");
            if (errors > 0) expected.Add(errors == 1 ? "1 error del rival" : errors + " errores del rival");
            Assert.That(label.text, Is.EqualTo(expected.Count == 0 ? "" : "Tus puntos: " + string.Join(" · ", expected)));
            Assert.That(Shown(label), Is.EqualTo(expected.Count > 0), "visibility follows the player score");
        }

        // (b) A complete Demo match uses only the player points of its own match ID.
        [UnityTest]
        public IEnumerator SummaryMatchesTheRecordedPlayerPoints()
        {
            yield return StartDemo(Phones[2]);
            yield return FinishDemo();
            Assert.That(rally.Match.Human, Is.Positive, "the Demo yields player points");
            AssertMatchesCurrentScore(Find<Label>(SummaryName));
        }

        // (c) Use the real buttons, then check each new result against its own metric rows.
        [UnityTest]
        public IEnumerator RematchAndLeavingStartWithAnEmptySummary()
        {
            yield return StartDemo(Phones[2]);
            yield return FinishDemo();
            var summary = Find<Label>(SummaryName);
            Assert.That(Shown(summary), Is.True, "the line shows in the first result");
            Click("match-result-rematch");
            yield return Settle();
            Assert.That(rally.Match.Human, Is.Zero);
            Assert.That(Shown(summary), Is.False);
            yield return FinishDemo();
            AssertMatchesCurrentScore(summary);

            Click("match-result-menu");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(Shown(summary), Is.False);
            Click("menu-play");
            yield return Settle();
            Assert.That(rally.Match.Human, Is.Zero);
            yield return FinishDemo();
            AssertMatchesCurrentScore(summary);
        }

        [UnityTest]
        public IEnumerator ExtendedCardSwitchHidesTheSummary()
        {
            yield return StartDemo(Phones[2]);
            yield return FinishDemo();
            var summary = Find<Label>(SummaryName);
            Assert.That(Shown(summary), Is.True, "the extended card shows the line");

            RallyHud.ExtendedCardOn = false;
            Click("match-result-rematch");
            yield return Settle();
            yield return FinishDemo();
            Assert.That(rally.Match.Human, Is.Positive);
            Assert.That(Shown(Find("match-result")), Is.True);
            Assert.That(Shown(summary), Is.False, "the basic card hides the line even with player points");
        }

        // (d) Match the real result layout, with the longest approved texts forced as in the PR 1 layout tests.
        [UnityTest]
        public IEnumerator LongestSummaryFitsWithTheStrokeAndRecords(
            [ValueSource(nameof(Phones))] PhoneScreen screen, [ValueSource(nameof(Styles))] RivalStyleId style)
        {
            yield return StartDemo(screen, style);
            yield return FinishDemo();
            Assert.That(Drive(() => rally.Human.Phase == BodyPhase.Waiting && rally.Rival.Phase == BodyPhase.Waiting, 30),
                Is.True, "both bodies end up waiting");
            app.DevTools = false;
            Find("dev-toggle").style.display = DisplayStyle.None;
            yield return Settle();

            var summary = Find<Label>(SummaryName);
            Assert.That(Shown(summary), Is.True, "the result shows the summary before the layout measurement");
            var card = Find("match-result-card");
            var children = card.Children().ToList();
            Assert.That(children.IndexOf(summary), Is.EqualTo(children.IndexOf(Find("match-result-last")) + 1));
            Assert.That(children.IndexOf(Find("match-result-duration")), Is.EqualTo(children.IndexOf(summary) + 1));
            var highlight = Find<Label>("match-result-highlight");
            var record = Find<Label>("match-result-record");
            highlight.text = LongestStroke;
            highlight.style.display = DisplayStyle.Flex;
            record.text = FourRecords;
            record.style.display = DisplayStyle.Flex;
            summary.text = "Tus puntos: 1 largo";
            yield return Settle();
            float oneLine = summary.worldBound.height;
            Assert.That(oneLine, Is.Positive);

            summary.text = LongestSummary;
            yield return Settle();
            string context = phone + " " + style;
            AssertResultFits(summary, oneLine, context + " (b3)");
            AssertFiguresClear(context + " (b3)", false);

            record.text = FiveRecords;
            yield return Settle();
            AssertResultFits(summary, oneLine, context + " (c)");
            AssertFiguresClear(context + " (c)", true);
        }

        private void AssertResultFits(Label summary, float oneLine, string context)
        {
            AssertFits("match-result", context);
            Assert.That(Shown(summary), Is.True, context);
            Assert.That(summary.worldBound.height, Is.LessThanOrEqualTo(2 * oneLine + 2), context + ": two lines at most");
            var measured = summary.MeasureTextSize(summary.text, summary.contentRect.width, VisualElement.MeasureMode.Exactly,
                0, VisualElement.MeasureMode.Undefined);
            Assert.That(measured.y, Is.LessThanOrEqualTo(summary.contentRect.height + 1.5f), context + ": the full summary fits");
            Assert.That(Find("match-result-card").worldBound.Contains(summary.worldBound.min), Is.True, context);
            Assert.That(Find("match-result-card").worldBound.Contains(summary.worldBound.max), Is.True, context);
            foreach (string part in new[] { "kicker", "title", "score", "last", "duration", "longest", "highlight", "record" })
                Assert.That(Shown(Find("match-result-" + part)), Is.True, context + ": " + part);
            foreach (string name in new[] { "match-result-rematch", "match-result-menu" })
            {
                var button = Find<Button>(name);
                Assert.That(Shown(button), Is.True, context + ": " + name);
                Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(44f), context + ": " + name);
            }
            Assert.That(Shown(Find("dev-toggle")), Is.False, context + ": player view");
        }

        private void AssertFiguresClear(string context, bool upperBodyOnly)
        {
            var card = Find("match-result-card").worldBound;
            var header = Find("boot-header").worldBound;
            foreach (var player in new[] { app.Players.Human, app.Players.Rival })
            {
                var figure = player.GetComponentInChildren<CharacterView>(true);
                var parts = figure.GetComponentsInChildren<MeshRenderer>();
                if (upperBodyOnly)
                {
                    foreach (string part in new[] { "Torso", "Head", "Racket" })
                        AssertClear(ProjectBox(parts.Where(p => p.name == part)), card, header, context + " " + player.name + " " + part);
                }
                else
                {
                    AssertClear(ProjectBox(parts.Where(p => p.name != "Contact shadow")), card, header, context + " " + player.name);
                }
            }
        }

        private static void AssertClear(Rect body, Rect card, Rect header, string context)
        {
            Assert.That(body.Overlaps(card), Is.False, context + ": figure " + body + " crosses card " + card);
            Assert.That(body.Overlaps(header), Is.False, context + ": figure " + body + " crosses header " + header);
        }

        private Rect ProjectBox(IEnumerable<MeshRenderer> parts)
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

        // (e) Compare the full written transcript, retaining the order, fields, and deterministic values.
        // Each fresh run has its own wall-clock timestamps, wall-clock offsets and costs, real duration and match ID.
        [UnityTest]
        public IEnumerator ExtendedCardKeepsTheMatchMetricTranscript()
        {
            RallyHud.ExtendedCardOn = false;
            yield return StartDemo(Phones[2]);
            yield return FinishDemo();
            var baseline = MatchTranscript();
            yield return Shutdown();
            booted = false;

            RallyHud.ExtendedCardOn = true;
            yield return StartDemo(Phones[2]);
            yield return FinishDemo();
            var visible = MatchTranscript();
            Assert.That(visible.Length, Is.EqualTo(baseline.Length), "same number of metric lines");
            for (int i = 0; i < baseline.Length; i++)
                Assert.That(SameMetricLine(baseline[i], visible[i]), Is.True, "metric line " + (i + 1) + " retains its fields and order");
        }

        // Everything must match exactly, names and order included; only the clock-derived values may differ, by 1e-6 ms at most.
        private static bool SameMetricLine(string baseline, string visible)
        {
            if (ClockDerived.Replace(baseline, "$1<derived>") != ClockDerived.Replace(visible, "$1<derived>")) return false;
            var expected = ClockDerived.Matches(baseline);
            var actual = ClockDerived.Matches(visible);
            return Enumerable.Range(0, expected.Count).All(i =>
                Math.Abs(Number(actual[i]) - Number(expected[i])) <= ClockDerivedToleranceMs);
        }

        private static double Number(Match value) => double.Parse(value.Groups[2].Value, CultureInfo.InvariantCulture);

        private string[] MatchTranscript()
        {
            var lines = MetricLines();
            var events = lines.Select(JsonUtility.FromJson<Metric>).ToArray();
            var first = Array.FindIndex(events, e => e.kind == "match-start");
            var last = Array.FindLastIndex(events, e => e.kind == "match-end");
            Assert.That(first, Is.GreaterThanOrEqualTo(0));
            Assert.That(last, Is.GreaterThan(first));
            Assert.That(events.Skip(first).Count(e => e.kind == "point-end"), Is.EqualTo(rally.PointsPlayed));
            Assert.That(events.Skip(last + 1).Any(e =>
            {
                if (e.kind != "menu") return false;
                var menu = JsonUtility.FromJson<MenuMetric>(e.payload);
                return menu.screen == "result" && menu.action == "open";
            }), Is.True, "the transcript includes the result-open event");
            var id = JsonUtility.FromJson<PointMetric>(events[first].payload).matchId;
            return Enumerable.Range(first, lines.Length - first).Select(i =>
            {
                var line = lines[i].Replace(events[i].ts, "<timestamp>").Replace(id, "<matchId>");
                // Mask only the values of the wall-clock fields inside the escaped payload; their names and order stay compared.
                line = Regex.Replace(line,
                    @"(\\""(?:launchReal|frontReal|bounceReal|kInReal|kOutReal|targetReal|observedRealTime|[A-Za-z]*AtReal|[A-Za-z]*CostMs)\\"":)[-+0-9.eE]+",
                    "$1<wallClock>");
                return i == last ? Regex.Replace(line, @"(durationSeconds\\"":)[-+0-9.eE]+", "$1<duration>") : line;
            }).ToArray();
        }
    }
}
