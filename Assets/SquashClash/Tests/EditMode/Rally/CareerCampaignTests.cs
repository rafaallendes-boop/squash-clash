using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using UnityEngine.UIElements;

namespace SquashClash.Core.Tests.Rally
{
    public sealed class CareerCampaignTests
    {
        [Test]
        public void ChaptersFollowTheCourtsWithIncreasingCrowdParticipation()
        {
            float last = 0;
            foreach (var stage in CareerLadder.Stages)
            {
                int n = stage.Number;
                Assert.That(stage.Chapter, Is.EqualTo(n <= 3 ? 1 : n <= 6 ? 2 : 3));
                Assert.That(stage.Court, Is.EqualTo(CourtThemes.ForStage(n - 1)));
                Assert.That(stage.IsBoss, Is.EqualTo(n == 3 || n == 6 || n == 8));
                Assert.That(stage.BestOfThree, Is.EqualTo(n == 8));
                Assert.That(stage.CrowdScale, Is.GreaterThan(last));
                Assert.That(stage.CrowdScale * .9f, Is.InRange(.51f, 1f));
                last = stage.CrowdScale;
            }
        }

        [TestCase(3, .85)]
        [TestCase(6, .80)]
        [TestCase(8, .75)]
        public void BossOnlyImprovesAimAndPower(int number, double factor)
        {
            var stage = CareerLadder.Stages[number - 1];
            var p = new RallyParams();
            var normal = RivalStyle.Difficulty(p, stage.Style, stage.Level);
            var boss = stage.Difficulty(p);
            Assert.That(boss.AimSigma, Is.EqualTo(normal.AimSigma * factor).And.LessThan(normal.AimSigma));
            Assert.That(boss.PowerSigma, Is.EqualTo(normal.PowerSigma * factor).And.LessThan(normal.PowerSigma));
            Assert.That(boss.PerceptionS, Is.EqualTo(normal.PerceptionS));
            Assert.That(boss.StanceSigma, Is.EqualTo(normal.StanceSigma));
            Assert.That(boss.TimingSigmaMs, Is.EqualTo(normal.TimingSigmaMs));
            Assert.That(boss.Temperature, Is.EqualTo(normal.Temperature));
            Assert.That(p.Hash, Is.EqualTo("188e3c238238"));
            foreach (var other in CareerLadder.Stages)
                if (!other.IsBoss)
                    Assert.That(other.Difficulty(p), Is.EqualTo(RivalStyle.Difficulty(p, other.Style, other.Level)));
        }

        [Test]
        public void EveryLegacyWinBecomesOneStarAndSurvivesTheNextSave()
        {
            for (int won = 0; won <= 8; won++)
            {
                var ladder = CareerProgress.Decode("1:" + won);
                Assert.That(ladder.Won, Is.EqualTo(won));
                string saved = CareerProgress.Encode(ladder);
                Assert.That(saved, Is.EqualTo(won == 0 ? "1:0" : "2:" + new string('1', won).PadRight(8, '0')));
                var restored = CareerProgress.Decode(saved);
                Assert.That(restored.Won, Is.EqualTo(won));
                if (won < 8) restored.Record(won, false);
                if (won > 0) restored.Record(won - 1, true);
                Assert.That(CareerProgress.Encode(restored), Is.EqualTo(saved));
                restored.Restart();
                Assert.That(CareerProgress.Encode(restored), Is.EqualTo("1:0"));
            }
            foreach (var bad in new[] { "2:10100000", "2:1111x000", "2:3", "2:111111111", "2:1111111", "3:11111111" })
                Assert.That(CareerProgress.Decode(bad).Won, Is.Zero);
        }

        private static void Game(MatchScore score, PlayerId winner)
        {
            for (int i = 0; i < 7; i++) Assert.That(score.PointWon(winner), Is.True);
        }

        [TestCase(PlayerId.Human)]
        [TestCase(PlayerId.Rival)]
        public void FinalRequiresTwoGamesAndKeepsTheDecidingScore(PlayerId winner)
        {
            var score = new MatchScore(7, 2, PlayerId.Human, true);
            Game(score, winner);
            Assert.That(score.Finished, Is.False);
            Assert.That(score.Winner, Is.Null);
            Assert.That(score.Box, Is.EqualTo(ServiceBox.Right));
            Assert.That(score.Server, Is.EqualTo(winner));
            Assert.That(score.Human + score.Rival, Is.Zero);
            Game(score, winner);
            Assert.That(score.Winner, Is.EqualTo(winner));
            Assert.That(score.HumanGames, Is.EqualTo(winner == PlayerId.Human ? 2 : 0));
            Assert.That(score.RivalGames, Is.EqualTo(winner == PlayerId.Rival ? 2 : 0));
            Assert.That(score.PointWon(winner), Is.False);
            Assert.That(score.PointsPlayed, Is.EqualTo(14));
            Assert.That(score.Human + score.Rival, Is.EqualTo(7));
        }

