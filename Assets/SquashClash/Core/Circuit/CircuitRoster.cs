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
        // How this rival chooses in the semi-final and the final (spec, §7.2): a boss's persona. None for the human.
        public readonly RivalPersonaId Persona;
        public bool IsHuman => Index == CircuitRoster.HumanIndex;

        public CircuitPlayer(int index, string name, string city, RivalStyleId style, AiLevel level, int strength, RivalPersonaId persona)
        {
            Index = index; Name = name; City = city; Style = style; Level = level; Strength = strength; Persona = persona;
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
            var players = new List<CircuitPlayer> { new CircuitPlayer(HumanIndex, "", "", RivalStyleId.Completo, AiLevel.Medium, 0, RivalPersonaId.None) };
            // A rival of the road is as strong as how far along the road it stands: 29 at stage 1, 89 at the final.
            foreach (var stage in stages)
                players.Add(new CircuitPlayer(players.Count, stage.Rival, stage.City, stage.Style, stage.Level, 25 + 4 * stage.Number,
                    RivalPersona.For(stage)?.Id ?? BossStyle(stage.Style, stage.Level)));
            void Add(string name, string city, RivalStyleId style, AiLevel level, int strength) =>
                players.Add(new CircuitPlayer(players.Count, name, city, style, level, strength, BossStyle(style, level)));
            Add("Rodri Fuentes", "Valparaíso", RivalStyleId.Completo, AiLevel.Easy, 33);
            Add("Beto Carrasco", "Temuco", RivalStyleId.Definidor, AiLevel.Easy, 41);
            Add("Mati Ojeda", "Rosario", RivalStyleId.Fondista, AiLevel.Medium, 47);
            Add("Joaco Lagos", "Montevideo", RivalStyleId.Completo, AiLevel.Medium, 54);
            Add("Andrés Molina", "Lima", RivalStyleId.Definidor, AiLevel.Medium, 61);
            Add("Sam Whitaker", "San Diego", RivalStyleId.Fondista, AiLevel.Hard, 68);
            Add("Diego Paz", "Bogotá", RivalStyleId.Completo, AiLevel.Hard, 76);
            return players.ToArray();
        }

        // The road's boss or mini-boss who plays this style (spec, §7.2). Santi's (OwnsTheT) is only his: he is a real person.
        private static RivalPersonaId BossStyle(RivalStyleId style, AiLevel level)
        {
            switch (style)
            {
                case RivalStyleId.Fondista: return level == AiLevel.Easy ? RivalPersonaId.Mover : RivalPersonaId.Marathoner;
                case RivalStyleId.Definidor: return level == AiLevel.Hard ? RivalPersonaId.Volleyer : RivalPersonaId.MidcourtAttacker;
                default: return level == AiLevel.Hard ? RivalPersonaId.Reader : RivalPersonaId.FrontAttacker;
            }
        }
    }
}
