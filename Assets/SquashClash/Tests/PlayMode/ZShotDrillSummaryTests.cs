using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // «Entrena tu golpe» PR 3 (docs/superpowers/specs/2026-12-05-entrena-tu-golpe-pr3.md): counter (c), summary (d),
    // metric in the real flow (e) and the allocation guard (f). Every run is driven by hand: no yield inside a run,
    // because the practice component would feed launches in real time (PR 2 spec, section 4).
    public sealed class ZShotDrillSummaryTests : ZFirstRunFixture
    {
        [Serializable] private sealed class Line { public string kind, payload; }
        [Serializable] private sealed class DrillPayload
        {
            public string drill, reason;
            public int total, played, perfect, validEarly, validLate, early, late, noSwing, afterBounce, other;
            public double durationSeconds;
        }

        private const string LaunchKey = "practice.launch";
        private const int PreviousRecipe = 2;

        private ShotDrillMode Mode => app.ShotDrill;
        private double Repeat => app.Tuning.Applied.Get("practice.repeatSeconds");
        private double Observe => app.Host.ActiveConfig.Source.Get("practice.observeMaxSeconds");

        [UnitySetUp]
        public IEnumerator Setup()
        {
            yield return Boot(true);
            trace.Clear();
            app.Tuning.Set(LaunchKey, PreviousRecipe);
            app.LaunchCurrent();
        }

        [UnityTearDown] public IEnumerator Cleanup() => Shutdown();

        // (c) Counter

        [TestCase("drive")]
        [TestCase("volley")]
        public void Counter_FollowsTheBall(string id)
        {
            Start(id);
            int total = Mode.Current.Drill.Launches.Count;
            Assert.That(Find<Label>("drill-bar-count").text, Is.EqualTo($"Pelota 1 de {total}"));
            Assert.That(Find("drill-bar-count").style.display.value, Is.Not.EqualTo(DisplayStyle.None));
            Assert.That(Find<Label>("drill-bar-name").text, Is.EqualTo(Mode.Current.Drill.Name));
            for (int played = 1; played < total; played++)
            {
                CloseBall();
                Assert.That(Mode.Current.Played, Is.EqualTo(played));
                Refresh();
                Assert.That(Find<Label>("drill-bar-count").text, Is.EqualTo($"Pelota {played + 1} de {total}"));
                FeedNext();
            }
            CloseBall();
            Refresh();
            Assert.That(Mode.Current.Finished, Is.True);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Assert.That(Find<Label>("drill-bar-count").text, Is.EqualTo($"Pelota {total} de {total}"));
            Assert.That(Find<Label>("drill-bar-name").text, Is.EqualTo(Mode.Current.Drill.Name));
        }

        [Test]
        public void Counter_HiddenWhenCut()
        {
            app.DevTools = true;
            Start("drive");
            CloseBall();
            app.Tuning.Set(LaunchKey, 1);
            app.LaunchCurrent();
            Refresh();
            Assert.That(Mode.EndReason, Is.EqualTo("foreign-launch"));
            Assert.That(Find<Label>("drill-bar-name").text, Is.EqualTo("Tanda cortada"));
            Assert.That(Find("drill-bar-count").style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void Counter_RestartsAtOneOnRepetir()
        {
            Start("volley");
            PlayRun(_ => "none");
            ShowEndCard();
            Click("drill-end-repeat");
            Refresh();
            Assert.That(Find<Label>("drill-bar-count").text, Is.EqualTo($"Pelota 1 de {Mode.Current.Drill.Launches.Count}"));
        }

        // (d) Summary

        [Test]
        public void Summary_ShowsTheRunTotals_Drive()
        {
            Start("drive");
            // Twelve balls: Perfect, early Valid, late Valid, a swing that is too early, a swing that is too late, no order.
            // The first two recipes close the window 6 ms after T*, so a late Valid needs the later ones.
            string[] plan = { "perfect", "perfect", "early", "none", "late", "air", "slow", "none", "late", "perfect", "early", "none" };
            PlayRun(i => plan[i]);
            ShowEndCard();
            var run = Mode.Current;

            AssertCardMatches(run);
            var summary = Find("drill-end-summary");
            Assert.That(summary.parent, Is.SameAs(Find("drill-end-card")));
            var card = Find("drill-end-card");
            Assert.That(card.IndexOf(summary), Is.GreaterThan(card.IndexOf(Find("drill-end-text"))));
            Assert.That(card.IndexOf(summary), Is.LessThan(card.IndexOf(Find("drill-end-repeat"))));
            Assert.That(root.Q("drill-end-row-afterbounce"), Is.Null);
            Assert.That(root.Q("drill-end-row-other"), Is.Null);
            Assert.That(run.Count(ShotDrillVerdict.Perfect), Is.GreaterThan(0), string.Join(" ", trace));
            Assert.That(run.Count(ShotDrillVerdict.ValidEarly), Is.GreaterThan(0), string.Join(" ", trace));
            Assert.That(run.Count(ShotDrillVerdict.ValidLate), Is.GreaterThan(0), string.Join(" ", trace));
            Assert.That(run.Count(ShotDrillVerdict.Early), Is.GreaterThan(0), string.Join(" ", trace));
            Assert.That(run.Count(ShotDrillVerdict.Late), Is.GreaterThan(0), string.Join(" ", trace));
            Assert.That(run.Count(ShotDrillVerdict.NoSwing), Is.GreaterThan(0), string.Join(" ", trace));
        }

        [Test]
        public void Summary_ShowsTheRunTotals_VolleyWithAnAfterBounceStroke()
        {
            Start("volley");
            PlayRun(i => i < 2 ? "perfect" : "none");
            ShowEndCard();
            var run = Mode.Current;

            AssertCardMatches(run);
            Assert.That(run.Count(ShotDrillVerdict.AfterBounce), Is.EqualTo(1));
            Assert.That(run.Count(ShotDrillVerdict.Perfect), Is.EqualTo(1), "the stroke after the bounce is not a Perfect");
            Assert.That(Find<Label>("drill-end-row-afterbounce-label").text, Is.EqualTo("Después del bote"));
            Assert.That(Find<Label>("drill-end-row-afterbounce-count").text, Is.EqualTo("1"));
            Assert.That(Find<Label>("drill-end-row-valid-count").text, Is.EqualTo("0"));
        }

        [Test]
        public void Summary_ResetsOnRepetir()
        {
            Start("drive");
            PlayRun(i => i < 4 ? "perfect" : "none");
            ShowEndCard();
            Assert.That(Find<Label>("drill-end-row-perfect-count").text, Is.EqualTo("4"));
            Click("drill-end-repeat");
            Assert.That(Mode.Active, Is.True);
            PlayRun(_ => "none");
            ShowEndCard();

            var run = Mode.Current;
            AssertCardMatches(run);
            Assert.That(Find<Label>("drill-end-row-perfect-count").text, Is.EqualTo("0"));
            Assert.That(Find<Label>("drill-end-row-noswing-count").text, Is.EqualTo(run.Drill.Launches.Count.ToString()));
        }

        // (e) Metric in the real flow

        [TestCase("finished")]
        [TestCase("stopped")]
        [TestCase("rally")]
        [TestCase("foreign-launch")]
        public void Metric_OneLinePerRun(string reason)
        {
            app.DevTools = true;
            int before = DrillLines().Length;
            Start("drive");
            ShotDrillRun run;
            if (reason == "finished")
            {
                PlayRun(i => i % 3 == 0 ? "perfect" : "none");
                run = Mode.Current;
                ShowEndCard();
                Click("drill-end-menu");
            }
            else
            {
                run = Mode.Current;
                PlayBall("perfect");
                CloseBall();
                Assert.That(run.Played, Is.EqualTo(1));
                if (reason == "stopped")
                    Click("drill-exit");
                else if (reason == "rally")
                    Assert.That(rally.StartMatch(), Is.True);
                else
                {
                    app.Tuning.Set(LaunchKey, 1);
                    app.LaunchCurrent();
                }
                flow.TickDrillEnd(Observe + Repeat + .1);
            }

            var lines = DrillLines().Skip(before).ToArray();
            Assert.That(lines, Has.Length.EqualTo(1), "exactly one drill-run line");
            var line = lines[0];
            Assert.That(line.drill, Is.EqualTo("drive"));
            Assert.That(line.reason, Is.EqualTo(reason));
            Assert.That(line.total, Is.EqualTo(run.Drill.Launches.Count));
            Assert.That(line.played, Is.EqualTo(run.Played));
            Assert.That(line.played, Is.EqualTo(reason == "finished" ? run.Drill.Launches.Count : 1));
            Assert.That((line.perfect, line.validEarly, line.validLate, line.early, line.late, line.noSwing, line.afterBounce, line.other),
                Is.EqualTo((run.Count(ShotDrillVerdict.Perfect), run.Count(ShotDrillVerdict.ValidEarly), run.Count(ShotDrillVerdict.ValidLate),
                    run.Count(ShotDrillVerdict.Early), run.Count(ShotDrillVerdict.Late), run.Count(ShotDrillVerdict.NoSwing),
                    run.Count(ShotDrillVerdict.AfterBounce), run.Count(ShotDrillVerdict.Other))));
            Assert.That(line.durationSeconds, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void Metric_FinishedLineMatchesTheCard()
        {
            Start("drive");
            PlayRun(i => i < 6 ? "perfect" : "none");
            ShowEndCard();
            var lines = DrillLines();
            Assert.That(lines, Is.Not.Empty, "a drill-run line");
            var line = lines.Last();
            Assert.That(line.reason, Is.EqualTo("finished"));
            Assert.That(line.played, Is.EqualTo(Mode.Current.Drill.Launches.Count));
            Assert.That(Find<Label>("drill-end-row-perfect-count").text, Is.EqualTo(line.perfect.ToString()));
            Assert.That(Find<Label>("drill-end-row-noswing-count").text, Is.EqualTo(line.noSwing.ToString()));
            Assert.That(Find<Label>("drill-end-row-valid-count").text, Is.EqualTo((line.validEarly + line.validLate).ToString()));
        }

        // Coverage of existing behaviour: these pass from the start. Each test boots its own app, so EndSession leaks nowhere.
        [Test]
        public void Metric_QuitMidRunCarriesTheTotals()
        {
            Start("drive");
            var run = Mode.Current;
            int before = DrillLines().Length;
            PlayBall("perfect");
            CloseBall();
            FeedNext();
            CloseBall();
            Assert.That(run.Played, Is.EqualTo(2));
            Assert.That(run.Count(ShotDrillVerdict.Perfect), Is.EqualTo(1));
            Assert.That(run.Count(ShotDrillVerdict.NoSwing), Is.EqualTo(1));

            app.UserEvents.EndSession();

            var lines = DrillLines().Skip(before).ToArray();
            Assert.That(lines, Has.Length.EqualTo(1), "exactly one drill-run line");
            Assert.That((lines[0].drill, lines[0].reason, lines[0].total, lines[0].played), Is.EqualTo(("drive", "quit", run.Drill.Launches.Count, 2)));
            Assert.That((lines[0].perfect, lines[0].validEarly, lines[0].validLate, lines[0].early, lines[0].late, lines[0].noSwing, lines[0].afterBounce, lines[0].other),
                Is.EqualTo((run.Count(ShotDrillVerdict.Perfect), run.Count(ShotDrillVerdict.ValidEarly), run.Count(ShotDrillVerdict.ValidLate),
                    run.Count(ShotDrillVerdict.Early), run.Count(ShotDrillVerdict.Late), run.Count(ShotDrillVerdict.NoSwing),
                    run.Count(ShotDrillVerdict.AfterBounce), run.Count(ShotDrillVerdict.Other))));
        }

        [Test]
        public void Metric_RepetirWritesTwoLines()
        {
            int before = DrillLines().Length;
            Start("drive");
            PlayRun(i => i == 0 ? "perfect" : "none");
            ShowEndCard();
            Click("drill-end-repeat");
            Assert.That(Mode.Active, Is.True);
            PlayRun(_ => "none");
            ShowEndCard();

            var lines = DrillLines().Skip(before).ToArray();
            Assert.That(lines.Select(line => line.reason), Is.EqualTo(new[] { "finished", "finished" }));
            Assert.That(lines.Select(line => line.perfect), Is.EqualTo(new[] { 1, 0 }));
            Assert.That(lines.Select(line => line.played), Is.EqualTo(new[] { 12, 12 }));
        }

        [Test]
        public void Metric_RallyDuringClosingWritesNoSecondLine()
        {
            int before = DrillLines().Length;
            Start("drive");
            PlayRun(_ => "none");
            Assert.That(Mode.Current.Finished, Is.True);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None), "still closing");
            Assert.That(rally.StartMatch(), Is.True);
            flow.TickDrillEnd(Observe + Repeat + .1);
            Refresh();

            var lines = DrillLines().Skip(before).ToArray();
            Assert.That(lines, Has.Length.EqualTo(1));
            Assert.That(lines[0].reason, Is.EqualTo("finished"));
        }

        [Test]
        public void Metric_NothingWithoutADrill()
        {
            app.DevTools = true;
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            Click("menu-practice");
            Assert.That(Drive(() => !app.Host.IsRunning), Is.True);
            app.Practice.Tick(0);
            app.Practice.Tick(Repeat + .1);
            Assert.That(DrillLines(), Is.Empty);
            app.UserEvents.EndSession();
            Assert.That(DrillLines(), Is.Empty);
        }

        // (f) Inert and garbage-free

        [Test]
        public void Refresh_AllocatesNothing_WithCounterAndSummary()
        {
            Start("drive");
            CloseBall();
            AssertNoRefreshAllocations(FirstRunScreen.None);
            FeedNext();
            PlayRun(_ => "none");
            Refresh();
            AssertNoRefreshAllocations(FirstRunScreen.None);
            ShowEndCard();
            Assert.That(Find("drill-end-summary").childCount, Is.GreaterThan(0));
            AssertNoRefreshAllocations(FirstRunScreen.DrillEnd);
        }

        // Helpers

        private void AssertCardMatches(ShotDrillRun run)
        {
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
            var expected = ShotDrillSummary.Rows(run);
            var summary = Find("drill-end-summary");
            var shown = summary.Query<VisualElement>().Where(e => e.name != null && e.name.StartsWith("drill-end-row-") &&
                !e.name.EndsWith("-label") && !e.name.EndsWith("-count") && !e.name.EndsWith("-split")).ToList();
            Assert.That(shown.Select(e => e.name), Is.EqualTo(expected.Select(row => "drill-end-row-" + row.Id)));
            foreach (var row in expected)
            {
                Assert.That(Find<Label>("drill-end-row-" + row.Id + "-label").text, Is.EqualTo(row.Label));
                Assert.That(Find<Label>("drill-end-row-" + row.Id + "-count").text, Is.EqualTo(row.Count.ToString()));
            }
            Assert.That(Find<Label>("drill-end-row-valid-split").text, Is.EqualTo(ShotDrillSummary.ValidSplit(run)));
            Assert.That(Find<Label>("drill-end-row-valid-count").text,
                Is.EqualTo((run.Count(ShotDrillVerdict.ValidEarly) + run.Count(ShotDrillVerdict.ValidLate)).ToString()));
            Assert.That(expected.Sum(row => row.Count), Is.EqualTo(run.Played));
            Assert.That(run.Played, Is.EqualTo(run.Drill.Launches.Count));
        }

        private readonly System.Collections.Generic.List<string> trace = new System.Collections.Generic.List<string>();

        private DrillPayload[] DrillLines() =>
            File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<Line>)
                .Where(line => line.kind == "drill-run").Select(line => JsonUtility.FromJson<DrillPayload>(line.payload)).ToArray();

        private void Start(string id)
        {
            Click("menu-drill");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills));
            Click("drills-item-" + id);
            Click("drills-start");
            Assert.That(Mode.Active, Is.True);
            Refresh();
        }

        // Plays every remaining ball of the run with the given order kind; the last ball is left resolved.
        private void PlayRun(Func<int, string> kind)
        {
            var run = Mode.Current;
            while (!run.Finished)
            {
                int index = run.Played;
                PlayBall(kind(index));
                CloseBall();
                var last = controller.LastRecord;
                trace.Add($"{index}:{kind(index)}={last?.Result}/{last?.Fail}/{last?.DeltaMs:F0}ms/{last?.Reason}");
                Assert.That(run.Played, Is.EqualTo(index + 1));
                if (!run.Finished)
                    FeedNext();
            }
        }

        private void PlayBall(string kind)
        {
            if (kind == "none")
                return;
            bool volley = Mode.Current.NextLaunch == PracticeLaunchDefinitions.VolleyIndex;
            var plan = volley && controller.Volley.Exists && Mode.Current.Played == 0 ? controller.Volley.Plan : controller.Plan;
            double tStar = plan.TStarStep;
            switch (kind)
            {
                case "perfect": Submit(Real(tStar)); break;
                case "early": Submit(Real(tStar) - .07); break;
                case "late": Submit(Real(tStar) + .1); break; // only the recipes from the third on leave room after T*
                case "air": Submit(Real(controller.Plan.KIn.Steps) - .02); break;
                case "slow": Submit(Real(plan.KOut.Steps) + .02); break;
                default: throw new ArgumentException(kind);
            }
        }

        private double Real(double steps)
        {
            var time = SimTime.FromSteps(steps);
            Assert.That(app.Host.ClockMap.TrySimToReal(time.Step, time.Fraction, out double real), Is.True);
            return real;
        }

        private void Submit(double release)
        {
            AdvanceTo(release);
            controller.Enqueue(new ClosedGesture(app.Host.LaunchId, Guid.NewGuid().ToString("N"), 1, app.Host.LaunchRealTime + .01,
                release, true, GestureOutcome.Swing, new Vector2(3.2f, 2.2f), .5f, app.Host.ActiveConfig.Source,
                "shot-drill-summary-test", release));
            controller.ProcessPending();
            for (int i = 0; i < 1200 && controller.WaitingForContact && app.Host.IsRunning; i++)
                app.Host.Advance(StepReal);
        }

        private void AdvanceTo(double target)
        {
            for (int i = 0; i < 3000 && app.Host.ObservedRealTime + StepReal < target - 1e-10; i++)
            {
                app.Host.Advance(StepReal);
                controller.ProcessPending();
            }
            double left = target - app.Host.ObservedRealTime;
            if (left > 0)
                app.Host.Advance(left);
        }

        private void CloseBall()
        {
            Assert.That(Drive(() => !app.Host.IsRunning), Is.True, "the current flight stops");
            Assert.That(app.Practice.isActiveAndEnabled, Is.True);
            app.Practice.Tick(0);
        }

        private void FeedNext()
        {
            long before = app.Host.LaunchId;
            app.Practice.Tick(Repeat + .1);
            Assert.That(app.Host.LaunchId, Is.EqualTo(before + 1));
        }

        private void ShowEndCard()
        {
            Assert.That(Drive(() => !app.Host.IsRunning), Is.True);
            flow.TickDrillEnd(0);
            flow.TickDrillEnd(Repeat + .1);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
        }

        private void AssertNoRefreshAllocations(FirstRunScreen screen)
        {
            Assert.That(flow.Screen, Is.EqualTo(screen));
            for (int i = 0; i < 10; i++)
                flow.Refresh();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 2000; i++)
                flow.Refresh();
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero, screen.ToString());
        }
    }
}
