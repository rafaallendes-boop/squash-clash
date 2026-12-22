using System;
using NUnit.Framework;
using SquashClash.Core.Rally;
using Unity.Profiling;
using UnityEngine;

namespace SquashClash.Core.Tests.Rally
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 4.2, A6): the ball's trail of the clip, from the recorded frames. Points come oldest
    // first and end with the ball at t. One frame every 1/60 s; the ball moves 0.1 m in x per frame (6 m/s).
    public sealed class ClipTrailTests
    {
        private const float Dt = 1f / 60f;
        private static Vector3 At(int k) => new Vector3(k * .1f, 1f, 3f);

        private static ReplayBuffer Make(int frames, Func<int, Vector3> ball = null, Func<int, bool> hidden = null)
        {
            var b = new ReplayBuffer(frames + 4, 60f, 8);
            for (int k = 0; k < frames; k++)
                b.Append(k == 0 ? 0f : Dt, ball == null ? At(k) : ball(k), hidden != null && hidden(k));
            return b;
        }
        private static int Points(ReplayBuffer b, float t, Vector3[] into) => ClipTrail.Points(b, t, ClipTrail.Seconds, into);

        [Test]
        public void TheConstants_AreThoseOfTheLiveTrail()
        {
            Assert.That(ClipTrail.Seconds, Is.EqualTo(.15f));
            Assert.That(ClipTrail.MaxSpeed, Is.EqualTo(80f));
        }

        [Test]
        public void Points_AreInOrder_WithinTheLast150Milliseconds_AndEndAtTheBall()
        {
            var b = Make(60);
            var into = new Vector3[32];
            float t = b.FrameTime(40);
            int n = Points(b, t, into);
            Assert.That(n, Is.InRange(9, 10), "0.15 s at 60 fps");
            Assert.That(Vector3.Distance(into[n - 1], At(40)), Is.LessThan(1e-3f), "the head is the ball at t");
            for (int i = 1; i < n; i++) Assert.That(into[i].x, Is.GreaterThan(into[i - 1].x), "oldest first");
            Assert.That(At(40).x - into[0].x, Is.LessThanOrEqualTo(6f * ClipTrail.Seconds + .101f), "no older than 0.15 s");
            Assert.That(At(40).x - into[0].x, Is.GreaterThanOrEqualTo(6f * ClipTrail.Seconds - .101f), "and reaching back that far");
        }

        [Test]
        public void BetweenTwoFrames_TheHeadIsInterpolated()
        {
            var b = Make(60);
            var into = new Vector3[32];
            float t = (b.FrameTime(40) + b.FrameTime(41)) * .5f;
            int n = Points(b, t, into);
            Assert.That(n, Is.GreaterThan(2));
            Assert.That(into[n - 1].x, Is.EqualTo((At(40).x + At(41).x) * .5f).Within(1e-3f));
        }

        [Test]
        public void TheTrailIsCut_WhereTheBallWasHidden()
        {
            var b = Make(60, hidden: k => k == 36);
            var into = new Vector3[32];
            int n = Points(b, b.FrameTime(40), into);
            Assert.That(n, Is.EqualTo(4), "frames 37 to 40");
            Assert.That(into[0].x, Is.EqualTo(At(37).x).Within(1e-3f));
            Assert.That(Points(b, b.FrameTime(36), into), Is.EqualTo(0), "a hidden ball has no trail");
        }

        [Test]
        public void TheTrailIsCut_WhereTheBallJumpsFasterThan80MetresASecond()
        {
            // Frame 36 is 2 m away from frame 35 (the placement of a serve): 120 m/s.
            var b = Make(60, k => k < 36 ? At(k) : At(k) + new Vector3(2f, 0f, 0f));
            var into = new Vector3[32];
            int n = Points(b, b.FrameTime(40), into);
            Assert.That(n, Is.EqualTo(5), "frames 36 to 40");
            Assert.That(into[0].x, Is.EqualTo(At(36).x + 2f).Within(1e-3f));
            // 70 m/s is a hard stroke, not a jump.
            var fast = Make(60, k => new Vector3(k * 70f * Dt, 1f, 3f));
            Assert.That(Points(fast, fast.FrameTime(40), into), Is.GreaterThanOrEqualTo(9));
        }

        [Test]
        public void ASmallArray_KeepsTheNewestPoints()
        {
            var b = Make(60);
            var into = new Vector3[4];
            int n = Points(b, b.FrameTime(40), into);
            Assert.That(n, Is.EqualTo(4));
            Assert.That(into[3].x, Is.EqualTo(At(40).x).Within(1e-3f));
            Assert.That(into[0].x, Is.EqualTo(At(37).x).Within(1e-3f));
        }

        private static int Allocations(bool allocate, out long points)
        {
            var b = Make(1200, hidden: k => k % 97 == 0);
            var into = new Vector3[32];
            for (int i = 0; i < 10; i++) Points(b, 5f, into);
            points = 0;
            using var recorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "GC.Alloc", 64, ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            for (int i = 0; i < 20000; i++)
            {
                points += Points(b, 1f + i * .0009f, into);
                if (allocate && i == 10000) GC.KeepAlive(new byte[4 * 1024 * 1024]);
            }
            recorder.Stop();
            Assert.That(recorder.Valid, Is.True, "GC.Alloc recorder must be available");
            return recorder.Count;
        }

        [Test]
        public void Points_AllocatesNothing()
        {
            int allocations = Allocations(false, out long points);
            Assert.That(points, Is.GreaterThan(100000), "not vacuous: the measured calls return trails");
            Assert.That(allocations, Is.Zero);
        }

        [Test]
        public void AllocationCounter_SeesADeliberateAllocation_PositiveControl()
            => Assert.That(Allocations(true, out _), Is.GreaterThan(0));
    }
}
