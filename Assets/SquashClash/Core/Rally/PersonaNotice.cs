namespace SquashClash.Core.Rally
{
    // Inert skeleton: the tests of spec 2026-12-22-jefes-personalidad §4.3 fail on it by assertion.
    public static class PersonaNotice
    {
        public static string Key(RivalPersonaId id, RivalPersonaMode played, int playedGame, RivalPersonaMode next, int nextGame, bool weakSpot, int weakShown) => "";
        public static bool IsWeakSpot(RivalPersonaId id, RivalPersonaMode played, PlayerId? winner, string cause, string bounce) => false;
        public static string Text(string key, string rival) => "";
    }
    public sealed class PersonaTally
    {
        public int WeakPoints { get; private set; }
        public int NoticesShown { get; private set; }
        public void Reset() { }
        public void OnPoint(bool weakSpot) { }
        public void OnShown(string key) { }
        public string ResultKey(RivalPersonaId id, bool humanWon) => "";
    }
}
