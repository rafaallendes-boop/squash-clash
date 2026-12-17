using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZReviewPromptTests : ZFirstRunFixture
    {
        private const string ProgressKey = "sc.review.progress";
        private const string TestVersion = "review-tests";
        private DateTimeOffset now;
        private string savedProgress;
        private Requester requester;
        private int metricsStart;

        private sealed class Requester : IStoreReviewRequester
        {
            public int Requests;
            public Action OnRequest;
            public bool Available = true;

            public bool Request()
            {
                Requests++;
                OnRequest?.Invoke();
                return Available;
            }
        }

        [Serializable]
        private sealed class Line
        {
            public string kind, payload;
        }

        [UnitySetUp]
        public IEnumerator Setup()
        {
            savedProgress = PlayerPrefs.HasKey(ProgressKey) ? PlayerPrefs.GetString(ProgressKey) : null;
            PlayerPrefs.DeleteKey(ProgressKey);
            now = new DateTimeOffset(2026, 12, 11, 23, 59, 0, TimeSpan.FromHours(-3));
            yield return Boot(true);
            rally.SetNewServe(false);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            requester = new Requester();
            metricsStart = File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            try { yield return Shutdown(); }
            finally
            {
                if (savedProgress == null) PlayerPrefs.DeleteKey(ProgressKey);
                else PlayerPrefs.SetString(ProgressKey, savedProgress);
                PlayerPrefs.Save();
            }
        }

        private void Attach(bool development = false, string version = TestVersion)
        {
            var field = typeof(RallyHud).GetField("reviewPrompt", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "the match result has an injectable review caller");
            field.SetValue(hud, Activator.CreateInstance(field.FieldType, requester, development, version,
                (Func<DateTimeOffset>)(() => now), app.UserEvents));
        }

        private void Finish(PlayerId winner)
        {
            Assert.That(rally.Match, Is.Not.Null);
            for (int i = 0; i < rally.Match.Target; i++) rally.Match.PointWon(winner);
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 60), Is.True, "the match must finish");
            Assert.That(rally.Match.Winner, Is.EqualTo(winner));
            Refresh();
        }

        private IEnumerator SettleResult()
        {
            for (int i = 0; i < 30; i++)
            {
                hud.Tick(.1f);
                Refresh();
                if (i % 5 == 0) yield return null;
            }
        }

        private void SeedEngagement()
        {
            PlayerPrefs.SetString(ProgressKey,
                "{\"completedMatches\":2,\"firstMatchDay\":\"2026-12-10\",\"playedOnMultipleDays\":true}");
        }

        private string[] ReviewEvents() => File.ReadAllLines(app.Metrics.CurrentFilePath).Skip(metricsStart)
            .Select(JsonUtility.FromJson<Line>).Where(line => line.kind == "review-prompt").Select(line => line.payload).ToArray();

        [UnityTest]
        public IEnumerator CorruptSavedProgress_FallsBackToEmptyHistory_WithoutBreakingTheHud()
        {
            PlayerPrefs.SetString(ProgressKey, "{not json");
            Assert.DoesNotThrow(() => Attach(), "a corrupt history must not break the caller");
            Click("menu-play");
            Finish(PlayerId.Human);
            yield return SettleResult();
            Assert.That(requester.Requests, Is.Zero, "an empty history is not engaged yet");
            Assert.That(PlayerPrefs.GetString(ProgressKey), Does.Contain("\"completedMatches\":1"), "counting restarts from zero");
        }

        [UnityTest]
        public IEnumerator EligibleWinWaitsForVisibleCardAndRequestsOnlyOnce()
        {
            Attach();
            requester.OnRequest = () =>
            {
                var card = Find("match-result-card");
                Assert.That(Shown(card), Is.True, "the card is visible at the request");
                Assert.That(card.resolvedStyle.opacity, Is.EqualTo(1f).Within(.001f), "the card has finished entering");
            };

            Click("menu-play");
            Finish(PlayerId.Rival);
            yield return SettleResult();
            Click("match-result-rematch");
            Finish(PlayerId.Human);
            yield return SettleResult();
            Assert.That(requester.Requests, Is.Zero, "two complete matches on one day");

            now = now.AddMinutes(2);
            Click("match-result-rematch");
            Finish(PlayerId.Human);
            Assert.That(requester.Requests, Is.Zero, "the opening frame must not request a review");
            yield return SettleResult();
            Assert.That(requester.Requests, Is.EqualTo(1), "the third match is a win on the second local day");
            Assert.That(ReviewEvents(), Is.EqualTo(new[] { "{}" }));

            Attach(); // Read the saved history through a new caller.
            Click("match-result-rematch");
            Finish(PlayerId.Human);
            yield return SettleResult();
            Assert.That(requester.Requests, Is.EqualTo(1), "a subsequent win on the same version must not request again");
            Assert.That(ReviewEvents(), Has.Length.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator EligibleDefeatDoesNotRequest()
        {
            SeedEngagement();
            Attach();
            Click("menu-play");
            Finish(PlayerId.Rival);
            yield return SettleResult();
            Assert.That(requester.Requests, Is.Zero);
            Assert.That(ReviewEvents(), Is.Empty);
            StringAssert.Contains("\"completedMatches\":3", PlayerPrefs.GetString(ProgressKey), "the defeat still counts");
        }

        [UnityTest]
        public IEnumerator DemoAtAnyPointDisqualifiesTheMatch()
        {
            SeedEngagement();
            Attach();
            Click("menu-play");
            hud.ToggleDemo();
            hud.ToggleDemo();
            Finish(PlayerId.Human);
            yield return SettleResult();
            Assert.That(requester.Requests, Is.Zero);
            Assert.That(ReviewEvents(), Is.Empty);
            StringAssert.Contains("\"completedMatches\":2", PlayerPrefs.GetString(ProgressKey));
        }

        [UnityTest]
        public IEnumerator TutorialAndPracticeDoNotRequestOrCount()
        {
            SeedEngagement();
            string originalProgress = PlayerPrefs.GetString(ProgressKey);
            Attach();
            Click("menu-howto");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Tutorial));
            Click("tutorial-skip");
            yield return SettleResult();

            flow.ClosePractice();
            Assert.That(rally.StartMode(), Is.True);
            Assert.That(rally.Match, Is.Null, "the practice rally has no match");
            Refresh();
            yield return SettleResult();

            Assert.That(requester.Requests, Is.Zero);
            Assert.That(ReviewEvents(), Is.Empty);
            Assert.That(PlayerPrefs.GetString(ProgressKey), Is.EqualTo(originalProgress));
        }

        [UnityTest]
        public IEnumerator DevelopmentLogsEligibilityWithoutRequesting()
        {
            SeedEngagement();
            Attach(development: true);
            Click("menu-play");
            bool loggedEligibility = false;
            Application.LogCallback observe = (message, _, kind) =>
            {
                if (kind == LogType.Log && message == "[ReviewPrompt] DEV: eligible=True") loggedEligibility = true;
            };
            Application.logMessageReceived += observe;
            try
            {
                Finish(PlayerId.Human);
                yield return SettleResult();
            }
            finally { Application.logMessageReceived -= observe; }
            Assert.That(loggedEligibility, Is.True, "DEV logs the decision an eligible win would make");
            Assert.That(requester.Requests, Is.Zero);
            Assert.That(ReviewEvents(), Is.Empty);
            Assert.That(PlayerPrefs.GetString(ProgressKey), Does.Not.Contain(TestVersion));
        }

        [UnityTest]
        public IEnumerator LeavingTheResultCancelsThePendingRequest()
        {
            SeedEngagement();
            Attach();
            Click("menu-play");
            Finish(PlayerId.Human);
            hud.Tick(RallyHud.ResultInSeconds);
            Click("match-result-rematch");
            yield return SettleResult();
            Assert.That(rally.Phase, Is.Not.EqualTo(RallyPhase.MatchOver));
            Assert.That(requester.Requests, Is.Zero);
            Assert.That(ReviewEvents(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ClearingRecordsKeepsReviewHistory()
        {
            SeedEngagement();
            Attach();
            Click("menu-play");
            Finish(PlayerId.Human);
            yield return SettleResult();
            Assert.That(requester.Requests, Is.EqualTo(1));
            string history = PlayerPrefs.GetString(ProgressKey);
            PersonalRecords.Clear();
            Assert.That(PlayerPrefs.GetString(ProgressKey), Is.EqualTo(history));
        }

        [UnityTest]
        public IEnumerator UnavailableApiWritesNoRequestEvent()
        {
            SeedEngagement();
            Attach();
            requester.Available = false;
            Click("menu-play");
            Finish(PlayerId.Human);
            yield return SettleResult();
            Assert.That(requester.Requests, Is.EqualTo(1));
            Assert.That(ReviewEvents(), Is.Empty);
            Assert.That(PlayerPrefs.GetString(ProgressKey), Does.Not.Contain(TestVersion));
        }
    }
}
