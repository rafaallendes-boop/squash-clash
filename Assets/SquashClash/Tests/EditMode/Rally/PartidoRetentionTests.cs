using System;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;

namespace SquashClash.Core.Tests
{
    public sealed class PartidoRetentionTests
    {
        private static MatchScore NewMatch(string format)
        {
            var formats = typeof(MatchScore).Assembly.GetType("SquashClash.Core.Rally.MatchFormat");
            Assert.That(formats, Is.Not.Null, "The public match formats must be selectable.");
            var factory = typeof(MatchScore).GetMethod("ForFormat", BindingFlags.Public | BindingFlags.Static);
            Assert.That(factory, Is.Not.Null);
            return (MatchScore)factory.Invoke(null, new[] { Enum.Parse(formats, format), (object)PlayerId.Human });
        }

        [Test]
        public void SevenIsTheDefaultAndOnlyThreePublicFormatsExist()
        {
            var formats = typeof(MatchScore).Assembly.GetType("SquashClash.Core.Rally.MatchFormat");
            Assert.That(formats, Is.Not.Null);
            Assert.That(Enum.GetNames(formats), Is.EqualTo(new[] { "Seven", "Eleven", "BestOfThree" }));
            Assert.That(Enum.GetName(formats, Activator.CreateInstance(formats)), Is.EqualTo("Seven"));
            var score = NewMatch("Seven");
            Assert.That(score.Target, Is.EqualTo(7));
            Assert.That(score.Margin, Is.EqualTo(2));
        }

        [TestCase("Seven", 7)]
        [TestCase("Eleven", 11)]
        public void SingleGameNeedsTwoClearPoints(string format, int target)
        {
            var score = NewMatch(format);
            for (int i = 0; i < target - 1; i++)
            {
                score.PointWon(PlayerId.Human);
                score.PointWon(PlayerId.Rival);
            }
            score.PointWon(PlayerId.Rival);
            Assert.That(score.Finished, Is.False);
            score.PointWon(PlayerId.Rival);
            Assert.That(score.Winner, Is.EqualTo(PlayerId.Rival));
            Assert.That(score.Rival, Is.EqualTo(target + 1));
            Assert.That(score.PointWon(PlayerId.Human), Is.False);
        }

        [Test]
        public void BestOfThreeKeepsOneMatchThroughTheDecidingGame()
        {
            var score = NewMatch("BestOfThree");
            WinGame(score, PlayerId.Human);
            Assert.That(score.Finished, Is.False);
            Assert.That(score.Winner, Is.Null);
            Assert.That(score.Human, Is.EqualTo(7));
            BeginNextGame(score);
            Assert.That((score.Human, score.Rival), Is.EqualTo((0, 0)));
            Assert.That(score.Server, Is.EqualTo(PlayerId.Human));
            Assert.That(score.Box, Is.EqualTo(ServiceBox.Right));

            WinGame(score, PlayerId.Rival);
            Assert.That(score.Finished, Is.False);
            BeginNextGame(score);
            Assert.That(score.Server, Is.EqualTo(PlayerId.Rival));
            WinGame(score, PlayerId.Human);
            Assert.That(score.Winner, Is.EqualTo(PlayerId.Human));
            Assert.That(score.PointsPlayed, Is.EqualTo(21));
            Assert.That(score.GetType().GetProperty("HumanGames").GetValue(score), Is.EqualTo(2));
            Assert.That(score.GetType().GetProperty("RivalGames").GetValue(score), Is.EqualTo(1));
        }

        [Test]
        public void BestOfThreeEndsAfterTwoGamesInASweep()
        {
            var score = NewMatch("BestOfThree");
            WinGame(score, PlayerId.Rival);
            BeginNextGame(score);
            WinGame(score, PlayerId.Rival);
            Assert.That(score.Winner, Is.EqualTo(PlayerId.Rival));
            Assert.That(score.PointWon(PlayerId.Rival), Is.False);
        }

        [Test]
        public void DailyRivalDependsOnlyOnTheLocalCalendarDate()
        {
            var type = typeof(MatchScore).Assembly.GetType("SquashClash.Core.Rally.DailyChallenge");
            Assert.That(type, Is.Not.Null, "The daily fixture is generated on-device.");
            var factory = type.GetMethod("ForDate", BindingFlags.Public | BindingFlags.Static);
            Assert.That(factory, Is.Not.Null);
            object On(DateTime date) => factory.Invoke(null, new object[] { date });
            var day = new DateTime(2026, 12, 19, 0, 1, 0, DateTimeKind.Local);
            var morning = On(day);
            Assert.That(On(day.AddHours(23)), Is.EqualTo(morning));
            Assert.That(On(day.AddDays(1)), Is.Not.EqualTo(morning));
            Assert.That(type.GetProperty("Seed").GetValue(On(day.AddDays(1))),
                Is.Not.EqualTo(type.GetProperty("Seed").GetValue(morning)));
        }

        [TestCase(Language.Spanish, "Enviar comentarios", "Comentarios sobre Squash Titans")]
        [TestCase(Language.English, "Send feedback", "Squash Titans feedback")]
        public void FeedbackOpensOnlyALocalizedMailDraft(Language language, string button, string subject)
        {
            var before = Loc.Current;
            Loc.Current = language;
            try
            {
                Assert.That(Loc.Get("settings.feedback"), Is.EqualTo(button));
                var type = typeof(FirstRunFlow).Assembly.GetType("SquashClash.Runtime.Menu.FeedbackMail");
                Assert.That(type, Is.Not.Null);
                var uri = (string)type.GetProperty("DraftUrl").GetValue(null);
                Assert.That(uri, Does.StartWith("mailto:rafa.allendes@gmail.com?subject="));
                Assert.That(Uri.UnescapeDataString(uri), Does.Contain(subject).And.Contain("&body="));
                Assert.That(uri.Split('&'), Has.Length.EqualTo(2));
            }
            finally { Loc.Current = before; }
        }

        private static void WinGame(MatchScore score, PlayerId player)
        {
            for (int i = 0; i < 7; i++) Assert.That(score.PointWon(player), Is.True);
        }

        private static void BeginNextGame(MatchScore score)
        {
            var advance = typeof(MatchScore).GetMethod("BeginNextGame");
            Assert.That(advance, Is.Not.Null);
            Assert.That(advance.Invoke(score, null), Is.EqualTo(true));
        }
    }
}
