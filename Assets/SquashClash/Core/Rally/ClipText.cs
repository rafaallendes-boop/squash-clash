using SquashClash.Core.Localization;

namespace SquashClash.Core.Rally
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, sections 4.4 and 5.3): the words on the clip and the suggested caption, in the app's language.
    public static class ClipText
    {
        public static string Title(BestPointKind kind) => Loc.Get(kind == BestPointKind.HumanWon ? "clip.best" : "clip.longest");
        public static string Context(int point, int shots) => Loc.Format("replay.point", point, Loc.Count("unit.strokes", shots));
        public static string Caption(BestPointKind kind, int shots)
            => Loc.Format(kind == BestPointKind.HumanWon ? "clip.caption.best" : "clip.caption.longest", Loc.Count("unit.strokes", shots));
        public static string Plate => GameBrand.Title + " · " + GameBrand.Handle;
        public static string Handle => GameBrand.Handle;
    }
}
