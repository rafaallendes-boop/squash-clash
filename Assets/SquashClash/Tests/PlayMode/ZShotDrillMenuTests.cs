using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Input;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZShotDrillMenuTests : ZFirstRunFixture
    {
        private const string LaunchKey = "practice.launch";
        private const int PreviousRecipe = 2;
        private const string ErrorText = "No se pudo empezar la tanda. Vuelve al menú e inténtalo otra vez.";
        private const string SelectedClass = "sc-level--selected";
        private static readonly string[] DrillIds = { "drive", "volley" };
        private static readonly bool[] BothStates = { false, true };
        private static readonly string[] EndActions = { "repeat", "repeat-rejected", "choose", "menu" };

        private ShotDrillMode Mode => app.ShotDrill;
        private ResumeOverlay Overlay => app.GetComponent<ResumeOverlay>();
        private double Repeat => app.Tuning.Applied.Get("practice.repeatSeconds");
        private double Observe => app.Host.ActiveConfig.Source.Get("practice.observeMaxSeconds");

        [UnitySetUp]
        public IEnumerator Setup()
        {
            int guidedState = TestContext.CurrentContext.Test.MethodName == nameof(Entry_OpensTheChooser_InDevAndProd) ? 0 : 2;
            yield return Boot(true, guidedState: guidedState);
            app.Tuning.Set(LaunchKey, PreviousRecipe);
            app.LaunchCurrent();
        }

        [UnityTearDown] public IEnumerator Cleanup() => Shutdown();

        [UnityTest]
        public IEnumerator Entry_OpensTheChooser_InDevAndProd([ValueSource(nameof(BothStates))] bool dev)
        {
            app.DevTools = dev;
            yield return Settle();
            var entry = Find<Button>("menu-drill");
            Assert.That(Shown(entry), Is.True);
            Assert.That(entry.text, Is.EqualTo("Entrena tu golpe"));
            Assert.That(Find("menu-layer").Query<Button>().ToList().Count(b => b.text == entry.text), Is.EqualTo(1));
            Assert.That(FirstRunFlow.TutorialSeen, Is.False);
            long before = app.Host.LaunchId;

            Click("menu-drill");
            yield return Settle();

            ZGuidedRallyDriver.AssertGuidedLayer(root);
            Assert.That(Shown(Find("drills-layer")), Is.False);
            Assert.That(Shown(Find("tutorial-layer")), Is.False);
            Assert.That(app.Clock.Paused, Is.True);
            Assert.That(rally.Active, Is.False);
            Assert.That(Mode.Active, Is.False);
            Assert.That(FirstRunFlow.TutorialSeen, Is.False);
            Assert.That(app.Host.LaunchId, Is.GreaterThan(before));
            Assert.That(app.Tuning.Applied.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe));
            Click(ZGuidedRallyDriver.Skip);
            yield return Settle();
            Assert.That(Shown(Find("drills-layer")), Is.True);
            Assert.That(Mode.Active, Is.False);
            long guidedLaunch = app.Host.LaunchId;
            Click("drills-start");
            Assert.That(Mode.Active, Is.True);
            Assert.That(app.Host.LaunchId, Is.GreaterThan(guidedLaunch));
        }

        [Test]
        public void Entry_FollowsCanStart()
        {
            var entry = Find<Button>("menu-drill");
            Assert.That(rally.CanStart, Is.True);
            Assert.That(entry.enabledInHierarchy, Is.True);
            app.Tuning.Set("practice.enabled", 0);
            Refresh();
            Assert.That(rally.CanStart, Is.False);
            Assert.That(entry.enabledInHierarchy, Is.False);
            Assert.That(entry.enabledInHierarchy, Is.EqualTo(Find<Button>("menu-play").enabledInHierarchy));
            flow.OpenDrills();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
        }

        [UnityTest]
        public IEnumerator Chooser_ListsTheCatalog_AndVolverComesBack()
        {
            long before = app.Host.LaunchId;
            var changes = new List<string>();
            app.Tuning.Changed += changes.Add;
            OpenChooser();
            yield return Settle();

            var layer = Find("drills-layer");
            Assert.That(Find<Label>("drills-title").text, Is.EqualTo("Entrena tu golpe"));
            Assert.That(layer.Query<Label>().ToList().Select(label => label.text), Does.Contain("Elige una tanda."));
            var items = layer.Query<Button>(className: "sc-level").ToList();
            Assert.That(items.Select(button => button.name), Is.EqualTo(ShotDrills.All.Select(drill => "drills-item-" + drill.Id)));
            Assert.That(items.Select(button => button.text), Is.EqualTo(ShotDrills.All.Select(drill => drill.Name)));
            Assert.That(items.Select(button => button.ClassListContains(SelectedClass)), Is.EqualTo(new[] { true, false, false }));
            var detail = Find<Label>("drills-detail");
            Assert.That(detail.text, Is.EqualTo($"{ShotDrills.All[0].Launches.Count} pelotas: desde la T, desde el fondo y adelante."));
            Click("drills-item-volley");
            Assert.That(items.Select(button => button.ClassListContains(SelectedClass)), Is.EqualTo(new[] { false, true, false }));
            Assert.That(detail.text, Is.EqualTo($"{ShotDrills.All[1].Launches.Count} pelotas altas. Pégales antes del bote."));
            Assert.That(Find<Button>("drills-start").text, Is.EqualTo("Empezar"));
            Assert.That(Find<Button>("drills-back").text, Is.EqualTo("Volver"));

            Click("drills-back");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(Shown(layer), Is.False);
            Assert.That(app.Clock.Paused, Is.True);
            Assert.That(changes, Is.Empty);
            AssertUnchangedLaunch(before);
        }

        [UnityTest]
        public IEnumerator Empezar_RunsTheChosenDrill([ValueSource(nameof(DrillIds))] string id)
        {
            long before = app.Host.LaunchId;
            Start(id);
            yield return Settle();

            var drill = ShotDrills.All.Single(item => item.Id == id);
            Assert.That(Mode.Active, Is.True);
            Assert.That(Mode.Current.Drill, Is.SameAs(drill));
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Assert.That(app.Clock.Paused, Is.False);
            Assert.That(app.Host.LaunchId, Is.EqualTo(before + 1));
            Assert.That(app.Host.ActiveConfig.Source.GetInt(LaunchKey), Is.EqualTo(drill.Launches[0]));
            Assert.That(Find("drill-bar").parent, Is.SameAs(Find("boot-header")));
            Assert.That(Shown(Find("drill-bar")), Is.True);
            Assert.That(Find<Label>("drill-bar-name").text, Is.EqualTo(drill.Name));
            Assert.That(Find<Button>("drill-exit").text, Is.EqualTo("Salir"));
            foreach (string layer in new[] { "menu-layer", "drills-layer", "drill-end-layer", "tutorial-layer", "records-layer", "credits-layer", "pause-layer" })
                Assert.That(Shown(Find(layer)), Is.False, layer);
        }

        [UnityTest]
        public IEnumerator Empezar_RejectedStaysOnTheChooser()
        {
            OpenChooser();
            yield return Settle();
            long before = app.Host.LaunchId;
            var error = Find<Label>("drills-error");
            Assert.That(Shown(error), Is.False);

            app.Tuning.Set("practice.enabled", 0);
            Click("drills-start");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills));
            Assert.That(app.Clock.Paused, Is.True);
            Assert.That(Mode.Active, Is.False);
            AssertUnchangedLaunch(before);
            Assert.That(Shown(error), Is.True);
            Assert.That(error.text, Is.EqualTo(ErrorText));

            app.Tuning.Set("practice.enabled", 1);
            Click("drills-start");
            yield return Settle();
            Assert.That(Mode.Active, Is.True);
            Assert.That(app.Host.LaunchId, Is.EqualTo(before + 1));
            Assert.That(error.style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [UnityTest]
        public IEnumerator Salir_StopsAndReturnsToTheMenu([ValueSource(nameof(DrillIds))] string id)
        {
            Start(id);
            yield return Settle();
            CloseBall();
            Assert.That(Mode.Current.Played, Is.EqualTo(1));
            long before = app.Host.LaunchId;
            Click("drill-exit");
            AssertStopped(before);
        }

        [Test]
        public void OpenMenu_NeverLeavesADrillAlive()
        {
            Start("drive");
            CloseBall();
            Assert.That(Mode.Current.Played, Is.EqualTo(1));
            long before = app.Host.LaunchId;
            flow.OpenMenu();
            AssertStopped(before);
        }

        [UnityTest]
        public IEnumerator AfterSalir_JugarAndDevPracticeWork([ValueSource(nameof(BothStates))] bool playMatch)
        {
            app.DevTools = true;
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            Start("drive");
            yield return Settle();
            CloseBall();
            Click("drill-exit");
            yield return Settle();
            long before = app.Host.LaunchId;
            Click(playMatch ? "menu-play" : "menu-practice");

            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Assert.That(app.Clock.Paused, Is.False);
            Assert.That(rally.Active, Is.EqualTo(playMatch));
            if (playMatch)
                Assert.That(rally.Match, Is.Not.Null);
            else
            {
                DrainBall();
                app.Practice.Tick(0);
                app.Practice.Tick(Repeat + .1);
                Assert.That(app.Host.LaunchId, Is.EqualTo(before + 1));
                Assert.That(app.Host.ActiveConfig.Source.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe));
            }
        }

        [Test]
        public void End_WaitsForTheLastStroke()
        {
            Start("volley");
            ReachLastBall();
            var contact = SimTime.FromSteps(controller.Volley.Plan.TStarStep);
            Assert.That(app.Host.ClockMap.TrySimToReal(contact.Step, contact.Fraction, out double release), Is.True);
            while (app.Host.ObservedRealTime + StepReal < release - 1e-10 && app.Host.IsRunning)
                app.Host.Advance(StepReal);
            double left = release - app.Host.ObservedRealTime;
            if (left > 0)
                app.Host.Advance(left);
            controller.Enqueue(new ClosedGesture(app.Host.LaunchId, Guid.NewGuid().ToString("N"), 1, app.Host.LaunchRealTime + .01,
                release, true, GestureOutcome.Swing, new Vector2(3.2f, 2.2f), .5f, app.Host.ActiveConfig.Source,
                "shot-drill-menu-test", release));
            controller.ProcessPending();
            for (int i = 0; i < 1200 && controller.WaitingForContact && app.Host.IsRunning; i++)
                app.Host.Advance(StepReal);

            Assert.That(controller.LastRecord?.Applied, Is.True, controller.LastRecord?.Reason);
            Assert.That(Mode.Current.Finished, Is.True);
            Assert.That(app.Host.IsRunning, Is.True);
            long before = app.Host.LaunchId;
            flow.TickDrillEnd(Repeat + .1);
            AssertClosing();
            double Observed() => (app.Host.Current.Step - controller.LastRecord.ContactStep) / (double)app.Clock.StepHz;
            for (int i = 0; i < 3000 && app.Host.IsRunning && Observed() + 1d / app.Clock.StepHz < Observe; i++)
                app.Host.Advance(StepReal);
            if (app.Host.IsRunning)
            {
                Assert.That(Observed(), Is.LessThan(Observe));
                flow.TickDrillEnd(Repeat + .1);
                AssertClosing();
            }
            for (int i = 0; i < 3000 && app.Host.IsRunning && Observed() < Observe; i++)
                app.Host.Advance(StepReal);
            Assert.That(!app.Host.IsRunning || Observed() >= Observe, Is.True);
            WaitForEndCard();
            AssertEnd("Volea", before);
        }

        [Test]
        public void End_WithoutASwing()
        {
            Start("drive");
            FinishWithoutSwing();
            Assert.That(controller.LastRecord.Result, Is.EqualTo("NoOrder"));
            long before = app.Host.LaunchId;
            AssertClosing();
            WaitForEndCard();
            AssertEnd("Drive", before);
        }

        [TestCaseSource(nameof(EndActions))]
        public void End_Buttons(string action)
        {
            Start("volley");
            FinishWithoutSwing();
            ShowEndCard();
            long before = app.Host.LaunchId;
            var previous = Mode.Current;
            if (action == "repeat" || action == "repeat-rejected")
            {
                if (action == "repeat")
                    Click("drill-end-repeat");
                else
                {
                    app.Tuning.Set("practice.enabled", 0);
                    Click("drill-end-repeat");
                    Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills));
                    Assert.That(app.Clock.Paused, Is.True);
                    Assert.That(Find("drills-error").style.display.value, Is.EqualTo(DisplayStyle.Flex));
                    Assert.That(app.Host.LaunchId, Is.EqualTo(before));
                    app.Tuning.Set("practice.enabled", 1);
                    Click("drills-start");
                }

                Assert.That(Mode.Active, Is.True);
                Assert.That(Mode.Current, Is.Not.SameAs(previous));
                Assert.That(Mode.Current.Drill, Is.SameAs(previous.Drill));
                Assert.That(Mode.Current.Played, Is.Zero);
                Assert.That(app.Host.LaunchId, Is.EqualTo(before + 1));
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
                Assert.That(app.Clock.Paused, Is.False);
                return;
            }

            Click("drill-end-" + action);
            Assert.That(flow.Screen, Is.EqualTo(action == "choose" ? FirstRunScreen.Drills : FirstRunScreen.Menu));
            Assert.That(app.Clock.Paused, Is.True);
            Assert.That(Mode.Current, Is.Null);
            Assert.That(app.Practice.enabled, Is.True);
            AssertUnchangedLaunch(before);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Rally_TakesOver(bool closing)
        {
            Start("drive");
            if (closing)
                FinishWithoutSwing();
            else
                CloseBall();

            Assert.That(rally.StartMatch(), Is.True);
            flow.TickDrillEnd(Observe + Repeat + .1);
            Refresh();
            Assert.That(Find("drill-bar").style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(Find("drill-end-layer").style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            long inMatch = app.Host.LaunchId;
            rally.StopMode();
            flow.TickDrillEnd(Observe + Repeat + .1);
            Refresh();
            Assert.That(Mode.Current, Is.Null);
            Assert.That(Find("drill-bar").style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(Find("drill-end-layer").style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(app.Practice.enabled, Is.True);
            Assert.That(app.Host.LaunchId, Is.EqualTo(inMatch + 1));
            Assert.That(app.Host.ActiveConfig.Source.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe));
        }

        [UnityTest]
        public IEnumerator ForeignLaunch_ShowsTheCut()
        {
            app.DevTools = true;
            Start("drive");
            yield return Settle();
            CloseBall();
            app.Tuning.Set(LaunchKey, 1);
            app.LaunchCurrent();
            flow.TickDrillEnd(Observe + Repeat + .1);
            yield return Settle();

            Assert.That(Mode.EndReason, Is.EqualTo("foreign-launch"));
            Assert.That(Shown(Find("drill-bar")), Is.True);
            Assert.That(Find<Label>("drill-bar-name").text, Is.EqualTo("Tanda cortada"));
            Assert.That(Shown(Find("drill-exit")), Is.True);
            Assert.That(Shown(Find("drill-end-layer")), Is.False);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Assert.That(app.Clock.Paused, Is.False);
            Click("drill-exit");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
        }

        [Test, Combinatorial]
        public void Interruption_SuspendsTheDrill([Values("pause", "focus", "both")] string how, [Values] bool closing)
        {
            Start("drive");
            if (closing)
            {
                FinishWithoutSwing();
                flow.TickDrillEnd(0);
                flow.TickDrillEnd(Repeat * .5);
            }
            else
            {
                CloseBall();
                FeedNext();
                app.Host.Advance(StepReal * 5);
            }
            long launch = app.Host.LaunchId;
            long step = app.Host.Current.Step;
            int played = Mode.Current.Played;

            SetInterrupted(how, true);
            Assert.That(Overlay.IsVisible, Is.True);
            Assert.That(app.Clock.Paused, Is.True);
            app.Host.Advance(Observe + Repeat + .1);
            flow.TickDrillEnd(Observe + Repeat + .1);
            SetInterrupted(how, false);
            Assert.That(Overlay.IsVisible, Is.True);
            Overlay.Continue();

            Assert.That(Overlay.IsVisible, Is.False);
            Assert.That(app.Clock.Paused, Is.False);
            Assert.That(app.Host.LaunchId, Is.EqualTo(launch));
            Assert.That(app.Host.Current.Step, Is.EqualTo(step));
            Assert.That(Mode.Current.Played, Is.EqualTo(played));
            AssertClosing();
            if (closing)
            {
                flow.TickDrillEnd(Repeat * .25);
                AssertClosing();
                flow.TickDrillEnd(Repeat * .3);
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
            }
        }

        [Test, Combinatorial]
        public void Interruption_OnDrillScreensAddsNoLayer([Values("pause", "focus", "both")] string how, [Values] bool finished)
        {
            if (finished)
            {
                Start("drive");
                FinishWithoutSwing();
                ShowEndCard();
            }
            else
                OpenChooser();
            var screen = flow.Screen;
            SetInterrupted(how, true);
            Assert.That(Overlay.IsVisible, Is.False);
            SetInterrupted(how, false);
            Assert.That(Overlay.IsVisible, Is.False);
            Assert.That(flow.Screen, Is.EqualTo(screen));
            Assert.That(app.Clock.Paused, Is.True);
        }

        [UnityTest]
        public IEnumerator Salir_IsNotAStroke()
        {
            app.DevTools = false;
            Start("drive");
            yield return Settle();
            var center = Find("drill-exit").worldBound.center;
            var bounds = root.worldBound;
            var finger = new Vector2((center.x - bounds.xMin) / bounds.width * Screen.width,
                (1 - (center.y - bounds.yMin) / bounds.height) * Screen.height);
            var frontis = UnityEngine.Camera.main.WorldToViewportPoint(new Vector3(app.Config.Court.Width * .5f, 2.2f, 0));
            var aim = new Vector2(frontis.x * Screen.width, frontis.y * Screen.height);
            var input = app.GetComponent<TouchInputAdapter>();
            Assert.That(input.UiBlocker(finger), Is.True);
            Assert.That(input.UiBlocker(aim), Is.False);
        }

        [Test]
        public void Refresh_AllocatesNothing_OnDrillScreens()
        {
            OpenChooser();
            AssertNoRefreshAllocations(FirstRunScreen.Drills);
            Click("drills-start");
            Assert.That(Mode.Active, Is.True);
            AssertNoRefreshAllocations(FirstRunScreen.None);
            FinishWithoutSwing();
            ShowEndCard();
            AssertNoRefreshAllocations(FirstRunScreen.DrillEnd);
        }

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
        }

        private void OpenChooser()
        {
            Click("menu-drill");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills));
        }

        private void Start(string id)
        {
            OpenChooser();
            Click("drills-item-" + id);
            Click("drills-start");
            Assert.That(Mode.Active, Is.True);
        }

        private void AssertUnchangedLaunch(long before)
        {
            Assert.That(app.Host.LaunchId, Is.EqualTo(before));
            Assert.That(app.Tuning.Applied.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe));
        }

        private void AssertStopped(long before)
        {
            Assert.That(Mode.EndReason, Is.EqualTo("stopped"));
            Assert.That(Mode.Current, Is.Null);
            Assert.That(app.Practice.enabled, Is.True);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(app.Clock.Paused, Is.True);
            app.Host.Advance(Observe + Repeat + .1);
            app.Practice.Tick(Observe + Repeat + .1);
            flow.TickDrillEnd(Observe + Repeat + .1);
            AssertUnchangedLaunch(before);
        }

        private void DrainBall()
        {
            Assert.That(Drive(() => !app.Host.IsRunning), Is.True, "the current flight stops");
        }

        private void CloseBall()
        {
            DrainBall();
            Assert.That(app.Practice.isActiveAndEnabled, Is.True);
            app.Practice.Tick(0);
        }

        private void FeedNext()
        {
            long before = app.Host.LaunchId;
            app.Practice.Tick(Repeat + .1);
            Assert.That(app.Host.LaunchId, Is.EqualTo(before + 1));
        }

        private void ReachLastBall()
        {
            var run = Mode.Current;
            for (int i = 1; i < run.Drill.Launches.Count; i++)
            {
                CloseBall();
                Assert.That(run.Played, Is.EqualTo(i));
                FeedNext();
            }
        }

        private void FinishWithoutSwing()
        {
            ReachLastBall();
            CloseBall();
            Assert.That(Mode.Current.Finished, Is.True);
        }

        private void AssertClosing()
        {
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Assert.That(Find("drill-end-layer").style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        private void ShowEndCard()
        {
            flow.TickDrillEnd(0);
            flow.TickDrillEnd(Repeat + .1);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
        }

        private void WaitForEndCard()
        {
            flow.TickDrillEnd(0);
            flow.TickDrillEnd(Repeat * .75);
            AssertClosing();
            app.Clock.Paused = true;
            flow.TickDrillEnd(Repeat + .1);
            AssertClosing();
            app.Clock.Paused = false;
            flow.TickDrillEnd(Repeat * .2);
            AssertClosing();
            flow.TickDrillEnd(Repeat * .1);
        }

        private void AssertEnd(string name, long before)
        {
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
            Assert.That(app.Clock.Paused, Is.True);
            var labels = Find("drill-end-card").Query<Label>().ToList();
            Assert.That(labels.Take(3).Select(label => label.text),
                Is.EqualTo(new[] { "TANDA TERMINADA", name, $"{Mode.Current.Drill.Launches.Count} pelotas jugadas." }));
            Assert.That(Find<Label>("drill-end-kicker").text, Is.EqualTo(labels[0].text));
            Assert.That(Find<Label>("drill-end-title").text, Is.EqualTo(name));
            Assert.That(Find<Label>("drill-end-text").text, Is.EqualTo(labels[2].text));
            Assert.That(Find<Button>("drill-end-repeat").text, Is.EqualTo("Repetir"));
            Assert.That(Find<Button>("drill-end-choose").text, Is.EqualTo("Elegir otra tanda"));
            Assert.That(Find<Button>("drill-end-menu").text, Is.EqualTo("Volver al menú"));
            flow.TickDrillEnd(Observe + Repeat + .1);
            AssertUnchangedLaunch(before);
        }

        private void SetInterrupted(string how, bool interrupted)
        {
            if (how != "focus")
                app.gameObject.SendMessage("OnApplicationPause", interrupted);
            if (how != "pause")
                app.gameObject.SendMessage("OnApplicationFocus", !interrupted);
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
