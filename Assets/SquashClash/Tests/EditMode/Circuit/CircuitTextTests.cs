using System;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SquashClash.Core.Circuit;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Circuit
{
    // Season circuit, increment 2, criteria 17 to 20 (spec docs/superpowers/specs/2026-12-22-circuito-temporada.md): every line of the
    // circuit's screens and of the result card, in Spanish and in English.
    public sealed class CircuitTextTests
    {
        private static readonly int W = CircuitWeek.FromDate(new DateTime(2026, 12, 21));
        private static readonly Regex Accents = new Regex("[áéíóúüñ¿¡]");
        private Language previous;

        [SetUp] public void Save() => previous = Loc.Current;
        [TearDown] public void Restore() => Loc.Current = previous;

        private static CircuitSeason Played(params bool[] results)
        {
            var season = CircuitSeason.Start(W);
            foreach (bool won in results) season.RecordHumanMatch(won);
            return season;
        }

        // Without the names of players and cities, an English line has no Spanish letters.
        private static string WithoutNames(string text) => CircuitRoster.Players
            .SelectMany(p => new[] { p.Name, p.City }).Where(n => n.Length > 0).OrderByDescending(n => n.Length)
            .Aggregate(text, (value, name) => value.Replace(name, ""));

        private static void Readable(string text, Language language, string what)
        {
            Assert.That(string.IsNullOrWhiteSpace(text), Is.False, what + " is empty");
            Assert.That(text, Does.Not.Contain("circuit."), what + " shows a key: " + text);
            Assert.That(text, Does.Not.Contain("{"), what + " has an empty slot: " + text);
            if (language == Language.English)
                Assert.That(Accents.IsMatch(WithoutNames(text)), Is.False, what + " reads Spanish in English: " + text);
        }

        private static string[] Lines()
        {
            var fresh = CircuitSeason.Start(W);
            var semi = Played(true);
            var final = Played(true, true);
            var champion = Played(true, true, true);
            var out1 = Played(true, false);
            var report = Played(true, true, true);
            var climb = report.Advance(W + 1);
            var drop = report.Advance(W + 6);
            return new[]
            {
                CircuitText.Title, CircuitText.OpenText, CircuitText.NextRoundText, CircuitText.WeekLabel(W),
                CircuitText.RankingRow(fresh, 1), CircuitText.RankingRow(fresh, fresh.HumanPosition), CircuitText.Standing(fresh),
                CircuitText.NextLine(fresh), CircuitText.NextLine(semi), CircuitText.NextLine(final), CircuitText.NextLine(champion), CircuitText.NextLine(out1),
                CircuitText.PlayText(fresh), CircuitText.PlayText(semi), CircuitText.PlayText(final), CircuitText.PlayText(out1),
                CircuitText.Projected(fresh), CircuitText.ReportLine(climb), CircuitText.ReportLine(drop),
                CircuitText.ResultLine(CircuitMatchOutcome.Advanced, semi), CircuitText.ResultLine(CircuitMatchOutcome.Advanced, final),
                CircuitText.ResultLine(CircuitMatchOutcome.Champion, champion), CircuitText.ResultLine(CircuitMatchOutcome.Lost, out1),
                CircuitText.ResultLine(CircuitMatchOutcome.Lost, Played(false))
            };
        }

        // Criterion 17
        [Test]
        public void EveryLine_ReadsInBothLanguages([Values(Language.Spanish, Language.English)] Language language)
        {
            Loc.Current = language;
            var lines = Lines();
            for (int i = 0; i < lines.Length; i++) Readable(lines[i], language, "line " + i);
            for (int week = W; week < W + CircuitSeason.EventCount; week++) Readable(CircuitText.EventName(week), language, "event " + week);
            Assert.That(Enumerable.Range(W, CircuitSeason.EventCount).Select(CircuitText.EventName).Distinct().Count(),
                Is.EqualTo(CircuitSeason.EventCount), "eight different weekly events");
        }

        [Test]
        public void SpanishAndEnglish_AreDifferentTexts()
        {
            Loc.Current = Language.Spanish;
            var spanish = Lines();
            Loc.Current = Language.English;
            var english = Lines();
            Assert.That(english, Is.Not.EqualTo(spanish));
            Assert.That(CircuitText.Title, Is.EqualTo("Weekly circuit"));
            Loc.Current = Language.Spanish;
            Assert.That(CircuitText.Title, Is.EqualTo("Circuito semanal"));
        }

        // Criterion 18
        [Test]
        public void Ranking_RowsNameThePlaceThePlayerAndThePoints_AndTheHumanIsYou()
        {
            Loc.Current = Language.Spanish;
            var season = Played(true, true, true);
            season.Advance(W + 1);
            for (int place = 1; place <= CircuitRoster.Count; place++)
            {
                int player = season.Ranking()[place - 1];
                string name = player == CircuitRoster.HumanIndex ? "Tú" : CircuitRoster.Players[player].Name;
                Assert.That(CircuitText.RankingRow(season, place), Is.EqualTo(place + ". " + name + " · " + season.Points(player) + " pts"));
            }
            Assert.That(CircuitText.Standing(season), Is.EqualTo(
                "Puesto " + season.HumanPosition + " de 24 · 100 pts · Mejor: " + season.BestPosition));
        }

        // Criterion 19
        [Test]
        public void NextLine_NamesTheRoundAndTheRival_OrHowTheWeekEnded()
        {
            Loc.Current = Language.Spanish;
            var season = CircuitSeason.Start(W);
            var rival = CircuitRoster.Players[season.NextOpponent];
            Assert.That(CircuitText.NextLine(season), Is.EqualTo("Cuartos de final · " + rival.Name + " · " +
                RivalStyle.DisplayName(rival.Style) + " · " + CareerLadder.LevelName(rival.Level)));
            Assert.That(CircuitText.PlayText(season), Is.EqualTo("Jugar cuartos de final"));
            Assert.That(CircuitText.NextLine(Played(true, false)), Is.EqualTo("Quedaste en semifinal. El lunes hay torneo nuevo."));
            Assert.That(CircuitText.PlayText(Played(true, false)), Is.EqualTo("Vuelve el lunes"));
            Assert.That(CircuitText.NextLine(Played(true, true, true)), Does.StartWith("¡Campeón! " + CircuitText.EventName(W)));
        }

        // Criterion 20
        [Test]
        public void ResultLine_SaysWhatTheMatchDid()
        {
            Loc.Current = Language.Spanish;
            var semi = Played(true);
            Assert.That(CircuitText.ResultLine(CircuitMatchOutcome.Advanced, semi), Is.EqualTo(
                CircuitText.EventName(W) + ": ¡pasas a la semifinal! Rival: " + CircuitRoster.Players[semi.NextOpponent].Name + "."));
            var out1 = Played(false);
            Assert.That(CircuitText.ResultLine(CircuitMatchOutcome.Lost, out1), Is.EqualTo(
                CircuitText.EventName(W) + ": quedaste en cuartos de final. Puesto proyectado: " + out1.ProjectedPosition + "."));
            var champion = Played(true, true, true);
            Assert.That(CircuitText.ResultLine(CircuitMatchOutcome.Champion, champion), Is.EqualTo(
                CircuitText.EventName(W) + ": ¡campeón! Puesto proyectado: " + champion.ProjectedPosition + "."));
            Assert.That(CircuitText.ResultLine(CircuitMatchOutcome.None, champion), Is.Empty);
            var report = Played(true, true, true).Advance(W + 1);
            Assert.That(CircuitText.ReportLine(report), Is.EqualTo("Ranking del lunes: subiste del puesto " + report.OldPosition +
                " al " + report.NewPosition + " con 100 pts la semana pasada."));
        }
    }
}
