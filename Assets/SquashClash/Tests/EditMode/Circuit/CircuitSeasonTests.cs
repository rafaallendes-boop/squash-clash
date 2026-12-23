using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Circuit;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Circuit
{
    // Season circuit, criteria 3 to 14 and 27 to 32 (spec docs/superpowers/specs/2026-12-22-circuito-temporada.md): pure logic only.
    public sealed class CircuitSeasonTests
    {
        private static readonly int W = CircuitWeek.FromDate(new DateTime(2026, 12, 21));
        private const int Human = CircuitRoster.HumanIndex;

        private static CircuitSeason Played(int week, params bool[] results)
        {
            var season = CircuitSeason.Start(week);
            foreach (bool won in results) season.RecordHumanMatch(won);
            return season;
        }

        // The quarter-final pairs (0-1, 2-3, 4-5, 6-7): the human's partner.
        private static int Partner(CircuitSeason season)
        {
            int slot = season.Draw.ToList().IndexOf(Human);
            return season.Draw[slot ^ 1];
        }

        // Criterion 3
        [Test]
        public void Start_TheHumanHasNoPoints_AndOnlyPlayersWithNoPointsStandBelow()
        {
            var season = CircuitSeason.Start(W);
            Assert.That(season.Points(Human), Is.Zero);
            var ranking = season.Ranking();
            Assert.That(ranking.Count, Is.EqualTo(CircuitRoster.Count));
            Assert.That(ranking.Distinct().Count(), Is.EqualTo(CircuitRoster.Count));
            int at = ranking.ToList().IndexOf(Human);
            for (int i = 0; i < at; i++) Assert.That(season.Points(ranking[i]), Is.GreaterThan(0), "above the human: " + ranking[i]);
            for (int i = at + 1; i < ranking.Count; i++) Assert.That(season.Points(ranking[i]), Is.Zero, "below the human: " + ranking[i]);
            Assert.That(season.HumanPosition, Is.EqualTo(at + 1));
            Assert.That(season.BestPosition, Is.EqualTo(at + 1));
            Assert.That(at, Is.GreaterThan(CircuitRoster.Count / 2), "a new player starts in the lower half");
        }

        [Test]
        public void Start_IsTheSameEveryTime()
        {
            Assert.That(CircuitSeason.Start(W).Serialize(), Is.EqualTo(CircuitSeason.Start(W).Serialize()));
            Assert.That(CircuitSeason.Start(W).Serialize(), Is.Not.EqualTo(CircuitSeason.Start(W + 1).Serialize()));
        }

        // Criterion 4
        [Test]
        public void Draw_IsEightNeighboursOfTheRanking_WithTheBestTwoAtTheEnds()
        {
            for (int week = W; week < W + 12; week++)
            {
                var season = CircuitSeason.Start(week);
                var draw = season.Draw;
                Assert.That(draw.Count, Is.EqualTo(CircuitSeason.DrawSize));
                Assert.That(draw.Distinct().Count(), Is.EqualTo(CircuitSeason.DrawSize));
                Assert.That(draw.Count(p => p == Human), Is.EqualTo(1));
                var positions = draw.Select(season.Position).OrderBy(p => p).ToList();
                for (int i = 1; i < positions.Count; i++) Assert.That(positions[i], Is.EqualTo(positions[i - 1] + 1), "week " + week);
                Assert.That(season.Position(draw[0]), Is.EqualTo(positions[0]));
                Assert.That(season.Position(draw[7]), Is.EqualTo(positions[1]));
            }
        }

        [Test]
        public void Draw_IsStableWithinTheWeek_AndVariesBetweenWeeks()
        {
            Assert.That(CircuitSeason.Start(W).Draw, Is.EqualTo(CircuitSeason.Start(W).Draw));
            var orders = new HashSet<string>();
            for (int week = W; week < W + 8; week++) orders.Add(string.Join(",", CircuitSeason.Start(week).Draw));
            Assert.That(orders.Count, Is.GreaterThanOrEqualTo(2));
        }

        // Criterion 5
        [Test]
        public void Opponent_IsThePartner_ThenTheWinnerOfTheOtherPair_AndNoneAfterALoss()
        {
            var season = CircuitSeason.Start(W);
            Assert.That(season.NextOpponent, Is.EqualTo(Partner(season)));
            int quarter = season.NextOpponent;
            Assert.That(season.RecordHumanMatch(true), Is.EqualTo(CircuitMatchOutcome.Advanced));
            int semi = season.NextOpponent;
            Assert.That(semi, Is.Not.EqualTo(Human));
            Assert.That(semi, Is.Not.EqualTo(quarter));
            Assert.That(season.Draw, Does.Contain(semi));
            int humanSlot = season.Draw.ToList().IndexOf(Human), semiSlot = season.Draw.ToList().IndexOf(semi);
            Assert.That(semiSlot / 4, Is.EqualTo(humanSlot / 4), "the semi-final rival comes from the human's half");
            Assert.That(semiSlot / 2, Is.Not.EqualTo(humanSlot / 2), "and from the other quarter-final");
            Assert.That(season.RecordHumanMatch(false), Is.EqualTo(CircuitMatchOutcome.Lost));
            Assert.That(season.RecordHumanMatch(false), Is.EqualTo(CircuitMatchOutcome.Lost), "the rematch");
            Assert.That(season.NextOpponent, Is.EqualTo(-1));
            Assert.That(season.RecordHumanMatch(true), Is.EqualTo(CircuitMatchOutcome.None));
            Assert.That(season.HumanWins, Is.EqualTo(1));
        }

        [Test]
        public void Opponent_InTheFinal_ComesFromTheOtherHalf()
        {
            var season = Played(W, true, true);
            int final = season.NextOpponent;
            int humanSlot = season.Draw.ToList().IndexOf(Human), finalSlot = season.Draw.ToList().IndexOf(final);
            Assert.That(final, Is.Not.EqualTo(-1));
            Assert.That(finalSlot / 4, Is.Not.EqualTo(humanSlot / 4));
        }

        // Criterion 6
        [Test]
        public void ThreeWins_MakeTheHumanChampion_AndAFourthMatchDoesNothing()
        {
            var season = CircuitSeason.Start(W);
            Assert.That(season.RecordHumanMatch(true), Is.EqualTo(CircuitMatchOutcome.Advanced));
            Assert.That(season.RecordHumanMatch(true), Is.EqualTo(CircuitMatchOutcome.Advanced));
            Assert.That(season.RecordHumanMatch(true), Is.EqualTo(CircuitMatchOutcome.Champion));
            Assert.That(season.HumanChampion, Is.True);
            Assert.That(season.NextOpponent, Is.EqualTo(-1));
            Assert.That(season.RecordHumanMatch(true), Is.EqualTo(CircuitMatchOutcome.None));
            Assert.That(season.RecordHumanMatch(false), Is.EqualTo(CircuitMatchOutcome.None));
            Assert.That(season.HumanOut, Is.False);
        }

        // Criterion 7
        // W won, L lost, in order; "" did not play.
        [TestCase("", 0)]
        [TestCase("L", 10)]
        [TestCase("WL", 25)]
        [TestCase("WWL", 50)]
        [TestCase("WWW", 100)]
        [TestCase("W", 25)]
        [TestCase("WW", 50)]
        // With the week's rematch.
        [TestCase("LL", 10)]
        [TestCase("LW", 25)]
        [TestCase("LWL", 25)]
        [TestCase("WLWL", 50)]
        [TestCase("LWWW", 100)]
        [TestCase("WWLW", 100)]
        public void Closing_GivesThePointsOfTheRoundReached(string results, int points)
        {
            var season = Played(W, results.Select(c => c == 'W').ToArray());
            var report = season.Advance(W + 1);
            Assert.That(report.HumanPoints, Is.EqualTo(points));
            Assert.That(season.History(Human)[CircuitSeason.WindowWeeks - 1], Is.EqualTo(points));
            Assert.That(season.Points(Human), Is.EqualTo(points));
        }

        // Criterion 8
        [Test]
        public void Closing_TheRivalTheHumanBeatInTheQuarterFinal_Gets10()
        {
            var season = CircuitSeason.Start(W);
            int beaten = season.NextOpponent;
            season.RecordHumanMatch(true);
            season.Advance(W + 1);
            Assert.That(season.History(beaten)[CircuitSeason.WindowWeeks - 1], Is.EqualTo(10));
        }

        [Test]
        public void Closing_AnEnteredDraw_GivesOneChampionOneFinalistTwoSemiFinalistsAndFourQuarterFinalists()
        {
            var season = Played(W, false);
            var draw = season.Draw.ToList();
            season.Advance(W + 1);
            var week = draw.Select(p => season.History(p)[CircuitSeason.WindowWeeks - 1]).OrderBy(p => p).ToList();
            Assert.That(week, Is.EqualTo(new[] { 10, 10, 10, 10, 25, 25, 50, 100 }));
        }

        [Test]
        public void Closing_WithoutTheHuman_TheDrawIsVoid_AndRivalsScoreOutsideIt()
        {
            // The same rivals in a week the human skipped by jumping over it score the same as in a week the human opened and did not play.
            var opened = CircuitSeason.Start(W);
            opened.Advance(W + 1);
            opened.Advance(W + 2);
            var skipped = CircuitSeason.Start(W);
            skipped.Advance(W + 2);
            for (int i = 0; i < CircuitRoster.Count; i++)
                Assert.That(opened.History(i), Is.EqualTo(skipped.History(i)), "player " + i);
            Assert.That(Enumerable.Range(0, CircuitRoster.Count).Count(i => opened.History(i)[CircuitSeason.WindowWeeks - 1] > 0),
                Is.GreaterThan(CircuitRoster.Count / 2), "most rivals score in a week outside the human's draw");
            var week = CircuitSeason.Start(W).Draw.Select(p => opened.History(p)[CircuitSeason.WindowWeeks - 2]).OrderBy(p => p).ToList();
            Assert.That(week, Is.Not.EqualTo(new[] { 10, 10, 10, 10, 25, 25, 50, 100 }), "a void draw does not hand out the draw's points");
        }

        // Criterion 9
        [Test]
        public void Champion_FromTheBottom_ClimbsOnMonday_AndTheReportSaysSo()
        {
            var season = Played(W, true, true, true);
            int before = season.HumanPosition;
            var report = season.Advance(W + 1);
            Assert.That(report.ClosedWeek, Is.EqualTo(W));
            Assert.That(report.WeeksClosed, Is.EqualTo(1));
            Assert.That(report.OldPosition, Is.EqualTo(before));
            Assert.That(report.NewPosition, Is.EqualTo(season.HumanPosition));
            Assert.That(report.NewPosition, Is.LessThan(report.OldPosition));
            Assert.That(report.HumanPoints, Is.EqualTo(100));
            Assert.That(season.Week, Is.EqualTo(W + 1));
            Assert.That(season.HumanWins, Is.Zero);
            Assert.That(season.HumanOut, Is.False);
            Assert.That(season.Draw, Does.Contain(Human));
        }

        // Criterion 10
        [Test]
        public void AWin_LeavesTheWindowAfterFourMoreWeeks()
        {
            var season = Played(W, true, true, true);
            season.Advance(W + 1);
            for (int week = W + 2; week <= W + 4; week++)
            {
                season.Advance(week);
                Assert.That(season.Points(Human), Is.EqualTo(100), "week " + week);
            }
            season.Advance(W + 5);
            Assert.That(season.Points(Human), Is.Zero);
        }

        // Criterion 11
        [Test]
        public void SkippingTenWeeks_EqualsOpeningEachWithoutPlaying()
        {
            var jumped = Played(W, true, false);
            var stepped = Played(W, true, false);
            var report = jumped.Advance(W + 10);
            for (int week = W + 1; week <= W + 10; week++) stepped.Advance(week);
            Assert.That(jumped.Serialize(), Is.EqualTo(stepped.Serialize()));
            Assert.That(report.WeeksClosed, Is.EqualTo(10));
            Assert.That(report.HumanPoints, Is.EqualTo(25));
            Assert.That(jumped.Points(Human), Is.Zero);
        }

        [Test]
        public void TheClockGoingBack_ChangesNothing()
        {
            var season = Played(W, true);
            string saved = season.Serialize();
            Assert.That(season.Advance(W), Is.Null);
            Assert.That(season.Advance(W - 3), Is.Null);
            Assert.That(season.Serialize(), Is.EqualTo(saved));
        }

        // Criterion 12
        [Test]
        public void SaveAndLoad_MidTournament_KeepsEverything()
        {
            var season = Played(W, true);
            season.Advance(W + 1);
            season.RecordHumanMatch(true);
            var loaded = CircuitSeason.Parse(season.Serialize());
            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded.Serialize(), Is.EqualTo(season.Serialize()));
            Assert.That(loaded.Week, Is.EqualTo(W + 1));
            Assert.That(loaded.HumanWins, Is.EqualTo(1));
            Assert.That(loaded.NextOpponent, Is.EqualTo(season.NextOpponent));
            Assert.That(loaded.Draw, Is.EqualTo(season.Draw));
            Assert.That(loaded.HumanPosition, Is.EqualTo(season.HumanPosition));
            Assert.That(loaded.BestPosition, Is.EqualTo(season.BestPosition));
        }

        [Test]
        public void SaveAndLoad_KeepsAnEliminationAndATitle()
        {
            var out1 = Played(W, true, false, false);
            var loadedOut = CircuitSeason.Parse(out1.Serialize());
            Assert.That(loadedOut, Is.Not.Null);
            Assert.That(loadedOut.HumanOut, Is.True);
            Assert.That(loadedOut.NextOpponent, Is.EqualTo(-1));
            var champion = CircuitSeason.Parse(Played(W, true, true, true).Serialize());
            Assert.That(champion, Is.Not.Null);
            Assert.That(champion.HumanChampion, Is.True);
        }

        [Test]
        public void Load_RejectsAnythingThatIsNotAWholeSave()
        {
            string good = CircuitSeason.Start(W).Serialize();
            var parts = good.Split(':');
            Assert.That(parts.Length, Is.EqualTo(8));
            string With(int index, string value)
            {
                var copy = (string[])parts.Clone();
                copy[index] = value;
                return string.Join(":", copy);
            }
            Assert.That(CircuitSeason.Parse(good), Is.Not.Null);
            foreach (string bad in new[]
            {
                null, "", "garbage", good + ":0", good + "\0", "1" + good.Substring(1), "3" + good.Substring(1),
                With(1, "-5"), With(1, " 7"), With(1, "99999999999"), With(1, "999999999"),
                With(2, "4"), With(3, "3"), With(2, "3"), With(3, "2"),
                string.Join(":", parts[0], parts[1], "3", "1", parts[4], parts[5], parts[6], parts[7]),
                With(4, "0"), With(4, "25"),
                // A rematch used with no loss to repeat, more prize than round reached, and marks out of range.
                With(5, "1"), With(5, "2"), With(5, "x"), With(6, "1"), With(6, "5"), With(6, "-1"),
                With(7, parts[7].Substring(1)), With(7, parts[7] + "0"), With(7, "5" + parts[7].Substring(1)), With(7, "x" + parts[7].Substring(1))
            })
                Assert.That(CircuitSeason.Parse(bad), Is.Null, "accepted: " + (bad ?? "null"));
        }

        // Criterion 27
        [TestCase("")]
        [TestCase("W")]
        [TestCase("WW")]
        public void ALoss_LeavesOneRematch_OfTheSameRoundAndRival(string wins)
        {
            var season = Played(W, wins.Select(_ => true).ToArray());
            int rival = season.NextOpponent;
            long seed = season.MatchSeed;
            Assert.That(season.CanRematch, Is.False, "nothing to repeat yet");
            Assert.That(season.RecordHumanMatch(false), Is.EqualTo(CircuitMatchOutcome.Lost));
            Assert.That(season.CanRematch, Is.True);
            Assert.That(season.RematchUsed, Is.False);
            Assert.That(season.NextOpponent, Is.EqualTo(rival));
            Assert.That(season.HumanWins, Is.EqualTo(wins.Length), "the same round");
            Assert.That(season.MatchSeed, Is.Not.EqualTo(seed), "not the same match again");

            var lost = CircuitSeason.Parse(season.Serialize());
            Assert.That(lost.RecordHumanMatch(false), Is.EqualTo(CircuitMatchOutcome.Lost));
            Assert.That((lost.NextOpponent, lost.CanRematch, lost.RematchUsed), Is.EqualTo((-1, false, true)));

            var expected = wins.Length == 2 ? CircuitMatchOutcome.Champion : CircuitMatchOutcome.Advanced;
            Assert.That(season.RecordHumanMatch(true), Is.EqualTo(expected));
            Assert.That((season.HumanOut, season.CanRematch, season.RematchUsed), Is.EqualTo((false, false, true)));
        }

        [Test]
        public void ASecondLoss_InALaterRound_HasNoRematch()
        {
            var season = Played(W, false, true, false);
            Assert.That(season.HumanWins, Is.EqualTo(1));
            Assert.That((season.HumanOut, season.CanRematch, season.NextOpponent), Is.EqualTo((true, false, -1)));
            Assert.That(season.RecordHumanMatch(true), Is.EqualTo(CircuitMatchOutcome.None));
        }

        // Criterion 28
        [Test]
        public void OnMonday_ThereIsARematchAgain_AndTheOneLeftIsLost()
        {
            foreach (var results in new[] { new[] { false }, new[] { false, false }, new[] { false, true } })
            {
                var season = Played(W, results);
                season.Advance(W + 1);
                Assert.That((season.HumanOut, season.CanRematch, season.RematchUsed), Is.EqualTo((false, false, false)));
                season.RecordHumanMatch(false);
                Assert.That(season.CanRematch, Is.True);
            }
        }

        // Criterion 29
        [Test]
        public void WinningTheRematch_IsWorthTheSameAsWinningAtOnce()
        {
            var atOnce = Played(W, true, true);
            var second = Played(W, true, false, true);
            Assert.That(second.NextOpponent, Is.EqualTo(atOnce.NextOpponent));
            Assert.That(second.ProjectedPosition, Is.EqualTo(atOnce.ProjectedPosition));
            atOnce.Advance(W + 1);
            second.Advance(W + 1);
            for (int i = 0; i < CircuitRoster.Count; i++) Assert.That(second.History(i), Is.EqualTo(atOnce.History(i)), "player " + i);
        }

        // Criterion 30
        [TestCase("L")]
        [TestCase("LL")]
        [TestCase("LW")]
        [TestCase("WLW")]
        [TestCase("WWLW")]
        public void SaveAndLoad_KeepsTheRematchAndThePrize(string results)
        {
            foreach (bool paid in new[] { false, true })
            {
                var season = Played(W, results.Select(c => c == 'W').ToArray());
                if (paid) season.TakeCoins();
                var loaded = CircuitSeason.Parse(season.Serialize());
                Assert.That(loaded, Is.Not.Null);
                Assert.That((loaded.CanRematch, loaded.RematchUsed, loaded.NextOpponent, loaded.MatchSeed, loaded.CoinsDue), Is.EqualTo(
                    (season.CanRematch, season.RematchUsed, season.NextOpponent, season.MatchSeed, season.CoinsDue)));
                Assert.That(loaded.CoinsDue, paid ? Is.Zero : Is.GreaterThan(0));
            }
        }

        // Criterion 31
        [Test]
        public void TheSemiFinalAndTheFinal_ArePlayedWithABossPersona_AndTheQuarterFinalIsNot()
        {
            for (int week = W; week < W + 8; week++)
            {
                var season = CircuitSeason.Start(week);
                Assert.That(season.NextPersona, Is.EqualTo(RivalPersonaId.None), "quarter-final");
                for (int round = 1; round < CircuitSeason.Rounds; round++)
                {
                    season.RecordHumanMatch(true);
                    Assert.That(season.NextPersona, Is.Not.EqualTo(RivalPersonaId.None), "round " + round);
                    Assert.That(season.NextPersona, Is.EqualTo(CircuitRoster.Players[season.NextOpponent].Persona));
                }
                season.RecordHumanMatch(false);
                Assert.That(season.NextPersona, Is.EqualTo(CircuitRoster.Players[season.NextOpponent].Persona), "the rematch too");
                season.RecordHumanMatch(false);
                Assert.That(season.NextPersona, Is.EqualTo(RivalPersonaId.None), "nobody left");
            }
        }

        // Criterion 32
        [Test]
        public void RoundCoins_AreTheOnesOfTheSpec() =>
            Assert.That(CircuitSeason.RoundCoins, Is.EqualTo(new[] { 0, 10, 35, 75, 150 }));

        // Every week that can be played, paid after each match, after some of them or only at the end: the total is the round's.
        [Test]
        public void WhatAWeekPays_IsWhatTheRoundReachedIsWorth_HoweverItWasReached()
        {
            var weeks = new List<string>();
            void Grow(string played)
            {
                weeks.Add(played);
                if (Played(W, played.Select(c => c == 'W').ToArray()).NextOpponent < 0) return;
                Grow(played + "W");
                Grow(played + "L");
            }
            Grow("");
            Assert.That(weeks.Count, Is.GreaterThan(10));
            foreach (string week in weeks)
                for (int skipped = 0; skipped < 1 << week.Length; skipped++)
                {
                    var season = CircuitSeason.Start(W);
                    int paid = 0;
                    for (int i = 0; i < week.Length; i++)
                    {
                        season.RecordHumanMatch(week[i] == 'W');
                        if ((skipped >> i & 1) == 0) paid += season.TakeCoins();
                        season = CircuitSeason.Parse(season.Serialize());
                    }
                    paid += season.TakeCoins();
                    Assert.That(season.TakeCoins(), Is.Zero, week);
                    int reached = week.Length == 0 ? 0 : season.HumanWins + 1;
                    Assert.That(paid, Is.EqualTo(CircuitSeason.RoundCoins[reached]), week + " " + skipped);
                }
        }

        [Test]
        public void OnMonday_WhatWasNotPaidIsLost_AndTheNewWeekPaysAgain()
        {
            var season = Played(W, true);
            season.Advance(W + 1);
            Assert.That(season.CoinsDue, Is.Zero);
            season.RecordHumanMatch(false);
            Assert.That(season.TakeCoins(), Is.EqualTo(10));
        }

        // Criterion 13
        [Test]
        public void ProjectedPosition_IsWhereMondayPutsTheHuman()
        {
            foreach (var results in new[] { new bool[0], new[] { false }, new[] { true }, new[] { true, true, true } })
            {
                var season = Played(W, results);
                int projected = season.ProjectedPosition;
                Assert.That(season.Advance(W + 1).NewPosition, Is.EqualTo(projected), string.Join(",", results));
            }
        }

        [Test]
        public void BestPosition_NeverGetsWorse()
        {
            var season = Played(W, true, true, true);
            season.Advance(W + 1);
            int best = season.BestPosition;
            Assert.That(best, Is.EqualTo(season.HumanPosition));
            season.Advance(W + 6);
            Assert.That(season.HumanPosition, Is.GreaterThan(best));
            Assert.That(season.BestPosition, Is.EqualTo(best));
        }

        // Criterion 14
        [Test]
        public void OutsideTheDraw_TheStrongestRivalScoresMoreThanTheWeakest()
        {
            var rivals = CircuitRoster.Players.Where(p => !p.IsHuman).ToList();
            int strongest = rivals.OrderByDescending(p => p.Strength).First().Index;
            int weakest = rivals.OrderBy(p => p.Strength).First().Index;
            var season = CircuitSeason.Start(W);
            int strong = 0, weak = 0;
            for (int week = W + 4; week <= W + 200; week += 4)
            {
                season.Advance(week);
                strong += season.Points(strongest);
                weak += season.Points(weakest);
            }
            Assert.That(weak, Is.GreaterThanOrEqualTo(0));
            Assert.That(strong, Is.GreaterThan(weak * 2));
        }
    }
}
