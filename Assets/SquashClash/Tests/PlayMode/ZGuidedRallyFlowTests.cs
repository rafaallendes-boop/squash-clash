using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using SquashClash.Core.Shot;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZGuidedRallyFlowTests : ZFirstRunFixture
    {
        private static readonly string[] Origins = { "drill", "play", "stage-1", "stage-2", "challenge" };
        private ZPrefsBackup backup;
        private int State => PlayerPrefs.GetInt(ZGuidedRallyDriver.Key, -1);

        private IEnumerator Menu(int? state = null, bool sawCards = false)
        {
            backup = ZPrefsBackup.Capture();
            PlayerPrefs.DeleteKey(CareerProgress.Key);
            yield return Boot(true, guidedState: state, legacyCardsSeen: sawCards);
            app.DevTools = false;
            rally.SetNewServe(false);
            Refresh();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return Shutdown();
            backup?.Restore();
        }

        private ChallengeCode Request(string origin)
        {
            Assert.That(ChallengeCode.TryCreate(AiLevel.Hard, RivalStyleId.Completo, 7, 4, 12, out var challenge), Is.True);
            switch (origin)
            {
                case "drill": Click("menu-drill"); break;
                case "play": Click("menu-play"); break;
                case "stage-1": Click("menu-career"); Click("career-stage-1"); break;
                case "stage-2":
                    ZCareerPrefs.Seed(1);
                    Click("menu-career"); Click("career-stage-2"); break;
                case "challenge":
                    Click("menu-challenge");
                    Find<TextField>("challenge-input").value = challenge.Encode();
                    Click("challenge-play");
                    break;
            }
            Refresh();
            return challenge;
        }

        private void Destination(string origin, ChallengeCode challenge)
        {
            Assert.That(Shown(root.Q(ZGuidedRallyDriver.Layer)), Is.False);
            if (origin == "drill")
            {
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills));
                Assert.That(app.ShotDrill.Active, Is.False);
                long before = app.Host.LaunchId;
                Click("drills-start");
                Assert.That(app.ShotDrill.Active, Is.True);
                Assert.That(app.Host.LaunchId, Is.GreaterThan(before));
                return;
            }
            if (origin == "play")
            {
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchSetup));
                Assert.That(PlayerPrefs.HasKey(PlayerSelection.PublicPreferenceKey), Is.False);
                Click("match-setup-play");
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
                Assert.That(PlayerPrefs.GetString(PlayerSelection.PublicPreferenceKey), Is.EqualTo(PlayerCatalog.ReferenceId));
            }
            Assert.That(rally.Active, Is.True);
            Assert.That(rally.Match, Is.Not.Null);
            Assert.That(rally.Match.PointsPlayed, Is.Zero);
            if (origin.StartsWith("stage-"))
                Assert.That(flow.CareerStagePlaying, Is.EqualTo(origin == "stage-1" ? 0 : 1));
            if (origin == "challenge")
                Assert.That(flow.ChallengePlaying, Is.EqualTo(challenge));
        }

        [UnityTest]
        public IEnumerator FirstValidEntryOwnsOneDestinationAndSkipContinuesExactlyOnce([ValueSource(nameof(Origins))] string origin)
        {
            yield return Menu();
            if (origin == "play")
            {
                PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
                PlayerPrefs.DeleteKey(MatchSetup.Key);
            }
            var challenge = Request(origin);
            yield return null;
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            Assert.That(Shown(Find(ZGuidedRallyDriver.Skip)), Is.True);
            Assert.That(Shown(Find("tutorial-layer")), Is.False);
            Assert.That(Shown(Find("drills-layer")), Is.False);
            Assert.That(Shown(Find("match-setup-layer")), Is.False);
            Assert.That(Shown(Find("picker-layer")), Is.False);
            Assert.That(rally.Active, Is.False);
            Assert.That(State, Is.Zero);

            long launch = app.Host.LaunchId;
            flow.OpenDrills();
            flow.Play();
            Assert.That(app.Host.LaunchId, Is.EqualTo(launch), "repeated input cannot replace the pending destination");
            Click(ZGuidedRallyDriver.Skip);
            long after = app.Host.LaunchId;
            Click(ZGuidedRallyDriver.Skip);
            Assert.That(app.Host.LaunchId, Is.EqualTo(after));
            Assert.That(State, Is.EqualTo(2));
            Assert.That(FirstRunFlow.TutorialSeen, Is.False);
            Assert.That(app.Practice.LaunchOverride, Is.Null, "the guide released the automatic practice launch");
            yield return null;
            Destination(origin, challenge);
        }

        [UnityTest]
        public IEnumerator ConsultationsAndInvalidEntriesLeaveTheGuidePending()
        {
            yield return Menu();
            Click("menu-career");
            Assert.That(Find("career-stage-2").enabledInHierarchy, Is.False);
            flow.PlayStage(1);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Career));
            flow.CloseCareer();
            Click("menu-challenge");
            flow.AcceptChallenge("");
            flow.AcceptChallenge("INVALID!");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Challenge));
            flow.CloseChallenge();
            Click("menu-settings");
            Click("settings-back");
            Click("menu-howto");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Tutorial));
            for (int i = 0; i < FirstRunFlow.TutorialSteps; i++) Click("tutorial-next");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(State, Is.Zero);
            Click("menu-howto");
            Click("tutorial-skip");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(FirstRunFlow.TutorialSeen, Is.True);
            Assert.That(State, Is.Zero);
            Request("drill");
            ZGuidedRallyDriver.AssertGuidedLayer(root);
        }

        [UnityTest]
        public IEnumerator UpdatedTesterSeesTheGuideOnlyOnceDespiteHavingSeenTheCards()
        {
            yield return Menu(sawCards: true);
            Assert.That(State, Is.Zero);
            Request("drill");
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            yield return null;
            Assert.That(Shown(Find(ZGuidedRallyDriver.Skip)), Is.True);
            Click(ZGuidedRallyDriver.Skip);
            Assert.That(State, Is.EqualTo(2));
            Assert.That(FirstRunFlow.TutorialSeen, Is.True);
            Click("drills-back");
            foreach (string origin in Origins.Where(origin => origin != "stage-2"))
            {
                var challenge = Request(origin);
                Assert.That(Shown(root.Q(ZGuidedRallyDriver.Layer)), Is.False, origin);
                if (origin == "play") Assert.That(rally.Match, Is.Not.Null);
                else Destination(origin, challenge);
                flow.OpenMenu();
                Refresh();
            }
        }

        // Repeating it is a button of «Entrena tu golpe» (spec 2026-12-24-menu-titan-al-frente): leaving it goes back there.
        [UnityTest]
        public IEnumerator ReplayOpensFromTheDrillChooserAndReturnsToIt([Values(1, 2)] int state)
        {
            yield return Menu(state);
            Click("menu-drill");
            Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills), "the chooser opens straight away once the guide was seen");
            Assert.That(Find<Button>(ZGuidedRallyDriver.Entry).text, Is.EqualTo(Loc.Get("guidedRally.replay")));
            Click(ZGuidedRallyDriver.Entry);
            Refresh();
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            yield return null;
            Click(ZGuidedRallyDriver.Skip);
            Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills), "skipping returns to the chooser");
            Assert.That(State, Is.EqualTo(state), "a replay changes no progress");
            Assert.That(app.Practice.LaunchOverride, Is.Null);
            Assert.That(rally.Match, Is.Null);
            Click(ZGuidedRallyDriver.Entry);
            Refresh();
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            Click("guided-rally-to-menu");
            Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(State, Is.EqualTo(state));
        }

        [UnityTest]
        public IEnumerator AbandonAndForeignLaunchLeavePendingProgressAndReleaseOwnership([Values(false, true)] bool foreign)
        {
            yield return Menu();
            Request("play");
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            using var run = new ZGuidedRallyDriver(app, Refresh);
            run.BeginAndPull();
            long before = app.Host.LaunchId;
            if (foreign) app.Host.Replay();
            else Click("guided-rally-to-menu");
            Refresh();
            Assert.That(Shown(root.Q(ZGuidedRallyDriver.Layer)), Is.False);
            Assert.That(State, Is.Zero);
            Assert.That(app.Practice.LaunchOverride, Is.Null);
            Assert.That(run.Results.Any(r => r.LaunchId == before && r.Applied), Is.False);
            if (foreign) Assert.That(app.Host.LaunchId, Is.EqualTo(before + 1));
            flow.OpenMenu();
            Request("drill");
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            Assert.That(run.Guide.Reception, Is.EqualTo(1));
            Click(ZGuidedRallyDriver.Skip);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills));
        }

        [UnityTest]
        public IEnumerator ReopeningAfterInterruptionUsesOnlySavedProgress([Values("pending", "summary", "skipped")] string exit)
        {
            yield return Menu();
            Request("play");
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            using (var run = new ZGuidedRallyDriver(app, Refresh))
            {
                if (exit == "summary") run.CompleteWithFourFailedSwings();
                else if (exit == "skipped") Click(ZGuidedRallyDriver.Skip);
                else run.BeginAndPull();
            }
            int persisted = PlayerPrefs.GetInt(ZGuidedRallyDriver.Key, -1);
            int expected = exit == "pending" ? 0 : exit == "summary" ? 1 : 2;
            Assert.That(persisted, Is.EqualTo(expected));
            yield return Shutdown();
            yield return Boot(true, guidedState: persisted);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Request("drill");
            if (exit == "pending")
            {
                ZGuidedRallyDriver.AssertGuidedLayer(root);
                using var run = new ZGuidedRallyDriver(app, Refresh);
                Assert.That(run.Guide.Reception, Is.EqualTo(1));
                Click(ZGuidedRallyDriver.Skip);
            }
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills));
            Assert.That(rally.Match, Is.Null);
        }

        [UnityTest]
        public IEnumerator CompletingPracticeBackReturnsToTheChooserWithoutStartingADrill()
        {
            yield return Menu();
            Request("drill");
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            using var run = new ZGuidedRallyDriver(app, Refresh);
            run.CompleteWithFourFailedSwings();
            Click("guided-rally-back");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills));
            Assert.That(app.ShotDrill.Active, Is.False);
            Assert.That(app.Practice.LaunchOverride, Is.Null);
        }

        [UnityTest]
        public IEnumerator SkipFallsBackToTheMenuIfTheSavedStageIsNoLongerUnlocked()
        {
            yield return Menu();
            Request("stage-2");
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            PlayerPrefs.DeleteKey(CareerProgress.Key);
            Click(ZGuidedRallyDriver.Skip);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(rally.Match, Is.Null);
            Click("menu-settings");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Settings));
        }

        [UnityTest]
        public IEnumerator SubsequentOrdinaryActivitiesRecordOrdinaryOrdersOnly(
            [Values("match", "rematch", "dev", "drill", "offer")] string activity)
        {
            yield return Menu();
            rally.SetNewServe(activity == "offer");
            rally.StyleOverride = RivalStyleId.Fondista;
            PlayerPrefs.DeleteKey(FirstRunFlow.ReceivingPracticeSeenKey);
            Request(activity == "drill" ? "drill" : "play");
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            Click(ZGuidedRallyDriver.Skip);
            if (activity == "drill") Click("drills-start");
            if (activity == "dev")
            {
                flow.OpenMenu();
                app.DevTools = true;
                Refresh();
                Click("menu-practice");
            }
            if (activity == "rematch" || activity == "offer")
            {
                Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 600), Is.True);
                hud.Tick(RallyHud.ResultInSeconds);
                Refresh();
                yield return null;
                string next = activity == "rematch" ? "match-result-rematch" : ZFirstMatchPracticeTests.PracticeButton;
                Assert.That(Shown(Find(next)), Is.True);
                Click(next);
            }
            Refresh();
            Assert.That(Shown(root.Q(ZGuidedRallyDriver.Layer)), Is.False);
            if (rally.Active)
                Assert.That(Drive(() => rally.Phase == RallyPhase.HumanReception && controller.Plan.Exists, 300), Is.True);
            using var run = new ZGuidedRallyDriver(app, Refresh);
            double target = run.Target();
            var ordinary = run.Close(target + controller.Snapshot.Timing.LatencyCompMs / 1000d, "after-skip-" + activity);
            run.Deliver(ordinary);
            var records = ZGuidedRallyDriver.Metrics(app);
            var orders = records.Where(l => l.kind == "shot-order" && l.Shot.LaunchId == ordinary.LaunchId &&
                l.Shot.AttemptId == ordinary.AttemptId).ToArray();
            Assert.That(orders, Has.Length.EqualTo(1));
            const string releaseField = nameof(ShotRecord.ReleaseEventAtReal);
            var expected = new ShotRecord { ReleaseEventAtReal = ordinary.ReleaseAt }.ToJson();
            Assert.That(ZGuidedRallyDriver.MetricNumber(orders[0].payload, releaseField),
                Is.EqualTo(ZGuidedRallyDriver.MetricNumber(expected, releaseField)));
            Assert.That(records.Any(l => l.kind.StartsWith("guided-") && l.kind.EndsWith("shot-order")), Is.False);
        }

        [UnityTest]
        public IEnumerator UnsupportedLaunchShowsRetryAndSkipWithoutStrandingNavigation(
            [ValueSource(nameof(Origins))] string origin)
        {
            yield return Menu();
            if (origin == "play")
            {
                PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
                PlayerPrefs.DeleteKey(MatchSetup.Key);
            }
            // Disable M2-4 without disabling the public launcher.
            app.Tuning.Set("gesture.control", 0);
            var challenge = Request(origin);
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            yield return null;
            Assert.That(Find<Label>(ZGuidedRallyDriver.Instruction).text, Is.EqualTo(Loc.Get("guidedRally.unavailable")));
            Assert.That(Shown(Find("guided-rally-retry")), Is.True);
            Click(ZGuidedRallyDriver.Skip);
            Assert.That(app.Practice.LaunchOverride, Is.Null);
            Assert.That(State, Is.EqualTo(2));
            yield return null;
            Destination(origin, challenge);
        }
    }
}
