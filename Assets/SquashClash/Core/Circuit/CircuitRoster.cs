using System.Collections.Generic;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Circuit
{
    // One player of the season circuit (spec docs/superpowers/specs/2026-12-22-circuito-temporada.md). The human has no name here:
    // the screen shows it in the player's language. Strength only decides the circuit's own results (rival against rival, and the
    // weeks a rival plays outside the human's draw); the human's matches use Style and Level with the normal difficulty.
    public sealed class CircuitPlayer
    {
        public readonly int Index;
        public readonly string Name, City;
        public readonly RivalStyleId Style;
        public readonly AiLevel Level;
        public readonly int Strength;
        // How this rival chooses in the semi-final and the final (spec, §7.2).
        public RivalPersonaId Persona => RivalPersonaId.None;
        public bool IsHuman => Index == CircuitRoster.HumanIndex;

        public CircuitPlayer(int index, string name, string city, RivalStyleId style, AiLevel level, int strength)
        {
            Index = index; Name = name; City = city; Style = style; Level = level; Strength = strength;
        }
    }

    // Twenty-four players: the human, the sixteen rivals of «Camino a Los Ángeles» (read from CareerLadder, so their names live in one
    // place) and seven players of the circuit only. Every name is fictional except Santi Tongoy, who appears with permission.
    // The order is part of the save format: append, never reorder.
    public static class CircuitRoster
    {
        public const int HumanIndex = 0;

        public static readonly IReadOnlyList<CircuitPlayer> Players = Build();

        public static int Count => Players.Count;

        private static CircuitPlayer[] Build()
        {
            var stages = CareerLadder.Stages;
            var players = new List<CircuitPlayer> { new CircuitPlayer(HumanIndex, "", "", RivalStyleId.Completo, AiLevel.Medium, 0) };
            // A rival of the road is as strong as how far along the road it stands: 29 at stage 1, 89 at the final.
            foreach (var stage in stages)
                players.Add(new CircuitPlayer(players.Count, stage.Rival, stage.City, stage.Style, stage.Level, 25 + 4 * stage.Number));
            players.Add(new CircuitPlayer(players.Count, "Rodri Fuentes", "Valparaíso", RivalStyleId.Completo, AiLevel.Easy, 33));
            players.Add(new CircuitPlayer(players.Count, "Beto Carrasco", "Temuco", RivalStyleId.Definidor, AiLevel.Easy, 41));
            players.Add(new CircuitPlayer(players.Count, "Mati Ojeda", "Rosario", RivalStyleId.Fondista, AiLevel.Medium, 47));
            players.Add(new CircuitPlayer(players.Count, "Joaco Lagos", "Montevideo", RivalStyleId.Completo, AiLevel.Medium, 54));
            players.Add(new CircuitPlayer(players.Count, "Andrés Molina", "Lima", RivalStyleId.Definidor, AiLevel.Medium, 61));
            players.Add(new CircuitPlayer(players.Count, "Sam Whitaker", "San Diego", RivalStyleId.Fondista, AiLevel.Hard, 68));
            players.Add(new CircuitPlayer(players.Count, "Diego Paz", "Bogotá", RivalStyleId.Completo, AiLevel.Hard, 76));
            return players.ToArray();
        }
    }
}
