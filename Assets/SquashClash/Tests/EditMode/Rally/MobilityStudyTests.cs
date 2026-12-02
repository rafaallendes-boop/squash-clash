using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using UnityEngine;

namespace SquashClash.Core.Tests.Rally
{
    public sealed class MobilityStudyTests
    {
        private sealed class NoSwing : IRallyBrain
        {
            public int PerceptionSteps => 0;
            public Vector2 StanceNoise() => Vector2.zero;
            public AiShot Decide(in AiObservation observation, in ReceptionPlan own) => default;
        }

        [Test]
        public void CaptureRestoresVelocityAndPendingTurnBeforeWalking()
        {
            var ctx = RallyFixtures.Context();
            var body = new PlayerBody(PlayerId.Human, new Vector2(2, 3), ctx.Move);
            body.MoveTo(new Vector2(4, 3), 0, BodyPhase.Recovering, BodyPhase.Waiting);
            for (int i = 0; i < 8; i++) body.Step();
            body.MoveTo(new Vector2(3, 6), 5, BodyPhase.Approaching, BodyPhase.Set);
            var state = JsonUtility.FromJson<MobilityBodyState>(JsonUtility.ToJson(body.CaptureMobilityState()));
            var restored = PlayerBody.RestoreMobilityState(state, ctx.Move);
            Assert.That(restored.Velocity, Is.EqualTo(body.Velocity));
            for (int i = 0; i < 40; i++)
            {
                Assert.That(restored.Position, Is.EqualTo(body.Position));
                Assert.That(restored.Velocity, Is.EqualTo(body.Velocity));
                Assert.That(restored.Phase, Is.EqualTo(body.Phase));
                Assert.That(restored.Reacting, Is.EqualTo(body.Reacting));
                restored.Step();
                body.Step();
            }
        }

        [TestCase(3.19f, 6.5f, 0)]
        [TestCase(3.2f, 6.5f, 1)]
        [TestCase(6.4f, 9.75f, 1)]
        [TestCase(1f, 6.49f, -1)]
        public void SameLegalDriveUsesInclusiveDepthAndAssignsTheCenterLeft(float x, float z, int half)
        {
            var entry = new MobilityReception { RivalReturn = true, IncomingLine = ShotLine.Cross };
            Assert.That(MobilityStudy.DeepHalf(CourtDimensions.Standard(), entry, PointEndCause.DoubleBounce,
                new Vector3(x, 0, z)) ?? -1, Is.EqualTo(half));
        }

        [Test]
        public void ServeDropBoastFallbackAndFaultsDoNotFillDeepSlots()
        {
            var court = CourtDimensions.Standard();
            var deep = new Vector3(1, 0, 7);
            var entry = new MobilityReception { RivalReturn = true, IncomingLine = ShotLine.Straight };
            Assert.That(MobilityStudy.DeepHalf(court, entry, PointEndCause.DoubleBounce, deep), Is.EqualTo(0));
            entry.Serving = true;
            Assert.That(MobilityStudy.DeepHalf(court, entry, PointEndCause.DoubleBounce, deep), Is.Null);
            entry.Serving = false;
            entry.IncomingLine = ShotLine.Drop;
            Assert.That(MobilityStudy.DeepHalf(court, entry, PointEndCause.DoubleBounce, deep), Is.Null);
            entry.IncomingLine = ShotLine.Boast;
            entry.Fallback = true;
            Assert.That(MobilityStudy.DeepHalf(court, entry, PointEndCause.DoubleBounce, deep), Is.Null);
            entry.IncomingLine = ShotLine.Straight;
            entry.Fallback = false;
            Assert.That(MobilityStudy.DeepHalf(court, entry, PointEndCause.Out, deep), Is.Null);
        }

        [Test]
        public void NeutralFlightRecordsAppliedStrikeAndReplaysBothGestures()
        {
            var ctx = RallyFixtures.ContextWithoutFatigue();
            using var control = new RallySim(ctx, new BotBrain(ctx, 0, 1), new NoSwing());
            using var observed = new RallySim(ctx, new BotBrain(ctx, 0, 1), new NoSwing());
            var rows = new List<MobilityReception>();
            observed.MobilityObserver = (_, flight) => rows.Add(flight);
            var original = control.Play(PlayerId.Human);
            var outcome = observed.Play(PlayerId.Human);
            Assert.That(outcome.Cause, Is.EqualTo(original.Cause));
            Assert.That(outcome.Steps, Is.EqualTo(original.Steps));
            Assert.That(rows.Count, Is.EqualTo(1));
            var entry = rows.Single();
            var contact = outcome.Receptions.Single(row => row.Who == PlayerId.Human);
            Assert.That(contact.Result, Is.EqualTo(ReceptionResult.Contact));
            Assert.That(entry.HasRelease, Is.True);
            Assert.That(entry.AppliedStep, Is.EqualTo(contact.ContactStep));
            foreach (MobilityGesture gesture in new[] { MobilityGesture.Common, MobilityGesture.OwnIdeal })
            {
                var replay = MobilityStudy.Replay(ctx, entry, ctx.Move, gesture);
                Assert.That(MobilityStudy.Placed(replay.Plan), Is.True);
                Assert.That(replay.ContactStep, Is.EqualTo(contact.ContactStep));
                Assert.That(replay.ReleaseStep, Is.EqualTo(entry.IdealStep));
                Assert.That(replay.LegalReturn, Is.True);
            }
        }

        [Test]
        public void EarlyMissIsRetainedAndANoSwingGetsAnExplicitSyntheticGesture()
        {
            var ctx = RallyFixtures.ContextWithoutFatigue();
            using var sim = new RallySim(ctx, new NoSwing(), new NoSwing());
            MobilityReception entry = null;
            sim.MobilityObserver = (_, flight) => entry = flight;
            sim.Play(PlayerId.Human);
            Assert.That(entry, Is.Not.Null);
            Assert.That(entry.HasRelease, Is.False);
            var synthetic = MobilityStudy.Replay(ctx, entry, ctx.Move, MobilityGesture.Common);
            Assert.That(synthetic.GestureSource, Is.EqualTo("reference-ideal"));
            Assert.That(synthetic.ContactStep, Is.Not.Null);
            entry.HasRelease = true;
            entry.ReleaseEventAtReal = ctx.Timing.LatencyCompMs / 1000;
            entry.Aim = new Vector2(1.7f, 2);
            entry.Power = .5f;
            var early = MobilityStudy.Replay(ctx, entry, ctx.Move, MobilityGesture.Common);
            Assert.That(early.GestureSource, Is.EqualTo("recorded"));
            Assert.That(early.ContactStep, Is.Null);
            Assert.That(early.Status, Is.EqualTo("no-contact"));
            var own = MobilityStudy.Replay(ctx, entry, ctx.Move, MobilityGesture.OwnIdeal);
            Assert.That(own.ContactStep, Is.Not.Null);
        }
    }
}
