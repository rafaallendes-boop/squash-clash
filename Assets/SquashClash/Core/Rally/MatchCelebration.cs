namespace SquashClash.Core.Rally
{
    public enum MatchCelebrationRole { None, Winner, Loser }
    public enum MatchCelebrationAudience { AnyWinner, HumanWinnerOnly }

    public struct MatchCelebrationFrame
    {
        public MatchScore Match;
        public bool MatchOver, GreetingsFinished, ScreenClear, ClockRunning, Focused, ReplayActive;
    }

    public sealed class MatchCelebration
    {
        public bool Active => false;
        public double Elapsed => 0;
        public bool Finished => false;
        public PlayerId? Winner => null;
        public void Update(in MatchCelebrationFrame frame, float dt) { }
        public static MatchCelebrationRole RoleFor(PlayerId? winner, bool isHuman, MatchCelebrationAudience audience) => MatchCelebrationRole.None;
        public static float GalleryTurn(double t) => 0;
        public static float Raise(double t) => 0;
        public static float RacketPresent(double t) => 0;
        public static float Clap(double t) => 0;
    }
}
