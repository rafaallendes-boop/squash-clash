namespace SquashClash.Core.Rally
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, sections 1 and 6.1): the clip's format, changed only here (the plugin receives it at Begin).
    public readonly struct ClipFormat
    {
        public const int Width = 1080, Height = 1920, Fps = 30, BitRate = 8000000, KeyframeSeconds = 1;

        public readonly int FrameWidth, FrameHeight, FramesPerSecond, BitsPerSecond;
        private ClipFormat(int width, int height, int fps, int bitRate)
        { FrameWidth = width; FrameHeight = height; FramesPerSecond = fps; BitsPerSecond = bitRate; }

        public static ClipFormat Standard => new ClipFormat(Width, Height, Fps, BitRate);
    }
}
