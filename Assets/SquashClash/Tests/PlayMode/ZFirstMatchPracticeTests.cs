using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZFirstMatchPracticeTests : ZFirstRunFixture
    {
        internal const string CompletedKey = "sc.firstRun.receivingPracticeSeen";
        internal const string PracticeButton = "match-result-practice-reception";
        internal const string PlayAgainButton = "drill-end-play";
        private bool hadCompleted;
        private int previousCompleted;
        private PlayerId? server;
        private int missed;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            server = null;
            missed = 0;
            hadCompleted = PlayerPrefs.HasKey(CompletedKey);
            previousCompleted = PlayerPrefs.GetInt(CompletedKey);
            PlayerPrefs.DeleteKey(CompletedKey);
            yield return Boot(true, (int)AiLevel.Medium);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
            rally.StyleOverride = RivalStyleId.Fondista;
            rally.RallyStarted += ObserveServer;
            rally.PointEnded += ObserveReturn;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (rally != null)
            {
                rally.RallyStarted -= ObserveServer;
                rally.PointEnded -= ObserveReturn;
            }
            yield return Shutdown();
            if (hadCompleted)
                PlayerPrefs.SetInt(CompletedKey, previousCompleted);
            else
                PlayerPrefs.DeleteKey(CompletedKey);
            PlayerPrefs.Save();
        }

        private void ObserveServer() => server = rally.Match?.Server;

        private void ObserveReturn(PointResult point)
        {
            if (server == PlayerId.Rival && point.Winner == PlayerId.Rival && point.Shots == 0 &&
                point.Cause == PointEndCause.DoubleBounce && point.Reception != ReceptionResult.SystemFault)
                missed++;
        }

        [UnityTest]
        public IEnumerator FirstMatch_OffersTheServeDrill_AndPlaysAgainDirectly()
        {
            // The hints can all be retired before an abandoned match. Their window is not proof of a completed match.
            PlayerPrefs.SetInt(FirstMatchHints.WindowKey, 1);
            StartFromMenu();
            var firstMatch = rally.Match;
            yield return FinishMatch();
            Assert.That(missed, Is.GreaterThanOrEqualTo(2), "the player missed at least two rival serves");
            Assert.That(PlayerPrefs.GetInt(CompletedKey), Is.EqualTo(1), "the completed match was recorded");
            var practice = root.Q<Button>(PracticeButton);
            Assert.That(Shown(practice), Is.True, "the result offers Practicar recepción");
            Assert.That(practice.text, Is.EqualTo("Practicar recepción"));
            var rematch = Find<Button>("match-result-rematch");
            Assert.That(Shown(rematch), Is.True);
            Assert.That(practice.parent, Is.SameAs(rematch.parent));

            Click(PracticeButton);
            Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Assert.That(rally.Active, Is.False, "the drill owns the court");
            Assert.That(app.ShotDrill.Active, Is.True);
            Assert.That(app.ShotDrill.Current.Drill.Id, Is.EqualTo("serve"));
            Assert.That(Shown(Find("match-result")), Is.False);

            yield return FinishDrill();
            var playAgain = Find<Button>(PlayAgainButton);
            Assert.That(Shown(playAgain), Is.True);
            Assert.That(playAgain.text, Is.EqualTo("Volver a jugar"));
            Click(PlayAgainButton);
            Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Assert.That(rally.Active, Is.True);
            Assert.That(rally.Match, Is.Not.Null.And.Not.SameAs(firstMatch));
            Assert.That(rally.Level, Is.EqualTo(AiLevel.Medium));
            Assert.That(app.ShotDrill.Current, Is.Null, "the finished drill released the court");

            missed = 0;
            yield return FinishMatch();
            Assert.That(missed, Is.GreaterThanOrEqualTo(2));
            Assert.That(Shown(root.Q<Button>(PracticeButton)), Is.False, "the offer is for the first completed match only");
            Assert.That(PlayerPrefs.GetInt(CompletedKey), Is.EqualTo(1));

            Click("match-result-menu");
            missed = 0;
            StartFromMenu();
            yield return FinishMatch();
            Assert.That(missed, Is.GreaterThanOrEqualTo(2));
            Assert.That(Shown(root.Q<Button>(PracticeButton)), Is.False, "the next Jugar also respects the recorded completion");
        }

        [UnityTest]
        public IEnumerator OneMissedServe_IsBelowTheThreshold()
        {
            StartFromMenu();
            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver), Is.True);
            Assert.That(rally.Match.Server, Is.EqualTo(PlayerId.Rival), "the rival next serves for match point");
            // Only the score is advanced here. The actual rival serve and its missed return close the match.
            for (int i = rally.Match.Rival; i < rally.Match.Target - 1; i++)
                Assert.That(rally.Match.PointWon(PlayerId.Rival), Is.True);
            yield return FinishMatch();
            Assert.That(missed, Is.EqualTo(1), "one real rival serve was missed");
            Assert.That(Shown(root.Q<Button>(PracticeButton)), Is.False);
            Assert.That(PlayerPrefs.GetInt(CompletedKey), Is.EqualTo(1), "completion counts even when there is no offer");
        }

        [UnityTest]
        public IEnumerator ExistingMatchLoss_IsRecognisedEvenWhenItsStreakIsZero()
        {
            PlayerPrefs.SetInt(PersonalRecords.StreakKey, 0);
            StartFromMenu();
            yield return FinishMatch();
            Assert.That(missed, Is.GreaterThanOrEqualTo(2));
            Assert.That(Shown(root.Q<Button>(PracticeButton)), Is.False, "the stored match loss predates the practice feature");
        }

        [UnityTest]
        public IEnumerator ReceptionFromTheDrillMenu_KeepsItsOrdinaryEndActions()
        {
            Click("menu-drill");
            Click("drills-item-serve");
            Click("drills-start");
            Assert.That(app.ShotDrill.Active, Is.True);
            yield return FinishDrill();
            Assert.That(Shown(root.Q<Button>(PlayAgainButton)), Is.False);
            Assert.That(Shown(Find("drill-end-repeat")), Is.True);
            Assert.That(Shown(Find("drill-end-menu")), Is.True);
        }

        [UnityTest]
        public IEnumerator ExactlyTwoMissedServes_OfferTheServeDrill()
        {
            StartFromMenu();
            yield return FinishWithMissedServes(2);
            Assert.That(Shown(root.Q<Button>(PracticeButton)), Is.True, "two missed rival serves reach the threshold");
            Assert.That(PlayerPrefs.GetInt(CompletedKey), Is.EqualTo(1));
        }

        // Regression (Codex review of 47a28bbf): the first match played with the DEV «Saque nuevo» off is excluded, yet its result
        // writes the match records. That record must not pass for a history older than the feature: the next Jugar is still evaluated.
        [UnityTest]
        public IEnumerator AMatchWithTheOldServe_DoesNotUseUpTheOffer()
        {
            rally.SetNewServe(false);
            StartFromMenu();
            yield return FinishMatch();
            Assert.That(rally.Params.ServeKindOn, Is.Zero, "the match was played with the old automatic serve");
            Assert.That(PlayerPrefs.HasKey(PersonalRecords.StreakKey), Is.True, "the excluded match wrote its records");
            Assert.That(Shown(root.Q<Button>(PracticeButton)), Is.False, "the excluded match offers nothing");
            Assert.That(PlayerPrefs.GetInt(CompletedKey), Is.Not.EqualTo(1), "the excluded match was not evaluated");

            rally.SetNewServe(true);
            Click("match-result-menu");
            Refresh();
            missed = 0;
            StartFromMenu();
            yield return FinishWithMissedServes(2);
            Assert.That(rally.Params.ServeKindOn, Is.EqualTo(1), "the next match has the new serve");
            Assert.That(Shown(root.Q<Button>(PracticeButton)), Is.True, "the first evaluated match still gets the offer");
            Assert.That(PlayerPrefs.GetInt(CompletedKey), Is.EqualTo(1));
        }

        // Regression (Codex review of 47a28bbf): a DEV rematch (RallyHud's rally-rematch, rally.Rematch) started during the first match
        // replaces it, and the rematch's result writes the match records. The next Jugar is still evaluated.
        [UnityTest]
        public IEnumerator ADevRematchDuringTheFirstMatch_DoesNotUseUpTheOffer()
        {
            StartFromMenu();
            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver), Is.True);
            var first = rally.Match;
            rally.Rematch();
            Refresh();
            Assert.That(rally.Match, Is.Not.SameAs(first), "the rematch is a new match");
            yield return FinishMatch();
            Assert.That(PlayerPrefs.HasKey(PersonalRecords.StreakKey), Is.True, "the rematch wrote its records");
            Assert.That(Shown(root.Q<Button>(PracticeButton)), Is.False, "the rematch is not the first match");
            Assert.That(PlayerPrefs.GetInt(CompletedKey), Is.Not.EqualTo(1), "the replaced first match was not evaluated");

            Click("match-result-menu");
            Refresh();
            missed = 0;
            StartFromMenu();
            yield return FinishWithMissedServes(2);
            Assert.That(Shown(root.Q<Button>(PracticeButton)), Is.True, "the first evaluated match still gets the offer");
            Assert.That(PlayerPrefs.GetInt(CompletedKey), Is.EqualTo(1));
        }

        // Plays the first point for real; the rival must serve the next one. Only the rival's score is advanced, so that the real rival
        // serves the player then misses bring the total to exactly `total` and close the match.
        private IEnumerator FinishWithMissedServes(int total)
        {
            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver), Is.True);
            Assert.That(rally.Match.Server, Is.EqualTo(PlayerId.Rival), "the rival serves the next point");
            int more = total - missed;
            Assert.That(more, Is.InRange(1, total), "the first point left room for the missed serves still to come");
            for (int i = rally.Match.Rival; i < rally.Match.Target - more; i++)
                Assert.That(rally.Match.PointWon(PlayerId.Rival), Is.True);
            yield return FinishMatch();
            Assert.That(missed, Is.EqualTo(total), "exactly " + total + " real rival serves were missed");
        }

        private void StartFromMenu()
        {
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Click("menu-play");
            Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Assert.That(rally.Match, Is.Not.Null);
            Assert.That(rally.Level, Is.EqualTo(AiLevel.Medium));
        }

        private IEnumerator FinishMatch()
        {
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 180), Is.True);
            Refresh();
            hud.Tick(RallyHud.ResultInSeconds);
            yield return null;
            Assert.That(Shown(Find("match-result")), Is.True);
        }

        private IEnumerator FinishDrill()
        {
            var run = app.ShotDrill.Current;
            double repeat = app.Tuning.Applied.Get("practice.repeatSeconds");
            for (int ball = 1; ball <= run.Drill.Launches.Count; ball++)
            {
                Assert.That(Drive(() => !app.Host.IsRunning), Is.True);
                app.Practice.Tick(0);
                Assert.That(run.Played, Is.EqualTo(ball));
                if (!run.Finished)
                    app.Practice.Tick(repeat + .1);
            }
            flow.TickDrillEnd(0);
            flow.TickDrillEnd(repeat + .1);
            Refresh();
            yield return null;
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
        }
    }

    public sealed class ZFirstMatchPracticeLayoutTests : ZDeviceFixture
    {
        private static void ClearFirstMatchProgress()
        {
            PlayerPrefs.DeleteKey(ZFirstMatchPracticeTests.CompletedKey);
            PlayerPrefs.DeleteKey(FirstRunFlow.RivalMatchesKey);
            FirstMatchHints.Clear();
            PersonalRecords.Clear();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return Shutdown();
            ClearFirstMatchProgress();
        }

        [UnityTest]
        public IEnumerator LinkedActions_FitTheSafeAreaAndTouchTargetsOnTheSE()
        {
            ClearFirstMatchProgress();
            yield return Boot(Phones[0], true);
            app.DevTools = false;
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
            rally.StyleOverride = RivalStyleId.Fondista;
            Click("menu-play");
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 180), Is.True);
            Refresh();
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Settle();
            AssertActionFits("match-result", ZFirstMatchPracticeTests.PracticeButton);

            Click(ZFirstMatchPracticeTests.PracticeButton);
            var run = app.ShotDrill.Current;
            Assert.That(run, Is.Not.Null);
            Assert.That(run.Drill.Id, Is.EqualTo("serve"));
            // The interaction test drives the actual feed. Here the same end card presents a complete row of successful returns.
            app.Practice.enabled = false;
            while (!run.Finished)
                Assert.That(run.Record(ShotDrillVerdict.Perfect), Is.True);
            Assert.That(Drive(() => !app.Host.IsRunning), Is.True);
            flow.TickDrillEnd(0);
            flow.TickDrillEnd(app.Tuning.Applied.Get("practice.repeatSeconds") + .1);
            yield return Settle();
            AssertActionFits("drill-end-layer", ZFirstMatchPracticeTests.PlayAgainButton);
        }

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        private void AssertActionFits(string layer, string id)
        {
            var button = Find<Button>(id);
            Assert.That(Shown(button), Is.True, phone + " " + id);
            Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(44), id + " width");
            Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(44), id + " height");
            AssertFits(layer, phone + " " + id);
        }
    }
}
