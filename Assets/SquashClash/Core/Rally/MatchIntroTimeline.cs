using System;

namespace SquashClash.Core.Rally
{
    public enum MatchIntroState { Idle, Presenting, Opening }
    // Why the screen stopped presenting.
    public enum MatchIntroExit { None, Tapped, Timeout, Cancelled }

    // Match intro (spec 2026-12-21-match-intro-vs-psa): the state machine of §5 and the curves of §3.5. Presenting plays the screen
    // with the game on hold; the launch runs once, on the timeout or a tap; Opening parts the two halves over the match already
    // running. It owns no clock: the caller feeds it frames and says whether the app has the input focus.
    public sealed class MatchIntroTimeline
    {
        public const double LaunchSeconds = 2.00, OpeningSeconds = .24, TappedOpeningSeconds = .16, MaxStepSeconds = .05;
        private const float VsStartScale = 1.6f, CameraMetres = .06f;
        private const double Tolerance = 1e-6;

        public MatchIntroState State { get; private set; }
        public MatchIntroExit Exit { get; private set; }
        // Presentation time. It stops at the launch: the picture holds while the halves part.
        public double Elapsed { get; private set; }
        private Action pending;
        private double opened, opening;

        // Ignored while presenting: that screen's launch is still owed.
        public void Show(Action launch)
        {
            if (launch == null) throw new ArgumentNullException(nameof(launch));
            if (State == MatchIntroState.Presenting) return;
            pending = launch;
            Elapsed = 0; Exit = MatchIntroExit.None; State = MatchIntroState.Presenting;
        }

        public void Advance(float dt, bool focused)
        {
            if (State == MatchIntroState.Idle) return;
            // In the background a presentation waits; an opening is over, the match is already there.
            if (!focused) { if (State == MatchIntroState.Opening) State = MatchIntroState.Idle; return; }
            double step = dt > 0 ? Math.Min(dt, MaxStepSeconds) : 0;
            if (State == MatchIntroState.Presenting)
            {
                Elapsed = Math.Min(LaunchSeconds, Elapsed + step);
                if (Elapsed >= LaunchSeconds - Tolerance) Launch(MatchIntroExit.Timeout);
                return;
            }
            opened += step;
            if (opened >= opening - Tolerance) State = MatchIntroState.Idle;
        }

        // A tap anywhere skips. While the halves part it is not the intro's any more.
        public void Tap()
        {
            if (State == MatchIntroState.Presenting) Launch(MatchIntroExit.Tapped);
        }

        // Before the launch nothing is launched; after it the screen just goes.
        public void Cancel()
        {
            if (State == MatchIntroState.Idle) return;
            if (State == MatchIntroState.Presenting) { pending = null; Exit = MatchIntroExit.Cancelled; }
            State = MatchIntroState.Idle;
        }

        // The action is removed before it runs, and the state is set first: the launch may cancel the intro (back to the menu).
        private void Launch(MatchIntroExit exit)
        {
            var launch = pending; pending = null;
            Exit = exit; State = MatchIntroState.Opening;
            opened = 0; opening = exit == MatchIntroExit.Tapped ? TappedOpeningSeconds : OpeningSeconds;
            launch?.Invoke();
        }

        // §3.5, seconds from the moment the screen appears.
        public float ServiceLine => Ramp(Elapsed, 0, .14);
        public float PlayerEntry => Ramp(Elapsed, .06, .36);
        public float VsDrop => Ramp(Elapsed, .30, .46);
        public float VsScale => VsStartScale + (1 - VsStartScale) * VsDrop;
        public float HalfCourtLine => VsDrop;
        public float Names => Ramp(Elapsed, .36, .56);
        // Bars 0, 1 and 2 start 0.06 s apart and the last one is full at 0.78 s.
        public float Bar(int index) => Ramp(Elapsed, .42 + .06 * index, .66 + .06 * index);
        // Metres the studio camera has come closer.
        public float CameraPush => CameraMetres * (float)Math.Max(0, Math.Min(1, (Elapsed - .78) / (LaunchSeconds - .78)));
        // 0 closed, 1 fully open.
        public float Doors => State == MatchIntroState.Opening ? Ramp(opened, 0, opening) : 0;

        // Smooth 0 to 1 between two moments, with exact ends.
        internal static float Ramp(double t, double from, double to)
        {
            if (t <= from + Tolerance) return 0;
            if (t >= to - Tolerance) return 1;
            double u = (t - from) / (to - from);
            return (float)(u * u * (3 - 2 * u));
        }
    }
}
