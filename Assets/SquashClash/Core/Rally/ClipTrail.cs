using UnityEngine;

namespace SquashClash.Core.Rally
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 4.2): the ball's trail of the clip, from the recorded frames (the replay has none and the
    // buffer is not changed). Drawing only; allocates nothing.
    public static class ClipTrail
    {
        // The live trail's length (aids.trailSeconds default) and the speed over which two frames are a placement (a serve), not a stroke.
        public const float Seconds = .15f, MaxSpeed = 80f;
        private const float TimeSlack = 1e-4f;

        // Fills `into` with the trail that ends at t seconds: oldest first, the ball at t last. Stops at a frame where the ball was hidden or jumped, and
        // keeps the newest points when the array is small. Returns the number of points; 0 with no ball to show.
        public static int Points(ReplayBuffer clip, float t, float seconds, Vector3[] into)
        {
            if (clip == null || clip.Count == 0 || into == null || into.Length == 0) return 0;
            t = Mathf.Clamp(t, 0f, clip.Duration);
            int lo = 0, hi = clip.Count - 1;
            while (lo < hi) { int mid = (lo + hi + 1) >> 1; if (clip.FrameTime(mid) <= t + 1e-6f) lo = mid; else hi = mid - 1; }
            int a = lo, b = Mathf.Min(a + 1, clip.Count - 1);
            float ta = clip.FrameTime(a), tb = clip.FrameTime(b);
            float f = tb > ta ? Mathf.Clamp01((t - ta) / (tb - ta)) : 0f;
            clip.ReadPositions(a, out var ballA, out _, out _);
            int n = 0, next = a;
            if (b == a || f <= 1e-4f)
            {
                if (!ballA.HasValue) return 0;
                into[n++] = ballA.Value; next = a - 1;
            }
            else
            {
                clip.ReadPositions(b, out var ballB, out _, out _);
                var near = f < .5f ? ballA : ballB;
                if (!near.HasValue) return 0;
                bool broken = !ballA.HasValue || !ballB.HasValue || Jump(ballA.Value, ballB.Value, tb - ta);
                if (broken)
                {
                    into[n++] = near.Value;
                    if (f >= .5f) return n;
                    next = a - 1;
                }
                else into[n++] = Vector3.Lerp(ballA.Value, ballB.Value, f);
            }
            for (int i = next; i >= 0 && n < into.Length; i--)
            {
                float ti = clip.FrameTime(i);
                if (t - ti > seconds + TimeSlack) break;
                clip.ReadPositions(i, out var ball, out _, out _);
                if (!ball.HasValue) break;
                if (i + 1 <= a)
                {
                    clip.ReadPositions(i + 1, out var newer, out _, out _);
                    if (newer.HasValue && Jump(ball.Value, newer.Value, clip.FrameTime(i + 1) - ti)) break;
                }
                into[n++] = ball.Value;
            }
            for (int i = 0, j = n - 1; i < j; i++, j--) { var swap = into[i]; into[i] = into[j]; into[j] = swap; }
            return n;
        }

        private static bool Jump(Vector3 from, Vector3 to, float dt) => dt > 0f && (to - from).sqrMagnitude > MaxSpeed * MaxSpeed * dt * dt;
    }
}
