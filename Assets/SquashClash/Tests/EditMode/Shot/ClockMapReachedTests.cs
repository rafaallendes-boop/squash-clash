using NUnit.Framework;
using SquashClash.Core.Shot;

namespace SquashClash.Tests.EditMode
{
    public sealed class ClockMapReachedTests
    {
        private const int StepHz = 120;
        private const double Tempo = .65;
        private const double StepReal = 1d / StepHz / Tempo;

        [Test]
        public void Reached_AtEveryObservedTargetAcross4096Anchors()
        {
            var map = new ClockMap();
            int missed = 0;
            int early = 0;
            string firstMiss = null;
            string firstEarly = null;
            for (int i = 0; i < 4096; i++)
            {
                double now = .5 + i * .0011;
                map.Begin(i, now, 0, Tempo, 1, StepHz);
                for (int step = 1; step <= 260; step++)
                {
                    double previous = now;
                    now += StepReal;
                    map.Mark(now, step, 0, Tempo, 1, false);
                    if (step < 20)
                        continue;

                    if (!map.TrySimToReal(step, 0, out double target))
                        Assert.Fail($"Unmapped target at anchor {i}, step {step}");
                    if (map.Reached(previous, target))
                    {
                        early++;
                        firstEarly ??= $"anchor {i}, step {step}, previous {previous:R}, target {target:R}";
                    }
                    if (!map.Reached(now, target))
                    {
                        missed++;
                        firstMiss ??= $"anchor {i}, step {step}, observed {now:R}, target {target:R}";
                    }
                }
            }

            Assert.That(early, Is.Zero, "Triggered one step early: " + firstEarly);
            Assert.That(missed, Is.Zero, "Missed at the target step: " + firstMiss);
        }

        [Test]
        public void Reached_RespectsRemainingHalfStepAndSlowMotion()
        {
            var map = new ClockMap();
            map.Begin(0, 1, 0, Tempo, .5, StepHz);
            double slowStep = StepReal / .5;
            Assert.That(map.TrySimToReal(1, 0, out double target), Is.True);
            Assert.That(target, Is.EqualTo(1 + slowStep));
            Assert.That(map.Reached(1, target), Is.False);
            Assert.That(map.Reached(1 + StepReal, target), Is.False);
            Assert.That(map.Reached(target, target), Is.True);
        }

        [Test]
        public void Reached_UsesRealComparisonInPauseGapAndBeforeLaunch()
        {
            var map = new ClockMap();
            map.Begin(0, 1, 0, Tempo, 1, StepHz);
            map.Mark(2, 8, 0, Tempo, 1, false, droppedSteps: true);
            map.Mark(3, 8, 0, Tempo, 1, true);

            foreach (var (now, target) in new[]
            {
                (3d, 4d), (4d, 3d),                         // Pause
                (1d, 1.5), (1.5, 2d), (1.6, 1.5),          // Gap
                (0d, 1d), (.5, .25),                       // Before launch
                (double.NaN, 1d), (1d, double.NaN),
                (double.PositiveInfinity, 1d), (1d, double.PositiveInfinity),
                (double.NegativeInfinity, 1d), (1d, double.NegativeInfinity)
            })
                Assert.That(map.Reached(now, target), Is.EqualTo(now >= target), $"now={now:R}, target={target:R}");
        }
    }
}
