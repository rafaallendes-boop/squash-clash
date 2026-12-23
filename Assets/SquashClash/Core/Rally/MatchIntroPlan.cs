namespace SquashClash.Core.Rally
{
    // Match intro (spec docs/superpowers/specs/2026-12-21-match-intro-vs-psa.md, §6): which starts show the «VS» screen.
    public enum MatchIntroSource { Classic, Career, Challenge, Daily, Circuit }
    public enum MatchIntroKind { None, Classic, MiniBoss, Boss }

    // Only the starts that go through the menu's match presentation ask: a rematch, «Continuar», the tutorial, the drills and the
    // DEV starts never do. It says whether there is an intro, not how it shares the time with the career poster.
    public static class MatchIntroPlan
    {
        // stage: the career stage about to be played, required for Career.
        public static MatchIntroKind For(MatchIntroSource source, CareerStage stage = null)
        {
            if (source == MatchIntroSource.Classic) return MatchIntroKind.Classic;
            if (source != MatchIntroSource.Career) return MatchIntroKind.None;
            return stage.IsBoss ? MatchIntroKind.Boss : stage.IsMiniBoss ? MatchIntroKind.MiniBoss : MatchIntroKind.None;
        }
    }
}
