using System;
using System.Globalization;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Circuit
{
    // Every line the circuit's screens and the result card show, in the player's language (spec
    // docs/superpowers/specs/2026-12-22-circuito-temporada.md, increment 2). Names of rivals and cities stay as they are.
    public static class CircuitText
    {
        public static string Title => Loc.Get("circuit.title");
        public static string OpenText => Loc.Get("circuit.title");
        public static string FriendlyText => "";
        public static string RematchLine(CircuitSeason season) => "";
        public static string PrizeLine => "";
        public static string NextRoundText => Loc.Get("circuit.nextRound");

        public static string EventName(int week) => Loc.Get("circuit.event." + ((week % CircuitSeason.EventCount) + CircuitSeason.EventCount) % CircuitSeason.EventCount);

        // «Abierto del Pacífico · 21 dic al 27 dic».
        public static string WeekLabel(int week)
        {
            var culture = CultureInfo.GetCultureInfo(Loc.Current == Language.English ? "en" : "es");
            string pattern = Loc.Current == Language.English ? "MMM d" : "d MMM";
            var monday = CircuitWeek.Monday(week);
            return Loc.Format("circuit.week", EventName(week), monday.ToString(pattern, culture), monday.AddDays(6).ToString(pattern, culture));
        }

        public static string PlayerName(int player) =>
            player == CircuitRoster.HumanIndex ? Loc.Get("circuit.you") : CircuitRoster.Players[player].Name;

        // One line of the ranking: «3. Cote Errázuriz · 175 pts».
        public static string RankingRow(CircuitSeason season, int place)
        {
            int player = season.Ranking()[place - 1];
            return Loc.Format("circuit.row", place, PlayerName(player), season.Points(player));
        }

        // «Puesto 13 de 24 · 100 pts · Mejor: 6».
        public static string Standing(CircuitSeason season) =>
            Loc.Format("circuit.standing", season.HumanPosition, CircuitRoster.Count, season.Points(CircuitRoster.HumanIndex), season.BestPosition);

        // What the human has to do this week: the next rival, or how the week ended.
        public static string NextLine(CircuitSeason season)
        {
            if (season.HumanChampion) return Loc.Format("circuit.champion", EventName(season.Week));
            if (season.HumanOut) return Loc.Format("circuit.out", RoundIn(season.HumanWins));
            var rival = CircuitRoster.Players[season.NextOpponent];
            return Loc.Format("circuit.next", Round(season.HumanWins), rival.Name, RivalStyle.DisplayName(rival.Style), CareerLadder.LevelName(rival.Level));
        }

        public static string PlayText(CircuitSeason season) =>
            season.NextOpponent < 0 ? Loc.Get("circuit.play.done") : Loc.Get("circuit.play." + season.HumanWins);

        public static string Projected(CircuitSeason season) => Loc.Format("circuit.projected", season.ProjectedPosition);

        // The Monday notice: how the closed week moved the human.
        public static string ReportLine(CircuitWeekReport report)
        {
            string key = report.NewPosition < report.OldPosition ? "circuit.report.up"
                : report.NewPosition > report.OldPosition ? "circuit.report.down" : "circuit.report.same";
            return Loc.Format(key, report.OldPosition, report.NewPosition, report.HumanPoints);
        }

        // The result card's line after a counted circuit match ("" for None).
        public static string ResultLine(CircuitMatchOutcome outcome, CircuitSeason season)
        {
            string name = EventName(season.Week);
            switch (outcome)
            {
                case CircuitMatchOutcome.Advanced:
                    return Loc.Format("circuit.result.advanced." + season.HumanWins, name, PlayerName(season.NextOpponent));
                case CircuitMatchOutcome.Champion:
                    return Loc.Format("circuit.result.champion", name, season.ProjectedPosition);
                case CircuitMatchOutcome.Lost:
                    return Loc.Format("circuit.result.lost", name, RoundIn(season.HumanWins), season.ProjectedPosition);
                default:
                    return "";
            }
        }

        // «Cuartos de final», «Semifinal», «Final».
        public static string Round(int round) => Loc.Get("circuit.round." + Math.Max(0, Math.Min(CircuitSeason.Rounds - 1, round)));

        // «en cuartos de final», «en semifinal», «en la final».
        public static string RoundIn(int round) => Loc.Get("circuit.roundIn." + Math.Max(0, Math.Min(CircuitSeason.Rounds - 1, round)));
    }
}
