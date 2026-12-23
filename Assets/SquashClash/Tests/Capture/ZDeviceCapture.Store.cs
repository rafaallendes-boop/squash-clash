using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using PlayerId = SquashClash.Core.Rally.PlayerId;
namespace SquashClash.Capture
{
    // The five screens of the App Store listing, in its order, at 1206x2622 with nothing drawn on top (no island, no home indicator): a perfect
    // stroke, «Elige a tu jugador», the start menu, the replay and «Camino a Los Ángeles», in English and Spanish. The match and the replay
    // write several frames to choose from. Run: scripts/capture.sh <set> <dir> ZDeviceCapture.Store
    public sealed partial class ZDeviceCapture
    {
#if UNITY_EDITOR
        private static readonly Language[] StoreLanguages = { Language.English, Language.Spanish };

        // Low by the left wall, as in the listing's first picture, then other targets.
        private static readonly Vector2[] StoreAims = { new Vector2(5.4f, 1.2f), new Vector2(1f, 1.2f), new Vector2(5.4f, 1.4f), new Vector2(1.2f, 1.7f), new Vector2(5.5f, 1.2f), new Vector2(5.3f, 1.9f) };

        // The game reads Screen for a few places (the graded word sits under the court): the Game view takes the phone's own size meanwhile, as
        // ZFirstRunFixture does in the PlayMode tests. Returns what puts the editor's size back.
        private static Action StoreGameView()
        {
            const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            var assembly = typeof(UnityEditor.Editor).Assembly;
            var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
            var sizes = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType)
                .GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            var group = sizesType.GetProperty("currentGroup").GetValue(sizes);
            var groupType = group.GetType();
            int custom = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
            var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),
                Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), 1206, 2622, "Store screens");
            groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
            var viewType = assembly.GetType("UnityEditor.GameView");
            var view = UnityEditor.EditorWindow.GetWindow(viewType, false, null, false);
            view.ShowTab();
            var selected = viewType.GetProperty("selectedSizeIndex", any);
            int before = (int)selected.GetValue(view);
            selected.SetValue(view, custom);
            view.Repaint();
            return () => { selected.SetValue(view, before); groupType.GetMethod("RemoveCustomSize").Invoke(group, new object[] { custom }); };
        }

        private bool storePlayed;

        // Plays frame by frame, so the figures move as in the game, and releases the next ball at its ideal instant towards that point of the
        // front wall. False in storePlayed when the point ended first.
        private IEnumerator StoreStroke(Vector2 aim, int perFrame)
        {
            storePlayed = false;
            double ideal = 0;
            bool ready = false, started = false;
            for (int i = 0; i < 12000 && !ready; i++)
            {
                started |= rally.Phase != RallyPhase.PointOver;
                if (rally.Phase == RallyPhase.MatchOver || (started && rally.Phase == RallyPhase.PointOver)) yield break;
                if (rally.Phase == RallyPhase.HumanReception && !controller.AttemptConsumed && !controller.VolleyShown
                    && controller.Plan.Exists && controller.Plan.TStarStep >= 0)
                {
                    ideal = HostReal(new SimTime(controller.Plan.TStarStep, 0));
                    double wait = ideal - app.Host.ObservedRealTime;
                    ready = wait >= 0 && wait <= perFrame * StepReal * 1.5;
                }
                if (!ready) { Step(1); if (i % perFrame == 0) yield return null; }
            }
            if (!ready) yield break;
            HostTo(ideal);
            controller.Enqueue(new ClosedGesture(app.Host.LaunchId, "store", 1, Math.Max(app.Host.LaunchRealTime, ideal - .05), ideal, true,
                GestureOutcome.Swing, aim, .5f, controller.Snapshot.Reception, "store", ideal));
            controller.ProcessPending();
            Until(() => controller.LastRecord.Applied || controller.LastRecord.Result == "SystemFault", 5);
            storePlayed = controller.LastRecord.Applied;
        }

        private void StoreStart(Language language)
        {
            careerLanguage = language; index = 0;
            phone = new Phone(language == Language.English ? "en" : "es", 1206, 2622, 186, 102, 1, false);
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator StoreScreens()
        {
            PersonaDirectory();
            written.Clear();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 1000;
            var gameView = StoreGameView();
            yield return null; yield return null; yield return null;
            Assert.That((Screen.width, Screen.height), Is.EqualTo((1206, 2622)), "the phone's own size");
            var restore = PersonaPreferences();
            bool left = Handedness.Left;
            float delta = Time.captureDeltaTime;
            var vsNow = VsPlate.Now;
            SceneManager.sceneLoaded += SelectCareerLanguage;
            try
            {
                Time.captureDeltaTime = 1f / 60f;
                Handedness.Left = true;
                PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.TacticianId);
                CourtChoice.Set(CourtThemeId.Noche);
                foreach (var language in StoreLanguages)
                {
                    StoreStart(language);
                    double vs = 0;
                    VsPlate.Now = () => vs;
                    yield return Boot();
                    yield return Shoot("menu");
                    Click("menu-player");
                    yield return Frames(40);
                    yield return Shoot("player");
                    Click("picker-back");
                    yield return Frames(2);
                    Click("menu-career");
                    yield return Frames(8);
                    yield return Shoot("road");
                    Click("career-back");
                    yield return Frames(4);
                    rally.StyleOverride = RivalStyleId.Fondista;
                    Click("menu-play");
                    vs += RallyText.VsInSeconds + .01;
                    hud.CloseVsPlateByTouch(root.worldBound.center);
                    int perFrame = Mathf.Max(1, Mathf.RoundToInt(1f / 60f / (float)StepReal));
                    for (int stroke = 0; stroke < StoreAims.Length; stroke++)
                    {
                        yield return StoreStroke(StoreAims[stroke], perFrame);
                        Assert.That(storePlayed, Is.True, "a ball to play");
                        Debug.Log("[SquashClash] store stroke " + stroke + " " + controller.LastRecord.Result + " " + rally.HumanPoints + "-" + rally.RivalPoints);
                        for (int frame = 1; frame <= 38; frame++)
                        {
                            Step(perFrame);
                            // The controller's own late update is off here: it is what shows the graded word.
                            app.GetComponent<ShotNoteView>().SetVisible(app.Tuning.Applied.GetBool("timing.showNotes"));
                            yield return null;
                            if (frame == 2 || frame % 8 == 6) yield return Shoot("match-" + stroke + "-" + frame.ToString("00") + "-" + controller.LastRecord.Result);
                        }
                    }
                    yield return Shutdown();
                }
            }
            finally
            {
                SceneManager.sceneLoaded -= SelectCareerLanguage;
                Time.captureDeltaTime = delta;
                VsPlate.Now = vsNow;
                Handedness.Left = left;
                restore();
                gameView();
            }
        }

        [UnityTest, Timeout(2400000)]
        public IEnumerator StoreReplay()
        {
            PersonaDirectory();
            written.Clear();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 1000;
            var gameView = StoreGameView();
            yield return null; yield return null; yield return null;
            Assert.That((Screen.width, Screen.height), Is.EqualTo((1206, 2622)), "the phone's own size");
            var restore = PersonaPreferences();
            bool left = Handedness.Left, greeting = RacketGreetingPose.Enabled, recording = ReplayRecorder.Enabled;
            float delta = Time.captureDeltaTime;
            var vsNow = VsPlate.Now;
            SceneManager.sceneLoaded += SelectCareerLanguage;
            try
            {
                Time.captureDeltaTime = 1f / 60f;
                Handedness.Left = false;
                PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.FinisherId);
                CourtChoice.Set(CourtThemeId.Noche);
                RacketGreetingPose.Enabled = false; ReplayRecorder.Enabled = true;
                foreach (var language in StoreLanguages)
                {
                    StoreStart(language);
                    PlayerPrefs.DeleteKey(FirstRunFlow.RivalMatchesKey);
                    PlayerPrefs.SetInt(FirstRunFlow.LevelKey, (int)AiLevel.Easy);
                    double vs = 0;
                    VsPlate.Now = () => vs;
                    yield return Boot();
                    var recorder = app.GetComponent<ReplayRecorder>();
                    var player = app.GetComponent<ReplayPlayer>();
                    rally.Seed = 9; rally.StyleOverride = RivalStyleId.Completo;
                    Click("menu-play");
                    vs += RallyText.VsInSeconds + .01;
                    hud.CloseVsPlateByTouch(root.worldBound.center);
                    int perFrame = Mathf.Max(1, Mathf.RoundToInt(1f / 60f / (float)StepReal));
                    // One point is played for real, the first the player wins with four strokes or more; quick winners then close the match, so
                    // the best point the recorder keeps is the real one.
                    bool kept = false;
                    for (int point = 0; point < 8 && !kept; point++)
                    {
                        for (int stroke = 0; stroke < 14; stroke++)
                        {
                            yield return StoreStroke(StoreAims[(point + stroke) % StoreAims.Length], perFrame);
                            if (!storePlayed) break;
                        }
                        for (int i = 0; i < 1200 && rally.Phase != RallyPhase.PointOver; i++) { Step(perFrame); yield return null; }
                        for (int i = 0; i < 300 && recorder.Recording; i++) { Step(1); yield return null; }
                        var tally = recorder.Tally;
                        Debug.Log("[SquashClash] store point " + rally.HumanPoints + "-" + rally.RivalPoints + " " + tally.Kind + " shots " + tally.Shots + " perfects " + tally.Perfects);
                        kept = tally.HasSelection && tally.Kind == BestPointKind.HumanWon && tally.Shots >= 4;
                    }
                    Assert.That(kept, Is.True, "a real point won by the player");
                    for (int point = 0; point < 12 && rally.Phase != RallyPhase.MatchOver; point++)
                    {
                        PersonaResume();
                        yield return PersonaPoint(PlayerId.Human, false, 0);
                        for (int i = 0; i < 300 && recorder.Recording; i++) { Step(1); yield return null; }
                    }
                    Assert.That(rally.Phase, Is.EqualTo(RallyPhase.MatchOver), "the match ends");
                    for (int i = 0; i < 300 && recorder.Recording; i++) { Step(1); yield return null; }
                    Debug.Log("[SquashClash] store match " + rally.HumanPoints + "-" + rally.RivalPoints);
                    hud.Tick(RallyHud.ResultInSeconds);
                    for (int i = 0; i < 24; i++) yield return null;
                    yield return Shoot("result");
                    player.enabled = false;
                    Click("match-result-replay");
                    yield return null; yield return null;
                    Assert.That(player.Playing, Is.True, "the replay plays");
                    var plan = player.Director.Plan;
                    for (int i = 0; i < plan.Count; i++)
                    {
                        var shot = plan.Shot(i);
                        foreach (float part in new[] { .3f, .6f, .85f })
                        {
                            float at = Mathf.Lerp(shot.From, shot.To, part);
                            for (int k = 0; k < 20000 && player.Playing && player.Head < at; k++) { player.Tick(1f / 60f); yield return null; }
                            if (!player.Playing) break;
                            for (int k = 0; k < 14; k++) yield return null; // the camera's name fades in
                            yield return Shoot("replay-" + i + "-" + shot.Angle.ToString().ToLowerInvariant() + "-" + Mathf.RoundToInt(part * 100));
                        }
                    }
                    player.Cut();
                    yield return null;
                    yield return Shutdown();
                }
            }
            finally
            {
                SceneManager.sceneLoaded -= SelectCareerLanguage;
                Time.captureDeltaTime = delta;
                VsPlate.Now = vsNow;
                Handedness.Left = left;
                RacketGreetingPose.Enabled = greeting; ReplayRecorder.Enabled = recording;
                restore();
                gameView();
            }
        }
#endif
    }
}
