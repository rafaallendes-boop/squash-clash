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
            Assert.That(CareerLadder.Stages.Count, Is.EqualTo(16));
            float last = 0;
            foreach (var stage in CareerLadder.Stages)
            {
                int n = stage.Number;
                Assert.That(stage.Chapter, Is.EqualTo(n <= 4 ? 1 : n <= 8 ? 2 : n <= 12 ? 3 : 4));
                Assert.That(stage.Court, Is.EqualTo(CourtThemes.ForStage(n - 1)));
                Assert.That(stage.IsBoss, Is.EqualTo(n == 4 || n == 8 || n == 12 || n == 16));
                Assert.That(stage.BestOfThree, Is.EqualTo(n == 16));
                Assert.That(stage.CrowdScale, Is.GreaterThan(last));
                Assert.That(stage.CrowdScale * .9f, Is.InRange(.51f, 1f));
                last = stage.CrowdScale;
            }
        }

        [TestCase(3, .925)]
        [TestCase(4, .85)]
        [TestCase(7, .90)]
        [TestCase(8, .80)]
        [TestCase(11, .8875)]
        [TestCase(12, .775)]
        [TestCase(15, .875)]
        [TestCase(16, .75)]
        public void BossAndMiniBossOnlyImproveAimAndPower(int number, double factor)
        {
            Assert.That(CareerLadder.Stages.Count, Is.GreaterThanOrEqualTo(number));
            var stage = CareerLadder.Stages[number - 1];
            var p = new RallyParams();
            var normal = RivalStyle.Difficulty(p, stage.Style, stage.Level);
            var boss = stage.Difficulty(p);
            Assert.That(boss.AimSigma, Is.EqualTo(normal.AimSigma * factor).Within(1e-12).And.LessThan(normal.AimSigma));
            Assert.That(boss.PowerSigma, Is.EqualTo(normal.PowerSigma * factor).Within(1e-12).And.LessThan(normal.PowerSigma));
            Assert.That(boss.PerceptionS, Is.EqualTo(normal.PerceptionS));
            Assert.That(boss.StanceSigma, Is.EqualTo(normal.StanceSigma));
            Assert.That(boss.TimingSigmaMs, Is.EqualTo(normal.TimingSigmaMs));
            Assert.That(boss.Temperature, Is.EqualTo(normal.Temperature));
            Assert.That(p.Hash, Is.EqualTo("188e3c238238"));
            foreach (var other in CareerLadder.Stages)
                if (other.Number % 4 == 1 || other.Number % 4 == 2)
                    Assert.That(other.Difficulty(p), Is.EqualTo(RivalStyle.Difficulty(p, other.Style, other.Level)));
        }

        [TestCase(1)]
        [TestCase(2)]
        public void BothOldFormatsKeepTheSameNextOpponentAndChampion(int version)
        {
            // #257's table (0 1 3 4 5 7 8 10 11 on eleven stages) followed by RAL-209's (spec 2026-12-21-camino-los-angeles-expansion, §4).
            int[] migrated = { 0, 1, 3, 4, 5, 7, 8, 15, 16 };
            for (int old = 0; old <= 8; old++)
            {
                string text = version == 1 ? "1:" + old : "2:" + new string('1', old).PadRight(8, '0');
                var ladder = CareerProgress.Decode(text);
                int won = migrated[old];
                Assert.That(ladder.Won, Is.EqualTo(won), text);
                Assert.That(ladder.Complete, Is.EqualTo(old == 8), text);
                Assert.That(ladder.NextStage, Is.EqualTo(old == 8 ? -1 : won), text);
                if (old < 8) ladder.Record(won, true);
                Assert.That(CareerProgress.Decode(CareerProgress.Encode(ladder)).Won, Is.EqualTo(old == 8 ? 16 : won + 1));
            }
        }

        [Test]
        public void SixteenStarsRoundTripWithoutRemigratingLossesOrReplays()
        {
            var ladder = new CareerLadder();
            for (int won = 0; won <= 16; won++)
            {
                string saved = CareerProgress.Encode(ladder);
                Assert.That(saved, Is.EqualTo(won == 0 ? "1:0" : "4:" + new string('1', won).PadRight(16, '0')));
                var restored = CareerProgress.Decode(saved);
                Assert.That(restored.Won, Is.EqualTo(won));
                if (won < 16) restored.Record(won, false);
                if (won > 0) restored.Record(won - 1, true);
                Assert.That(CareerProgress.Encode(restored), Is.EqualTo(saved));
                restored.Restart();
                Assert.That(CareerProgress.Encode(restored), Is.EqualTo("1:0"));
                if (won < 16) ladder.Record(won, true);
            }
            foreach (var bad in new[] { "1:9", "2:10100000", "2:1111x000", "2:3", "2:111111111", "2:1111111",
                "3:11111111", "3:10100000000", "3:11111x00000", "3:111111111111", "4:11111111111" })
                Assert.That(CareerProgress.Decode(bad).Won, Is.Zero, bad);
        }

        [TestCase(Language.Spanish)]
        [TestCase(Language.English)]
        public void ChileBossUsesApprovedNameCityAndQuote(Language language)
        {
            var previous = Loc.Current;
            try
            {
                Loc.Current = language;
                var poster = new CareerPresentation();
                poster.Show(CareerLadder.Stages[3], false, () => { });
                Assert.That(poster.View.Q<Label>("career-boss-name").text, Is.EqualTo("Santi Tongoy"));
                Assert.That(poster.View.Q<Label>("career-boss-info").text, Does.StartWith("Santiago · "));
                Assert.That(poster.View.Q<Label>("career-quote").text,
                    Is.EqualTo(language == Language.Spanish ? "Déjame la T, chico" : "Leave me the T, kid"));
            }
            finally { Loc.Current = previous; }
        }

        [TestCase(Language.Spanish)]
        [TestCase(Language.English)]
        public void MiniBossPostersLastTwoSecondsAndCanBeSkippedOnce(Language language)
        {
            var previous = Loc.Current;
            try
            {
                Loc.Current = language;
                var poster = new CareerPresentation();
                int launches = 0;
                foreach (int number in new[] { 3, 7, 11, 15 })
                {
                    var stage = CareerLadder.Stages[number - 1];
                    int before = launches;
                    poster.Show(stage, false, () => launches++);
                    poster.Tick(1.99f);
                    Assert.That(launches, Is.EqualTo(before));
                    poster.Tick(.01f);
                    Assert.That(launches, Is.EqualTo(before + 1));
                    poster.Show(stage, false, () => launches++);
                    Assert.That(stage.Chapter, Is.EqualTo(CareerLadder.Stages[number].Chapter));
                    Assert.That(CareerLadder.Stages[number].IsBoss, Is.True);
                    Assert.That(poster.View.Q<Label>("career-kicker").text,
                        Does.EndWith(language == Language.Spanish ? "Subjefe" : "Mini-boss"));
                    Assert.That(Loc.Has("career.quote." + number, language), Is.True);
                    Assert.That(poster.View.Q<Label>("career-quote").text, Is.EqualTo(Loc.Get("career.quote." + number)));
                    Assert.That(poster.View.Q<Label>("career-format").text, Is.EqualTo(stage.Event));
                    poster.Skip();
                    poster.Tick(5);
                    Assert.That(launches, Is.EqualTo(before + 2));
                }
            }
            finally { Loc.Current = previous; }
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

        [TestCase(8, "That lob won’t reach\nthe back wall.")]
        [TestCase(16, "Tonight,\nevery corner is mine.")]
        public void EnglishBossQuotesKeepTheLastPhraseTogether(int stage, string line)
        {
            Assert.That(Loc.Get("career.quote." + stage, Language.English), Is.EqualTo(line));
        }

        [Test]
        public void OnlyTheTrophyUsesTheNarrowChampionHeading()
        {
            var poster = new CareerPresentation();
            var title = poster.View.Q<Label>("career-boss-name");
            poster.Show(CareerLadder.Stages[15], true, () => { });
            Assert.That(title.ClassListContains("sc-career-champion"), Is.True);
            Assert.That(title.text, Is.EqualTo(CareerLadder.ChampionText));
            poster.Show(CareerLadder.Stages[3], false, () => { });
            Assert.That(title.ClassListContains("sc-career-champion"), Is.False);
        }

        [Test]
        public void FinalPosterBreaksAtThePauseAndCupAvoidsRepeatedPlaceNames()
        {
            var before = Loc.Current;
            try
            {
                Loc.Current = Language.Spanish;
                var poster = new CareerPresentation();
                Assert.That(CareerLadder.Stages.Count, Is.EqualTo(16));
                var stage = CareerLadder.Stages[15];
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
                    ? new[] { "Chile", "Sudamérica", "California", "Los Ángeles" }
                    : new[] { "Chile", "South America", "California", "Los Angeles" };
                int launches = 0;
                Assert.That(CareerLadder.Stages.Count, Is.EqualTo(16));
                foreach (int index in new[] { 3, 7, 11, 15 })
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
                poster.Show(CareerLadder.Stages[15], true, () => launches++);
                Assert.That(poster.View.Q("career-trophy"), Is.Not.Null);
                Assert.That(poster.View.Q<Label>("career-boss-name").text, Is.EqualTo(CareerLadder.ChampionText));
                poster.Skip();
                poster.Tick(5);
                Assert.That(launches, Is.EqualTo(5));
                poster.Show(CareerLadder.Stages[3], false, () => launches++);
                poster.Skip();
                poster.Skip();
                Assert.That(launches, Is.EqualTo(6));
                poster.Show(CareerLadder.Stages[3], false, () => launches++);
                poster.Cancel();
                poster.Tick(5);
                Assert.That(launches, Is.EqualTo(6));
            }
            finally { Loc.Current = before; }
        }
    }
}
