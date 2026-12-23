using System;
using NUnit.Framework;
using SquashClash.Core.Players;
using SquashClash.Core.Titan;

namespace SquashClash.Core.Tests.Titan
{
    public sealed class TitanSaveTests
    {
        [TestCase(0, 1)]
        [TestCase(99, 1)]
        [TestCase(100, 2)]
        [TestCase(239, 2)]
        [TestCase(240, 3)]
        [TestCase(int.MaxValue, 50)]
        public void Level_FollowsTheCurve(int xp, int level) => Assert.That(TitanLevel.Of(xp), Is.EqualTo(level));

        [Test]
        public void Level_StepsAndProgressInsideTheLevel()
        {
            Assert.That(TitanLevel.Step(1), Is.EqualTo(100));
            Assert.That(TitanLevel.Step(2), Is.EqualTo(140));
            Assert.That(TitanLevel.Into(0), Is.EqualTo(0));
            Assert.That(TitanLevel.Into(99), Is.EqualTo(99));
            Assert.That(TitanLevel.Into(100), Is.EqualTo(0));
            Assert.That(TitanLevel.Into(304), Is.EqualTo(64));
            // At the cap the plate stays full instead of counting XP nobody can spend.
            Assert.That(TitanLevel.Into(int.MaxValue), Is.EqualTo(TitanLevel.Step(TitanLevel.Max)));
        }

        [Test]
        public void Attributes_AreTheRadarAxesInItsOrder() =>
            Assert.That(TitanSave.Attributes, Is.EqualTo(PlayerTraits.RadarAxes));

        [Test]
        public void SerializeAndParse_KeepEverything()
        {
            var save = new TitanSave
            {
                Name = "Nico", Active = true, Look = TitanLook.Default.With(TitanSlot.Hair, "bun").With(TitanSlot.Shorts, "plum"),
                Xp = 304, CoinsEarned = 90, CoinsSpent = 20, Matches = 4, Wins = 3, Drills = 2
            };
            for (int i = 0; i < PlayerTraits.RadarAxes.Length; i++) save.AddPoints(PlayerTraits.RadarAxes[i], 10 + i);

            var back = TitanSave.Parse(save.Serialize(), out var state);

            Assert.That(state, Is.EqualTo(TitanSaveState.Ready));
            Assert.That(back, Is.Not.Null);
            Assert.That(back.Name, Is.EqualTo("Nico"));
            Assert.That(back.Active, Is.True);
            foreach (TitanSlot slot in Enum.GetValues(typeof(TitanSlot)))
                Assert.That(back.Look[slot], Is.EqualTo(save.Look[slot]), slot.ToString());
            Assert.That(new[] { back.Xp, back.CoinsEarned, back.CoinsSpent, back.Matches, back.Wins, back.Drills },
                Is.EqualTo(new[] { 304, 90, 20, 4, 3, 2 }));
            Assert.That(back.Coins, Is.EqualTo(70));
            Assert.That(back.Level, Is.EqualTo(3));
            for (int i = 0; i < PlayerTraits.RadarAxes.Length; i++)
                Assert.That(back.Points(PlayerTraits.RadarAxes[i]), Is.EqualTo(10 + i), PlayerTraits.RadarAxes[i].ToString());
        }

        [TestCase(null, TitanSaveState.None)]
        [TestCase("", TitanSaveState.None)]
        [TestCase("{", TitanSaveState.Broken)]
        [TestCase("hola", TitanSaveState.Broken)]
        [TestCase("{}", TitanSaveState.Broken)]
        [TestCase("{\"version\":0}", TitanSaveState.Broken)]
        [TestCase("{\"version\":3}", TitanSaveState.Newer)]
        public void Parse_WithoutAReadableSave_SaysWhy_AndGivesNone(string text, TitanSaveState expected)
        {
            var save = TitanSave.Parse(text, out var state);
            Assert.That(state, Is.EqualTo(expected));
            Assert.That(save, Is.Null);
        }

        [Test]
        public void Parse_RepairsUnknownPiecesAndNegativeValues()
        {
            const string text = "{\"version\":1,\"name\":\"\",\"look\":{\"hair\":\"mohawk\",\"shirt\":\"pink\"},\"xp\":-5,\"coinsEarned\":-1,"
                + "\"coinsSpent\":-9,\"matches\":-2,\"wins\":-3,\"drills\":-4,\"points\":[{\"id\":\"Speed\",\"value\":-7},{\"id\":\"Nope\",\"value\":3}]}";

            var save = TitanSave.Parse(text, out var state);

            Assert.That(state, Is.EqualTo(TitanSaveState.Ready));
            Assert.That(save, Is.Not.Null);
            Assert.That(save.Name, Is.Not.Empty);
            Assert.That(save.Look[TitanSlot.Hair], Is.EqualTo("quiff"));
            Assert.That(save.Look[TitanSlot.Shirt], Is.EqualTo("pink"));
            Assert.That(save.Look[TitanSlot.Skin], Is.EqualTo("tan"));
            Assert.That(new[] { save.Xp, save.CoinsEarned, save.CoinsSpent, save.Matches, save.Wins, save.Drills, save.Coins },
                Is.All.EqualTo(0));
            Assert.That(save.Points(PlayerAttribute.Speed), Is.EqualTo(0));
        }

        [Test]
        public void Rating_StartsAtForty_AndGrowsTowardsNinetyNineWithoutPassingIt()
        {
            var save = new TitanSave();
            Assert.That(save.Rating(PlayerAttribute.Speed), Is.EqualTo(40));
            save.AddPoints(PlayerAttribute.Speed, 400);
            Assert.That(save.Rating(PlayerAttribute.Speed), Is.EqualTo(69));
            int last = 69;
            foreach (int step in new[] { 1, 10, 400, 4000, 100000, int.MaxValue, int.MaxValue })
            {
                save.AddPoints(PlayerAttribute.Speed, step);
                Assert.That(save.Rating(PlayerAttribute.Speed), Is.GreaterThanOrEqualTo(last).And.LessThanOrEqualTo(98));
                last = save.Rating(PlayerAttribute.Speed);
            }
            Assert.That(save.Points(PlayerAttribute.Speed), Is.EqualTo(int.MaxValue));
            Assert.That(last, Is.EqualTo(98));
        }
    }
}
