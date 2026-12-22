using UnityEngine;

namespace SquashClash.Core.Rally
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 6.1): which stretch of the best point goes into the clip and which recorded second each
    // video frame shows. Pure: it reads the buffer once. The play runs at 1x except the automatic slow window of the replay (the same one), and ends in a
    // closing that holds the last frame.
    public sealed class ClipTimeline
    {
        // At most this many recorded seconds; a longer point opens at the first cut of the plan inside the first CutWindowSeconds of its last stretch.
        public const float MaxSourceSeconds = 20f, CutWindowSeconds = 5f;
        public const float ClosingSeconds = 1.6f, ClosingFadeSeconds = .25f;

        public float From { get; }
        public float To { get; }
        // The recorded seconds played at half speed (NaN without a window).
        public float SlowFrom { get; }
        public float SlowTo { get; }
        public float PlaySeconds { get; }
        public int FrameCount { get; }

        private ClipTimeline(float from, float to, float slowFrom, float slowTo)
        {
            From = from; To = to; SlowFrom = slowFrom; SlowTo = slowTo;
            float extra = float.IsNaN(slowFrom) ? 0f : (slowTo - slowFrom) * (1f / ReplaySlowWindow.Speed - 1f);
            PlaySeconds = to - from + extra;
            FrameCount = Mathf.RoundToInt((PlaySeconds + ClosingSeconds) * ClipFormat.Fps);
        }

        public static ClipTimeline For(ReplayBuffer clip, bool slow)
        {
            float duration = clip == null ? 0f : clip.Duration;
            float from = 0f;
            if (duration > MaxSourceSeconds)
            {
                float earliest = duration - MaxSourceSeconds;
                from = earliest;
                var plan = ReplayPlan.For(clip);
                for (int i = 1; i < plan.Count; i++)
                {
                    float cut = plan.Shot(i).From;
                    if (cut < earliest || cut > earliest + CutWindowSeconds) continue;
                    from = cut;
                    break;
                }
            }
            float slowFrom = float.NaN, slowTo = float.NaN;
            if (slow && ReplaySlowWindow.Find(clip, ReplaySlowWindow.Before, ReplaySlowWindow.MaxAfter, out float start, out float end))
            {
                start = Mathf.Max(start, from);
                if (end > start) { slowFrom = start; slowTo = end; }
            }
            return new ClipTimeline(from, duration, slowFrom, slowTo);
        }

        // Recorded seconds shown by video frame k (at k / 30 s of the video). The closing holds the last frame.
        public float SourceAt(int frame)
        {
            float t = frame / (float)ClipFormat.Fps;
            if (t >= PlaySeconds) return To;
            if (float.IsNaN(SlowFrom)) return Mathf.Min(From + t, To);
            float lead = SlowFrom - From;
            if (t < lead) return From + t;
            float slowVideo = (SlowTo - SlowFrom) / ReplaySlowWindow.Speed;
            float source = t < lead + slowVideo ? SlowFrom + (t - lead) * ReplaySlowWindow.Speed : SlowTo + (t - lead - slowVideo);
            return Mathf.Min(source, To);
        }

        // How far the closing has faded in at video frame k: 0 while the play runs, 1 after ClosingFadeSeconds of closing.
        public float ClosingAt(int frame) => Mathf.Clamp01((frame / (float)ClipFormat.Fps - PlaySeconds) / ClosingFadeSeconds);
    }
}
