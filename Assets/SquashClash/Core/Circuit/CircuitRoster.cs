using System.Collections.Generic;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Circuit
{
    // RED skeleton (spec docs/superpowers/specs/2026-12-22-circuito-temporada.md): compiles, holds no behaviour yet.
    public sealed class CircuitPlayer
    {
        public readonly int Index;
        public readonly string Name, City;
        public readonly RivalStyleId Style;
        public readonly AiLevel Level;
        public readonly int Strength;
        public bool IsHuman => false;

        public CircuitPlayer(int index, string name, string city, RivalStyleId style, AiLevel level, int strength)
        {
            Index = index; Name = name; City = city; Style = style; Level = level; Strength = strength;
        }
    }

    public static class CircuitRoster
    {
        public const int HumanIndex = 0;

        public static readonly IReadOnlyList<CircuitPlayer> Players = Build();

        public static int Count => Players.Count;

        private static CircuitPlayer[] Build()
        {
            var players = new CircuitPlayer[24];
            for (int i = 0; i < players.Length; i++) players[i] = new CircuitPlayer(0, "", "", RivalStyleId.Completo, AiLevel.Easy, 0);
            return players;
        }
    }
}
