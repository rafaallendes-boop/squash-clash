using System;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Core.Tests.Config;
using SquashClash.Runtime.Shot;
using UnityEngine;

namespace SquashClash.Core.Tests.Shot
{
    public sealed class GuidedShotTimingTests
    {
        private const long Launch = 31, Star = 150;
        private const double Target = 1.7;
        private ClockMap map;
        private ContactPlan plan;
        private PresentedPlans visible;
        private Trajectory trajectory;

        [SetUp]
        public void SetUp()
        {
            map = new ClockMap();
            map.Begin(Launch, .2, 0, 1, 1, 100);
            plan = Plan(1);
            visible = new PresentedPlans();
            visible.Present(.2, plan, Target);
            trajectory = new Trajectory();
            var ball = new Vector3(2.6f, .6f, 5.5f);
            for (var i = 0; i <= 230; i++) trajectory.States.Add(new BallState { Step = i, Position = ball });
            foreach (var (surface, step) in new[] { (SurfaceId.FrontWall, 1), (SurfaceId.Floor, 101), (SurfaceId.Floor, 201) })
            {
                var n = CourtDimensions.InwardNormal(surface);
                var point = surface == SurfaceId.FrontWall ? new Vector3(ball.x, 1.2f, 0) : ball;
                trajectory.Contacts.Add(new ContactEvent(surface, point - n * .02f, Vector2.zero, n, step,
                    0, ContactTiming.Exact, Vector3.zero, false));
            }
        }

        private static ContactPlan Plan(int version) => new ContactPlan(true, SimTime.FromSteps(100), SimTime.FromSteps(200),
            Star, new Vector3(2.6f, .6f, 5.5f), StrokeSide.Drive, version,
            new BodyFrame(new Vector2(3.2f, 5.5f), true, 1.3f, .6f, .4f, 1.1f, .3f),
            new LegalSettings(.05f, 2, 100, 0), CourtDimensions.Standard());

        private static ClosedGesture Touch(double release) => new ClosedGesture(Launch, "touch-1", 7, 1.2,
            release, true, GestureOutcome.Swing, new Vector2(3.2f, 2f), .5f, ConfigFixtures.Default(), "test", release);

        [TestCase(0d)]
        [TestCase(125d)]
        public void HoldStartsAtInclusive120AndEndsBeforeThePerfectBand(double latencyMs)
        {
            var timing = new TimingSettings(40, true, 100, false, latencyMs);
            double latency = latencyMs / 1000d;
            // These inputs preserve each reconstructed boundary and both adjacent comparisons.
            const double target = 2d;
            double early = target - .120d + latency;
            double perfect = target - timing.AssistMs / 1000d + latency;
            double Previous(double time) => BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(time) - 1);
            double Next(double time) => BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(time) + 1);
            Assert.That(GuidedShotTiming.ShouldHold(2, Previous(early), target, timing), Is.False);
            Assert.That(GuidedShotTiming.ShouldHold(2, early, target, timing), Is.True);
            Assert.That(GuidedShotTiming.ShouldHold(2, Next(early), target, timing), Is.True);
            Assert.That(GuidedShotTiming.ShouldHold(2, Previous(perfect), target, timing), Is.True);
            Assert.That(GuidedShotTiming.ShouldHold(2, perfect, target, timing), Is.False);
            Assert.That(GuidedShotTiming.ShouldHold(2, Next(perfect), target, timing), Is.False);
            Assert.That(GuidedShotTiming.ShouldHold(2, target + latency + .08d, target, timing), Is.False);
            for (int reception = 3; reception <= 6; reception++)
                Assert.That(GuidedShotTiming.ShouldHold(reception, early, target, timing), Is.False, "reception " + reception);
        }

        [TestCase(false, 0d)]
        [TestCase(true, 0d)]
        [TestCase(false, 118d)]
        [TestCase(true, 118d)]
        public void BothSyntheticOrdersUseTheVisiblePlanAndScheduleTheRealContractAtTStar(bool held, double latencyMs)
        {
            var timing = new TimingSettings(40, true, 100, false, latencyMs);
            double latency = latencyMs / 1000d;
            if (latencyMs != 0) Assert.That((Target + latency) - latency, Is.GreaterThan(Target));
            var touch = Touch(Target - .08d + latency);
            Assert.That(GuidedShotTiming.TrySchedule(touch, held, plan, Target, visible, map, trajectory, timing, out var order),
                Is.True, "the producer should build a valid scheduled order");
            var decision = ContactContract.Decide(order.ReleaseAt, visible, map, trajectory, timing, false);
            Assert.That(decision.ReleaseCorrectedAtReal, Is.LessThanOrEqualTo(Target));
            Assert.That(decision.Result, Is.EqualTo(ShotResult.Perfect));
            Assert.That(decision.Scheduled, Is.True);
            Assert.That(decision.ContactStep, Is.EqualTo(Star));
            Assert.That(decision.PlanVersionUsed, Is.EqualTo(plan.Version));
            Assert.That(decision.TargetContactAtReal, Is.EqualTo(Target));
            Assert.That(order.Aim, Is.EqualTo(touch.Aim));
            Assert.That(order.P, Is.EqualTo(touch.P));
            if (held)
            {
                Assert.That(order.AttemptId, Is.EqualTo(touch.AttemptId));
                Assert.That(order.BeganAt, Is.EqualTo(touch.BeganAt));
                Assert.That(order.ReceivedAt, Is.EqualTo(touch.ReceivedAt));
            }
            Assert.That(touch.ReleaseAt, Is.LessThan(order.ReleaseAt));
        }

        [Test]
        public void ObsoleteOrMissingPlanAndMapPreventScheduling()
        {
            var timing = new TimingSettings(40);
            var touch = Touch(1.62);
            Assert.That(GuidedShotTiming.TrySchedule(touch, true, plan, Target, visible, map, trajectory, timing, out _), Is.True);
            Assert.That(GuidedShotTiming.TrySchedule(touch, true, plan, Target, visible, new ClockMap(), trajectory, timing, out _), Is.False);
            visible.Present(1.65, Plan(2), Target);
            Assert.That(GuidedShotTiming.TrySchedule(touch, true, plan, Target, visible, map, trajectory, timing, out _), Is.False);
        }

        [TestCase("duplicate")]
        [TestCase("foreign-launch")]
        [TestCase("foreign-token")]
        [TestCase("replaced-plan")]
        [TestCase("discontinuity")]
        public void DeliveryWaitsForObservedTimeAndRejectsInvalidContexts(string invalid)
        {
            var token = new object();
            var order = Touch(Target);
            var delivery = new GuidedShotDelivery(order, token, plan.Version);
            Assert.That(delivery.TryTake(token, Launch, plan.Version, map, Target - .001, out _), Is.False);
            Assert.That(new GuidedShotDelivery(order, token, plan.Version).TryTake(token, Launch, plan.Version, map, Target, out var accepted),
                Is.True, "positive control");
            Assert.That(accepted.ReleaseAt, Is.EqualTo(order.ReleaseAt));

            if (invalid == "duplicate") Assert.That(delivery.TryTake(token, Launch, plan.Version, map, Target, out _), Is.True);
            if (invalid == "discontinuity") map.Mark(1.65, 145, 0, 1, 1, true);
            Assert.That(delivery.TryTake(invalid == "foreign-token" ? new object() : token,
                invalid == "foreign-launch" ? Launch + 1 : Launch,
                invalid == "replaced-plan" ? plan.Version + 1 : plan.Version, map, Target, out _), Is.False);
        }
    }
}
