using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Runtime.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.DevPanel;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Audio;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZReviewerWalkthroughTests : ZDeviceFixture
    {
        private const string Menu = "menu-layer";
        private const string Tutorial = "tutorial-layer";
        private const string Result = "match-result-card";
        private const string Drills = "drills-layer";
        private const string DrillBar = "drill-bar";
        private const string DrillEnd = "drill-end-layer";
        private const string Pause = "pause-layer";
        private const string Replay = "match-replay";
        private const string Resume = "resume-overlay";

        private static readonly string[] Layers =
        {
            Menu, Tutorial, "picker-layer", Result, Drills, DrillEnd, "records-layer", "credits-layer",
            "career-layer", "difficulty-layer", Pause, Replay, Resume, DrillBar
        };

        private readonly List<string> appErrors = new List<string>();
        private Language language;
        private Language previousLanguage;
        private bool restorePending;
        private bool previousSound;
        private bool previousRecords;
        private bool previousGreeting;
        private float previousVolume;
        private double presentationTime;
        private ReplayRecorder recorder;
        private ReplayPlayer player;
        private BallView ball;
        private SwingView swing;
        private CharacterView[] characters;
        private RacketGreetingPose[] greetings;

        [UnityTest]
        public IEnumerator PressRejectsButtonCoveredByOverlay()
        {
            SaveState();
            yield return Boot(Phones[0], true);
            var container = new VisualElement();
            container.style.position = Position.Absolute;
            container.style.left = 10;
            container.style.top = 10;
            container.style.width = 120;
            container.style.height = 50;
            root.Add(container);

            bool clicked = false;
            var button = new Button(() => clicked = true) { name = "covered-test-button" };
            button.StretchToParentSize();
            container.Add(button);
            var overlay = new VisualElement { name = "test-touch-overlay", pickingMode = PickingMode.Position };
            overlay.StretchToParentSize();
            container.Add(overlay);
            yield return Settle();

            Assert.That(root.panel.Pick(button.worldBound.center), Is.SameAs(overlay));
            var failure = Assert.Throws<AssertionException>(() => Press(button.name));
            Assert.That(failure.Message, Does.Contain(button.name).And.Contain(overlay.name));
            Assert.That(clicked, Is.False);
        }

        [UnityTest]
        public IEnumerator PlayerWalkthrough([Values(Language.Spanish, Language.English)] Language testLanguage,
            [Values(false, true)] bool useSE)
        {
            SaveState();
            Application.logMessageReceived -= CaptureError;
            Application.logMessageReceived += CaptureError;
            language = testLanguage;
            PersonalRecords.Enabled = RacketGreetingPose.Enabled = true;
            ReplayRecorder.Reset();
            PointEndFreeze.Reset();
            SceneManager.sceneLoaded += UsePlayerProfile;
            yield return Boot(useSE ? Phones[0] : Phones[2], true, guidedState: null);
            PrepareMatchPresentation();

            yield return Show(Menu);
            Assert.That(app.DevTools, Is.False);
            Assert.That(root.Q("dev-toggle"), Is.Null);
            Assert.That(root.Q("dev-bar"), Is.Null);
            Assert.That(Shown(Find("menu-practice")), Is.False);
            Assert.That(Find<Button>("menu-play").text, Is.EqualTo(language == Language.English ? "Play" : "Jugar"));
            Assert.That(PlayerPrefs.HasKey(FirstRunFlow.TutorialSeenKey), Is.False);

            PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
            using (var run = new ZGuidedRallyDriver(app, Refresh))
            {
                Press("menu-play");
                ZGuidedRallyDriver.AssertGuidedLayer(root);
                run.CompleteWithFourFailedSwings();
                yield return Show(ZGuidedRallyDriver.Summary);
                Press(ZGuidedRallyDriver.GoToMatch);
            }

            yield return Show("picker-layer");
            Assert.That(rally.Active, Is.False);
            Assert.That(app.Clock.Paused, Is.True);
            Assert.That(Find<Label>("picker-name").text, Is.EqualTo(Loc.Get("picker.all-round.name").ToUpperInvariant()));
            AssertFits("picker-layer", language + " " + phone);
            Press("picker-confirm");
            Assert.That(PlayerPrefs.GetString(PlayerSelection.PublicPreferenceKey), Is.EqualTo(PlayerCatalog.ReferenceId));
            yield return ShowMatch();
            Assert.That(PlayerPrefs.GetInt(ZGuidedRallyDriver.Key), Is.EqualTo(1));
            Assert.That(PlayerPrefs.HasKey(FirstRunFlow.TutorialSeenKey), Is.False);
            yield return FinishMatch();
            var firstMatch = rally.Match;
            Press("match-result-rematch");
            yield return ShowMatch();
            Assert.That(rally.Match, Is.Not.SameAs(firstMatch));
            Assert.That(rally.Match.Human + rally.Match.Rival, Is.Zero);

            yield return PauseAndLeave();
            foreach (var drill in ShotDrills.All)
                yield return CompleteDrill(drill);

            Press("menu-records");
            yield return Show("records-layer");
            Assert.That(Find<Label>("records-title").text, Is.EqualTo(Loc.Get("records.title")));
            foreach (var drill in ShotDrills.All)
                Assert.That(PersonalRecords.DrillBest(drill.Id), Is.Zero, drill.Id);
            Press("records-back");
            yield return Show(Menu);

            Press("menu-settings");
            yield return Show("settings-layer");
            Press("settings-credits");
            yield return Show("credits-layer");
            Assert.That(Find<Label>("credits-title").text, Is.EqualTo(Loc.Get("menu.credits")));
            Press("credits-back");
            yield return Show("settings-layer");
            Press("settings-back");
            yield return Show(Menu);

            Press("menu-career");
            yield return Show("career-layer");
            Assert.That(Find<Button>("career-stage-2").enabledInHierarchy, Is.False);
            Press("career-stage-1");
            yield return ShowMatch();
            Assert.That(flow.CareerStagePlaying, Is.Zero);
            yield return PauseAndLeave();
            Assert.That(flow.CareerStagePlaying, Is.EqualTo(-1));

            SetApplicationActive(false);
            yield return Show(Menu);
            SetApplicationActive(true);
            yield return Show(Menu);
            Assert.That(app.Clock.Paused, Is.True, "the menu keeps the court paused after coming back");

            // Leaving a match clears its replay. Record a new point now so the replay can be the last stop.
            Press("menu-play");
            yield return ShowMatch();
            yield return FinishMatch();
            var replayMatch = rally.Match;
            SetApplicationActive(false);
            yield return Settle();
            Assert.That(Shown(Find(Resume)), Is.True, "the system overlay covers the finished match");
            Assert.That(app.Clock.Paused, Is.True);
            SetApplicationActive(true);
            yield return Show(Result, Resume);
            var overlay = Find(Resume);
            Assert.That(root.IndexOf(overlay), Is.EqualTo(root.childCount - 1));
            Assert.That(overlay.Q<Label>().text, Is.EqualTo(Loc.Get("resume.tap")));
            using (var tap = PointerDownEvent.GetPooled())
            {
                tap.target = overlay;
                overlay.SendEvent(tap);
            }
            yield return Show(Result);
            Assert.That(app.Clock.Paused, Is.False);
            Assert.That(rally.Match, Is.SameAs(replayMatch));
            AdvanceMatchUntil(() => greetings[0].Finished && !recorder.Recording, 30, "the replay becomes ready");
            yield return Show(Result);
            Assert.That(recorder.Tally.HasSelection, Is.True, "a played point supplies the replay");
            Assert.That(Find<Button>("match-result-replay").text, Is.EqualTo(Loc.Get("replay.open")));
            Press("match-result-replay");
            yield return Show(Replay);
            Assert.That(player.Playing, Is.True);
            for (int frame = 0; player.Playing && frame < 6000; frame++)
                player.Tick(1f / 60f);
            Assert.That(player.Playing, Is.False, "the replay ends on its own");
            yield return Show(Result);
            Assert.That(rally.Match, Is.SameAs(replayMatch));
        }

        private void UsePlayerProfile(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Main") return;
            SceneManager.sceneLoaded -= UsePlayerProfile;
            // Awake has selected editor defaults. Apply the player profile before Start builds any UI.
            Loc.Current = language;
            var bootstrap = AppBootstrap.Instance;
            bootstrap.DevTools = false;
            var devBar = Object.FindFirstObjectByType<DevBar>();
            if (devBar == null) return;
            devBar.gameObject.SetActive(false);
            Object.Destroy(devBar.gameObject);
        }

        private void PrepareMatchPresentation()
        {
            recorder = app.GetComponent<ReplayRecorder>();
            player = app.GetComponent<ReplayPlayer>();
            ball = Object.FindFirstObjectByType<BallView>();
            swing = Object.FindFirstObjectByType<SwingView>();
            characters = new[]
            {
                app.Players.Human.GetComponentInChildren<CharacterView>(true),
                app.Players.Rival.GetComponentInChildren<CharacterView>(true)
            };
            greetings = new[]
            {
                app.Players.Human.GetComponentInChildren<RacketGreetingPose>(true),
                app.Players.Rival.GetComponentInChildren<RacketGreetingPose>(true)
            };
            recorder.enabled = player.enabled = ball.enabled = swing.enabled = false;
            foreach (var character in characters) character.enabled = false;
            foreach (var greeting in greetings) greeting.enabled = false;
            presentationTime = 0;
            ReplayRecorder.Now = PointEndFreeze.Now = () => presentationTime;
            rally.Seed = 9;
        }

        private IEnumerator FinishMatch()
        {
            // Put the rival one point from victory through the public score API, then play the deciding point.
            var match = rally.Match;
            while (match.Rival < match.Target - 1)
                Assert.That(match.PointWon(PlayerId.Rival), Is.True);
            AdvanceMatchUntil(() => rally.Phase == RallyPhase.MatchOver, 90, "the match reaches its result");
            Assert.That(rally.PointsPlayed, Is.GreaterThan(0));
            Refresh();
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Show(Result);
            Assert.That(Find<Label>("match-result-score").text, Is.EqualTo($"{match.Human} – {match.Rival}"));
        }

        private void AdvanceMatchUntil(Func<bool> done, double seconds, string checkpoint)
        {
            // The simulation still runs step by step. Advance the visual clock separately, as the replay tests do.
            const float frame = 1f / 60f;
            double elapsed = 0;
            for (int i = 0; i < (int)(seconds / StepReal) && !done(); i++)
            {
                presentationTime += StepReal;
                app.Host.Advance(StepReal);
                controller.ProcessPending();
                rally.Tick();
                scape.Tick((float)StepReal);
                elapsed += StepReal;
                if (elapsed < frame) continue;
                swing.Tick(elapsed);
                if (!PointEndFreeze.Active)
                {
                    ball.transform.position = app.Host.RenderPosition;
                    foreach (var character in characters) character.Animate((float)elapsed);
                }
                foreach (var greeting in greetings) greeting.Apply((float)elapsed);
                recorder.Tick((float)elapsed);
                Refresh();
                hud.Tick((float)elapsed);
                elapsed = 0;
            }
            Assert.That(done(), Is.True, checkpoint);
        }

        private IEnumerator CompleteDrill(ShotDrill drill)
        {
            var lifecycle = new System.Collections.Generic.List<string>();
            void Record(string checkpoint) => lifecycle.Add(
                $"{checkpoint}: frame={Time.frameCount}, focused={app.DevHasInputFocus}, paused={app.Clock.Paused}, " +
                $"screen={flow.Screen}, practice={app.Practice.Phase}, launch={app.Host.LaunchId}");
            Record("menu before opening drills");
            Press("menu-drill");
            yield return Show(Drills);
            Record("before starting the drill");
            Press("drills-item-" + drill.Id);
            Press("drills-start");
            yield return Show(DrillBar);
            Record("after opening the drill bar");
            var run = app.ShotDrill.Current;
            Assert.That(run, Is.Not.Null, drill.Id);
            Assert.That(run.Drill.Id, Is.EqualTo(drill.Id));
            double repeat = app.Tuning.Applied.Get("practice.repeatSeconds") + .1;
            for (int played = 1; played <= drill.Launches.Count; played++)
            {
                Assert.That(Find<Label>("drill-bar-count").text, Is.EqualTo(Loc.Format("drills.ball", played, drill.Launches.Count)));
                Assert.That(Drive(() => !app.Host.IsRunning), Is.True, drill.Id + " ball " + played);
                app.Practice.Tick(0);
                Assert.That(run.Played, Is.EqualTo(played), drill.Id);
                if (!run.Finished)
                {
                    long launch = app.Host.LaunchId;
                    Record($"before next feed after ball {played}");
                    app.Practice.Tick(repeat);
                    Record($"after next feed after ball {played}");
                    Assert.That(app.Host.LaunchId, Is.GreaterThan(launch),
                        $"{drill.Id}: no next feed after ball {played}\n{string.Join("\n", lifecycle)}");
                }
                Refresh();
            }
            Assert.That(run.Finished, Is.True, drill.Id);
            flow.TickDrillEnd(0);
            flow.TickDrillEnd(repeat);
            yield return Show(DrillEnd);
            Assert.That(Shown(Find("drill-end-summary")), Is.True, drill.Id);
            Press("drill-end-menu");
            yield return Show(Menu);
        }

        private IEnumerator PauseAndLeave()
        {
            Press("rally-pause");
            yield return Show(Pause);
            Assert.That(app.Clock.Paused, Is.True);
            Press("pause-menu");
            yield return Show(Menu);
            Assert.That(rally.Active, Is.False);
            Assert.That(Shown(Find("rally-score")), Is.False);
        }

        private void SetApplicationActive(bool active)
        {
            app.gameObject.SendMessage("OnApplicationPause", !active);
            app.gameObject.SendMessage("OnApplicationFocus", active);
        }

        private IEnumerator ShowMatch()
        {
            yield return Show(null);
            Assert.That(rally.Active, Is.True);
            Assert.That(rally.Match, Is.Not.Null);
            Assert.That(Shown(Find("rally-score")), Is.True);
        }

        private IEnumerator Show(string visible, string alsoVisible = null)
        {
            yield return Settle();
            Assert.That(Loc.Current, Is.EqualTo(language));
            foreach (string layer in Layers)
                Assert.That(Shown(Find(layer)), Is.EqualTo(layer == visible || layer == alsoVisible),
                    $"{language} {phone}: {layer} at {visible ?? "the court"}");
            Assert.That(appErrors, Is.Empty, "the app logged an error");
        }

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        private void Press(string name)
        {
            var button = Find<Button>(name);
            Assert.That(Shown(button) && button.enabledInHierarchy && root.worldBound.Overlaps(button.worldBound),
                Is.True, name + " is available");

            var center = button.worldBound.center;
            var picked = button.panel.Pick(center);
            var pickedElement = picked == null ? "no element" : $"{picked.GetType().Name} '{picked.name}'";
            Assert.That(picked == button || (picked != null && button.Contains(picked)), Is.True,
                $"{language} {phone}: {name} is not reachable at {center}; panel picked {pickedElement}");
            Click(name);
        }

        private void SaveState()
        {
            appErrors.Clear();
            if (!restorePending)
            {
                previousLanguage = Loc.Current;
                previousSound = AudioScape.SoundOn;
                previousRecords = PersonalRecords.Enabled;
                previousGreeting = RacketGreetingPose.Enabled;
                previousVolume = AudioListener.volume;
            }
            ZCareerPrefs.SaveAndClear();
            restorePending = true;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            SceneManager.sceneLoaded -= UsePlayerProfile;
            if (player != null) player.Cut();
            yield return Shutdown();
            RestoreState();
            Assert.That(appErrors, Is.Empty, "the app logged an error during the walkthrough or shutdown");
        }

        private void CaptureError(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                appErrors.Add($"{type}: {message}\n{stackTrace}");
        }

        // Unity may skip the rest of the teardown iterator if its nested shutdown fails.
        [OneTimeTearDown]
        public void RestoreState()
        {
            Application.logMessageReceived -= CaptureError;
            if (!restorePending) return;
            Loc.Current = previousLanguage;
            FirstRunFlow.ResetOpenAtBoot();
            ReplayRecorder.Reset();
            PointEndFreeze.Reset();
            PersonalRecords.Enabled = previousRecords;
            RacketGreetingPose.Enabled = previousGreeting;
            AudioScape.SoundOn = previousSound;
            AudioListener.volume = previousVolume;
            ZCareerPrefs.Restore();
            restorePending = false;
        }
    }
}
