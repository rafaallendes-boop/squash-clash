using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Titan;

namespace SquashClash.Core.Tests.Titan
{
    public sealed class TitanRewardsTests
    {
        private static void AssertOnlyPoints(TitanSave save, Dictionary<PlayerAttribute, int> expected)
        {
            foreach (var axis in PlayerTraits.RadarAxes)
                Assert.That(save.Points(axis), Is.EqualTo(expected.TryGetValue(axis, out int p) ? p : 0), axis.ToString());
        }

        [Test]
        public void AMediumWinSevenFive_PaysWhatTheTableSays()
        {
            var save = new TitanSave();
            var reward = TitanRewards.ApplyMatch(save, new TitanMatchFacts(true, AiLevel.Medium, pointsPlayed: 12, pointsWon: 7));

            Assert.That(reward.Xp, Is.EqualTo(84));
            Assert.That(reward.Coins, Is.EqualTo(35));
            Assert.That(reward.LeveledUp, Is.False);
            Assert.That(new[] { save.Xp, save.Coins, save.Matches, save.Wins }, Is.EqualTo(new[] { 84, 35, 1, 1 }));
        }

        [TestCase(AiLevel.Easy, 74, 30)]
        [TestCase(AiLevel.Hard, 94, 40)]
        public void TheWinBonus_GrowsWithTheLevel(AiLevel level, int xp, int coins)
        {
            var reward = TitanRewards.ApplyMatch(new TitanSave(), new TitanMatchFacts(true, level, pointsPlayed: 12));
            Assert.That(reward.Xp, Is.EqualTo(xp));
            Assert.That(reward.Coins, Is.EqualTo(coins));
        }

        [Test]
        public void ALoss_StillPays_WhateverTheLevel()
        {
            var save = new TitanSave();
            var reward = TitanRewards.ApplyMatch(save, new TitanMatchFacts(false, AiLevel.Hard, pointsPlayed: 9));

            Assert.That(reward.Xp, Is.EqualTo(38));
            Assert.That(reward.Coins, Is.EqualTo(10));
            Assert.That(new[] { save.Matches, save.Wins }, Is.EqualTo(new[] { 1, 0 }));
        }

        [Test]
        public void OnlySixtyPointsCountTowardsXp()
        {
            var reward = TitanRewards.ApplyMatch(new TitanSave(), new TitanMatchFacts(false, AiLevel.Easy, pointsPlayed: 80));
            Assert.That(reward.Xp, Is.EqualTo(140));
        }

