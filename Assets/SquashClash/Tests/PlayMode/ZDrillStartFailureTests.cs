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
    // SP-57, criterion (k) / P10 (a): when the first ball of any drill fails to launch, StartDrill puts the player back on the chooser
    // (never on the court without a way out). The three drills, both entries («Empezar» and «Repetir»), the player profile (prod)
    // and, once per drill, dev. The tests call flow.StartDrill() directly: the UI event dispatch is not under test.
    public sealed class ZDrillStartFailureTests : ZFirstRunFixture
    {
        private const string LaunchKey = "practice.launch";
        private const int PreviousRecipe = 2;
        private const string ErrorText = "No se pudo empezar la tanda. Vuelve al menú e inténtalo otra vez.";

        [Serializable] private sealed class Line { public string kind, payload; }
        [Serializable] private sealed class DrillPayload { public string drill, reason; public int total, played; }

        private Action<SquashClash.Core.Config.EffectiveConfig, SquashClash.Core.Simulation.BallState, int, SquashClash.Core.Simulation.StopCondition> originalHost;
        private Action originalPractice;

        private ShotDrillMode Mode => app.ShotDrill;
        private double Repeat => app.Tuning.Applied.Get("practice.repeatSeconds");

        [UnitySetUp]
        public IEnumerator Setup()
        {
            ResetRecords();
            yield return Boot(true);
            app.Tuning.Set(LaunchKey, PreviousRecipe);
            app.LaunchCurrent();
            originalHost = Mode.HostLaunch;
            originalPractice = Mode.LaunchPractice;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (app != null && Mode != null)
            {
                Mode.HostLaunch = originalHost;
                Mode.LaunchPractice = originalPractice;
            }
            ResetRecords();
            yield return Shutdown();
            ResetRecords();
        }

        private static void ResetRecords()
        {
            PersonalRecords.Enabled = true;
            PlayerPrefs.DeleteKey(PersonalRecords.DrillKey("serve"));
            foreach (var drill in ShotDrills.All)
                PlayerPrefs.DeleteKey(PersonalRecords.DrillKey(drill.Id));
            PlayerPrefs.Save();
        }

        private DrillPayload[] DrillLines() =>
            File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<Line>)
                .Where(line => line.kind == "drill-run").Select(line => JsonUtility.FromJson<DrillPayload>(line.payload)).ToArray();

        private int IndexOf(string id) => ShotDrills.All.ToList().FindIndex(drill => drill.Id == id);

        private void CloseBall()
        {
            Assert.That(Drive(() => !app.Host.IsRunning), Is.True, "the flight stops");
            Assert.That(app.Practice.isActiveAndEnabled, Is.True);
            app.Practice.Tick(0);
        }

        private void FeedNext()
        {
            long before = app.Host.LaunchId;
            app.Practice.Tick(Repeat + .1);
            Assert.That(app.Host.LaunchId, Is.EqualTo(before + 1));
        }

        // A run without a single swing, up to the end card.
        private void FinishWithoutSwing(int drillIndex)
        {
            flow.OpenDrills();
            flow.SelectDrill(drillIndex);
            flow.StartDrill();
            Assert.That(Mode.Active, Is.True);
            var run = Mode.Current;
            for (int i = 1; i < run.Drill.Launches.Count; i++)
            {
                CloseBall();
                Assert.That(run.Played, Is.EqualTo(i));
                FeedNext();
            }
            CloseBall();
            Assert.That(run.Finished, Is.True);
            flow.TickDrillEnd(0);
            flow.TickDrillEnd(Repeat + .1);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
        }

        private void Fail(string id)
        {
            if (id == "serve")
                Mode.HostLaunch = (config, ball, horizon, stop) => throw new ArgumentOutOfRangeException("rejected by the test");
            else
                Mode.LaunchPractice = () => throw new ArgumentOutOfRangeException("rejected by the test");
        }

        private void Restore()
        {
            Mode.HostLaunch = originalHost;
            Mode.LaunchPractice = originalPractice;
        }

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        private void AssertNobodyIsStuck()
        {
            bool bar = Shown(Find("drill-bar")) && Shown(Find("drill-exit")) && Find<Button>("drill-exit").enabledInHierarchy;
            bool chooser = flow.Screen == FirstRunScreen.Drills && Shown(Find("drills-back")) && Find<Button>("drills-back").enabledInHierarchy;
            Assert.That(bar || chooser, Is.True, "the drill bar with «Salir», or the chooser with «Volver»");
            Assert.That(flow.Screen == FirstRunScreen.None && !bar, Is.False, "never the court without a drill bar");
        }

        // «Empezar» and «Repetir» in prod, and «Empezar» in dev, for each drill (a [UnityTest] cannot take [TestCase]).
        private static readonly string[] Cases =
        {
            "drive start prod", "volley start prod", "serve start prod",
            "drive repeat prod", "volley repeat prod", "serve repeat prod",
            "drive start dev", "volley start dev", "serve start dev"
        };

        [UnityTest]
        public IEnumerator FirstBallFailure_GoesBackToTheChooser([ValueSource(nameof(Cases))] string spec)
        {
            string[] parts = spec.Split(' ');
            string id = parts[0], entry = parts[1];
            bool dev = parts[2] == "dev";
            app.DevTools = dev;
            int index = IndexOf(id);
            Assert.That(index, Is.GreaterThanOrEqualTo(0), "the catalog has " + id);
            if (entry == "repeat")
                FinishWithoutSwing(index);
            else
            {
                flow.OpenDrills();
                flow.SelectDrill(index);
            }
            Assert.That(flow.Screen, Is.EqualTo(entry == "repeat" ? FirstRunScreen.DrillEnd : FirstRunScreen.Drills));
            int lines = DrillLines().Count(line => line.drill == id);
            Fail(id);

            var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => flow.StartDrill());
            Debug.Log($"[P10] throws-ok {thrown.GetType().Name} drill={id} entry={entry} profile={(dev ? "dev" : "prod")}");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills), "P10 screen");
            Assert.That(app.Clock.Paused, Is.True);
            Assert.That(Mode.Active, Is.False);
            Assert.That(Mode.Current, Is.Null);
            var error = Find<Label>("drills-error");
            Assert.That(Shown(error), Is.True);
            Assert.That(error.text, Is.EqualTo(ErrorText));
            Assert.That(Shown(Find("drill-bar")), Is.False);
            foreach (string name in new[] { "drills-start", "drills-back" })
            {
                Assert.That(Shown(Find(name)), Is.True, name);
                Assert.That(Find<Button>(name).enabledInHierarchy, Is.True, name);
            }
            Assert.That(DrillLines().Count(line => line.drill == id), Is.EqualTo(lines + 1), "one line of its own");
            Assert.That(DrillLines().Last().reason, Is.EqualTo("stopped"));
            AssertNobodyIsStuck();

            // The way out works, and the drill can be tried again once the cause is gone.
            Click("drills-back");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(Find<Button>("menu-drill").enabledInHierarchy, Is.True);
            Click("menu-drill");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills));
            Restore();
            flow.SelectDrill(index);
            flow.StartDrill();
            yield return Settle();
            Assert.That(Mode.Active, Is.True, "and it can be retried");
            Assert.That(Shown(Find("drills-error")), Is.False);
            AssertNobodyIsStuck();
        }
    }
}
