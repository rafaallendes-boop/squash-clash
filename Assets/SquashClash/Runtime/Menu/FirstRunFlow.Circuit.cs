using SquashClash.Core.Rally;

namespace SquashClash.Runtime.Menu
{
    // RED skeleton of «Circuito semanal» (spec docs/superpowers/specs/2026-12-22-circuito-temporada.md, increment 2): compiles, no screen yet.
    public sealed partial class FirstRunFlow
    {
        internal int CircuitPlaying => -1;
        internal string NextStageText => CareerLadder.NextStageText;
    }
}
