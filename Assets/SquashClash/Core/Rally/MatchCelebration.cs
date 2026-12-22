using System;

namespace SquashClash.Core.Rally
{
    public enum MatchCelebrationRole { None, Winner, Loser }
    // Who gets the celebration: whoever wins, or only the human.
    public enum MatchCelebrationAudience { AnyWinner, HumanWinnerOnly }

    // What the celebration needs to know about one frame.
    public struct MatchCelebrationFrame
    {
        public MatchScore Match;
        public bool MatchOver, GreetingsFinished, ScreenClear, ClockRunning, Focused, ReplayActive;
    }

    // Match celebration (spec 2026-12-21-match-intro-vs-psa, §9): when it starts, holds and cuts, and the curves of its two roles.
    // View data only. It starts once per finished match, after the racket greeting, and ends when that match is left.
    public sealed class MatchCelebration
    {
        public const double Seconds = 2.0;
        private const double TurnUntil = .35, RaiseUntil = .60, HoldUntil = 1.60, PatSeconds = (RaiseUntil - TurnUntil) / 3;

        public bool Active { get; private set; }
        public double Elapsed { get; private set; }
        public bool Finished => Active && Elapsed >= Seconds;
        public PlayerId? Winner => Active ? celebrated.Winner : null;
        private MatchScore celebrated;
        private bool held;

        public void Update(in MatchCelebrationFrame frame, float dt)
        {
            bool over = frame.MatchOver && frame.Match != null && frame.Match.Finished;
            if (Active && (!over || !ReferenceEquals(frame.Match, celebrated))) { Active = false; Elapsed = 0; }
            if (!over) return;
            bool running = frame.ScreenClear && frame.ClockRunning && frame.Focused && !frame.ReplayActive;
            if (!Active)
            {
                if (ReferenceEquals(frame.Match, celebrated) || !frame.GreetingsFinished || !running) return;
                celebrated = frame.Match; Active = true; Elapsed = 0; held = false;
                return;
            }
            if (!running) { held = true; return; }
            // The first frame back adds nothing: it may carry all the time away.
            if (held) { held = false; return; }
            Elapsed = Math.Min(Seconds, Elapsed + Math.Max(0, dt));
        }

        public static MatchCelebrationRole RoleFor(PlayerId? winner, bool isHuman, MatchCelebrationAudience audience)
        {
            if (!winner.HasValue || (audience == MatchCelebrationAudience.HumanWinnerOnly && winner.Value != PlayerId.Human))
                return MatchCelebrationRole.None;
            return (winner.Value == PlayerId.Human) == isHuman ? MatchCelebrationRole.Winner : MatchCelebrationRole.Loser;
        }

        // Winner: turns from the rival to the gallery.
        public static float GalleryTurn(double t) => MatchIntroTimeline.Ramp(t, 0, TurnUntil);
        // Winner: racket and free fist up, held, and down.
        public static float Raise(double t) => t <= HoldUntil ?
            MatchIntroTimeline.Ramp(t, TurnUntil, RaiseUntil) : 1 - MatchIntroTimeline.Ramp(t, HoldUntil, Seconds);
        // Loser: the racket held out to be patted, then lowered.
        public static float RacketPresent(double t) => t <= RaiseUntil ?
            MatchIntroTimeline.Ramp(t, TurnUntil, TurnUntil + PatSeconds / 2) : 1 - MatchIntroTimeline.Ramp(t, RaiseUntil, HoldUntil);
        // Loser: the free hand pats the strings three times.
        public static float Clap(double t) => t <= TurnUntil || t >= RaiseUntil ?
            0 : (float)(.5 - .5 * Math.Cos(2 * Math.PI * (t - TurnUntil) / PatSeconds));
    }
}
