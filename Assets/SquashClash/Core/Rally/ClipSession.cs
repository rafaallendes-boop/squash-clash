using System;

namespace SquashClash.Core.Rally
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 6.1): the export's state machine.
    //   Idle -> Preparing -> Rendering -> Finishing -> Ready <-> Sharing
    //   Preparing, Rendering, Finishing -> Cancelled or Failed -> Idle
    // A move that is not listed changes nothing and returns false. A new export after Ready is a new session.
    public enum ClipState { Idle, Preparing, Rendering, Finishing, Ready, Sharing, Cancelled, Failed }
    public enum ClipError { None, DiskFull, Interrupted, Other }

    public sealed class ClipSession
    {
        // The percentage counts the frames the encoder accepted; it stays at 99 % until the file is closed.
        private const float Ceiling = .99f;
        private int total, accepted;

        public ClipState State { get; private set; } = ClipState.Idle;
        public ClipError Error { get; private set; }
        public float Progress { get; private set; }

        public bool Prepare() => Move(ClipState.Idle, ClipState.Preparing);

        public bool Render(int frames)
        {
            if (!Move(ClipState.Preparing, ClipState.Rendering)) return false;
            total = Math.Max(1, frames); accepted = 0;
            return true;
        }

        public bool Accepted(int frames)
        {
            if (State != ClipState.Rendering) return false;
            accepted = Math.Max(accepted, Math.Min(frames, total));
            Progress = Math.Min(Ceiling, accepted / (float)total);
            return true;
        }

        public bool Finish() => Move(ClipState.Rendering, ClipState.Finishing);

        public bool Complete()
        {
            if (!Move(ClipState.Finishing, ClipState.Ready)) return false;
            Progress = 1f;
            return true;
        }

        public bool Share() => Move(ClipState.Ready, ClipState.Sharing);
        public bool ShareClosed() => Move(ClipState.Sharing, ClipState.Ready);

        public bool Cancel()
        {
            if (!Busy) return false;
            State = ClipState.Cancelled;
            return true;
        }

        public bool Fail(ClipError error)
        {
            if (!Busy) return false;
            State = ClipState.Failed; Error = error;
            return true;
        }

        public bool Reset()
        {
            if (State != ClipState.Cancelled && State != ClipState.Failed) return false;
            State = ClipState.Idle; Error = ClipError.None; Progress = 0f; total = accepted = 0;
            return true;
        }

        // Exporting: the states a cancel, a failure or the app leaving the screen can cut.
        public bool Busy => State == ClipState.Preparing || State == ClipState.Rendering || State == ClipState.Finishing;

        private bool Move(ClipState from, ClipState to)
        {
            if (State != from) return false;
            State = to;
            return true;
        }
    }
}
