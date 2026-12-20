using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Core.Tests
{
    public sealed class MatchResultActionsTests
    {
        private GameObject court;
        private RallyDirector director;
        private RallyHud hud;
        private VisualElement root;

        [SetUp]
        public void SetUp()
        {
            court = new GameObject("Result card fixture");
            court.SetActive(false);
            var app = court.AddComponent<AppBootstrap>();
            director = court.AddComponent<RallyDirector>();
            hud = court.AddComponent<RallyHud>();
            SetProperty(app.Host, "Clock", new SimClock(120, .65));
            root = new VisualElement();
            var header = new VisualElement { name = "boot-header" };
            root.Add(header);
            hud.Initialize(app, director, header);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(court);

        private void ShowFinishedMatch(bool reception = true, MatchScore match = null)
        {
            if (match == null)
            {
                match = new MatchScore(7, 2, PlayerId.Human);
                for (var i = 0; i < 7; i++) match.PointWon(PlayerId.Human);
            }
            SetProperty(director, "Match", match);
            SetProperty(director, "Rules", new PointRules(CourtDimensions.Standard(), .02f));
            SetProperty(director, "Phase", RallyPhase.MatchOver);
            SetProperty(director, "Active", true);
            hud.ReceptionPracticeMatch = reception ? match : null;
            hud.Refresh();
        }

        private static void SetProperty(object target, string name, object value) =>
            target.GetType().GetProperty(name).SetValue(target, value);

        private static FieldInfo Field(object target, string name) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

        private void QualifyForVolley()
        {
            var flow = court.AddComponent<FirstRunFlow>();
            Field(flow, "rally").SetValue(flow, director);
            Field(flow, "hud").SetValue(flow, hud);
            hud.MenuMatch = true;
            var tally = (MissedStrokeTally)Field(hud, "missedStrokes").GetValue(hud);
            for (int launch = 1; launch <= 3; launch++)
            {
                tally.BeginPoint(PlayerId.Human, 0);
                tally.Record(new ShotRecord { LaunchId = launch, Result = nameof(ShotResult.Failed) },
                    Opportunity.Volley, false, false);
                tally.EndPoint(PlayerId.Rival, PointEndCause.DoubleBounce, 0, null, launch, 0);
            }
            hud.Refresh();
        }

        [Test]
        public void MatchResultActionsRequireFullOpacityEveryTimeTheCardOpens()
        {
            ShowFinishedMatch();
            var card = root.Q("match-result-card");
            var menu = card.Q<Button>("match-result-menu");
            var rematch = card.Q<Button>("match-result-rematch");
            Assert.That(card.style.opacity.value, Is.Zero);
            Assert.That(menu.enabledInHierarchy, Is.False, "menu must ignore touches on the opening frame");
            Assert.That(rematch.enabledInHierarchy, Is.False);
            hud.Tick(RallyHud.ResultInSeconds / 2);
            Assert.That(card.style.opacity.value, Is.InRange(0f, .999f));
            Assert.That(menu.enabledInHierarchy, Is.False);
            hud.Refresh();
            hud.Tick(RallyHud.ResultInSeconds / 2);
            Assert.That(card.style.opacity.value, Is.EqualTo(1f));
            Assert.That(menu.enabledInHierarchy && rematch.enabledInHierarchy, Is.True);
            SetProperty(director, "Active", false);
            hud.Refresh();
            ShowFinishedMatch();
            Assert.That(menu.enabledInHierarchy, Is.False, "a second result starts locked again");
        }

        [TestCase(-1)]
        [TestCase(0)]
        public void ResultShareIsOnlyVisibleForACompletedPlayerMatchAndWaitsForTheCard(int stage)
        {
            var flow = court.AddComponent<FirstRunFlow>();
            typeof(FirstRunFlow).GetField("careerStage",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(flow, stage);
            Assert.That(root.Q<Button>("match-result-share"), Is.Null);
            hud.MenuMatch = true;
            bool recordsEnabled = PersonalRecords.Enabled;
            try
            {
                PersonalRecords.Enabled = false;
                ShowFinishedMatch();
            }
            finally { PersonalRecords.Enabled = recordsEnabled; }
            var share = root.Q<Button>("match-result-share");
            Assert.That(share, Is.Not.Null, "A completed player match can share its result card.");
            Assert.That(share.enabledInHierarchy, Is.False);
            hud.Tick(RallyHud.ResultInSeconds);
            Assert.That(share.enabledInHierarchy, Is.True);
            SetProperty(director, "Active", false);
            hud.Refresh();
            Assert.That(root.Q<Button>("match-result-share"), Is.Null);
        }

        [Test]
        public void SeriesResultShowsGamesWonAndTheScoreOfEachGame()
        {
            var match = MatchScore.ForFormat(MatchFormat.BestOfThree, PlayerId.Human);
            foreach (var winner in new[] { PlayerId.Human, PlayerId.Rival, PlayerId.Human })
            {
                match.BeginNextGame();
                for (var i = 0; i < 7; i++) match.PointWon(winner);
            }

            var language = Loc.Current;
            try
            {
                Loc.Current = Language.English;
                ShowFinishedMatch(match: match);
                Assert.That(root.Q<Label>("match-result-score").text, Is.EqualTo("2 – 1"));
                Assert.That(root.Q<Label>("match-result-format").text, Is.EqualTo("Games: 7–0 · 0–7 · 7–0"));
            }
            finally { Loc.Current = language; }
        }

        [TestCase("match-result-format")]
        [TestCase("match-result-share-notice")]
        public void OptionalResultLabelIsAbsentFromTheTreeWhenUnused(string labelName)
        {
            ShowFinishedMatch(reception: false);
            var card = root.Q("match-result-card");
            Assert.That(card.Q<Label>(labelName), Is.Null, $"The result card must not contain the unused {labelName} label.");
        }

        [Test]
        public void MatchResultNeverOffersReceptionOrVolleyPractice()
        {
            ShowFinishedMatch(reception: false);
            hud.Tick(RallyHud.ResultInSeconds);
            Assert.That(root.Q<Button>("match-result-practice-reception"), Is.Null);
            Assert.That(root.Q<Button>("match-result-practice-volley"), Is.Null);
            Assert.That(root.Q<Button>("match-result-menu").enabledInHierarchy, Is.True);
        }

        [TestCase(true, false, "reception")]
        [TestCase(false, true, "volley")]
        [TestCase(true, true, "reception")]
        public void EligiblePracticeActionWaitsForFullOpacity(bool reception, bool volley, string offer)
        {
            ShowFinishedMatch(reception);
            if (volley) QualifyForVolley();

            var card = root.Q("match-result-card");
            var button = card.Q<Button>("match-result-practice-" + offer);
            Assert.That(button, Is.Not.Null, "the eligible practice belongs to the result card");
            Assert.That(card.Q<Button>("match-result-practice-" + (reception ? "volley" : "reception")), Is.Null);

            Assert.That(button.enabledInHierarchy, Is.False);
            hud.Tick(RallyHud.ResultInSeconds / 2);
            Assert.That(button.enabledInHierarchy, Is.False);
            hud.Tick(RallyHud.ResultInSeconds / 2);
            Assert.That(card.style.opacity.value, Is.EqualTo(1f));
            Assert.That(button.enabledInHierarchy, Is.True);
        }

        [Test]
        public void IneligibleMatchKeepsTheOrdinaryResultActions()
        {
            ShowFinishedMatch(reception: false);
            hud.Tick(RallyHud.ResultInSeconds);
            Assert.That(root.Q<Button>("match-result-practice-reception"), Is.Null);
            Assert.That(root.Q<Button>("match-result-practice-volley"), Is.Null);
            Assert.That(root.Q<Button>("match-result-menu").enabledInHierarchy, Is.True);
        }
    }
}
