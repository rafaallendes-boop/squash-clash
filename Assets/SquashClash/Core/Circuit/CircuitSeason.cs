using System;
using System.Collections.Generic;
using System.Text;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Circuit
{
    // What one human match did to the week's tournament. None: nothing to play (out, champion).
    public enum CircuitMatchOutcome { None, Lost, Advanced, Champion }

    // What closing one or more weeks did to the human's place. Positions are 1-based.
    public sealed class CircuitWeekReport
    {
        public readonly int ClosedWeek, HumanPoints, OldPosition, NewPosition, WeeksClosed;
        public CircuitWeekReport(int closedWeek, int humanPoints, int oldPosition, int newPosition, int weeksClosed)
        {
            ClosedWeek = closedWeek; HumanPoints = humanPoints; OldPosition = oldPosition; NewPosition = newPosition; WeeksClosed = weeksClosed;
        }
    }

    // The season circuit without a server (spec docs/superpowers/specs/2026-12-22-circuito-temporada.md): a ranking of the last four
    // closed weeks and one eight-player tournament each week, built from the ranking at the week's opening. Pure and deterministic:
    // the same save, week and human results give the same circuit on every phone. The caller saves after every change.
    public sealed class CircuitSeason
    {
        public const int Version = 2;
        public const int WindowWeeks = 4;
        public const int DrawSize = 8;
        public const int Rounds = 3;
        public const int EventCount = 8;
        public const int MaxReplayWeeks = 52;
        // Points for the round reached: did not play, lost the quarter-final, the semi-final, the final, champion. A save stores the index.
        public static readonly IReadOnlyList<int> RoundPoints = new[] { 0, 10, 25, 50, 100 };

        // Titan coins for the round reached, in all, in RoundPoints order (spec, §7.3).
        public static readonly IReadOnlyList<int> RoundCoins = new[] { 0, 10, 35, 75, 150 };

        private const long Seed = 20261222;
        // The last week a calendar can hold: a later one is corrupt (and CircuitWeek.Monday could not draw it).
        private static readonly int LastWeek = CircuitWeek.FromDate(DateTime.MaxValue);
        private const double OutsideSigma = 15, MatchScale = 12;
        private static readonly int[] OutsideThresholds = { 40, 55, 70, 85 };

        // results[player, k]: index into RoundPoints of the week Week - WindowWeeks + k (oldest first).
        private readonly byte[,] results = new byte[CircuitRoster.Count, WindowWeeks];
        private int[] slots;

        public int Week { get; private set; }
        // Matches the human won this week: 0 in the quarter-final, 1 in the semi-final, 2 in the final, 3 champion.
        public int HumanWins { get; private set; }
        // The human lost its last match: over for the week, unless the rematch is still there.
        public bool HumanOut { get; private set; }
        // The week's one rematch that counts (spec, §7.1).
        public bool RematchUsed { get; private set; }
        public bool CanRematch => HumanOut && !RematchUsed;
        // The round whose coins were already paid this week, an index into RoundCoins.
        private int paidRound;
        private int RoundReached => HumanEntered ? HumanWins + 1 : 0;
        public bool HumanChampion => HumanWins == Rounds;
        public bool HumanEntered => HumanWins > 0 || HumanOut;
        public int BestPosition { get; private set; }
        // Which of the EventCount weekly tournaments this is; the screen names it.
        public int EventIndex => Week % EventCount;
        // The draw in bracket order: slots 0-1, 2-3, 4-5 and 6-7 meet in the quarter-finals. Roster indices.
        public IReadOnlyList<int> Draw => slots;

        private CircuitSeason() { }

        // A new season: the rivals arrive with four simulated weeks outside any draw, the human with nothing.
        public static CircuitSeason Start(int week)
        {
            var season = new CircuitSeason { Week = week };
            for (int k = 0; k < WindowWeeks; k++)
            {
                int w = week - WindowWeeks + k;
                for (int i = 0; i < CircuitRoster.Count; i++)
                    season.results[i, k] = i == CircuitRoster.HumanIndex ? (byte)0 : OutsideResult(i, w);
            }
            season.OpenWeek();
            return season;
        }

        public int Points(int player)
        {
            int total = 0;
            for (int k = 0; k < WindowWeeks; k++) total += RoundPoints[results[player, k]];
            return total;
        }

        // The points of each of the four closed weeks, oldest first.
        public int[] History(int player)
        {
            var points = new int[WindowWeeks];
            for (int k = 0; k < WindowWeeks; k++) points[k] = RoundPoints[results[player, k]];
            return points;
        }

        // Roster indices, best first.
        public IReadOnlyList<int> Ranking() => Order(results);

        public int Position(int player) => PositionIn(Order(results), player);

        public int HumanPosition => Position(CircuitRoster.HumanIndex);

        private bool HumanDone => HumanChampion || HumanOut && RematchUsed;

        // The human's next rival this week (the same one for the rematch), or -1 when the week is over for the human. The human's half of this round's match is
        // the human's; the other half has already been decided among rivals.
        public int NextOpponent
        {
            get
            {
                if (HumanDone) return -1;
                int match = Array.IndexOf(slots, CircuitRoster.HumanIndex) >> (HumanWins + 1);
                int a = Winner(HumanWins - 1, match * 2, false), b = Winner(HumanWins - 1, match * 2 + 1, false);
                return a == CircuitRoster.HumanIndex ? b : a;
            }
        }

        // How the next rival chooses: a boss's persona from the semi-final on.
        public RivalPersonaId NextPersona =>
            HumanWins == 0 || HumanDone ? RivalPersonaId.None : CircuitRoster.Players[NextOpponent].Persona;

        // Titan coins the round reached is worth and this week has not paid yet.
        public int CoinsDue => RoundCoins[RoundReached] - RoundCoins[paidRound];

        // Marks them as paid. The caller saves the season before it hands the coins over.
        public int TakeCoins()
        {
            int due = CoinsDue;
            paidRound = RoundReached;
            return due;
        }

        // The seed of the human's match in this round, so the same round plays the same match; the rematch is another one.
        public long MatchSeed => Mix(Week, (CanRematch ? 510 : 500) + HumanWins);

        public CircuitMatchOutcome RecordHumanMatch(bool won)
        {
            if (HumanDone) return CircuitMatchOutcome.None;
            if (HumanOut) RematchUsed = true;
            HumanOut = !won;
            if (!won) return CircuitMatchOutcome.Lost;
            HumanWins++;
            return HumanChampion ? CircuitMatchOutcome.Champion : CircuitMatchOutcome.Advanced;
        }

        // Where the human would stand if the week closed now (an unplayed match counts as not played).
        public int ProjectedPosition
        {
            get
            {
                var next = (byte[,])results.Clone();
                Shift(next, ClosingResults());
                return PositionIn(Order(next), CircuitRoster.HumanIndex);
            }
        }

        // Close every week before `week` and open it. Weeks the phone never opened count as not played. A week that is not later than
        // the open one (the clock went back) changes nothing and returns null.
        public CircuitWeekReport Advance(int week)
        {
            if (week <= Week) return null;
            int oldPosition = HumanPosition;
            int closed = Week;
            var closing = ClosingResults();
            int humanPoints = RoundPoints[closing[CircuitRoster.HumanIndex]];
            Shift(results, closing);
            NoteBest();
            // Every missed week moves the ranking, and the best place counts it, as if the phone had opened it. A clock that jumps more
            // than a year replays only the last year: older weeks would leave the window anyway.
            for (int w = Math.Max(Week + 1, week - MaxReplayWeeks); w < week; w++)
            {
                Shift(results, OutsideWeek(w));
                NoteBest();
            }
            Week = week;
            OpenWeek();
            return new CircuitWeekReport(closed, humanPoints, oldPosition, HumanPosition, week - closed);
        }

        // Format: 2:<week>:<wins>:<state>:<best>:<rematch>:<paid>:<marks>. state 0 still playing, 1 lost the last match, 2 champion.
        // rematch 1 once used; paid is paidRound. Four marks per player in roster order, oldest week first, each an index into RoundPoints.
        public string Serialize()
        {
            var marks = new StringBuilder(CircuitRoster.Count * WindowWeeks);
            for (int i = 0; i < CircuitRoster.Count; i++)
                for (int k = 0; k < WindowWeeks; k++) marks.Append((char)('0' + results[i, k]));
            int state = HumanChampion ? 2 : HumanOut ? 1 : 0;
            return Version + ":" + Week + ":" + HumanWins + ":" + state + ":" + BestPosition + ":" + (RematchUsed ? 1 : 0) + ":" + paidRound + ":" + marks;
        }

        // Null for anything that is not a whole, consistent save of this version: the caller starts a new season.
        public static CircuitSeason Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var parts = text.Split(':');
            if (parts.Length != 8 || parts[0] != Version.ToString()) return null;
            for (int p = 1; p < 7; p++) if (!AllDigits(parts[p]) || parts[p].Length > 9) return null;
            int week = int.Parse(parts[1]), wins = int.Parse(parts[2]), state = int.Parse(parts[3]), best = int.Parse(parts[4]);
            int rematch = int.Parse(parts[5]), paid = int.Parse(parts[6]);
            if (week > LastWeek || wins > Rounds || state > 2 || best < 1 || best > CircuitRoster.Count) return null;
            if ((state == 2) != (wins == Rounds)) return null;
            // A rematch follows a loss: it was won, so there is a win, or it was lost.
            if (rematch > 1 || rematch == 1 && wins == 0 && state != 1) return null;
            string marks = parts[7];
            if (marks.Length != CircuitRoster.Count * WindowWeeks) return null;
            var season = new CircuitSeason { Week = week, HumanWins = wins, HumanOut = state == 1, BestPosition = best, RematchUsed = rematch == 1, paidRound = paid };
            if (paid > season.RoundReached) return null;
            for (int i = 0; i < CircuitRoster.Count; i++)
                for (int k = 0; k < WindowWeeks; k++)
                {
                    char c = marks[i * WindowWeeks + k];
                    if (c < '0' || c >= '0' + RoundPoints.Count) return null;
                    season.results[i, k] = (byte)(c - '0');
                }
            season.slots = season.BuildDraw();
            return season;
        }

        private void OpenWeek()
        {
            HumanWins = 0;
            HumanOut = RematchUsed = false;
            paidRound = 0;
            slots = BuildDraw();
            NoteBest();
        }

        private void NoteBest()
        {
            int position = HumanPosition;
            BestPosition = BestPosition == 0 ? position : Math.Min(BestPosition, position);
        }

        // The eight places of the ranking around the human, from three above; the draw's two best at the ends, the rest shuffled.
        private int[] BuildDraw()
        {
            var order = Order(results);
            int at = PositionIn(order, CircuitRoster.HumanIndex) - 1;
            int start = Math.Max(0, Math.Min(at - 3, order.Count - DrawSize));
            var rest = new List<int>();
            for (int i = start + 2; i < start + DrawSize; i++) rest.Add(order[i]);
            var rng = new RallyRng(Mix(Week, 1));
            for (int i = rest.Count - 1; i > 0; i--)
            {
                int j = (int)(rng.NextDouble() * (i + 1));
                int t = rest[i]; rest[i] = rest[j]; rest[j] = t;
            }
            var draw = new int[DrawSize];
            draw[0] = order[start];
            draw[DrawSize - 1] = order[start + 1];
            for (int i = 0; i < rest.Count; i++) draw[i + 1] = rest[i];
            return draw;
        }

        // The winner (roster index) of match `match` in round `round` (0 quarter-finals, 1 semi-finals, 2 final); round -1 is the slot
        // itself. When `closing` is false a human match not played yet returns -1; when it is true the human did not show up.
        private int Winner(int round, int match, bool closing)
        {
            if (round < 0) return slots[match];
            int a = Winner(round - 1, match * 2, closing), b = Winner(round - 1, match * 2 + 1, closing);
            if (a < 0 || b < 0) return -1;
            int human = CircuitRoster.HumanIndex;
            if (a == human || b == human)
            {
                if (HumanWins > round) return human;
                if (HumanOut || closing) return a == human ? b : a;
                return -1;
            }
            return RivalBeats(a, b, round, match) ? a : b;
        }

        private bool RivalBeats(int a, int b, int round, int match)
        {
            double gap = CircuitRoster.Players[a].Strength - CircuitRoster.Players[b].Strength;
            double p = 1 / (1 + Math.Exp(-gap / MatchScale));
            return new RallyRng(Mix(Week, 100 + round * DrawSize + match)).NextDouble() < p;
        }

        // The column the open week adds when it closes. A human who never played leaves the draw void: everyone plays outside it.
        private byte[] ClosingResults()
        {
            var column = OutsideWeek(Week);
            if (!HumanEntered) return column;
            var wins = new int[CircuitRoster.Count];
            for (int round = 0; round < Rounds; round++)
                for (int match = 0; match < DrawSize >> (round + 1); match++)
                    wins[Winner(round, match, true)]++;
            // Everyone in the draw played: the round reached is the matches won plus one (a champion's three wins give the last index).
            foreach (int player in slots) column[player] = (byte)(wins[player] + 1);
            return column;
        }

        // Everyone's result in a week without the human's draw; the human did not play.
        private static byte[] OutsideWeek(int week)
        {
            var column = new byte[CircuitRoster.Count];
            for (int i = 0; i < CircuitRoster.Count; i++)
                column[i] = i == CircuitRoster.HumanIndex ? (byte)0 : OutsideResult(i, week);
            return column;
        }

        private static byte OutsideResult(int player, int week)
        {
            var rng = new RallyRng(Mix(week, 1000 + player));
            double form = CircuitRoster.Players[player].Strength + rng.NextGaussian(OutsideSigma);
            byte result = 0;
            foreach (int threshold in OutsideThresholds) if (form >= threshold) result++;
            return result;
        }

        private static void Shift(byte[,] table, byte[] column)
        {
            for (int i = 0; i < CircuitRoster.Count; i++)
            {
                for (int k = 0; k < WindowWeeks - 1; k++) table[i, k] = table[i, k + 1];
                table[i, WindowWeeks - 1] = column[i];
            }
        }

        private static int Total(byte[,] table, int player)
        {
            int total = 0;
            for (int k = 0; k < WindowWeeks; k++) total += RoundPoints[table[player, k]];
            return total;
        }

        // Most points first; on a tie the human first, then the stronger rival, then the lower index.
        private static List<int> Order(byte[,] table)
        {
            var order = new List<int>(CircuitRoster.Count);
            for (int i = 0; i < CircuitRoster.Count; i++) order.Add(i);
            order.Sort((a, b) =>
            {
                int byPoints = Total(table, b).CompareTo(Total(table, a));
                if (byPoints != 0) return byPoints;
                bool humanA = a == CircuitRoster.HumanIndex, humanB = b == CircuitRoster.HumanIndex;
                if (humanA != humanB) return humanA ? -1 : 1;
                int byStrength = CircuitRoster.Players[b].Strength.CompareTo(CircuitRoster.Players[a].Strength);
                return byStrength != 0 ? byStrength : a.CompareTo(b);
            });
            return order;
        }

        private static int PositionIn(IReadOnlyList<int> order, int player)
        {
            for (int i = 0; i < order.Count; i++) if (order[i] == player) return i + 1;
            return -1;
        }

        private static long Mix(int week, int salt) => unchecked((long)week * 1000003L + salt * 7919L + Seed);

        // Only ASCII digits: int.Parse would also accept signs and spaces.
        private static bool AllDigits(string text)
        {
            if (text.Length == 0) return false;
            foreach (char c in text) if (c < '0' || c > '9') return false;
            return true;
        }
    }
}
