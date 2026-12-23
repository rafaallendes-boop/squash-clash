using NUnit.Framework;
using SquashClash.Runtime.Visual;
using UnityEngine;
using Shape = SquashClash.Runtime.Visual.CharacterView.StrokeShape;

namespace SquashClash.Core.Tests.Visual
{
    // The end of the stroke (spec 2026-12-21-pase-pro-3d-show-court, section 2.4 D2, criterion 21): the pure curves. RED-first: the skeleton returns zeros,
    // so every test that asks for a zero also asks for the movement next to it.
    public sealed class FollowThroughPoseTests
    {
        private const float Tick = 1f / 120, Peak = FollowThroughPose.PeakSeconds;
        private static readonly Shape[] Shapes = { Shape.Drive, Shape.Lob, Shape.Drop, Shape.Volley };

        private static FollowThrough Drive(float age, float power = 1, float speed = 0) => FollowThroughPose.At(age, power, Shape.Drive, false, speed);
        private static bool Still(FollowThrough f) => f.Twist == 0 && f.Rise == 0 && f.Forward == 0 && f.Dip == 0 && f.Heel == 0;

        [Test]
        public void TheContactWindow_IsExactlyUntouched_AndTheBodyMovesRightAfterIt()
        {
            foreach (var shape in Shapes)
                foreach (float age in new[] { -1f, 0f, .03f, .06f, .1199f, FollowThroughPose.StartSeconds })
                    Assert.That(Still(FollowThroughPose.At(age, 1, shape, false, 0)), Is.True, shape + " at " + age);
            Assert.That(Still(Drive(.2f)), Is.False, "80 ms later the trunk is following the racket");
        }

        [Test]
        public void TheStrokeEndsNeutral_At540Ms()
        {
            Assert.That(Still(Drive(.45f)), Is.False, "still settling at 450 ms");
            foreach (var shape in Shapes)
                foreach (float age in new[] { FollowThroughPose.EndSeconds, .541f, .7f, 5f })
                    Assert.That(Still(FollowThroughPose.At(age, 1, shape, false, 0)), Is.True, shape + " at " + age);
        }

        [Test]
        public void AFullDrive_TurnsTheTrunkTwelveDegrees_StepsInFourCentimetres_AndLiftsTheHeel()
        {
            var peak = Drive(Peak);
            Assert.That(peak.Twist, Is.EqualTo(12).Within(.05f));
            Assert.That(peak.Forward, Is.EqualTo(.04f).Within(.0005f));
            Assert.That(peak.Heel, Is.GreaterThan(.9f));
            for (float age = 0; age < .6f; age += Tick)
            {
                var at = Drive(age);
                Assert.That(at.Twist, Is.InRange(0, FollowThroughPose.MaxTwist + 1e-4f), "never more than twelve degrees, never against the stroke");
                Assert.That(at.Forward, Is.InRange(0, FollowThroughPose.MaxForward + 1e-5f));
            }
        }

        [Test]
        public void ThenItSettles_TwoCentimetresDown_OnlyAfterThePeak()
        {
            float deepest = 0, when = 0;
            for (float age = 0; age < .6f; age += Tick) { float dip = Drive(age).Dip; if (dip > deepest) { deepest = dip; when = age; } }
            Assert.That(deepest, Is.EqualTo(.02f).Within(.001f));
            Assert.That(when, Is.InRange(Peak + .04f, FollowThroughPose.EndSeconds - .04f));
            Assert.That(Drive(Peak).Dip, Is.EqualTo(0).Within(1e-5f), "going through the ball the hip does not drop");
        }

        [Test]
        public void AHarderStroke_FollowsThroughMore()
        {
            float soft = Drive(Peak, .1f).Twist, medium = Drive(Peak, .5f).Twist, hard = Drive(Peak, 1).Twist;
            Assert.That(medium, Is.GreaterThan(soft + 1.5f));
            Assert.That(hard, Is.GreaterThan(medium + 1.5f));
            Assert.That(soft, Is.GreaterThan(0));
        }

        [Test]
        public void ADropKeepsAQuarter_AndAVolleyFortyPercent()
        {
            float drive = Drive(Peak, .8f).Twist;
            Assert.That(drive, Is.GreaterThan(5));
            Assert.That(FollowThroughPose.At(Peak, .8f, Shape.Drop, false, 0).Twist, Is.EqualTo(drive * .25f).Within(.01f));
            Assert.That(FollowThroughPose.At(Peak, .8f, Shape.Volley, false, 0).Twist, Is.EqualTo(drive * .40f).Within(.01f));
        }

        [Test]
        public void OnlyALob_OpensTheChestUpward()
        {
            Assert.That(FollowThroughPose.At(Peak, 1, Shape.Lob, false, 0).Rise, Is.GreaterThan(3));
            foreach (var shape in new[] { Shape.Drive, Shape.Drop, Shape.Volley })
                Assert.That(FollowThroughPose.At(Peak, 1, shape, false, 0).Rise, Is.Zero, shape.ToString());
        }

        [Test]
        public void AMiss_KeepsItsOwnGesture()
        {
            Assert.That(Still(Drive(Peak)), Is.False, "the same stroke, had it met the ball");
            for (float age = 0; age < .6f; age += Tick) Assert.That(Still(FollowThroughPose.At(age, 1, Shape.Drive, true, 0)), Is.True, "at " + age);
        }

        [Test]
        public void RunningToTheNextBall_ReleasesTheBody()
        {
            float still = Drive(Peak).Twist, walking = Drive(Peak, 1, 1.5f).Twist, running = Drive(Peak, 1, 4).Twist;
            Assert.That(walking, Is.LessThan(still));
            Assert.That(running, Is.LessThan(still * .15f), "no animation holds a player who runs");
            Assert.That(walking, Is.GreaterThan(running));
        }

        [Test]
        public void LeavingForTheT_StillShowsTheFinish()
        {
            // After a normal stroke the player is already on the way back at about 2 m/s when the finish peaks: it must still be seen.
            Assert.That(Drive(Peak, 1, 2).Twist, Is.GreaterThan(FollowThroughPose.MaxTwist * .6f));
        }

        [Test]
        public void NothingJumps_FromOneFrameToTheNext()
        {
            var before = Drive(0);
            float travelled = 0;
            for (float age = Tick; age < .6f; age += Tick)
            {
                var now = Drive(age);
                travelled += Mathf.Abs(now.Twist - before.Twist);
                Assert.That(Mathf.Abs(now.Twist - before.Twist), Is.LessThan(1f), "degrees in a 120th of a second, at " + age);
                Assert.That(Mathf.Abs(now.Forward - before.Forward), Is.LessThan(.004f), "at " + age);
                Assert.That(Mathf.Abs(now.Dip - before.Dip), Is.LessThan(.004f), "at " + age);
                Assert.That(Mathf.Abs(now.Heel - before.Heel), Is.LessThan(.12f), "at " + age);
                before = now;
            }
            Assert.That(travelled, Is.EqualTo(24).Within(.5f), "twelve degrees out and twelve back");
        }
    }
}
