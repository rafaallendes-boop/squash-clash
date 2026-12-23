using NUnit.Framework;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    // Match intro (spec 2026-12-21-match-intro-vs-psa, §3.5 and §5): the state machine and its curves. One launch, a tap skips,
    // no frame adds more than 0.05 s, and the background freezes the screen.
    public sealed class MatchIntroTimelineTests
    {
        private const float Frame = 1f / 60f;
        private MatchIntroTimeline timeline;
        private int launches;

        [SetUp]
        public void SetUp()
        {
            timeline = new MatchIntroTimeline();
            launches = 0;
        }

        private void Show() => timeline.Show(() => launches++);

        private void Run(double seconds, bool focused = true)
        {
            for (int i = 0; i < (int)System.Math.Round(seconds / Frame); i++) timeline.Advance(Frame, focused);
        }

        // Frames until the launch; returns the presentation time the launch happened at.
        private double RunUntilLaunch()
        {
            for (int i = 0; i < 600 && launches == 0; i++) timeline.Advance(Frame, true);
            Assert.That(launches, Is.EqualTo(1), "it launches");
            return timeline.Elapsed;
        }

        [Test]
        public void ANewTimelineIsIdle()
        {
            Assert.That(timeline.State, Is.EqualTo(MatchIntroState.Idle));
            timeline.Advance(Frame, true);
            timeline.Tap();
            Assert.That(launches, Is.Zero);
            Show();
            Assert.That(timeline.State, Is.EqualTo(MatchIntroState.Presenting), "Show starts it");
            Assert.That(launches, Is.Zero, "and launches nothing yet");
        }

        // Criterion 2: untouched, it launches between 2.00 and 2.05 s and the layer is gone between 2.20 and 2.50 s.
        [Test]
        public void UntouchedItLaunchesAtTwoSecondsAndOpensForAQuarterSecond()
        {
            Show();
            double total = 0;
            while (launches == 0 && total < 5) { timeline.Advance(Frame, true); total += Frame; }
            Assert.That(total, Is.InRange(2.0 - 1e-4, 2.05));
            Assert.That(timeline.State, Is.EqualTo(MatchIntroState.Opening));
            Assert.That(timeline.Exit, Is.EqualTo(MatchIntroExit.Timeout));
            while (timeline.State == MatchIntroState.Opening && total < 5) { timeline.Advance(Frame, true); total += Frame; }
            Assert.That(timeline.State, Is.EqualTo(MatchIntroState.Idle));
            Assert.That(total, Is.InRange(2.20, 2.50));
            Assert.That(launches, Is.EqualTo(1));
        }

        // Criterion 3: a tap launches in that call and the layer is gone in 0.20 s or less.
        [Test]
        public void ATapLaunchesAtOnceAndOpensInASixthOfASecond()
        {
            Show();
            Run(.5);
            timeline.Tap();
            Assert.That(launches, Is.EqualTo(1), "in the tap's own call");
            Assert.That(timeline.State, Is.EqualTo(MatchIntroState.Opening));
            Assert.That(timeline.Exit, Is.EqualTo(MatchIntroExit.Tapped));
            double opening = 0;
            while (timeline.State == MatchIntroState.Opening && opening < 1) { timeline.Advance(Frame, true); opening += Frame; }
            Assert.That(timeline.State, Is.EqualTo(MatchIntroState.Idle));
            Assert.That(opening, Is.InRange(.16 - 1e-4, .20));
            Assert.That(launches, Is.EqualTo(1));
        }

        // Criterion 4: exactly one launch, in each of the three cases.
        [Test]
        public void TwoTapsLaunchOnce()
        {
            Show();
            Run(.5);
            timeline.Tap();
            timeline.Tap();
            Run(3);
            Assert.That(launches, Is.EqualTo(1));
        }

        [Test]
        public void ATapAndTheTimeoutInTheSameFrameLaunchOnce()
        {
            Show();
            Run(2.0 - Frame);
            Assert.That(launches, Is.Zero, "precondition: one frame left");
            timeline.Advance(Frame, true);
            timeline.Tap();
            Assert.That(launches, Is.EqualTo(1));
            Assert.That(timeline.Exit, Is.EqualTo(MatchIntroExit.Timeout), "the first one wins");

            SetUp();
            Show();
            Run(2.0 - Frame);
            timeline.Tap();
            timeline.Advance(Frame, true);
            Assert.That(launches, Is.EqualTo(1));
            Assert.That(timeline.Exit, Is.EqualTo(MatchIntroExit.Tapped), "the first one wins");
        }

        // §5.5: each frame adds 0.05 s at most, so a long frame does not launch by itself.
        [Test]
        public void ATenSecondJumpAddsFiftyMillisecondsAndLaunchesOnce()
        {
            Show();
            timeline.Advance(10, true);
            Assert.That(timeline.Elapsed, Is.EqualTo(.05).Within(1e-6));
            Assert.That(launches, Is.Zero);
            for (int i = 0; i < 100; i++) timeline.Advance(10, true);
            Assert.That(launches, Is.EqualTo(1));
        }

        [Test]
        public void ANegativeFrameAddsNothing()
        {
            Show();
            Run(.5);
            double before = timeline.Elapsed;
            Assert.That(before, Is.GreaterThan(.4), "precondition");
            timeline.Advance(-1, true);
            Assert.That(timeline.Elapsed, Is.EqualTo(before));
        }

        // Criterion 8: in the background it freezes, and on return it goes on from there.
        [Test]
        public void InTheBackgroundItFreezesAndThenGoesOn()
        {
            Show();
            Run(1);
            double before = timeline.Elapsed;
            Run(10, focused: false);
            Assert.That(timeline.State, Is.EqualTo(MatchIntroState.Presenting));
            Assert.That(timeline.Elapsed, Is.EqualTo(before));
            Assert.That(before, Is.EqualTo(1).Within(.02));
            Assert.That(launches, Is.Zero, "it never launches on its own");
            Run(1.05);
            Assert.That(launches, Is.EqualTo(1));
        }

        [Test]
        public void CancelWhilePresentingNeverLaunches()
        {
            Show();
            Run(1);
            timeline.Cancel();
            Assert.That(timeline.State, Is.EqualTo(MatchIntroState.Idle));
            Assert.That(timeline.Exit, Is.EqualTo(MatchIntroExit.Cancelled));
            timeline.Tap();
            Run(5);
            Assert.That(launches, Is.Zero);
        }

        [Test]
        public void LosingFocusWhileOpeningClosesAtOnce()
        {
            Show();
            RunUntilLaunch();
            timeline.Advance(Frame, false);
            Assert.That(timeline.State, Is.EqualTo(MatchIntroState.Idle));
            Assert.That(timeline.Exit, Is.EqualTo(MatchIntroExit.Timeout), "the closing reason stays the launch's");
            Assert.That(launches, Is.EqualTo(1));
        }

        [Test]
        public void CancelWhileOpeningClosesAndKeepsTheReason()
        {
            Show();
            timeline.Advance(Frame, true);
            timeline.Tap();
            Assert.That(timeline.State, Is.EqualTo(MatchIntroState.Opening), "precondition");
            timeline.Cancel();
            Assert.That(timeline.State, Is.EqualTo(MatchIntroState.Idle));
            Assert.That(timeline.Exit, Is.EqualTo(MatchIntroExit.Tapped));
        }

        // §5.4: the launch may decide to go back to the menu, which cancels the intro from inside the call.
        [Test]
        public void ALaunchThatCancelsLeavesItIdle()
        {
            timeline.Show(() => { launches++; timeline.Cancel(); });
            timeline.Tap();
            Assert.That(launches, Is.EqualTo(1));
            Assert.That(timeline.State, Is.EqualTo(MatchIntroState.Idle));
        }

        [Test]
        public void ASecondShowWhilePresentingKeepsTheFirstLaunch()
        {
            int other = 0;
            Show();
            Run(.5);
            timeline.Show(() => other++);
            timeline.Tap();
            Assert.That(launches, Is.EqualTo(1));
            Assert.That(other, Is.Zero);
        }

        [Test]
        public void ItCanPlayAgain()
        {
            Show();
            timeline.Tap();
            Run(1);
            Show();
            Assert.That(timeline.State, Is.EqualTo(MatchIntroState.Presenting));
            Assert.That(timeline.Elapsed, Is.Zero);
            Assert.That(timeline.Exit, Is.EqualTo(MatchIntroExit.None));
            Run(2.05);
            Assert.That(launches, Is.EqualTo(2));
        }

        // §3.5: the choreography, read as the timeline plays.
        [Test]
        public void TheServiceLineTheEntryAndTheVsFollowTheChoreography()
        {
            Show();
            Assert.That(timeline.ServiceLine, Is.Zero);
            Assert.That(timeline.PlayerEntry, Is.Zero);
            Assert.That(timeline.VsDrop, Is.Zero);
            Assert.That(timeline.VsScale, Is.EqualTo(1.6f).Within(1e-4f));
            At(.06);
            Assert.That(timeline.ServiceLine, Is.InRange(.01f, .99f), "the line is being drawn");
            Assert.That(timeline.PlayerEntry, Is.Zero.Within(.02f));
            At(.14);
            Assert.That(timeline.ServiceLine, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(timeline.PlayerEntry, Is.InRange(.01f, .99f), "the players are coming in");
            At(.30);
            Assert.That(timeline.VsDrop, Is.Zero.Within(.02f));
            At(.36);
            Assert.That(timeline.PlayerEntry, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(timeline.VsDrop, Is.InRange(.01f, .99f), "the «vs» is falling");
            Assert.That(timeline.VsScale, Is.InRange(1.001f, 1.599f));
            Assert.That(timeline.HalfCourtLine, Is.InRange(.01f, .99f), "the half court line comes down with it");
            At(.46);
            Assert.That(timeline.VsDrop, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(timeline.VsScale, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(timeline.HalfCourtLine, Is.EqualTo(1f).Within(1e-3f));
        }

        [Test]
        public void TheNamesAppearAndTheBarsGrowOneAfterTheOther()
        {
            Show();
            At(.36);
            Assert.That(timeline.Names, Is.Zero.Within(.02f));
            At(.42);
            Assert.That(timeline.Names, Is.InRange(.01f, .99f));
            Assert.That(timeline.Bar(0), Is.Zero.Within(.02f));
            At(.54);
            Assert.That(timeline.Bar(0), Is.GreaterThan(timeline.Bar(1)), "0.06 s apart");
            Assert.That(timeline.Bar(1), Is.GreaterThan(timeline.Bar(2)));
            At(.56);
            Assert.That(timeline.Names, Is.EqualTo(1f).Within(1e-3f));
            At(.66);
            Assert.That(timeline.Bar(0), Is.EqualTo(1f).Within(1e-3f));
            Assert.That(timeline.Bar(1), Is.LessThan(.99f));
            At(.78);
            for (int i = 0; i < 3; i++) Assert.That(timeline.Bar(i), Is.EqualTo(1f).Within(1e-3f), "bar " + i);
        }

        [Test]
        public void TheCameraAdvancesSixCentimetresAndTheDoorsOpenAfterTheLaunch()
        {
            Show();
            At(.78);
            Assert.That(timeline.CameraPush, Is.Zero.Within(1e-3f));
            At(1.39);
            Assert.That(timeline.CameraPush, Is.InRange(.01f, .05f));
            Assert.That(timeline.Doors, Is.Zero, "closed until the launch");
            double atLaunch = RunUntilLaunch();
            Assert.That(timeline.CameraPush, Is.EqualTo(.06f).Within(1e-3f));
            timeline.Advance(.05f, true);
            timeline.Advance(.05f, true);
            Assert.That(timeline.Doors, Is.InRange(.3f, .6f), "0.10 s of 0.24");
            Assert.That(timeline.Elapsed, Is.EqualTo(atLaunch), "the picture holds while the halves part");
        }

        // Plays up to a presentation time with small steps.
        private void At(double seconds)
        {
            while (timeline.State == MatchIntroState.Presenting && timeline.Elapsed < seconds - 1e-6)
            {
                double before = timeline.Elapsed;
                timeline.Advance((float)System.Math.Min(.01, seconds - before), true);
                if (timeline.Elapsed <= before) break;
            }
            Assert.That(timeline.Elapsed, Is.EqualTo(seconds).Within(1e-3), "reached");
        }
    }
}