        [Test]
        public void SplitFinalUsesTheExistingMarginAndOnlyCallsRealMatchBalls()
        {
            var score = new MatchScore(7, 2, PlayerId.Human, true);
            for (int i = 0; i < 6; i++) score.PointWon(PlayerId.Human);
            Assert.That(score.MatchBall, Is.False);
            score.PointWon(PlayerId.Human);
            Game(score, PlayerId.Rival);
            for (int i = 0; i < 6; i++)
            {
                score.PointWon(PlayerId.Rival);
                score.PointWon(PlayerId.Human);
            }
            Assert.That(score.TiedAtTarget, Is.True);
            score.PointWon(PlayerId.Rival);
            Assert.That(score.MatchBall, Is.True);
            score.PointWon(PlayerId.Rival);
            Assert.That(score.Winner, Is.EqualTo(PlayerId.Rival));
            Assert.That(score.HumanGames, Is.EqualTo(1));
            Assert.That(score.RivalGames, Is.EqualTo(2));
            Assert.That(score.PointsPlayed, Is.EqualTo(28));
        }

        [Test]
        public void FinalPosterBreaksAtThePauseAndCupAvoidsRepeatedPlaceNames()
        {
            var before = Loc.Current;
            try
            {
                Loc.Current = Language.Spanish;
                var poster = new CareerPresentation();
                var stage = CareerLadder.Stages[7];
                poster.Show(stage, false, () => { });
                string line = poster.View.Q<Label>("career-quote").text;
                poster.Show(stage, true, () => { });
                Assert.That(new[] { line, poster.View.Q<Label>("career-kicker").text, poster.View.Q<Label>("career-quote").text },
                    Is.EqualTo(new[] { "Esta noche,\ncada rincón es mío.", Loc.Get("career.cup"), Loc.Get("career.final") }));
            }
            finally { Loc.Current = before; }
        }

        [TestCase(Language.Spanish)]
        [TestCase(Language.English)]
        public void PortraitShowsTheRivalAndCanOnlyLaunchOnce(Language language)
        {
            var before = Loc.Current;
            try
            {
                Loc.Current = language;
                var poster = new CareerPresentation();
                var chapters = language == Language.Spanish
                    ? new[] { "Chile", "Sudamérica", "Los Ángeles" }
                    : new[] { "Chile", "South America", "Los Angeles" };
                int launches = 0;
                foreach (int index in new[] { 2, 5, 7 })
                {
                    var stage = CareerLadder.Stages[index];
                    poster.Show(stage, false, () => launches++);
                    Assert.That(poster.View.Q("career-portrait"), Is.Not.Null);
                    string Text(string id) => poster.View.Q<Label>(id).text;
                    Assert.That(Text("career-boss-name"), Is.EqualTo(stage.Rival));
                    Assert.That(Text("career-boss-info"), Does.Contain(stage.City)
                        .And.Contain(RivalStyle.DisplayName(stage.Style)).And.Contain(CareerLadder.LevelName(stage.Level)));
                    Assert.That(Text("career-kicker"), Does.Contain(chapters[stage.Chapter - 1]));
                    Assert.That(Loc.Has("career.quote." + stage.Number, language), Is.True);
                    Assert.That(Text("career-quote"), Is.EqualTo(Loc.Get("career.quote." + stage.Number)));
                    Assert.That(Text("career-skip"), Is.EqualTo(language == Language.Spanish ? "Toca para saltar" : "Tap to skip"));
                    int previous = launches;
                    poster.Tick(3.9f);
                    Assert.That(launches, Is.EqualTo(previous));
                    poster.Tick(.11f);
                    poster.Skip();
                    Assert.That(launches, Is.EqualTo(previous + 1));
                }
                poster.Show(CareerLadder.Stages[7], true, () => launches++);
                Assert.That(poster.View.Q("career-trophy"), Is.Not.Null);
                Assert.That(poster.View.Q<Label>("career-boss-name").text, Is.EqualTo(CareerLadder.ChampionText));
                poster.Skip();
                poster.Tick(5);
                Assert.That(launches, Is.EqualTo(4));
                poster.Show(CareerLadder.Stages[2], false, () => launches++);
                poster.Skip();
                poster.Skip();
                Assert.That(launches, Is.EqualTo(5));
                poster.Show(CareerLadder.Stages[2], false, () => launches++);
                poster.Cancel();
                poster.Tick(5);
                Assert.That(launches, Is.EqualTo(5));
            }
            finally { Loc.Current = before; }
        }
    }
}
