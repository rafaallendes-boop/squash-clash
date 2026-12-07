namespace SquashClash.Core.Rally
{
    // Replay PR 6 (spec 2026-12-07-repeticion-pr6-camara-lenta-automatica, section 5 item 1). NEUTRAL BODY for the RED commit: it finds no window.
    public static class ReplaySlowWindow
    {
        public static bool Find(ReplayBuffer buffer,float before,float maxAfter,out float from,out float to)
        {
            from=float.NaN;to=float.NaN;
            return false;
        }
    }
}
