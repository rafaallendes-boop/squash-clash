using System;

namespace SquashClash.Core.Rally
{
    public enum MatchIntroState { Idle, Presenting, Opening }
    public enum MatchIntroExit { None, Tapped, Timeout, Cancelled }

    public sealed class MatchIntroTimeline
    {
        public MatchIntroState State => MatchIntroState.Idle;
        public MatchIntroExit Exit => MatchIntroExit.None;
        public double Elapsed => 0;
        public void Show(Action launch) { }
        public void Advance(float dt, bool focused) { }
        public void Tap() { }
        public void Cancel() { }
        public float ServiceLine => 0;
        public float PlayerEntry => 0;
        public float VsDrop => 0;
        public float VsScale => 0;
        public float HalfCourtLine => 0;
        public float Names => 0;
        public float Bar(int index) => 0;
        public float CameraPush => 0;
        public float Doors => 0;
    }
}
