using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace SquashClash.Core.Tests
{
    public sealed class MatchRetentionTests
    {
        [Test]
        public void SevenIsTheDefaultAndOnlyThreePublicFormatsExist()
        {
            Assert.That(Enum.GetNames(typeof(MatchFormat)), Is.EqualTo(new[] { "Seven", "Eleven", "BestOfThree" }));
            Assert.That(default(MatchFormat), Is.EqualTo(MatchFormat.Seven));
            var score = MatchScore.ForFormat(MatchFormat.Seven, PlayerId.Human);
            Assert.That(score.Target, Is.EqualTo(7));
            Assert.That(score.Margin, Is.EqualTo(2));
        }

        [Test]
        public void SavedFormatFallsBackToSevenForExistingInstallsOrAnUnknownValue()
        {
            bool existed = PlayerPrefs.HasKey(MatchSetup.FormatKey);
            int prior = PlayerPrefs.GetInt(MatchSetup.FormatKey);
            try
            {
                PlayerPrefs.DeleteKey(MatchSetup.FormatKey);
                Assert.That(MatchSetup.Format, Is.EqualTo(MatchFormat.Seven));
                MatchSetup.Format = MatchFormat.Eleven;
                Assert.That(MatchSetup.Format, Is.EqualTo(MatchFormat.Eleven));
                MatchSetup.Format = MatchFormat.BestOfThree;
                Assert.That(MatchSetup.Format, Is.EqualTo(MatchFormat.BestOfThree));
                PlayerPrefs.SetInt(MatchSetup.FormatKey, 3);
                Assert.That(MatchSetup.Format, Is.EqualTo(MatchFormat.Seven));
            }
            finally
            {
                if (existed) PlayerPrefs.SetInt(MatchSetup.FormatKey, prior);
                else PlayerPrefs.DeleteKey(MatchSetup.FormatKey);
                PlayerPrefs.Save();
            }
        }

        [TestCase(MatchFormat.Seven, 7)]
        [TestCase(MatchFormat.Eleven, 11)]
        public void SingleGameNeedsTwoClearPoints(MatchFormat format, int target)
        {
            var score = MatchScore.ForFormat(format, PlayerId.Human);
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
            var score = MatchScore.ForFormat(MatchFormat.BestOfThree, PlayerId.Human);
            WinGame(score, PlayerId.Human);
            Assert.That(score.Finished, Is.False);
            Assert.That(score.Winner, Is.Null);
            Assert.That(score.Human, Is.EqualTo(7));
            Assert.That(score.PointWon(PlayerId.Human), Is.False,
                "The final game score stays on screen through the existing point-end pause.");
            Assert.That(score.BeginNextGame(), Is.True);
            Assert.That((score.Human, score.Rival), Is.EqualTo((0, 0)));
            Assert.That(score.Server, Is.EqualTo(PlayerId.Human));
            Assert.That(score.Box, Is.EqualTo(ServiceBox.Right));

            WinGame(score, PlayerId.Rival);
            Assert.That(score.Finished, Is.False);
            Assert.That(score.BeginNextGame(), Is.True);
            Assert.That(score.Server, Is.EqualTo(PlayerId.Rival));
            WinGame(score, PlayerId.Human);
            Assert.That(score.Winner, Is.EqualTo(PlayerId.Human));
            Assert.That(score.PointsPlayed, Is.EqualTo(21));
            Assert.That((score.HumanGames, score.RivalGames), Is.EqualTo((2, 1)));
            Assert.That(score.CompletedGames, Is.EqualTo(new[] { (7, 0), (0, 7), (7, 0) }));
        }

        [Test]
        public void BestOfThreeEndsAfterTwoGamesInASweep()
        {
            var score = MatchScore.ForFormat(MatchFormat.BestOfThree, PlayerId.Human);
            WinGame(score, PlayerId.Rival);
            Assert.That(score.BeginNextGame(), Is.True);
            WinGame(score, PlayerId.Rival);
            Assert.That(score.Winner, Is.EqualTo(PlayerId.Rival));
            Assert.That(score.PointWon(PlayerId.Rival), Is.False);
        }

        [Test]
        public void DailyRivalDependsOnlyOnTheLocalCalendarDate()
        {
            var day = new DateTime(2026, 12, 19, 0, 1, 0, DateTimeKind.Local);
            var morning = DailyChallenge.ForDate(day);
            var evening = DailyChallenge.ForDate(day.AddHours(23));
            var tomorrow = DailyChallenge.ForDate(day.AddDays(1));
            Assert.That((evening.Date, evening.Seed, evening.Level, evening.Style),
                Is.EqualTo((morning.Date, morning.Seed, morning.Level, morning.Style)));
            Assert.That(tomorrow.Seed, Is.Not.EqualTo(morning.Seed));
        }

        [Test]
        public void LaunchingAnExpiredDailySelectionReturnsToTheCurrentPreview()
        {
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            var court = new GameObject("Pending daily match fixture");
            court.SetActive(false);
            bool hadHistory = PlayerPrefs.HasKey(FirstRunFlow.ReceivingPracticeSeenKey);
            try
            {
                var app = court.AddComponent<AppBootstrap>();
                var flow = court.AddComponent<FirstRunFlow>();
                var rally = court.AddComponent<RallyDirector>();
                var hud = court.AddComponent<RallyHud>();
                var clock = new SimClock(120, .65) { Paused = true };
                app.Host.GetType().GetProperty("Clock").SetValue(app.Host, clock);
                typeof(FirstRunFlow).GetField("app", fields).SetValue(flow, app);
                typeof(FirstRunFlow).GetField("rally", fields).SetValue(flow, rally);
                typeof(FirstRunFlow).GetField("hud", fields).SetValue(flow, hud);
                typeof(FirstRunFlow).GetProperty("Screen").SetValue(flow, FirstRunScreen.Player);
                var dateLabel = new Label();
                var rivalLabel = new Label();
                typeof(FirstRunFlow).GetField("dailyDate", fields).SetValue(flow, dateLabel);
                typeof(FirstRunFlow).GetField("dailyRival", fields).SetValue(flow, rivalLabel);
                var today = DailyChallenge.ForDate(DateTime.Today);
                var yesterday = DailyChallenge.ForDate(today.Date.AddDays(-1));

                typeof(FirstRunFlow).GetMethod("LaunchMatch", fields)
                    .Invoke(flow, new object[] { false, -1, null, yesterday });

                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Daily));
                Assert.That(dateLabel.text, Is.EqualTo(today.DateLabel));
                Assert.That(rivalLabel.text, Is.EqualTo(Loc.Format("daily.rival",
                    RivalStyle.DisplayName(today.Style), CareerLadder.LevelName(today.Level))));
                Assert.That(flow.DailyPlaying, Is.Null);
                Assert.That(clock.Paused, Is.True);
            }
            finally
            {
                if (!hadHistory) PlayerPrefs.DeleteKey(FirstRunFlow.ReceivingPracticeSeenKey);
                Object.DestroyImmediate(court);
            }
        }

        [TestCase(Language.Spanish, MatchFormat.Seven, "Partido a 7, con 2 de ventaja.")]
        [TestCase(Language.Spanish, MatchFormat.Eleven, "Partido a 11, con 2 de ventaja.")]
        [TestCase(Language.Spanish, MatchFormat.BestOfThree, "Mejor de 3 games a 7, con 2 de ventaja por game.")]
        [TestCase(Language.English, MatchFormat.Seven, "First to 7, win by 2.")]
        [TestCase(Language.English, MatchFormat.Eleven, "First to 11, win by 2.")]
        [TestCase(Language.English, MatchFormat.BestOfThree, "Best of 3 games to 7, win each game by 2.")]
        public void HowToPlayDescribesTheSavedMatchFormat(Language language, MatchFormat format, string rules)
        {
            const BindingFlags members = BindingFlags.Instance | BindingFlags.NonPublic;
            var court = new GameObject("How to Play fixture");
            court.SetActive(false);
            var previousLanguage = Loc.Current;
            bool hadFormat = PlayerPrefs.HasKey(MatchSetup.FormatKey);
            int previousFormat = PlayerPrefs.GetInt(MatchSetup.FormatKey);
            try
            {
                Loc.Current = language;
                MatchSetup.Format = format;
                var flow = court.AddComponent<FirstRunFlow>();
                var rally = court.AddComponent<RallyDirector>();
                typeof(FirstRunFlow).GetField("rally", members).SetValue(flow, rally);
                var body = (string)typeof(FirstRunFlow).GetMethod("StepBody", members)
                    .Invoke(flow, new object[] { FirstRunFlow.TutorialSteps });
                Assert.That(body, Does.EndWith(rules));
            }
            finally
            {
                Loc.Current = previousLanguage;
                if (hadFormat) PlayerPrefs.SetInt(MatchSetup.FormatKey, previousFormat);
                else PlayerPrefs.DeleteKey(MatchSetup.FormatKey);
                PlayerPrefs.Save();
                Object.DestroyImmediate(court);
            }
        }

        [TestCase(Language.Spanish, "Enviar comentarios", "Comentarios sobre Squash Titans")]
        [TestCase(Language.English, "Send feedback", "Squash Titans feedback")]
        public void FeedbackOpensOnlyALocalizedMailDraft(Language language, string button, string subject)
        {
            var before = Loc.Current;
            var previousOpener = StoreLinks.BrowserOpenOverride;
            var opened = new List<string>();
            try
            {
                Loc.Current = language;
                StoreLinks.BrowserOpenOverride = opened.Add;
                Assert.That(Loc.Get("settings.feedback"), Is.EqualTo(button));
                var uri = FeedbackMail.DraftUrl;
                Assert.That(uri, Does.StartWith("mailto:rafa.allendes@gmail.com?subject="));
                Assert.That(Uri.UnescapeDataString(uri), Does.Contain(subject).And.Contain("&body="));
                Assert.That(uri.Split('&'), Has.Length.EqualTo(2));

                StoreLinks.OpenFeedbackDraft();
                Assert.That(opened, Is.EqualTo(new[] { uri }));
            }
            finally
            {
                StoreLinks.BrowserOpenOverride = previousOpener;
                Loc.Current = before;
            }
        }

        private static void WinGame(MatchScore score, PlayerId player)
        {
            for (int i = 0; i < 7; i++) Assert.That(score.PointWon(player), Is.True);
        }
    }
}
