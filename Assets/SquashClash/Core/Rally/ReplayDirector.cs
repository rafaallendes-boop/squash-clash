using SquashClash.Core.Court;
using UnityEngine;

namespace SquashClash.Core.Rally
{
    public struct ReplayCameraPose
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public float FieldOfView;
    }

    // RAL-210 (spec 2026-12-21-psa-replay-angles, section 5): where the camera of the replay is at each recorded second. Pure (no Camera, no MonoBehaviour), so the
    // 9:16 export can build its own with another aspect. The plan and each shot's field of view are worked out once, here; Pose and AngleAt allocate nothing.
    // Every shot has one constant field of view: the narrowest that keeps the ball and both players inside x .01-.99 and y .15-.85 of the viewport in all
    // of the shot's recorded frames (the margins and the .52 floor of today's ReplayLens). BackGlass and GlassCorner are fixed seats; CourtLevel turns to follow.
    public sealed class ReplayDirector
    {
        // CourtLevel looks at the average centre of play over this many seconds either side (the window is clipped, not moved, at the ends of the clip).
        public const float FollowSeconds = .4f;
        private const float Tangent = .52f, BallMargin = .24f, PlayerMargin = .69f, FrontMargin = .12f, FrontTop = 4.57f;
        private readonly ReplayBuffer clip;
        private readonly CourtDimensions court;
        private readonly float aspect;
        private readonly Vector3[] position;
        private readonly Quaternion[] rotation;
        private readonly float[] fov;

        public ReplayDirector(ReplayBuffer clip, CourtDimensions court, float aspect)
        {
            this.clip = clip; this.court = court; this.aspect = aspect;
            Plan = ReplayPlan.For(clip);
            int n = Plan.Count;
            position = new Vector3[n]; rotation = new Quaternion[n]; fov = new float[n];
            for (int i = 0; i < n; i++)
            {
                var shot = Plan.Shot(i);
                switch (shot.Angle)
                {
                    case ReplayAngle.BackGlass:
                        var general = BackGlass(clip, court, aspect, shot.From, shot.To);
                        position[i] = general.Position; rotation[i] = general.Rotation; fov[i] = general.FieldOfView; break;
                    case ReplayAngle.GlassCorner:
                        CornerSeat(shot.From, shot.To, out position[i], out rotation[i]);
                        fov[i] = FitFixed(clip, aspect, position[i], rotation[i], shot.From, shot.To, null); break;
                    default: fov[i] = FitFollowing(shot.From, shot.To); break;
                }
            }
        }

        public ReplayPlan Plan { get; }

        public ReplayAngle AngleAt(float t) => Plan.Shot(Plan.IndexAt(t)).Angle;

        public ReplayCameraPose Pose(float t)
        {
            int i = Plan.IndexAt(t);
            var pose = new ReplayCameraPose { FieldOfView = fov[i] };
            if (Plan.Shot(i).Angle == ReplayAngle.CourtLevel) CourtSeat(t, out pose.Position, out pose.Rotation);
            else { pose.Position = position[i]; pose.Rotation = rotation[i]; }
            return pose;
        }

        // Today's ReplayLens shot over the frames from..to: a seat on the flank of the last visible ball, tilted to the middle of the court, with the front
        // wall's top corners in view. Over the whole buffer this is exactly ReplayLens.Compose, which asks for it here.
        public static ReplayCameraPose BackGlass(ReplayBuffer clip, CourtDimensions court, float aspect, float from, float to)
        {
            float middle = court.Width * .5f, offset = 0f;
            for (int i = FirstFrame(clip, from); i < clip.Count && clip.FrameTime(i) <= to; i++)
            {
                clip.ReadPositions(i, out var ball, out _, out _);
                if (ball.HasValue) offset = (ball.Value.x - middle) * .45f;
            }
            offset = Mathf.Clamp(offset, -middle * .45f, middle * .45f);
            var seat = new Vector3(middle + offset, 3.8f, court.Length + 6.4f);
            var turn = Quaternion.LookRotation(new Vector3(middle, 1.32f, court.Length * .52f) - seat, Vector3.up);
            var corners = new[] { new Vector3(0, FrontTop, 0), new Vector3(court.Width, FrontTop, 0) };
            return new ReplayCameraPose { Position = seat, Rotation = turn, FieldOfView = FitFixed(clip, aspect, seat, turn, from, to, corners) };
        }

        // The rear corner opposite to where the play is (the mean ball x, else the mean human x), looking across the court to the front wall.
        private void CornerSeat(float from, float to, out Vector3 seat, out Quaternion turn)
        {
            float middle = court.Width * .5f, ballSum = 0f, humanSum = 0f;
            int balls = 0, frames = 0;
            for (int i = FirstFrame(clip, from); i < clip.Count && clip.FrameTime(i) <= to; i++)
            {
                clip.ReadPositions(i, out var ball, out var human, out _);
                if (ball.HasValue) { ballSum += ball.Value.x; balls++; }
                humanSum += human.x; frames++;
            }
            float mean = balls > 0 ? ballSum / balls : frames > 0 ? humanSum / frames : middle;
            float side = middle - mean >= 0f ? 1f : -1f;
            seat = new Vector3(middle + .8f * side * middle, 2.9f, court.Length + 5.6f);
            turn = Quaternion.LookRotation(new Vector3(middle - .18f * side * middle, 1.15f, court.Length * .5f) - seat, Vector3.up);
        }

        // Low, behind the glass at the height of a spectator's eyes, turning with the centre of play (half the ball, a quarter of each player).
        private void CourtSeat(float t, out Vector3 seat, out Quaternion turn)
        {
            var c = Centre(t);
            seat = new Vector3(Mathf.Clamp(c.x, court.Width * .25f, court.Width * .75f), 1.45f, court.Length + 5.2f);
            turn = Quaternion.LookRotation(new Vector3(c.x, 1.05f, c.z) - seat, Vector3.up);
        }

        // The mean over time of the centre of play on [t - FollowSeconds, t + FollowSeconds] clipped to [0, Duration], the centre interpolated linearly
        // between recorded frames (as Sample does): continuous even when the recorder leaves gaps. Exact trapezoids over the clipped segments.
        private Vector3 Centre(float t)
        {
            float from = Mathf.Max(0f, t - FollowSeconds), to = Mathf.Min(clip.Duration, t + FollowSeconds);
            if (clip.Count < 2 || !(to > from)) return FrameCentre(Mathf.Clamp(FirstFrame(clip, t), 0, clip.Count - 1));
            var sum = Vector3.zero;
            for (int i = Mathf.Max(0, FirstFrame(clip, from) - 1); i < clip.Count - 1; i++)
            {
                float t0 = clip.FrameTime(i), t1 = clip.FrameTime(i + 1);
                if (t0 >= to) break;
                if (t1 <= from || t1 <= t0) continue;
                float s = Mathf.Max(t0, from), e = Mathf.Min(t1, to);
                var c0 = FrameCentre(i); var c1 = FrameCentre(i + 1);
                sum += (Vector3.Lerp(c0, c1, (s - t0) / (t1 - t0)) + Vector3.Lerp(c0, c1, (e - t0) / (t1 - t0))) * (.5f * (e - s));
            }
            return sum / (to - from);
        }

        private Vector3 FrameCentre(int frame)
        {
            clip.ReadPositions(frame, out var ball, out var human, out var rival);
            return ball.HasValue ? .5f * ball.Value + .25f * human + .25f * rival : .5f * (human + rival);
        }

        // First recorded frame at or after t seconds (binary search on the frame times).
        private static int FirstFrame(ReplayBuffer clip, float t)
        {
            int lo = 0, hi = clip.Count;
            while (lo < hi) { int mid = (lo + hi) >> 1; if (clip.FrameTime(mid) < t) lo = mid + 1; else hi = mid; }
            return lo;
        }

        private static float FitFixed(ReplayBuffer clip, float aspect, Vector3 seat, Quaternion turn, float from, float to, Vector3[] frontCorners)
        {
            var inverse = Quaternion.Inverse(turn);
            float tangent = Tangent;
            if (frontCorners != null) foreach (var corner in frontCorners) tangent = Grow(tangent, aspect, seat, inverse, corner, FrontMargin);
            for (int i = FirstFrame(clip, from); i < clip.Count && clip.FrameTime(i) <= to; i++)
                tangent = GrowFrame(clip, aspect, tangent, seat, inverse, i);
            return 2 * Mathf.Rad2Deg * Mathf.Atan(tangent);
        }

        private float FitFollowing(float from, float to)
        {
            float tangent = Tangent;
            for (int i = FirstFrame(clip, from); i < clip.Count && clip.FrameTime(i) <= to; i++)
            {
                CourtSeat(clip.FrameTime(i), out var seat, out var turn);
                tangent = GrowFrame(clip, aspect, tangent, seat, Quaternion.Inverse(turn), i);
            }
            return 2 * Mathf.Rad2Deg * Mathf.Atan(tangent);
        }

        private static float GrowFrame(ReplayBuffer clip, float aspect, float tangent, Vector3 seat, Quaternion inverse, int frame)
        {
            clip.ReadPositions(frame, out var ball, out var human, out var rival);
            if (ball.HasValue) tangent = Grow(tangent, aspect, seat, inverse, ball.Value, BallMargin);
            tangent = Grow(tangent, aspect, seat, inverse, human + Vector3.up, PlayerMargin);
            return Grow(tangent, aspect, seat, inverse, rival + Vector3.up, PlayerMargin);
        }

        // The tangent of the half vertical field that still holds the point with its margin: x against depth x aspect, y against depth x .68 (the band left
        // free at the top and the bottom for the tag and for the buttons).
        private static float Grow(float tangent, float aspect, Vector3 seat, Quaternion inverse, Vector3 point, float margin)
        {
            var v = inverse * (point - seat);
            float depth = Mathf.Max(1f, v.z);
            tangent = Mathf.Max(tangent, (Mathf.Abs(v.x) + margin) / (depth * aspect));
            return Mathf.Max(tangent, (Mathf.Abs(v.y) + margin) / (depth * .68f));
        }
    }
}
