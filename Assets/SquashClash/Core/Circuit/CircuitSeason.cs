using System.Collections.Generic;

namespace SquashClash.Core.Circuit
{
    public enum CircuitMatchOutcome { None, Lost, Advanced, Champion }

    public sealed class CircuitWeekReport
    {
        public readonly int ClosedWeek, HumanPoints, OldPosition, NewPosition, WeeksClosed;
        public CircuitWeekReport(int closedWeek, int humanPoints, int oldPosition, int newPosition, int weeksClosed)
        {
            ClosedWeek = closedWeek; HumanPoints = humanPoints; OldPosition = oldPosition; NewPosition = newPosition; WeeksClosed = weeksClosed;
        }
    }

    // RED skeleton (spec docs/superpowers/specs/2026-12-22-circuito-temporada.md): compiles, holds no behaviour yet.
    public sealed class CircuitSeason
    {
        public const int Version = 1;
        public const int WindowWeeks = 4;
        public const int DrawSize = 8;
        public const int Rounds = 3;
        public const int EventCount = 8;
        public const int MaxReplayWeeks = 52;
        public static readonly IReadOnlyList<int> RoundPoints = new[] { 0, 10, 25, 50, 100 };

        public int Week { get; private set; }
        public int HumanWins { get; private set; }
        public bool HumanOut { get; private set; }
        public bool HumanChampion => false;
        public bool HumanEntered => false;
        public int BestPosition { get; private set; }
        public int EventIndex => 0;
        public IReadOnlyList<int> Draw => new int[DrawSize];

        private CircuitSeason() { }

        public static CircuitSeason Start(int week) => new CircuitSeason();
        public int Points(int player) => -1;
        public int[] History(int player) => new int[WindowWeeks];
        public IReadOnlyList<int> Ranking() => new int[CircuitRoster.Count];
        public int Position(int player) => 0;
        public int HumanPosition => 0;
        public int NextOpponent => 0;
        public long MatchSeed => 0;
        public CircuitMatchOutcome RecordHumanMatch(bool won) => CircuitMatchOutcome.None;
        public int ProjectedPosition => -1;
        public CircuitWeekReport Advance(int week) => new CircuitWeekReport(-1, -1, 0, 0, 0);
        public string Serialize() => "";
        public static CircuitSeason Parse(string text) => null;
    }
}
