namespace SquashClash.Core.Rally
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 6.1). Stub.
    public sealed class ClipTimeline
    {
        public const float MaxSourceSeconds = 0f, CutWindowSeconds = 0f, ClosingSeconds = 0f, ClosingFadeSeconds = 0f;
        public static ClipTimeline For(ReplayBuffer clip, bool slow) => new ClipTimeline();
        public float From => 0f;
        public float To => 0f;
        public float SlowFrom => float.NaN;
        public float SlowTo => float.NaN;
        public float PlaySeconds => 0f;
        public int FrameCount => 0;
        public float SourceAt(int frame) => 0f;
        public float ClosingAt(int frame) => 0f;
    }
}
