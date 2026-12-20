using System;
using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZMatchRetentionTests : ZFirstRunFixture
    {
        private DateTime date;
        private bool hadFormat;
        private int previousFormat;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            hadFormat = PlayerPrefs.HasKey(MatchSetup.FormatKey);
            previousFormat = PlayerPrefs.GetInt(MatchSetup.FormatKey);
            PlayerPrefs.DeleteKey(MatchSetup.FormatKey);
            yield return Boot(true);
            date = new DateTime(2026, 12, 19);
            flow.DailyLocalDate = () => date;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            try { yield return Shutdown(); }
            finally
            {
                if (hadFormat) PlayerPrefs.SetInt(MatchSetup.FormatKey, previousFormat);
                else PlayerPrefs.DeleteKey(MatchSetup.FormatKey);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator MidnightDuringGuidedPracticeReturnsToTheNewChallengeBeforeThePlayerPicker()
        {
            PlayerPrefs.SetInt(ZGuidedRallyDriver.Key, 0);
            PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
            OpenDaily();
            Click("daily-play");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.GuidedRally));
            date = date.AddDays(1);
            Click(ZGuidedRallyDriver.Skip);
            yield return null;

            AssertDailyPreview();
            Click("daily-play");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
            Click("picker-confirm");
            AssertDailyMatch(DailyChallenge.ForDate(date));
        }

        [UnityTest]
        public IEnumerator LocalDateMovingBackDuringTheFirstPickerRequiresConfirmingTheCurrentChallenge()
        {
            PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
            OpenDaily();
            Click("daily-play");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
            long launch = app.Host.LaunchId;
            date = date.AddDays(-1);
            Click("picker-confirm");
            yield return null;

            AssertDailyPreview();
            Assert.That(app.Host.LaunchId, Is.EqualTo(launch), "the first serve did not launch");
            Click("daily-play");
            AssertDailyMatch(DailyChallenge.ForDate(date));
        }

        [UnityTest]
        public IEnumerator DailyRematchKeepsTheOriginalDateLevelStyleAndSeed()
        {
            MatchSetup.Format = MatchFormat.BestOfThree;
            OpenDaily();
            Click("daily-play");
            var original = DailyChallenge.ForDate(date);
            AssertDailyMatch(original);
            date = date.AddDays(1);
            WinCurrentGame(PlayerId.Human);
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 30), Is.True);
            hud.Tick(RallyHud.ResultInSeconds);
            yield return null;
            Assert.That(Find<Label>("match-result-format").text, Is.EqualTo(Loc.Format("daily.result", original.DateLabel)));
            Assert.That(Shown(Find<Button>("match-result-share")), Is.True);
            Click("match-result-rematch");
            AssertDailyMatch(original);
            Assert.That(rally.Match.PointsPlayed, Is.Zero);
        }

        [UnityTest]
        public IEnumerator SavedFormatsReachTheCourtAndASeriesRematchKeepsItsFormat()
        {
            foreach (var (format, target, gamesToWin) in new[]
            {
                (MatchFormat.Seven, 7, 1), (MatchFormat.Eleven, 11, 1), (MatchFormat.BestOfThree, 7, 2)
            })
            {
                MatchSetup.Show = true;
                Click("menu-play");
                Click("match-setup-format-" + (int)format);
                Click("match-setup-play");
                Assert.That(MatchSetup.Format, Is.EqualTo(format));
                Assert.That((rally.Match.Target, rally.Match.GamesToWin), Is.EqualTo((target, gamesToWin)));
                if (format != MatchFormat.BestOfThree) flow.OpenMenu();
            }

            WinCurrentGame(PlayerId.Human);
            Assert.That(Drive(() => rally.Match.Human == 0 && rally.Match.HumanGames == 1, 30), Is.True);
            Assert.That(rally.Phase, Is.Not.EqualTo(RallyPhase.MatchOver));
            Assert.That(root.Q<Button>("match-result-share"), Is.Null, "the first game does not show a result card");
            WinCurrentGame(PlayerId.Human);
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 30), Is.True);
            hud.Tick(RallyHud.ResultInSeconds);
            yield return null;
            Assert.That(Find<Label>("match-result-score").text, Is.EqualTo("2 – 0"));
            Assert.That(Find<Label>("match-result-format").text, Is.EqualTo(Loc.Format("result.games", "7–0 · 7–0")));
            Assert.That(Shown(Find<Button>("match-result-share")), Is.True);

            MatchSetup.Format = MatchFormat.Eleven;
            Click("match-result-rematch");
            Assert.That((rally.Match.Target, rally.Match.GamesToWin, rally.Match.PointsPlayed), Is.EqualTo((7, 2, 0)));
        }

        private void OpenDaily()
        {
            Click("menu-daily");
            AssertDailyPreview();
        }

        private void AssertDailyPreview()
        {
            var current = DailyChallenge.ForDate(date);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Daily));
            Assert.That(rally.Active, Is.False);
            Assert.That(flow.DailyPlaying, Is.Null);
            Assert.That(app.Clock.Paused, Is.True);
            Assert.That(Find<Label>("daily-date").text, Is.EqualTo(current.DateLabel));
            Assert.That(Find<Label>("daily-rival").text, Is.EqualTo(Loc.Format("daily.rival",
                RivalStyle.DisplayName(current.Style), CareerLadder.LevelName(current.Level))));
        }

        private void AssertDailyMatch(DailyChallenge daily)
        {
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Assert.That(flow.DailyPlaying?.Date, Is.EqualTo(daily.Date));
            Assert.That((rally.MatchSeed, rally.Level, rally.Style), Is.EqualTo((daily.Seed, daily.Level, daily.Style)));
            Assert.That((rally.Match.Target, rally.Match.GamesToWin), Is.EqualTo((7, 1)));
        }

        private void WinCurrentGame(PlayerId winner)
        {
            for (int i = 0; i < rally.Match.Target; i++) Assert.That(rally.Match.PointWon(winner), Is.True);
        }
    }
}
