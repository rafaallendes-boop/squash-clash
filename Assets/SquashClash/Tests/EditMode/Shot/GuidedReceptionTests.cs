using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Shot;
using SquashClash.Core.Tests.Config;
using SquashClash.Runtime.Shot;
using UnityEngine;

namespace SquashClash.Core.Tests.Shot
{
    public sealed class GuidedReceptionTests
    {
        private static readonly Vector2 Aim = new Vector2(500, 500);
        private static readonly Vector2 Pulled = Aim - new Vector2(0, 100);
        private readonly SlingSettings settings = SlingSettings.From(ConfigFixtures.Default());
        private GuidedReceptionSequence sequence;
        private FrontisProjection frontis;
        private long serial;

        [SetUp]
        public void SetUp()
        {
            sequence = new GuidedReceptionSequence();
            serial = 0;
            var area = new Rect(0, 0, 1000, 1000);
            var view = Matrix4x4.TRS(new Vector3(3.2f, 2f, 8f), Quaternion.identity, new Vector3(1, 1, -1));
            frontis = new FrontisProjection(view, Matrix4x4.identity, area, area, CourtDimensions.Standard(), 1, 1);
        }

        private void Push(TouchPhaseKind phase, Vector2 point, int finger = 7)
        {
            serial++;
            sequence.Push(new TouchSample(finger, phase, point, 1 + serial / 100d, serial), frontis, settings, .1f);
        }

        [Test]
        public void OnlyTheOriginalFingerCanAimPullAndReleaseAfterTheRingFits()
        {
            Push(TouchPhaseKind.Began, new Vector2(-1, -1), 9);
            Assert.That(sequence.Step, Is.EqualTo(GuidedStep.Aim));
            Push(TouchPhaseKind.Began, Aim);
            Assert.That(sequence.Step, Is.EqualTo(GuidedStep.Pull));
            Push(TouchPhaseKind.Moved, Pulled, 8);
            Push(TouchPhaseKind.Ended, Pulled, 8);
            Assert.That(sequence.Step, Is.EqualTo(GuidedStep.Pull));
            Push(TouchPhaseKind.Moved, Pulled);
            Assert.That(sequence.Step, Is.EqualTo(GuidedStep.Approach));
            sequence.ObserveRing(false);
            Assert.That(sequence.Step, Is.EqualTo(GuidedStep.Approach));
            sequence.ObserveRing(true);
            Assert.That(sequence.Step, Is.EqualTo(GuidedStep.Release));
            Push(TouchPhaseKind.Ended, Pulled);
            Assert.That(sequence.Step, Is.EqualTo(GuidedStep.Watch));
            var gesture = sequence.ConfirmedGesture;
            Assert.That(gesture.HasValue, Is.True);
            Assert.That(gesture.Value.FingerId, Is.EqualTo(7));
            Assert.That(gesture.Value.Aim, Is.EqualTo(new Vector2(3.2f, 2f)));
            Assert.That(gesture.Value.P, Is.EqualTo((10f-settings.DeadMm)/(settings.FullMm-settings.DeadMm)));
        }

        [TestCase("tap")]
        [TestCase("dead-zone")]
        [TestCase("early")]
        [TestCase("canceled")]
        public void IncompleteGesturesKeepTheFirstReception(string kind)
        {
            Push(TouchPhaseKind.Began, Aim);
            Assert.That(sequence.Step, Is.EqualTo(GuidedStep.Pull));
            if (kind != "tap") Push(TouchPhaseKind.Moved, Pulled);
            if (kind == "dead-zone") Push(TouchPhaseKind.Moved, Aim);
            Push(kind == "canceled" ? TouchPhaseKind.Canceled : TouchPhaseKind.Ended,
                kind == "tap" || kind == "dead-zone" ? Aim : Pulled);
            Assert.That(sequence.Step, Is.EqualTo(GuidedStep.Aim));
            Assert.That(sequence.Reception, Is.EqualTo(1));
            Assert.That(sequence.ConfirmedGesture, Is.Null);
        }

        [Test]
        public void OnlyEvaluatedSwingsCountAndOnlyNormalPerfectsReachTheSummary()
        {
            Push(TouchPhaseKind.Began, Aim);
            Push(TouchPhaseKind.Moved, Pulled);
            sequence.ObserveRing(true);
            Push(TouchPhaseKind.Ended, Pulled);
            Assert.That(sequence.Reception, Is.EqualTo(1));
            sequence.ObserveShot(ShotResult.Perfect, false);
            Assert.That(sequence.Reception, Is.EqualTo(1), "a scheduled result needs an applied contact");

            sequence.ObserveShot(ShotResult.Perfect, true);
            Assert.That(sequence.Reception, Is.EqualTo(2));
            sequence.ObserveShot(ShotResult.Failed, false);
            Assert.That(sequence.Reception, Is.EqualTo(3));
            foreach (var excluded in new[] { ShotResult.NoOrder, ShotResult.SystemFault, ShotResult.NotEvaluable })
            {
                sequence.ObserveShot(excluded, false);
                Assert.That(sequence.Reception, Is.EqualTo(3));
            }
            foreach (var evaluated in new[] { ShotResult.Valid, ShotResult.Failed, ShotResult.Perfect, ShotResult.Failed })
                sequence.ObserveShot(evaluated, evaluated != ShotResult.Failed);
            Assert.That(sequence.Step, Is.EqualTo(GuidedStep.Summary));
            Assert.That(sequence.NormalPerfects, Is.EqualTo(1));
        }
    }
}
