using System.Collections.Generic;

namespace SquashClash.Core.Rally
{
    // RAL-210 (spec 2026-12-21-psa-replay-angles, section 4): the three broadcast angles of the best-point replay and the plan that cuts between them.
    // Pure and deterministic: the plan reads only the events of the buffer, so it does not depend on the aspect, the speed or the device's frame rate.
    public enum ReplayAngle { BackGlass, GlassCorner, CourtLevel }

    public readonly struct ReplayShot
    {
        public readonly float From, To;
        public readonly ReplayAngle Angle;
        public ReplayShot(float from, float to, ReplayAngle angle) { From = from; To = to; Angle = angle; }
    }

    // Shots tile [0, Duration] (seconds from the oldest frame, the axis of ReplayBuffer.Sample):
    //   first shot BackGlass; cuts only on front-wall contacts before the first PointEnd, at least MinDwell from the last cut and from the limit;
    //   the peloteo alternates GlassCorner, BackGlass, GlassCorner...; the finale is CourtLevel from F = anchor - FinaleLead to the end, where the anchor is the
    //   last HumanStroke before the first PointEnd (else the last RivalSwing), when F >= MinDwell and Duration - F >= FinaleMin. A clip shorter than
    //   2 x MinDwell is one BackGlass shot.
    public sealed class ReplayPlan
    {
        public const float MinDwell = 1.6f, FinaleLead = .5f, FinaleMin = 1f;
        private readonly float[] from, to;
        private readonly ReplayAngle[] angle;

        private ReplayPlan(List<float> starts, List<ReplayAngle> angles, float duration)
        {
            int n = starts.Count;
            from = new float[n]; to = new float[n]; angle = new ReplayAngle[n];
            for (int i = 0; i < n; i++) { from[i] = starts[i]; to[i] = i + 1 < n ? starts[i + 1] : duration; angle[i] = angles[i]; }
        }

        public static ReplayPlan For(ReplayBuffer clip)
        {
            var starts = new List<float> { 0f };
            var angles = new List<ReplayAngle> { ReplayAngle.BackGlass };
            float duration = clip == null ? 0f : clip.Duration;
            if (clip != null && duration >= 2 * MinDwell)
            {
                int end = -1, human = -1, rival = -1;
                for (int i = 0; i < clip.EventCount && end < 0; i++)
                {
                    var kind = clip.EventKind(i);
                    if (kind == ReplayEventKind.PointEnd) end = i;
                    else if (kind == ReplayEventKind.HumanStroke) human = i;
                    else if (kind == ReplayEventKind.RivalSwing) rival = i;
                }
                int anchor = human >= 0 ? human : rival;
                float finale = float.NaN;
                if (end >= 0 && anchor >= 0)
                {
                    float f = clip.EventTime(anchor) - FinaleLead;
                    if (f < 0f) f = 0f;
                    if (f >= MinDwell && duration - f >= FinaleMin) finale = f;
                }
                float limit = float.IsNaN(finale) ? duration : finale, lastCut = 0f;
                int stop = end < 0 ? clip.EventCount : end;
                for (int i = 0; i < stop; i++)
                {
                    if (clip.EventKind(i) != ReplayEventKind.Contact || clip.EventSurface(i) != (int)SquashClash.Core.Court.SurfaceId.FrontWall) continue;
                    float t = clip.EventTime(i);
                    if (t - lastCut < MinDwell || limit - t < MinDwell) continue;
                    starts.Add(t); lastCut = t;
                    angles.Add(angles[angles.Count - 1] == ReplayAngle.GlassCorner ? ReplayAngle.BackGlass : ReplayAngle.GlassCorner);
                }
                if (!float.IsNaN(finale)) { starts.Add(finale); angles.Add(ReplayAngle.CourtLevel); }
            }
            return new ReplayPlan(starts, angles, duration);
        }

        public int Count => from.Length;
        public ReplayShot Shot(int i) => new ReplayShot(from[i], to[i], angle[i]);
        // The shot on the air at t: a cut belongs to the shot it starts; before zero is the first and after the end the last.
        public int IndexAt(float t)
        {
            for (int i = from.Length - 1; i > 0; i--) if (t >= from[i]) return i;
            return 0;
        }
    }
}
