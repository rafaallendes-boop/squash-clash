namespace SquashClash.Core.Rally
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 6.1). Stub.
    public enum ClipState { Idle, Preparing, Rendering, Finishing, Ready, Sharing, Cancelled, Failed }
    public enum ClipError { None, DiskFull, Interrupted, Other }
    public sealed class ClipSession
    {
        public ClipState State => ClipState.Idle;
        public ClipError Error => ClipError.None;
        public float Progress => 0f;
        public bool Prepare() => false;
        public bool Render(int frames) => false;
        public bool Accepted(int frames) => false;
        public bool Finish() => false;
        public bool Complete() => false;
        public bool Share() => false;
        public bool ShareClosed() => false;
        public bool Cancel() => false;
        public bool Fail(ClipError error) => false;
        public bool Reset() => false;
    }
}