        [Test]
        public void EveryLevelGained_AddsFiftyCoins()
        {
            var save = new TitanSave { Xp = 99 };
            var reward = TitanRewards.ApplyMatch(save, new TitanMatchFacts(false, AiLevel.Easy, pointsPlayed: 60));

            // 99 + 140 = 239: level 2.
            Assert.That(new[] { reward.LevelBefore, reward.LevelAfter }, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(reward.LeveledUp, Is.True);
            Assert.That(reward.Coins, Is.EqualTo(60));

            var two = new TitanSave { Xp = 99 };
            var jump = TitanRewards.ApplyMatch(two, new TitanMatchFacts(true, AiLevel.Hard, pointsPlayed: 60));
            // 99 + 190 = 289: level 3.
            Assert.That(jump.LevelAfter, Is.EqualTo(3));
            Assert.That(jump.Coins, Is.EqualTo(40 + 100));
            Assert.That(two.Coins, Is.EqualTo(140));
        }

        private static IEnumerable<TestCaseData> Rows()
        {
            TestCaseData Row(string name, TitanMatchFacts facts, PlayerAttribute axis, int points) =>
                new TestCaseData(facts, axis, points).SetName("Match_" + name);
            yield return Row("PointsPlayed_Speed", new TitanMatchFacts(false, AiLevel.Easy, pointsPlayed: 80), PlayerAttribute.Speed, 80);
            yield return Row("LongestRally_Endurance", new TitanMatchFacts(false, AiLevel.Easy, longestRally: 9), PlayerAttribute.Endurance, 9);
            yield return Row("PointsWon_Power", new TitanMatchFacts(false, AiLevel.Easy, pointsWon: 7), PlayerAttribute.Power, 7);
            yield return Row("BoastWinners_Power", new TitanMatchFacts(false, AiLevel.Easy, boastWinners: 2), PlayerAttribute.Power, 6);
            yield return Row("Perfects_Control", new TitanMatchFacts(false, AiLevel.Easy, perfects: 4), PlayerAttribute.Control, 8);
            yield return Row("Volleys_Volley", new TitanMatchFacts(false, AiLevel.Easy, volleys: 3), PlayerAttribute.Volley, 6);
            yield return Row("Streak_Positioning", new TitanMatchFacts(false, AiLevel.Easy, pointStreak: 5), PlayerAttribute.Positioning, 10);
            yield return Row("Forehand", new TitanMatchFacts(false, AiLevel.Easy, forehandPoints: 3), PlayerAttribute.Forehand, 9);
            yield return Row("Backhand", new TitanMatchFacts(false, AiLevel.Easy, backhandPoints: 2), PlayerAttribute.Backhand, 6);
        }

        [TestCaseSource(nameof(Rows))]
        public void EachRowOfTheTable_MovesItsAttributeAndNoOther(TitanMatchFacts facts, PlayerAttribute axis, int points)
        {
            var save = new TitanSave();
            TitanRewards.ApplyMatch(save, facts);
            AssertOnlyPoints(save, new Dictionary<PlayerAttribute, int> { { axis, points } });
        }

        [Test]
        public void AVolleyDrill_PaysAndTrainsVolleyAndControl()
        {
            var save = new TitanSave();
            var reward = TitanRewards.ApplyDrill(save, "volley", 8, 5);

            Assert.That(reward.Xp, Is.EqualTo(26));
            Assert.That(reward.Coins, Is.EqualTo(2));
            Assert.That(new[] { save.Xp, save.Coins, save.Drills, save.Matches }, Is.EqualTo(new[] { 26, 2, 1, 0 }));
            AssertOnlyPoints(save, new Dictionary<PlayerAttribute, int> { { PlayerAttribute.Volley, 10 }, { PlayerAttribute.Control, 5 } });
        }

        [TestCase("drive", PlayerAttribute.Power, 4)]
        [TestCase("serve", PlayerAttribute.Positioning, 8)]
        public void TheOtherDrills_TrainTheirAttribute(string drill, PlayerAttribute axis, int points)
        {
            var save = new TitanSave();
            TitanRewards.ApplyDrill(save, drill, 8, 4);
            AssertOnlyPoints(save, new Dictionary<PlayerAttribute, int> { { axis, points }, { PlayerAttribute.Control, 4 } });
        }

        [Test]
        public void DrillLevelUps_PayTheSameBonus()
        {
            var reward = TitanRewards.ApplyDrill(new TitanSave { Xp = 90 }, "drive", 12, 4);
            Assert.That(reward.LevelAfter, Is.EqualTo(2));
            Assert.That(reward.Coins, Is.EqualTo(52));
        }

        [Test]
        public void SumsSaturate_InsteadOfWrapping()
        {
            var save = new TitanSave { Xp = int.MaxValue - 1, CoinsEarned = int.MaxValue - 1, Matches = int.MaxValue, Wins = int.MaxValue };
            TitanRewards.ApplyMatch(save, new TitanMatchFacts(true, AiLevel.Hard, int.MaxValue, int.MaxValue, int.MaxValue,
                int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue));

            Assert.That(new[] { save.Xp, save.CoinsEarned, save.Matches, save.Wins }, Is.All.EqualTo(int.MaxValue));
            foreach (var axis in PlayerTraits.RadarAxes)
                Assert.That(save.Points(axis), Is.EqualTo(int.MaxValue), axis.ToString());
        }

        // Spec 2026-12-22-circuito-temporada, §7.3: coins only, so a prize never trains, levels or counts as a match.
        [Test]
        public void ACircuitPrize_IsCoinsAndNothingElse()
        {
            var save = new TitanSave { Xp = 90, CoinsEarned = 20 };
            TitanRewards.ApplyCircuitPrize(save, 75);
            Assert.That(new[] { save.CoinsEarned, save.Xp, save.Matches, save.Wins }, Is.EqualTo(new[] { 95, 90, 0, 0 }));
            save.CoinsEarned = int.MaxValue - 1;
            TitanRewards.ApplyCircuitPrize(save, 75);
            Assert.That(save.CoinsEarned, Is.EqualTo(int.MaxValue));
        }

        [TestCase(16, 500, 1000)]
        [TestCase(3, 4, 100)]
        [TestCase(0, 0, 0)]
        [TestCase(int.MaxValue, int.MaxValue, 1000)]
        public void WelcomeXp_RecognisesWhatWasPlayed_UpToAThousand(int stages, int wins, int xp) =>
            Assert.That(TitanRewards.WelcomeXp(stages, wins), Is.EqualTo(xp));
    }
}
