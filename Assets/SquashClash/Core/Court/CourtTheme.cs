using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
namespace SquashClash.Core.Court
{
    // The three court looks (spec 2026-12-13-canchas). Looks only: every court measures the same, so nothing here touches the game.
    public enum CourtThemeId { Barrio, Cobre, Noche, Show }

    // Rules only: which court a career stretch plays on, which ones the player has reached, and how a saved choice is read.
    public static class CourtThemes
    {
        // The order «Cancha» cycles in Settings.
        private static readonly CourtThemeId[] CycleOrder={CourtThemeId.Cobre,CourtThemeId.Barrio,CourtThemeId.Noche};
        private const int NocheStage=8;
        // Stages 1-4 the neighborhood club, 5-8 Cobre, 9-11 the night in Los Angeles.
        public static CourtThemeId ForStage(int stageIndex)=>stageIndex<4?CourtThemeId.Barrio:stageIndex<NocheStage?CourtThemeId.Cobre:CourtThemeId.Noche;
        // All three are open from the start (PO, 13 Dec 2026: «Abierta desde el inicio»). The road still plays each on its own stretch (ForStage).
        // The ladder stays in the signature so a court can be locked again without changing every caller.
        public static bool IsUnlocked(CourtThemeId id,CareerLadder ladder)=>true;
        public static string Key(CourtThemeId id)=>id==CourtThemeId.Barrio?"barrio":id==CourtThemeId.Noche?"noche":"cobre";
        // Unknown, empty or another version's value: Cobre.
        public static CourtThemeId Parse(string s)=>s=="barrio"?CourtThemeId.Barrio:s=="noche"?CourtThemeId.Noche:CourtThemeId.Cobre;
        // What is saved, or Cobre when it is unknown or not unlocked.
        public static CourtThemeId Selected(string saved,CareerLadder ladder)
        {
            var id=Parse(saved);
            return IsUnlocked(id,ladder)?id:CourtThemeId.Cobre;
        }
        // The next unlocked court in the order Cobre, Barrio, Noche, Cobre.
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
