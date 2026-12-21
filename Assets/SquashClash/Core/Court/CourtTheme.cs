using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
namespace SquashClash.Core.Court
{
    // The court looks (spec 2026-12-13-canchas; Show added by spec 2026-12-21-show-court-trails-shadows). Looks only: every court measures
    // the same, so nothing here touches the game. New looks go at the end: the saved value is the key, never the number.
    public enum CourtThemeId { Barrio, Cobre, Noche, Show }

    // Rules only: which court a career stretch plays on, which ones the player has reached, and how a saved choice is read.
    public static class CourtThemes
    {
        // The order «Cancha» cycles in Settings.
        private static readonly CourtThemeId[] CycleOrder={CourtThemeId.Cobre,CourtThemeId.Barrio,CourtThemeId.Noche,CourtThemeId.Show};
        private const int NocheStage=8;
        // Stages 1-4 the neighborhood club, 5-8 Cobre, 9-16 the night in Los Angeles (chapters III and IV). This is the stretch the road's rules read (chapter,
        // boss); where the grand final is drawn is CareerStage.Venue.
        public static CourtThemeId ForStage(int stageIndex)=>stageIndex<4?CourtThemeId.Barrio:stageIndex<NocheStage?CourtThemeId.Cobre:CourtThemeId.Noche;
        // All of them are open from the start (PO, 13 Dec 2026: «Abierta desde el inicio»). The road still plays each on its own stretch (ForStage).
        // The ladder stays in the signature so a court can be locked again without changing every caller.
        public static bool IsUnlocked(CourtThemeId id,CareerLadder ladder)=>true;
        public static string Key(CourtThemeId id)=>id==CourtThemeId.Barrio?"barrio":id==CourtThemeId.Noche?"noche":id==CourtThemeId.Show?"show":"cobre";
        // Unknown, empty or another version's value: Cobre.
        public static CourtThemeId Parse(string s)=>s=="barrio"?CourtThemeId.Barrio:s=="noche"?CourtThemeId.Noche:s=="show"?CourtThemeId.Show:CourtThemeId.Cobre;
        // What is saved, or Cobre when it is unknown or not unlocked.
        public static CourtThemeId Selected(string saved,CareerLadder ladder)
        {
            var id=Parse(saved);
            return IsUnlocked(id,ladder)?id:CourtThemeId.Cobre;
        }
        // The next unlocked court in the order Cobre, Barrio, Noche, Show, Cobre.
        public static CourtThemeId Next(CourtThemeId current,CareerLadder ladder)
        {
            int at=System.Array.IndexOf(CycleOrder,current);
            for(int step=1;step<=CycleOrder.Length;step++)
            {
                var candidate=CycleOrder[(at+step)%CycleOrder.Length];
                if(IsUnlocked(candidate,ladder))return candidate;
            }
            return CourtThemeId.Cobre;
        }
        public static string DisplayName(CourtThemeId id)=>Loc.Get("court.theme."+Key(id));
    }
}
