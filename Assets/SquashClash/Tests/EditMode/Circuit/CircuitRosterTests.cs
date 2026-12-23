using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Circuit;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Circuit
{
    // Season circuit, criteria 1 and 2 (spec docs/superpowers/specs/2026-12-22-circuito-temporada.md).
    public sealed class CircuitRosterTests
    {
        [Test]
        public void Roster_HasTheHumanFirst_AndTwentyThreeRivalsWithTheirOwnNames()
        {
            Assert.That(CircuitRoster.Count, Is.EqualTo(24));
            Assert.That(CircuitRoster.Players[CircuitRoster.HumanIndex].IsHuman, Is.True);
            var names = new HashSet<string>();
            for (int i = 0; i < CircuitRoster.Count; i++)
            {
                var player = CircuitRoster.Players[i];
                Assert.That(player.Index, Is.EqualTo(i));
                if (i == CircuitRoster.HumanIndex) continue;
                Assert.That(player.IsHuman, Is.False, "player " + i);
                Assert.That(string.IsNullOrWhiteSpace(player.Name), Is.False, "name of " + i);
                Assert.That(string.IsNullOrWhiteSpace(player.City), Is.False, "city of " + i);
                Assert.That(names.Add(player.Name), Is.True, "name repeated: " + player.Name);
                Assert.That(player.Strength, Is.InRange(1, 99), "strength of " + player.Name);
            }
        }

        [Test]
        public void Roster_HoldsEveryRivalOfTheRoad_WithTheirStyleAndLevel()
        {
            foreach (var stage in CareerLadder.Stages)
            {
                var player = CircuitRoster.Players.SingleOrDefault(p => p.Name == stage.Rival);
                Assert.That(player, Is.Not.Null, "missing " + stage.Rival);
                Assert.That(player.Style, Is.EqualTo(stage.Style), stage.Rival);
                Assert.That(player.Level, Is.EqualTo(stage.Level), stage.Rival);
                Assert.That(player.City, Is.EqualTo(stage.City), stage.Rival);
            }
        }

        // Criterion 31
        [Test]
        public void Personas_AreTheRoadsOwn_OrTheOneOfTheBossWithTheSameStyle()
        {
            foreach (var stage in CareerLadder.Stages)
            {
                var own = RivalPersona.For(stage);
                if (own != null) Assert.That(CircuitRoster.Players[stage.Number].Persona, Is.EqualTo(own.Id), stage.Rival);
            }
            foreach (var player in CircuitRoster.Players)
            {
                if (player.IsHuman) { Assert.That(player.Persona, Is.EqualTo(RivalPersonaId.None)); continue; }
                Assert.That(player.Persona, Is.Not.EqualTo(RivalPersonaId.None), player.Name);
                // The boss it comes from plays the same style, so the habit changes the style it was made for.
                var boss = CareerLadder.Stages.Single(s => RivalPersona.For(s)?.Id == player.Persona);
                Assert.That(boss.Style, Is.EqualTo(player.Style), player.Name);
                Assert.That(player.Persona == RivalPersonaId.OwnsTheT, Is.EqualTo(player.Name == "Santi Tongoy"), player.Name + ": Santi's is only his");
            }
            string Persona(string name) => CircuitRoster.Players.Single(p => p.Name == name).Persona.ToString();
            Assert.That(new[] { "Checho Valdivia", "Mati Ojeda", "Sam Whitaker", "Beto Carrasco", "Andrés Molina", "Danny Herrera", "Rodri Fuentes", "Joaco Lagos", "Diego Paz" }.Select(Persona),
                Is.EqualTo(new[] { "Mover", "Marathoner", "Marathoner", "MidcourtAttacker", "MidcourtAttacker", "Volleyer", "FrontAttacker", "FrontAttacker", "Reader" }));
        }

        // The roster's order is the save's order: a change to the road's rivals or to this list has to be dealt with on purpose
        // (a new save version), never silently.
        [Test]
        public void Roster_KeepsItsOrder_BecauseTheSaveDependsOnIt()
        {
            var expected = new[]
            {
                "", "Checho Valdivia", "Nico Araneda", "Pancho Sanhueza", "Santi Tongoy", "Feña Riquelme", "Facu Giménez", "Tomi Peralta",
                "Cote Errázuriz", "Danny Herrera", "Kenji Sato", "Marcus Reed", "Nate Holloway", "Gonza Ibarra", "Juanca Villacís", "Leo Cruz",
                "Lucho Paredes", "Rodri Fuentes", "Beto Carrasco", "Mati Ojeda", "Joaco Lagos", "Andrés Molina", "Sam Whitaker", "Diego Paz"
            };
            Assert.That(CircuitRoster.Players.Select(p => p.Name).ToArray(), Is.EqualTo(expected));
        }

        [Test]
        public void Roster_StrengthGrowsWithTheLevel()
        {
            var rivals = CircuitRoster.Players.Where(p => !p.IsHuman).ToList();
            foreach (AiLevel level in Enum.GetValues(typeof(AiLevel)))
                Assert.That(rivals.Count(p => p.Level == level), Is.GreaterThanOrEqualTo(3), "rivals at " + level);
            double Mean(AiLevel level) => rivals.Where(p => p.Level == level).Average(p => p.Strength);
            Assert.That(Mean(AiLevel.Easy), Is.LessThan(Mean(AiLevel.Medium)));
            Assert.That(Mean(AiLevel.Medium), Is.LessThan(Mean(AiLevel.Hard)));
            int strongestEasy = rivals.Where(p => p.Level == AiLevel.Easy).Max(p => p.Strength);
            int weakestHard = rivals.Where(p => p.Level == AiLevel.Hard).Min(p => p.Strength);
            Assert.That(strongestEasy, Is.LessThan(weakestHard));
        }

        [Test]
        public void Week_RunsFromMondayToSunday_AndIgnoresTheTimeOfDay()
        {
            int monday = CircuitWeek.FromDate(new DateTime(2026, 12, 21, 0, 0, 1));
            Assert.That(CircuitWeek.FromDate(new DateTime(2026, 12, 27, 23, 59, 59)), Is.EqualTo(monday));
            Assert.That(CircuitWeek.FromDate(new DateTime(2026, 12, 24, 13, 30, 0)), Is.EqualTo(monday));
            Assert.That(CircuitWeek.FromDate(new DateTime(2026, 12, 28)), Is.EqualTo(monday + 1));
            Assert.That(CircuitWeek.FromDate(new DateTime(2026, 12, 20)), Is.EqualTo(monday - 1));
            Assert.That(CircuitWeek.Monday(monday), Is.EqualTo(new DateTime(2026, 12, 21)));
            Assert.That(CircuitWeek.Monday(monday).DayOfWeek, Is.EqualTo(DayOfWeek.Monday));
        }
    }
}
