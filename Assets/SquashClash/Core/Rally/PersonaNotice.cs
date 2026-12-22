using SquashClash.Core.Localization;
namespace SquashClash.Core.Rally
{
    // Boss notices (spec docs/superpowers/specs/2026-12-22-jefes-personalidad.md, §4.3): the one line a pause between points may show in a
    // chapter-boss match. View only: it reads what the director already decided and nothing in the rally reads it.
    public static class PersonaNotice
    {
        // Weak-spot notices per match.
        public const int WeakCap = 2;
        private const string WeakDeep = "persona.weak.deep", WeakReader = "persona.weak.reader";

        // Only the four chapter bosses have notices; a mini-boss has a habit and says nothing.
        public static bool HasNotices(RivalPersonaId id)
            => id == RivalPersonaId.OwnsTheT || id == RivalPersonaId.FrontAttacker || id == RivalPersonaId.Reader || id == RivalPersonaId.Champion;

        // Played: the point that just ended. Next: the one to come. A change of plan beats the weak spot; "" is no notice.
        public static string Key(RivalPersonaId id, RivalPersonaMode played, int playedGame, RivalPersonaMode next, int nextGame, bool weakSpot, int weakShown)
        {
            if (!HasNotices(id)) return "";
            string change = ModeKey(id, played, playedGame, next, nextGame);
            if (change.Length > 0 || !weakSpot || weakShown >= WeakCap) return change;
            return id == RivalPersonaId.Reader ? WeakReader : WeakDeep;
        }

        private static string ModeKey(RivalPersonaId id, RivalPersonaMode played, int playedGame, RivalPersonaMode next, int nextGame)
        {
            switch (id)
            {
                case RivalPersonaId.OwnsTheT:
                    if (next == played) return "";
                    return next == RivalPersonaMode.Hot ? "persona.santi.hot" : played == RivalPersonaMode.Hot ? "persona.santi.cooled" : "";
                case RivalPersonaId.FrontAttacker:
                    return next != played && next == RivalPersonaMode.Reckless ? "persona.cote.reckless" : "";
                case RivalPersonaId.Reader:
                    if (next == played) return "";
                    return next == RivalPersonaMode.Reading ? "persona.nate.reading" : played == RivalPersonaMode.Reading ? "persona.nate.lost" : "";
                case RivalPersonaId.Champion:
                    if (next == RivalPersonaMode.Clutch) return played != next ? "persona.lucho.clutch" : "";
                    // Lucho's plan belongs to the game: it is said when a new game starts, not when he leaves his game ball behind.
                    if (nextGame == playedGame) return "";
                    return next == RivalPersonaMode.Attacking ? "persona.lucho.attacking" : next == RivalPersonaMode.Decider ? "persona.lucho.decider" : "";
                default: return "";
            }
        }

        // The point the player won where this rival is weak. Cause and bounce are the «point-end» strings (PointEndFields), so «deep» is the
        // same class the result card counts. Nate's weak spot is a winner he was not reading.
        public static bool IsWeakSpot(RivalPersonaId id, RivalPersonaMode played, PlayerId? winner, string cause, string bounce)
        {
            if (!HasNotices(id) || winner != PlayerId.Human || (cause != "winner" && cause != "unreachable")) return false;
            return id == RivalPersonaId.Reader ? played == RivalPersonaMode.Base : bounce == "long";
        }

        public static bool IsWeakKey(string key) => key == WeakDeep || key == WeakReader;

        // The rival goes by first name; lines without a placeholder ignore it.
        public static string Text(string key, string rival) => Loc.Format(key, rival.Split(' ')[0]);
    }

    // One match against a boss: the points won on the weak spot (for the result card) and the weak-spot notices already shown.
    public sealed class PersonaTally
    {
        // Points on the weak spot from which a win says how it was won.
        public const int SummaryFrom = 3;
        public int WeakPoints { get; private set; }
        public int NoticesShown { get; private set; }
        public void Reset() { WeakPoints = NoticesShown = 0; }
        public void OnPoint(bool weakSpot) { if (weakSpot) WeakPoints++; }
        public void OnShown(string key) { if (PersonaNotice.IsWeakKey(key)) NoticesShown++; }
        // The result card's line, "" for none. The count formats the win lines; the loss line takes the stage's advice.
        public string ResultKey(RivalPersonaId id, bool humanWon)
        {
            if (!PersonaNotice.HasNotices(id)) return "";
            if (!humanWon) return "persona.result.rematch";
            if (WeakPoints < SummaryFrom) return "";
            return id == RivalPersonaId.Reader ? "persona.result.unread" : "persona.result.deep";
        }
    }
}
