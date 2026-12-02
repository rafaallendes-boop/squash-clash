using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZRallyClockDeterminismTests
    {
        // The last case carries the previous launch's observation across launches.
        private static readonly double?[] Anchors =
        {
            .5033, 3.034, 9.3, 13.7, 45, 100, 200, 300, 600, 3000, 65530, 100000, null
        };

        private const int MatchSeed = 3;
        private const int RallySeed = 5;
        private const int TickLimit = 700000;
        private AppBootstrap app;
        private ShotController controller;
        private RallyDirector rally;
        private double StepReal => 1d / app.Config.Physics.StepHz / app.Config.Tempo;

        private static string AnchorName(double? anchor) =>
            anchor.HasValue ? anchor.Value.ToString("R", CultureInfo.InvariantCulture) : "continuous from 9.3";

        private static void ClearPrefs()
        {
            foreach (var key in new[] { "sc.firstRun.tutorialSeen", "sc.firstRun.sound", "sc.firstRun.level", "sc.firstRun.rivalMatches" }
                .Concat(PersonalRecords.AllKeys()).Concat(FirstMatchHints.AllKeys()))
                PlayerPrefs.DeleteKey(key);
        }

        private IEnumerator Boot()
        {
            ClearPrefs();
            FirstRunFlow.OpenAtBoot = false;
            yield return PlayModeTestWorld.ClearApp();
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            yield return null;
            app = AppBootstrap.Instance;
            app.GetComponent<ResumeOverlay>().Continue();
            app.Clock.Paused = false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults, "Rally clock fixture", app.Build.Label), new List<string>());
            app.Tuning.Set("fatigue.enabled", 0);
            app.Tuning.Set("launcher.repeatSeconds", 0);
            controller = app.GetComponent<ShotController>();
            rally = app.Rally;
            app.LaunchCurrent();
            app.Host.enabled = app.enabled = controller.enabled = rally.enabled = app.Scape.enabled = false;
            app.FirstRun.ClosePractice();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            FirstRunFlow.ResetOpenAtBoot();
            PointEndFreeze.Reset();
            RivalServeRitual.Reset();
            ClearPrefs();
            yield return PlayModeTestWorld.ClearApp();
        }

        private void Configure(double? anchor, bool match, double sigma, double? restartSeconds = null)
        {
            bool firstRead = true;
            app.Host.ReadRealTime = () =>
            {
                if (anchor.HasValue)
                    return anchor.Value;
                if (!firstRead)
                    return app.Host.ObservedRealTime;
                firstRead = false;
                return 9.3;
            };
            rally.Autopilot = true;
            rally.AutopilotTimingSigmaMs = sigma;
            rally.Level = AiLevel.Easy;
            rally.Seed = match ? MatchSeed : RallySeed;
            rally.AutoRestart = true;
            rally.RandomStyles = false;
            rally.StyleOverride = RivalStyleId.Fondista;
            if (restartSeconds.HasValue)
            {
                var parameters = rally.Params.Clone();
                parameters.RestartSeconds = restartSeconds.Value;
                rally.SetParams(parameters);
            }
        }

        private void Step()
        {
            app.Host.Advance(StepReal);
            controller.ProcessPending();
            rally.Tick();
        }

        [UnityTest] public IEnumerator Match_Sigma0_HasIdenticalTrace() => CompareTraces(true, 0);
        [UnityTest] public IEnumerator Match_Sigma25_HasIdenticalTrace() => CompareTraces(true, 25);
        [UnityTest] public IEnumerator Rally_Sigma0_HasIdenticalTrace() => CompareTraces(false, 0);
        [UnityTest] public IEnumerator Rally_Sigma25_HasIdenticalTrace() => CompareTraces(false, 25);

        private sealed class Run
        {
            public readonly List<TraceFrame> Frames = new List<TraceFrame>();
            public readonly List<(double Seconds, int Ticks)> Pauses = new List<(double, int)>();
        }

        private readonly struct TraceFrame
        {
            private readonly long ballStep, launchId;
            private readonly RallyPhase phase;
            private readonly Vector2 human, rival;
            private readonly int humanPoints, rivalPoints;
            private readonly PointResult? ended;
            private readonly bool started;

            public TraceFrame(long ballStep, long launchId, RallyDirector rally, PointResult? ended, bool started)
            {
                this.ballStep = ballStep;
                this.launchId = launchId;
                phase = rally.Phase;
                human = rally.Human.Position;
                rival = rally.Rival.Position;
                humanPoints = rally.HumanPoints;
                rivalPoints = rally.RivalPoints;
                this.ended = ended;
                this.started = started;
            }

            private static string Position(Vector2 position) =>
                FormattableString.Invariant($"({position.x:R},{position.y:R})");

            public string FirstDifference(TraceFrame actual)
            {
                if (ballStep != actual.ballStep) return $"ball step {ballStep} / {actual.ballStep}";
                if (launchId != actual.launchId) return $"LaunchId {launchId} / {actual.launchId}";
                if (phase != actual.phase) return $"phase {phase} / {actual.phase}";
                if (!human.Equals(actual.human)) return $"human position {Position(human)} / {Position(actual.human)}";
                if (!rival.Equals(actual.rival)) return $"rival position {Position(rival)} / {Position(actual.rival)}";
                if (humanPoints != actual.humanPoints || rivalPoints != actual.rivalPoints)
                    return $"score {humanPoints}-{rivalPoints} / {actual.humanPoints}-{actual.rivalPoints}";
                if (ended.HasValue != actual.ended.HasValue) return $"PointEnded {ended.HasValue} / {actual.ended.HasValue}";
                if (ended?.Winner != actual.ended?.Winner) return $"PointEnded winner {ended?.Winner} / {actual.ended?.Winner}";
                if (ended?.Cause != actual.ended?.Cause) return $"PointEnded cause {ended?.Cause} / {actual.ended?.Cause}";
                if (started != actual.started) return $"RallyStarted {started} / {actual.started}";
                return null;
            }
        }

        private Run Capture(bool match, bool trace)
        {
            var run = new Run();
            int tick = 0, endedAt = -1;
            double wait = 0;
            bool humanWon = false, rivalWon = false, started = false;
            PointResult? ended = null;
            Action<PointResult> onEnd = result =>
            {
                ended = result;
                endedAt = tick;
                wait = rally.WaitBetweenPoints;
                humanWon |= result.Winner == PlayerId.Human;
                rivalWon |= result.Winner == PlayerId.Rival;
            };
            Action onStart = () =>
            {
                started = true;
                if (endedAt >= 0)
                    run.Pauses.Add((wait, tick - endedAt));
            };
            rally.PointEnded += onEnd;
            rally.RallyStarted += onStart;
            try
            {
                Assert.That(match ? rally.StartMatch() : rally.StartMode(), Is.True);
                if (trace)
                    run.Frames.Add(new TraceFrame(app.Host.Current.Step, app.Host.LaunchId, rally, ended, started));
                for (tick = 1; tick <= TickLimit; tick++)
                {
                    started = false;
                    ended = null;
                    Step();
                    if (trace)
                        run.Frames.Add(new TraceFrame(app.Host.Current.Step, app.Host.LaunchId, rally, ended, started));
                    if (match ? rally.Phase == RallyPhase.MatchOver : rally.PointsPlayed >= 3 && humanWon && rivalWon && started)
                        return run;
                }

                Assert.Fail(match ? "Expected a finished match" : "Expected at least three completed points and a win for each side");
                return run;
            }
            finally
            {
                rally.PointEnded -= onEnd;
                rally.RallyStarted -= onStart;
            }
        }

        private IEnumerator CompareTraces(bool match, double sigma)
        {
            List<TraceFrame> baseline = null;
            var differences = new List<string>();
            foreach (double? anchor in Anchors)
            {
                yield return Boot();
                Configure(anchor, match, sigma);
                var actual = Capture(match, trace: true).Frames;
                if (baseline == null)
                {
                    baseline = actual;
                    continue;
                }

                string difference = null;
                for (int tick = 0; tick < Math.Min(baseline.Count, actual.Count); tick++)
                {
                    string field = baseline[tick].FirstDifference(actual[tick]);
                    if (field == null)
                        continue;
                    difference = $"tick {tick}, {field}";
                    break;
                }
                if (difference == null && baseline.Count != actual.Count)
                    difference = $"tick {Math.Min(baseline.Count, actual.Count)}, trace length {baseline.Count} / {actual.Count}";

                string result = $"{AnchorName(anchor)} vs {AnchorName(Anchors[0])}: {difference ?? "identical"}";
                TestContext.WriteLine(result);
                if (difference != null)
                    differences.Add(result);
            }
            Assert.That(differences, Is.Empty, string.Join("\n", differences));
        }

        [UnityTest]
        public IEnumerator Match_Waits195And234Ticks() =>
            CheckPauses(true, null, (2.5, 195), (3, 234));

        [UnityTest]
        public IEnumerator Rally_Waits125Ticks() =>
            CheckPauses(false, null, (1.6, 125));

        [UnityTest]
        public IEnumerator Rally_Waits39Ticks_WhenRestartIsHalfSecond() =>
            CheckPauses(false, .5, (.5, 39));

        private IEnumerator CheckPauses(bool match, double? restart, params (double Seconds, int Ticks)[] expected)
        {
            var differences = new List<string>();
            foreach (double? anchor in Anchors)
            {
                yield return Boot();
                Configure(anchor, match, 0, restart);
                var pauses = Capture(match, trace: false).Pauses;
                foreach (var pause in expected)
                {
                    var observed = pauses.Where(p => p.Seconds == pause.Seconds).Select(p => p.Ticks).Distinct().ToArray();
                    string result = FormattableString.Invariant(
                        $"{AnchorName(anchor)}, {pause.Seconds:R} s: expected {pause.Ticks} ticks, observed [{string.Join(", ", observed)}]");
                    TestContext.WriteLine(result);
                    if (observed.Length != 1 || observed[0] != pause.Ticks)
                        differences.Add(result);
                }
                Assert.That(pauses.All(p => expected.Any(e => e.Seconds == p.Seconds)), Is.True, "Only the declared pause lengths occur");
            }
            Assert.That(differences, Is.Empty, string.Join("\n", differences));
        }

        [UnityTest]
        public IEnumerator Rally_BodiesAdvanceExactlyOneStepPerTickWithBallDead()
        {
            var differences = new List<string>();
            foreach (double? anchor in Anchors)
            {
                yield return Boot();
                Configure(anchor, false, 0);
                rally.AutoRestart = false;
                Assert.That(rally.StartMode(), Is.True);
                DriveToDeadBall();
                Assert.That(rally.Phase, Is.EqualTo(RallyPhase.PointOver), "The point has closed");
                Assert.That(app.Host.IsRunning, Is.False, "The ball is dead");
                var human = rally.Human.Clone();
                var rival = rally.Rival.Clone();
                var startHuman = human.Position;
                var startRival = rival.Position;
                string firstDifference = null;
                for (int tick = 1; tick <= 125; tick++)
                {
                    human.Step();
                    rival.Step();
                    Step();
                    if (firstDifference == null && !SameBody(rally.Human, human))
                        firstDifference = $"{AnchorName(anchor)}, dead-ball tick {tick}, human differs from one-step clone";
                    if (firstDifference == null && !SameBody(rally.Rival, rival))
                        firstDifference = $"{AnchorName(anchor)}, dead-ball tick {tick}, rival differs from one-step clone";
                }
                Assert.That(!human.Position.Equals(startHuman) || !rival.Position.Equals(startRival), Is.True, "A clone actually returns to its waiting position");
                TestContext.WriteLine(firstDifference ?? $"{AnchorName(anchor)}: bodies match the clones");
                if (firstDifference != null)
                    differences.Add(firstDifference);
            }
            Assert.That(differences, Is.Empty, string.Join("\n", differences));
        }

        private void DriveToDeadBall()
        {
            for (int i = 0; i < TickLimit && (rally.Phase != RallyPhase.PointOver || app.Host.IsRunning); i++)
                Step();
        }

        private static bool SameBody(PlayerBody actual, PlayerBody expected) =>
            actual.Position.Equals(expected.Position) && actual.Velocity.Equals(expected.Velocity) &&
            actual.Phase == expected.Phase && actual.Target.Equals(expected.Target) && actual.Reacting == expected.Reacting;

        [UnityTest]
        public IEnumerator DefaultLaunchAndUpdateKeepTheAbsoluteClockContract()
        {
            yield return Boot();
            var host = app.Host;
            double launch = double.NaN, observed = double.NaN, elapsed = double.NaN;
            host.Launched += _ =>
            {
                launch = host.LaunchRealTime;
                observed = host.ObservedRealTime;
                elapsed = host.ObservedElapsed;
            };
            double before = Time.realtimeSinceStartupAsDouble;
            app.LaunchCurrent();
            Assert.That(launch, Is.InRange(before, Time.realtimeSinceStartupAsDouble));
            Assert.That(observed, Is.EqualTo(launch));
            Assert.That(elapsed, Is.Zero);
            host.enabled = true;
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                Assert.That(host.ObservedRealTime, Is.GreaterThanOrEqualTo(observed));
                Assert.That(host.ObservedElapsed, Is.GreaterThanOrEqualTo(elapsed));
                Assert.That(host.ObservedElapsed, Is.EqualTo(host.ObservedRealTime - launch));
                observed = host.ObservedRealTime;
                elapsed = host.ObservedElapsed;
            }
            Assert.That(elapsed, Is.GreaterThan(0), "Update actually observed the clock");
        }

        [UnityTest]
        public IEnumerator PausedTickLeavesTheBodiesAndWaitUnchanged()
        {
            yield return Boot();
            Configure(9.3, false, 0);
            Assert.That(rally.StartMode(), Is.True);
            DriveToDeadBall();
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.PointOver));
            Assert.That(app.Host.IsRunning, Is.False);
            Step();
            var human = rally.Human.Clone();
            var rival = rally.Rival.Clone();
            double waited = rally.PauseElapsed;
            double elapsed = app.Host.ObservedElapsed;
            long launch = app.Host.LaunchId;
            app.Clock.Paused = true;
            for (int i = 0; i < 125; i++)
                Step();
            Assert.That(rally.PauseElapsed, Is.EqualTo(waited));
            Assert.That(app.Host.LaunchId, Is.EqualTo(launch));
            Assert.That(app.Host.ObservedElapsed, Is.GreaterThan(elapsed));
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.PointOver));
            Assert.That(SameBody(rally.Human, human), Is.True);
            Assert.That(SameBody(rally.Rival, rival), Is.True);
        }
    }
}
