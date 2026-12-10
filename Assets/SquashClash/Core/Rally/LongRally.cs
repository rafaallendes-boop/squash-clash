namespace SquashClash.Core.Rally
{
    // Spec 2026-12-10-aplauso-rally-largo: a rally is long at 12 strokes (PO, literal). Strokes are PointRules.Shots:
    // legal racket contacts of both players, the serve not included.
    public static class LongRally
    {
        public const int ApplauseShots=12;
        // RED skeleton: never applauds.
        public static bool Applauds(PlayerId? winner,int shots)=>false;
    }
}
