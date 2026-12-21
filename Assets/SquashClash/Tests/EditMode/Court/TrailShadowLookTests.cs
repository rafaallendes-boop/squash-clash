using NUnit.Framework;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Visual;
using UnityEngine;

namespace SquashClash.Core.Tests.Court
{
    // Trails and shadows as pure looks (spec 2026-12-21-show-court-trails-shadows, section 5): nothing here reads or writes the game.
    public sealed class TrailShadowLookTests
    {
        [Test]
        public void BallTrail_IsWhite_WithAClearTailAndANearlyOpaqueHead()
        {
            Assert.That(BallTrailLook.Head.r, Is.EqualTo(1f)); Assert.That(BallTrailLook.Head.g, Is.EqualTo(1f)); Assert.That(BallTrailLook.Head.b, Is.EqualTo(1f));
            Assert.That(BallTrailLook.Head.a, Is.InRange(.88f, .96f));
            Assert.That(BallTrailLook.Tail.r, Is.EqualTo(1f)); Assert.That(BallTrailLook.Tail.g, Is.EqualTo(1f)); Assert.That(BallTrailLook.Tail.b, Is.EqualTo(1f));
            Assert.That(BallTrailLook.Tail.a, Is.EqualTo(0f));
            Assert.That(BallTrailLook.WidthInDiameters, Is.InRange(1.5f, 1.8f), "more marked than the 1.4 diameters it had");
        }

        [Test]
        public void BallTrail_HasADarkEdge_ThatCutsItOutOnLightWalls()
        {
            Assert.That(BallTrailLook.Edge.r + BallTrailLook.Edge.g + BallTrailLook.Edge.b, Is.LessThan(.6f), "ink, not colour");
            Assert.That(BallTrailLook.Edge.a, Is.InRange(.2f, .45f), "a soft edge, never a second trail");
            Assert.That(BallTrailLook.EdgeWidthFactor, Is.InRange(1.4f, 1.8f));
        }

        [Test]
        public void RacketTrail_ShowsOnlyOnFastSwings_AndStaysSubtle()
        {
            Assert.That(RacketTrailLook.Alpha(0), Is.EqualTo(0f));
            Assert.That(RacketTrailLook.Alpha(RacketTrailLook.SlowSpeed), Is.EqualTo(0f));
            Assert.That(RacketTrailLook.Alpha(RacketTrailLook.FastSpeed), Is.EqualTo(RacketTrailLook.MaxAlpha).Within(1e-6f));
            Assert.That(RacketTrailLook.Alpha(30), Is.EqualTo(RacketTrailLook.MaxAlpha).Within(1e-6f));
            Assert.That(RacketTrailLook.MaxAlpha, Is.InRange(.35f, .5f), "subtle");
            Assert.That(RacketTrailLook.SlowSpeed, Is.GreaterThanOrEqualTo(2f), "running with the racket does not draw it");
            Assert.That(RacketTrailLook.FastSpeed, Is.GreaterThan(RacketTrailLook.SlowSpeed));
            float previous = 0;
            for (float s = 0; s <= 12; s += .25f)
            {
                float a = RacketTrailLook.Alpha(s);
                Assert.That(a, Is.GreaterThanOrEqualTo(previous - 1e-6f), "never fades as the head speeds up (" + s + ")");
                previous = a;
            }
            Assert.That(RacketTrailLook.MaxWidth, Is.LessThanOrEqualTo(.12f), "narrower than the old .15-.21 m trail");
            Assert.That(RacketTrailLook.Width(0), Is.LessThan(RacketTrailLook.Width(1)));
        }

        [Test]
        public void RacketTrail_TintLeansToWhite_ButKeepsItsSide()
        {
            var human = RacketTrailLook.Tint(new Color(1f, .90f, .35f));
            var rival = RacketTrailLook.Tint(new Color(.45f, .98f, .90f));
            Assert.That(human.b, Is.GreaterThan(.6f), "warm, lifted toward white");
            Assert.That(human.r, Is.GreaterThan(human.b), "still warm");
            Assert.That(rival.r, Is.GreaterThan(.65f), "cool, lifted toward white");
            Assert.That(rival.g, Is.GreaterThan(rival.r), "still cool");
        }

        [Test]
        public void BlobShadow_HasASoftGaussianFalloff_AndAReadableCore()
        {
            Assert.That(BlobShadowLook.Alpha(0), Is.InRange(.55f, .7f), "a core that reads on a dark floor");
            Assert.That(BlobShadowLook.Alpha(1), Is.EqualTo(0f), "nothing at the rim: no hard edge");
            Assert.That(BlobShadowLook.Alpha(.5f), Is.InRange(.2f, .45f), "a soft shoulder, not a disc");
            float previous = 1;
            for (float r = 0; r <= 1.0001f; r += .05f)
            {
                float a = BlobShadowLook.Alpha(r);
                Assert.That(a, Is.LessThanOrEqualTo(previous + 1e-6f), "falls off from the centre (" + r + ")");
                previous = a;
            }
            Assert.That(BlobShadowLook.Footprint.x, Is.InRange(1.0f, 1.2f), "wider than the stance");
            Assert.That(BlobShadowLook.Footprint.y, Is.InRange(.7f, .9f));
        }

        [Test]
        public void BlobShadow_Texture_FollowsTheProfile()
        {
            var texture = BlobShadowLook.Texture;
            Assert.That(texture, Is.Not.Null);
            Assert.That(texture.name, Is.EqualTo("Blob shadow"));
            int size = texture.width;
            float centre = texture.GetPixel(size / 2, size / 2).a, rim = texture.GetPixel(0, size / 2).a;
            Assert.That(centre, Is.EqualTo(1f).Within(.02f), "the material colour carries the core alpha");
            Assert.That(rim, Is.EqualTo(0f).Within(.01f));
        }
    }
}
