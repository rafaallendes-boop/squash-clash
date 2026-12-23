namespace SquashClash.Core.Rally
{
    // A rival off the road who plays a match with a boss's persona (spec 2026-12-22-circuito-temporada, §7.2): only how he chooses. His
    // difficulty is the normal one of his style and level, with no boss factors.
    public sealed class PersonaRival
    {
        public readonly RivalPersonaId Id;
        public readonly string Name;
        // The road's advice against that persona, in the player's language.
        public readonly string Scout;
        public readonly RivalStyleId Style;
        public readonly AiLevel Level;

        public PersonaRival(RivalPersonaId id, string name, string scout, RivalStyleId style, AiLevel level)
        {
            Id = id; Name = name; Scout = scout; Style = style; Level = level;
        }
    }
}
