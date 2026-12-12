using SquashClash.Core.Localization;
namespace SquashClash.Runtime.Shot
{
    // Single source of the reception rule text (24 nov), in two halves, one per ring. The tutorial (step 4) and the first-match hint (H1)
    // show Full; the caption on the white ring shows White, word for word.
    public static class ReceptionRule
    {
        // In the player's language (spec 2026-12-11-ingles): rule.amber and rule.white.
        public static string Amber=>Loc.Get("rule.amber");
        public static string White=>Loc.Get("rule.white");
        public static string Full=>Amber+" "+White;
    }
}
