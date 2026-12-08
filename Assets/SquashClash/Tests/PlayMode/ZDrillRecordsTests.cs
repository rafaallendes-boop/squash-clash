using System;
using System.Collections;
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
    // «Entrena tu golpe» PR 4 (docs/superpowers/specs/2026-12-05-entrena-tu-golpe-pr4.md): the record of Perfects per drill.
    // Rule (a), end card (b), cut runs (c), records screen (d). Runs are driven by hand like in PR 3: no yield inside a run.
    public sealed class ZDrillRecordsTests : ZFirstRunFixture
    {
        private const string LaunchKey = "practice.launch";
        private const int PreviousRecipe = 2;

        private ShotDrillMode Mode => app.ShotDrill;
        private double Repeat => app.Tuning.Applied.Get("practice.repeatSeconds");
        private double Observe => app.Host.ActiveConfig.Source.Get("practice.observeMaxSeconds");

        [UnitySetUp]
        public IEnumerator Setup()
        {
            ResetRecords();
            yield return Boot(true);
            app.Tuning.Set(LaunchKey, PreviousRecipe);
            app.LaunchCurrent();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            ResetRecords();
            yield return Shutdown();
            ResetRecords();
        }

        private static void ResetRecords()
        {
            PersonalRecords.Enabled = true;
            foreach (var drill in ShotDrills.All)
                PlayerPrefs.DeleteKey(PersonalRecords.DrillKey(drill.Id));
            PlayerPrefs.Save();
        }

        private static bool AnyDrillKey() => ShotDrills.All.Any(drill => PlayerPrefs.HasKey(PersonalRecords.DrillKey(drill.Id)));

        // (a) Rule

        [Test]
        public void DrillRecord_RuleAndKeys()
        {
            Assert.That(ShotDrills.All.Count, Is.GreaterThanOrEqualTo(2));
            foreach (var drill in ShotDrills.All)
            {
                Assert.That(PersonalRecords.DrillKey(drill.Id), Is.EqualTo("sc.records.drill." + drill.Id + ".perfect"));
                Assert.That(PersonalRecords.AllKeys(), Does.Contain(PersonalRecords.DrillKey(drill.Id)));
                Assert.That(PersonalRecords.DrillBest(drill.Id), Is.Null, "nothing before the first finished run");
            }

            Assert.That(PersonalRecords.ApplyDrill("drive", 5), Is.EqualTo((true, 5)));
            Assert.That(PersonalRecords.DrillBest("drive"), Is.EqualTo(5));
            Assert.That(PersonalRecords.ApplyDrill("drive", 3), Is.EqualTo((false, 5)));
            Assert.That(PersonalRecords.DrillBest("drive"), Is.EqualTo(5));
            Assert.That(PersonalRecords.ApplyDrill("drive", 5), Is.EqualTo((false, 5)), "a tie is not a record");
            Assert.That(PersonalRecords.ApplyDrill("drive", 7), Is.EqualTo((true, 7)));
            Assert.That(PersonalRecords.DrillBest("drive"), Is.EqualTo(7));

            Assert.That(PersonalRecords.DrillBest("volley"), Is.Null, "drills are independent");
            Assert.That(PersonalRecords.ApplyDrill("volley", 0), Is.EqualTo((false, 0)), "a first 0 is stored without celebrating");
            Assert.That(PlayerPrefs.HasKey(PersonalRecords.DrillKey("volley")), Is.True);
            Assert.That(PersonalRecords.DrillBest("volley"), Is.EqualTo(0));
            Assert.That(PersonalRecords.ApplyDrill("volley", 1), Is.EqualTo((true, 1)));
            Assert.That(PersonalRecords.DrillBest("drive"), Is.EqualTo(7));

            PersonalRecords.Clear();
            foreach (var drill in ShotDrills.All)
            {
                Assert.That(PlayerPrefs.HasKey(PersonalRecords.DrillKey(drill.Id)), Is.False, drill.Id);
                Assert.That(PersonalRecords.DrillBest(drill.Id), Is.Null, drill.Id);
            }
        }

        [Test]
        public void DrillRecord_OffWritesNothing()
        {
            PersonalRecords.Enabled = false;
            Assert.That(PersonalRecords.ApplyDrill("drive", 5), Is.EqualTo((false, 0)));
            Assert.That(AnyDrillKey(), Is.False);
            PersonalRecords.Enabled = true;
            PersonalRecords.ApplyDrill("drive", 4);
            PersonalRecords.Enabled = false;
            Assert.That(PersonalRecords.ApplyDrill("drive", 9), Is.EqualTo((false, 4)), "off returns the best it already has");
            Assert.That(PersonalRecords.DrillBest("drive"), Is.EqualTo(4));
        }

        [Test]
        public void DrillRecord_KeysAreCoveredByTheMatchPrefix()
        {
            foreach (var drill in ShotDrills.All)
                Assert.That(PersonalRecords.DrillKey(drill.Id), Does.StartWith("sc.records."));
        }

        // (b) End card

        [Test]
        public void EndCard_ShowsAndUpdatesTheRecord()
        {
            Start("drive");
            PlayRun(i => i < 5 ? "perfect" : "none");
            ShowEndCard();
            int first = Mode.Current.Count(ShotDrillVerdict.Perfect);
            Assert.That(first, Is.GreaterThan(1), "plural case");
            var label = Find<Label>("drill-end-record");
            Assert.That(label.text, Is.EqualTo($"¡Nuevo récord! {first} Perfectos"));
            Assert.That(label.ClassListContains("sc-result-record"), Is.True);
            Assert.That(label.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            var card = Find("drill-end-card");
            Assert.That(card.IndexOf(label), Is.GreaterThan(card.IndexOf(Find("drill-end-text"))));
            Assert.That(card.IndexOf(label), Is.LessThan(card.IndexOf(Find("drill-end-summary"))));
            Assert.That(PersonalRecords.DrillBest("drive"), Is.EqualTo(first));

            Click("drill-end-repeat");
            PlayRun(i => i < 2 ? "perfect" : "none");
            ShowEndCard();
            int second = Mode.Current.Count(ShotDrillVerdict.Perfect);
            Assert.That(second, Is.LessThan(first));
            Assert.That(Find<Label>("drill-end-record").text, Is.EqualTo($"Tu récord: {first} Perfectos"));
            Assert.That(PersonalRecords.DrillBest("drive"), Is.EqualTo(first));

            Click("drill-end-repeat");
            PlayRun(i => i < 8 ? "perfect" : "none");
            ShowEndCard();
            int third = Mode.Current.Count(ShotDrillVerdict.Perfect);
            Assert.That(third, Is.GreaterThan(first));
            Assert.That(Find<Label>("drill-end-record").text, Is.EqualTo($"¡Nuevo récord! {third} Perfectos"));
            Assert.That(PersonalRecords.DrillBest("drive"), Is.EqualTo(third));
        }

        [Test]
        public void EndCard_UsesTheSingular()
        {
            Start("drive");
            PlayRun(i => i == 0 ? "perfect" : "none");
            ShowEndCard();
            Assert.That(Mode.Current.Count(ShotDrillVerdict.Perfect), Is.EqualTo(1));
            Assert.That(Find<Label>("drill-end-record").text, Is.EqualTo("¡Nuevo récord! 1 Perfecto"));
            Click("drill-end-repeat");
            PlayRun(_ => "none");
            ShowEndCard();
            Assert.That(Find<Label>("drill-end-record").text, Is.EqualTo("Tu récord: 1 Perfecto"));
        }

        [Test]
        public void EndCard_AZeroFirstRunDoesNotCelebrate()
        {
            Start("drive");
            PlayRun(_ => "none");
            ShowEndCard();
            Assert.That(Find<Label>("drill-end-record").text, Is.EqualTo("Tu récord: 0 Perfectos"));
            Assert.That(PersonalRecords.DrillBest("drive"), Is.EqualTo(0));
        }

        [Test]
        public void EndCard_HiddenAndInertWhenRecordsAreOff()
        {
            PersonalRecords.Enabled = false;
            Start("drive");
            PlayRun(i => i < 3 ? "perfect" : "none");
            ShowEndCard();
            Assert.That(Mode.Current.Count(ShotDrillVerdict.Perfect), Is.GreaterThan(0));
            Assert.That(Find("drill-end-record").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(AnyDrillKey(), Is.False);
        }

        [Test]
        public void EndCard_VolleyAfterBounceDoesNotCount()
        {
            Start("volley");
            PlayRun(i => i < 2 ? "perfect" : "none");
            ShowEndCard();
            var run = Mode.Current;
            Assert.That(run.Count(ShotDrillVerdict.AfterBounce), Is.EqualTo(1));
            Assert.That(run.Count(ShotDrillVerdict.Perfect), Is.EqualTo(1));
            Assert.That(Find<Label>("drill-end-record").text, Is.EqualTo("¡Nuevo récord! 1 Perfecto"));
            Assert.That(PersonalRecords.DrillBest("volley"), Is.EqualTo(1));
            Assert.That(PersonalRecords.DrillBest("drive"), Is.Null);
        }

        // (c) Cut runs

        [TestCase("exit")]
        [TestCase("rally")]
        [TestCase("rally-while-closing")]
        [TestCase("foreign-launch")]
        public void CutRuns_DoNotSetARecord(string how)
        {
            app.DevTools = true;
            Start("drive");
            if (how == "rally-while-closing")
            {
                PlayRun(_ => "none");
                Assert.That(Mode.Current.Finished, Is.True);
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None), "still closing");
            }
            else
            {
                PlayBall("perfect");
                CloseBall();
                Assert.That(Mode.Current.Count(ShotDrillVerdict.Perfect), Is.EqualTo(1));
            }
            if (how == "exit")
                Click("drill-exit");
            else if (how == "foreign-launch")
            {
                app.Tuning.Set(LaunchKey, 1);
                app.LaunchCurrent();
            }
            else
                Assert.That(rally.StartMatch(), Is.True);
            flow.TickDrillEnd(Observe + Repeat + .1);
            Refresh();
            Assert.That(flow.Screen, Is.Not.EqualTo(FirstRunScreen.DrillEnd));
            Assert.That(AnyDrillKey(), Is.False, how);
            Assert.That(PersonalRecords.DrillBest("drive"), Is.Null, how);
        }

        // (d) Records screen

        [Test]
        public void RecordsScreen_ShowsTheDrillRow()
        {
            AssertRow("—");
            PlayerPrefs.SetInt(PersonalRecords.DrillKey("drive"), 9);
            AssertRow("Drive 9 de 12 · Volea — · Recepción —");
            PlayerPrefs.SetInt(PersonalRecords.DrillKey("volley"), 6);
            AssertRow("Drive 9 de 12 · Volea 6 de 8 · Recepción —");
            PlayerPrefs.DeleteKey(PersonalRecords.DrillKey("drive"));
            AssertRow("Drive — · Volea 6 de 8 · Recepción —");
        }

        [Test]
        public void RecordsScreen_ShowsARecordSetByARun()
        {
            Start("volley");
            PlayRun(i => i < 2 ? "perfect" : "none");
            ShowEndCard();
            Click("drill-end-menu");
            AssertRow("Drive — · Volea 1 de " + ShotDrills.All.First(drill => drill.Id == "volley").Launches.Count + " · Recepción —");
        }

        private void AssertRow(string expected)
        {
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Click("menu-records");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Records));
            Refresh();
            var value = Find<Label>("records-drills-value");
            Assert.That(value.text, Is.EqualTo(expected));
            var body = Find("records-body");
            Assert.That(body.IndexOf(value), Is.EqualTo(body.childCount - 1), "last row");
            Assert.That(body.IndexOf(value), Is.GreaterThan(body.IndexOf(Find("records-fastest-value"))));
            Assert.That(body[body.IndexOf(value) - 1] is Label caption && caption.text == "Entrena tu golpe", Is.True, "its caption");
            Click("records-back");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
        }

        // Helpers (same driving as ZShotDrillSummaryTests)

        private void Start(string id)
        {
            Click("menu-drill");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills));
            Click("drills-item-" + id);
            Click("drills-start");
            Assert.That(Mode.Active, Is.True);
            Refresh();
        }

        private void PlayRun(Func<int, string> kind)
        {
            var run = Mode.Current;
            while (!run.Finished)
            {
                int index = run.Played;
                PlayBall(kind(index));
                CloseBall();
                Assert.That(run.Played, Is.EqualTo(index + 1));
                if (!run.Finished)
                    FeedNext();
            }
        }

        private void PlayBall(string kind)
        {
            if (kind == "none")
                return;
            Assert.That(kind, Is.EqualTo("perfect"));
            bool volley = Mode.Current.NextLaunch == PracticeLaunchDefinitions.VolleyIndex;
            var plan = volley && controller.Volley.Exists && Mode.Current.Played == 0 ? controller.Volley.Plan : controller.Plan;
            Submit(Real(plan.TStarStep));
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
                "drill-records-test", release));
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
    }
}
