namespace SquashClash.Core.Rally
{
    public enum MatchIntroSource { Classic, Career, Challenge, Daily }
    public enum MatchIntroKind { None, Classic, MiniBoss, Boss }

    public static class MatchIntroPlan
    {
        public static MatchIntroKind For(MatchIntroSource source, CareerStage stage = null) => MatchIntroKind.None;
    }
}
