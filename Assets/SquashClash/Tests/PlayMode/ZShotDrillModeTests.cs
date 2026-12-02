using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZShotDrillModeTests
    {
        private const string LaunchKey = "practice.launch";
        private const int PreviousRecipe = 2;
        private static readonly ShotDrill Drive = new ShotDrill("drive", "Drive", 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5);
        private static readonly ShotDrill Volley = new ShotDrill("volley", "Volea", 6, 6, 6, 6, 6, 6, 6, 6);
        private static readonly ShotDrillVerdict[] Verdicts =
            (ShotDrillVerdict[])Enum.GetValues(typeof(ShotDrillVerdict));

        private AppBootstrap app;
        private ShotController controller;
        private PracticeMode practice;
        private ShotDrillMode mode;
        private double StepReal => 1d / app.Clock.StepHz / app.Clock.Tempo;
        private int Recipe => app.Host.ActiveConfig.Source.GetInt(LaunchKey);
        private double Repeat => app.Tuning.Applied.Get("practice.repeatSeconds");

        [UnitySetUp]
        public IEnumerator Setup()
        {
            yield return PlayModeTestWorld.ClearApp();
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            yield return null;

            app = AppBootstrap.Instance;
            app.GetComponent<ResumeOverlay>().Continue();
            app.Clock.Paused = false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults, "Shot drill fixture", app.Build.Label), new List<string>());
            app.Tuning.Set("launcher.repeatSeconds", 0);
            app.Tuning.Set(LaunchKey, PreviousRecipe);
            controller = app.GetComponent<ShotController>();
            practice = app.Practice;
            mode = app.ShotDrill;
            app.LaunchCurrent();
            app.Host.enabled = app.enabled = controller.enabled = app.Rally.enabled = false;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return PlayModeTestWorld.ClearApp();
        }

        [Test]
        public void DriveFeedsAllRecipesAndCountsEachLaunchOnce()
        {
            Assert.That(mode.Begin(Drive), Is.True);
            var run = mode.Current;
            var results = new List<ShotRecord>();
            controller.ShotResolved += results.Add;
            var seen = new HashSet<long>();
            var expectedCounts = Verdicts.ToDictionary(verdict => verdict, _ => 0);
            long firstLaunch = app.Host.LaunchId;
            var requestedResults = new[] { "Perfect", "Valid", "Failed", "NoOrder" };

            for (int i = 0; i < Drive.Launches.Count; i++)
            {
                long launch = app.Host.LaunchId;
                Assert.That(launch, Is.EqualTo(firstLaunch + i));
                Assert.That(seen.Add(launch), Is.True);
                Assert.That(Recipe, Is.EqualTo(Drive.Launches[i]));
                Assert.That(run.Played, Is.EqualTo(i));
                Assert.That(mode.Active, Is.True);

                if (i == 0)
                    Submit(Real(controller.Plan.TStarStep));
                else if (i == 1)
                    Submit(Real(controller.Plan.TStarStep) - 0.07);
                else if (i == 2)
                    Submit(Real(controller.Plan.KIn.Steps) - 0.02);
                else
                    ResolveWithoutOrder();

                var record = controller.LastRecord;
                Assert.That(record, Is.Not.Null);
                Assert.That(record.LaunchId, Is.EqualTo(launch));
                if (i < requestedResults.Length)
                    Assert.That(record.Result, Is.EqualTo(requestedResults[i]), record.Reason);
                Assert.That(results.Count, Is.EqualTo(i + 1));
                Assert.That(results[i], Is.SameAs(record));
                expectedCounts[ShotDrills.Classify(record)]++;
                Assert.That(run.Played, Is.EqualTo(i + 1));
                Assert.That(Verdicts.Select(run.Count), Is.EqualTo(Verdicts.Select(verdict => expectedCounts[verdict])));

                controller.CloseReception();
                controller.CloseReception();
                Assert.That(results.Count, Is.EqualTo(i + 1));
                Assert.That(run.Played, Is.EqualTo(i + 1));
                if (i + 1 < Drive.Launches.Count)
                    AdvanceToNextFeed();
            }

            AssertFinished(run);
            mode.Stop();
            Assert.That(mode.Current, Is.Null);
            Assert.That(practice.enabled, Is.True);
            Assert.That(app.Tuning.Applied.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe));
        }

        [Test]
        public void VolleyFeedsVl1AndCountsARealBounceSeparately()
        {
            Assert.That(mode.Begin(Volley), Is.True);
            var run = mode.Current;
            long firstLaunch = app.Host.LaunchId;

            for (int i = 0; i < Volley.Launches.Count; i++)
            {
                Assert.That(app.Host.LaunchId, Is.EqualTo(firstLaunch + i));
                Assert.That(Recipe, Is.EqualTo(PracticeLaunchDefinitions.VolleyIndex));
                Assert.That(controller.Volley.Exists, Is.True, controller.Volley.Reason);

                if (i < 2)
                {
                    var opportunity = i == 0 ? Opportunity.Volley : Opportunity.Bounce;
                    var plan = i == 0 ? controller.Volley.Plan : controller.Plan;
                    Submit(Real(plan.TStarStep));
                    Assert.That(controller.LastRecord.Result, Is.EqualTo("Perfect"), controller.LastRecord.Reason);
                    Assert.That(controller.LastOpportunity, Is.EqualTo(opportunity));
                    Assert.That(run.Count(ShotDrillVerdict.Perfect), Is.EqualTo(1));
                    Assert.That(run.Count(ShotDrillVerdict.AfterBounce), Is.EqualTo(i));
                }
                else
                {
                    ResolveWithoutOrder();
                    Assert.That(controller.LastRecord.Result, Is.EqualTo("NoOrder"));
                    Assert.That(run.Count(ShotDrillVerdict.NoSwing), Is.EqualTo(i - 1));
                }

                Assert.That(controller.LastRecord.LaunchId, Is.EqualTo(firstLaunch + i));
                Assert.That(run.Played, Is.EqualTo(i + 1));
                if (i + 1 < Volley.Launches.Count)
                    AdvanceToNextFeed();
            }

            AssertFinished(run);
        }

        [Test]
        public void StartingAMatchCutsTheRunAndLetsRallyRestorePractice()
        {
            Assert.That(mode.Begin(Drive), Is.True);
            ResolveWithoutOrder();
            var run = mode.Current;
            Assert.That(run.Played, Is.EqualTo(1));

            Assert.That(app.Rally.StartMatch(), Is.True);
            Assert.That(mode.Active, Is.False);
            Assert.That(mode.EndReason, Is.EqualTo("rally"));
            Assert.That(practice.enabled, Is.False);
            long inMatch = app.Host.LaunchId;
            Assert.That(mode.Begin(Volley), Is.False);
            Assert.That(app.Host.LaunchId, Is.EqualTo(inMatch));
            Assert.That(app.Tuning.Applied.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe));

            mode.Stop();
            Assert.That(practice.enabled, Is.False);
            app.Rally.StopMode();
            Assert.That(practice.enabled, Is.True);
            Assert.That(app.Host.LaunchId, Is.EqualTo(inMatch + 1));
            Assert.That(Recipe, Is.EqualTo(PreviousRecipe));
            ResolveWithoutOrder();
            Assert.That(run.Played, Is.EqualTo(1));
            AdvanceToNextFeed();
            Assert.That(app.Host.LaunchId, Is.EqualTo(inMatch + 2));
            Assert.That(Recipe, Is.EqualTo(PreviousRecipe));
        }

        [Test]
        public void AForeignLaunchCutsTheRunAndRestoresThePreviousRecipe()
        {
            Assert.That(mode.Begin(Drive), Is.True);
            ResolveWithoutOrder();
            var run = mode.Current;
            long before = app.Host.LaunchId;

            app.Tuning.Set(LaunchKey, 1);
            app.LaunchCurrent();

            Assert.That(mode.Active, Is.False);
            Assert.That(mode.EndReason, Is.EqualTo("foreign-launch"));
            Assert.That(app.Host.LaunchId, Is.EqualTo(before + 1));
            Assert.That(Recipe, Is.EqualTo(1));
            Assert.That(app.Tuning.Applied.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe));
            Assert.That(practice.enabled, Is.True);
            ResolveWithoutOrder();
            Assert.That(run.Played, Is.EqualTo(1));
        }

        [Test]
        public void StopCutsAndRestoresPracticeWithoutLaunching()
        {
            Assert.That(mode.Begin(Drive), Is.True);
            ResolveWithoutOrder();
            var run = mode.Current;
            long before = app.Host.LaunchId;

            mode.Stop();

            Assert.That(mode.Active, Is.False);
            Assert.That(mode.EndReason, Is.EqualTo("stopped"));
            Assert.That(app.Tuning.Applied.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe));
            Assert.That(practice.enabled, Is.True);
            Assert.That(app.Host.LaunchId, Is.EqualTo(before));
            Assert.That(run.Played, Is.EqualTo(1));
        }

        [Test]
        public void ADelayedOrderCannotCountALaunchAlreadyClosedWithoutAnOrder()
        {
            var drill = new ShotDrill("delayed-order", "Delayed order", 4, 0);
            Assert.That(mode.Begin(drill), Is.True);
            long launch = app.Host.LaunchId;
            var order = Order(Real(controller.Plan.KOut.Steps) - .03);
            var records = new List<ShotRecord>();
            controller.ShotResolved += records.Add;

            DrainBall();
            app.Host.Advance(StepReal * 2);
            TickPractice(0);
            Assert.That(records.Count, Is.EqualTo(1));
            Assert.That(records[0].Result, Is.EqualTo("NoOrder"));
            Assert.That(mode.Current.Played, Is.EqualTo(1));

            controller.Enqueue(order);
            controller.ProcessPending();
            Assert.That(records.Select(record => record.LaunchId), Is.EqualTo(new[] { launch, launch }));
            Assert.That(records[1].Applied, Is.True, records[1].Reason);
            Assert.That(mode.Current.Played, Is.EqualTo(1));
            Assert.That(mode.Current.Count(ShotDrillVerdict.NoSwing), Is.EqualTo(1));
            Assert.That(app.Tuning.Applied.GetInt(LaunchKey), Is.Zero);
        }

        [Test]
        public void PausingPreventsTheNextFeedUntilPracticeResumes()
        {
            Assert.That(mode.Begin(Drive), Is.True);
            ResolveWithoutOrder();
            long firstLaunch = app.Host.LaunchId;
            app.Clock.Paused = true;
            AdvanceToNextFeed();
            Assert.That(mode.Active, Is.True);
            Assert.That(mode.Current.Played, Is.EqualTo(1));
            Assert.That(app.Host.LaunchId, Is.EqualTo(firstLaunch));

            app.Clock.Paused = false;
            AdvanceToNextFeed();
            Assert.That(app.Host.LaunchId, Is.EqualTo(firstLaunch + 1));
            Assert.That(mode.Current.Played, Is.EqualTo(1));
        }

        [Test]
        public void BeginRejectsDisabledPracticeAndAnUnsupportedBackend()
        {
            app.Tuning.Set("practice.enabled", 0);
            AssertRejectedWithoutLaunching();
            app.Tuning.Set("practice.enabled", 1);
            app.Tuning.Set("physics.backend", 0);
            app.LaunchCurrent();
            Assert.That(app.Host.ActiveConfig.Backend, Is.EqualTo("P1-PhysX"));
            AssertRejectedWithoutLaunching();
            app.Tuning.Set("physics.backend", 1);
            app.LaunchCurrent();
            Assert.That(mode.Begin(Drive), Is.True);
        }

        [UnityTest]
        public IEnumerator Guard_PracticeWithoutBeginMatchesPracticeWithoutTheComponent()
        {
            Assert.That(mode, Is.Not.Null);
            var withComponent = PracticeTrace();
            UnityEngine.Object.Destroy(mode);
            yield return null;
            Assert.That(app.ShotDrill == null, Is.True);

            var withoutComponent = PracticeTrace();
            Assert.That(withComponent, Is.EqualTo(withoutComponent));
            Assert.That(withComponent, Is.EqualTo(new[] { (0L, PreviousRecipe), (1L, PreviousRecipe), (2L, PreviousRecipe) }));
        }

        [Test]
        public void Guard_ProdMenuKeepsPracticeHiddenAndHasNoDrillEntry()
        {
            app.DevTools = false;
            app.FirstRun.OpenMenu();
            app.FirstRun.Refresh();
            var menu = app.GetComponent<UIDocument>().rootVisualElement.Q<VisualElement>("menu-layer");
            Assert.That(menu, Is.Not.Null);
            Assert.That(menu.Q<Button>("menu-practice").style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(menu.Query<Button>().ToList().Select(button => button.text), Does.Not.Contain("Entrena tu golpe"));
        }

        private void AssertRejectedWithoutLaunching()
        {
            long before = app.Host.LaunchId;
            Assert.That(mode.Begin(Drive), Is.False);
            Assert.That(app.Host.LaunchId, Is.EqualTo(before));
            Assert.That(app.Tuning.Applied.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe));
            Assert.That(mode.Active, Is.False);
        }

        private (long, int)[] PracticeTrace()
        {
            app.LaunchCurrent();
            long first = app.Host.LaunchId;
            var changes = new List<string>();
            app.Tuning.Changed += changes.Add;
            var trace = new (long, int)[3];
            try
            {
                for (int i = 0; i < trace.Length; i++)
                {
                    trace[i] = (app.Host.LaunchId - first, Recipe);
                    Assert.That(app.Tuning.Applied.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe));
                    ResolveWithoutOrder();
                    if (i + 1 < trace.Length)
                        AdvanceToNextFeed();
                }
                Assert.That(changes, Is.Empty);
                Assert.That(practice.enabled, Is.True);
                return trace;
            }
            finally
            {
                app.Tuning.Changed -= changes.Add;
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
            controller.Enqueue(Order(release));
            controller.ProcessPending();
            for (int i = 0; i < 1200 && controller.WaitingForContact && app.Host.IsRunning; i++)
                app.Host.Advance(StepReal);
            Assert.That(controller.WaitingForContact, Is.False);
        }

        private ClosedGesture Order(double release) =>
            new ClosedGesture(app.Host.LaunchId, Guid.NewGuid().ToString("N"), 1, app.Host.LaunchRealTime + .01,
                release, true, GestureOutcome.Swing, new Vector2(3.2f, 2.2f), .5f, app.Host.ActiveConfig.Source,
                "shot-drill-test", release);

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

        private void DrainBall()
        {
            for (int i = 0; i < 3000 && app.Host.IsRunning; i++)
                app.Host.Advance(StepReal);
            Assert.That(app.Host.IsRunning, Is.False);
        }

        private void TickPractice(double seconds)
        {
            // The fixture advances Update manually. Unity skips it when the component is disabled.
            if (practice.isActiveAndEnabled)
                practice.Tick(seconds);
        }

        private void ResolveWithoutOrder()
        {
            DrainBall();
            TickPractice(0);
        }

        private void AdvanceToNextFeed()
        {
            DrainBall();
            TickPractice(0);
            TickPractice(Repeat + 0.1);
        }

        private void AssertFinished(ShotDrillRun run)
        {
            Assert.That(run.Finished, Is.True);
            Assert.That(mode.Active, Is.False);
            Assert.That(mode.Current, Is.SameAs(run));
            Assert.That(mode.EndReason, Is.EqualTo("finished"));
            Assert.That(practice.enabled, Is.False);
            Assert.That(app.Tuning.Applied.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe));
            long last = app.Host.LaunchId;
            DrainBall();
            TickPractice(0);
            TickPractice(app.Tuning.Applied.Get("practice.observeMaxSeconds") + Repeat + 0.1);
            Assert.That(app.Host.LaunchId, Is.EqualTo(last));
        }
    }
}
