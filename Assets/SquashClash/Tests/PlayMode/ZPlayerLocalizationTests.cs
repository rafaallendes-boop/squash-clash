using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Audio;
using SquashClash.Runtime.Feedback;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZPlayerLocalizationTests : ZDeviceFixture
    {
        // Developer-only elements (DEV line and panel). Each must be hidden in the player profile; they are never read for text.
        private static readonly HashSet<string> DevOnly = new HashSet<string>
        {
            "rally-status", "rally-toggle", "rally-match", "rally-demo", "rally-rematch",
            "match-result-leave", "menu-practice", "build-label", "fps-label", "sling-status",
            "practice-task", "dev-toggle", "dev-bar", "dev-panel", "shot-overlay"
        };
        private static readonly Regex SpanishText = new Regex(
            @"[áéíóúüñ¿¡]|\b(?:apunta|bote|camino|dificultad|etapa|ganaste|golpes?|jugar|listo|pared(?:es)?|partido|" +
            @"pausa|pelota|revancha|salir|saque|siguiente|suelta|tanda|volea|volver|" +
            // Frequent interface words that carry no accent, so the character test cannot catch them.
            @"inicio|saltar|continuar|derrota|victoria|practicar|practica|puntos?|reanudar|repetir|repeticion|empezar|" +
            @"comenzar|cerrar|etapas?|nivel|facil|dificil|creditos|sonido|musica|diestro|zurdo|ganaste|perdiste)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex FormatSlot = new Regex(@"\{\d+\}");
        private static readonly Regex[] EnglishText = EnglishPatterns();
        private static readonly string[] ProperNames = CareerLadder.Stages
            .SelectMany(stage => new[] { stage.City, stage.Rival })
            .Append("Biobío") // The region keeps its name in Biobío Cup.
            .Distinct().OrderByDescending(name => name.Length).ToArray();

        private readonly HashSet<string> problems = new HashSet<string>();
        private readonly HashSet<string> overflow = new HashSet<string>();
        private Language language, previousLanguage;
        private bool overrideBootLanguage;
        private ReplayRecorder recorder;
        private double replayNow, lastCapture;
        private Func<double> previousReplayNow, previousVsNow;
        private bool previousRecording, previousGreeting, previousRecords, previousReferee, previousPlate;
        private bool previousSound, previousMusic, previousHand;
        private float previousVolume;
        private int? previousLanguagePreference, previousHapticsPreference;
        private bool restoreLanguagePreference;
        private IHapticsBackend previousHapticsBackend;
        private bool previousHapticsEnabled;
        private FieldInfo hapticsSessionPreference;
        private object previousHapticsSession;
        private PropertyInfo bootEnvironmentOverride;
        private object previousBootEnvironment;

        // Awake has selected the editor's Spanish. Start builds the UI, including the labels that are only read once.
        private void SelectPlayerProfile(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Main") return;
            if (overrideBootLanguage) Loc.Current = language;
            AppBootstrap.Instance.DevTools = false;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            SceneManager.sceneLoaded -= SelectPlayerProfile;
            RestoreSettings();
            Loc.Current = previousLanguage;
            ReplayRecorder.Now = previousReplayNow;
            ReplayRecorder.Enabled = previousRecording;
            RacketGreetingPose.Enabled = previousGreeting;
            VsPlate.Now = previousVsNow;
            PersonalRecords.Enabled = previousRecords;
            RallyHud.RefereeOn = previousReferee;
            RallyHud.VsPlateOn = previousPlate;
            yield return Shutdown();
            AudioScape.SoundOn = previousSound;
            MusicPlayer.MusicOn = previousMusic;
            Handedness.Left = previousHand;
            AudioListener.volume = previousVolume;
            ZCareerPrefs.Restore();
        }

        [OneTimeTearDown]
        public void RestorePrefs()
        {
            RestoreSettings();
            ZCareerPrefs.Restore();
        }

        private IEnumerator BootPlayer(Language? selected = null)
        {
            previousSound = AudioScape.SoundOn;
            previousMusic = MusicPlayer.MusicOn;
            previousHand = Handedness.Left;
            previousVolume = AudioListener.volume;
            ZCareerPrefs.SaveAndClear();
            problems.Clear();
            overflow.Clear();
            overrideBootLanguage = selected.HasValue;
            language = selected ?? Language.Spanish;
            previousLanguage = Loc.Current;
            previousReplayNow = ReplayRecorder.Now;
            previousRecording = ReplayRecorder.Enabled;
            previousGreeting = RacketGreetingPose.Enabled;
            previousVsNow = VsPlate.Now;
            previousRecords = PersonalRecords.Enabled;
            previousReferee = RallyHud.RefereeOn;
            previousPlate = RallyHud.VsPlateOn;
            ReplayRecorder.Enabled = true;
            PersonalRecords.Enabled = true;
            RallyHud.RefereeOn = true;
            RallyHud.VsPlateOn = true;
            // Replay eligibility is covered by ZReplayButtonTests. Here the greeting needn't delay the text check.
            RacketGreetingPose.Enabled = false;
            VsPlate.Now = () => 0;
            SceneManager.sceneLoaded += SelectPlayerProfile;
            yield return Boot(Phones[0], true);
            SceneManager.sceneLoaded -= SelectPlayerProfile;
            Assert.That(Loc.Current, Is.EqualTo(selected ?? Language.Spanish));
            Assert.That(app.DevTools, Is.False);
            var editorToggle = root.Q("dev-toggle");
            if (editorToggle != null) editorToggle.style.display = DisplayStyle.None;

            recorder = app.GetComponent<ReplayRecorder>();
            recorder.enabled = false;
            replayNow = 1000;
            lastCapture = replayNow;
            ReplayRecorder.Now = () => replayNow;
            rally.SetNewServe(true);
            rally.StyleOverride = RivalStyleId.Fondista;
            rally.Seed = 9;
        }

        [UnityTest]
        public IEnumerator PlayerScreensUseTheSelectedLanguage([Values(Language.English, Language.Spanish)] Language selected)
        {
            yield return BootPlayer(selected);

            double vsNow = 0;
            VsPlate.Now = () => vsNow;

            yield return Inspect("Main menu", "menu-play");
            Click("menu-settings");
            Click("settings-sound");
            Click("settings-music");
            Click("settings-hand");
            yield return Inspect("Settings with switches flipped", "settings-sound", "settings-music", "settings-hand");
            Click("settings-sound");
            Click("settings-music");
            Click("settings-hand");

            Click("settings-credits");
            yield return Inspect("Credits", "credits-font-copyright");
            // The font's legal notice is verbatim in both languages, and belongs in the same table as its other credits.
            if (!Loc.Has("credits.copyright", language) ||
                Find<Label>("credits-font-copyright").text != Loc.Get("credits.copyright", language))
                problems.Add("Credits / credits-font-copyright: visible English notice is outside the bilingual table");
            Click("credits-back");
            Click("settings-back");

            Click("menu-records");
            yield return Inspect("Empty records", "records-title", "records-drills-value");
            Click("records-back");
            Click("menu-settings");Click("settings-difficulty");
            yield return Inspect("Difficulty", "difficulty-level-easy", "difficulty-level-medium", "difficulty-level-hard");
            Click("difficulty-level-medium");
            Click("difficulty-back");Click("settings-back");

            Click("menu-howto");
            for (int step = 1; step <= FirstRunFlow.TutorialSteps + 1; step++)
            {
                yield return Inspect("Tutorial step " + step, "tutorial-title", "tutorial-body", "tutorial-next");
                Click("tutorial-next");
            }

            Click("menu-play");
            yield return Inspect("Match opening", "rally-score", "vs-plate-card");
            vsNow += RallyText.VsInSeconds;
            yield return Inspect("Settled vs plate", "vs-plate-style");
            hud.CloseVsPlateByTouch(root.worldBound.center);
            Click("rally-pause");
            yield return Inspect("Player pause", "pause-card", "pause-menu");
            Click("pause-continue");

            var resume = app.GetComponent<ResumeOverlay>();
            resume.Suspend();
            yield return Inspect("Resume overlay", "resume-overlay");
            resume.Continue();

            Assert.That(PlayUntil(() => rally.Phase == RallyPhase.PointOver && !rally.HumanServePause, 180), Is.True, "A point ends with the banner visible.");
            hud.Tick(RallyHud.BannerInSeconds);
            yield return Inspect("Between points", "rally-banner-title", "rally-referee-score");
            var note = app.GetComponent<ShotNoteView>();
            foreach (var record in new[]
            {
                new ShotRecord { Result = nameof(ShotResult.Perfect) },
                new ShotRecord { Result = nameof(ShotResult.Valid), DeltaMs = -1 },
                new ShotRecord { Result = nameof(ShotResult.Valid), DeltaMs = 1 },
                new ShotRecord { Result = nameof(ShotResult.Failed), Fail = nameof(FailKind.Air) },
                new ShotRecord { Result = nameof(ShotResult.Failed) },
                new ShotRecord { Result = nameof(ShotResult.NoOrder) },
                new ShotRecord { Result = nameof(ShotResult.Unreachable) },
                new ShotRecord { Result = nameof(ShotResult.NotEvaluable) },
                new ShotRecord { Result = nameof(ShotResult.SystemFault) }
            })
            {
                note.Show(record);
                note.SetVisible(true);
                yield return Inspect("Shot note (" + record.Result + " " + record.Fail + " " + record.DeltaMs + ")", "shot-note");
            }
            note.SetVisible(false);

            yield return FinishMatch(PlayerId.Rival);
            yield return Inspect("Defeat and reception offer", "match-result-title", "match-result-practice-reception", "match-result-replay");
            Assert.That(Find<Button>("match-result-replay").enabledInHierarchy, Is.True);
            Click("match-result-replay");
            yield return Inspect("Replay", "match-replay-title", "match-replay-slow", "match-replay-skip");
            Click("match-replay-slow");
            yield return Inspect("Replay in slow motion", "match-replay-title", "match-replay-slow");
            Click("match-replay-skip");
            yield return Inspect("Result after replay", "match-result-practice-reception");

            Click("match-result-practice-reception");
            yield return Inspect("Offered return drill", "drill-bar-name", "drill-bar-count");
            yield return FinishDrill();
            yield return Inspect("Offered return drill result", "drill-end-play", "drill-end-summary");
            Click("drill-end-menu");

            foreach (var drill in ShotDrills.All)
            {
                Click("menu-drill");
                Click("drills-item-" + drill.Id);
                yield return Inspect("Drill selection (" + drill.Id + ")", "drills-detail", "drills-start");
                Click("drills-start");
                yield return Inspect("Drill on court (" + drill.Id + ")", "drill-bar-name", "drill-bar-count");
                yield return FinishDrill();
                yield return Inspect("Drill result (" + drill.Id + ")", "drill-end-title", "drill-end-summary", "drill-end-record");
                Click("drill-end-menu");
            }

            Click("menu-career");
            yield return Inspect("Career ladder", CareerLadder.Stages.Select(stage => "career-stage-" + stage.Number).ToArray());
            Click("career-stage-1");
            Assert.That(flow.CareerStagePlaying, Is.Zero);
            vsNow += RallyText.VsInSeconds;
            yield return Inspect("Career stage on court", "rally-score", "vs-plate-style");
            Assert.That(PlayUntil(() => rally.Phase == RallyPhase.PointOver, 60), Is.True, "The first stage point finishes.");
            // Seed the scoreboard as in ZCareerRecordTests to reach the player's serve guide and match-ball call.
            while (rally.Match.Human < rally.Match.Target - 1)
                Assert.That(rally.Match.PointWon(PlayerId.Human), Is.True);
            Refresh();
            Assert.That(Drive(() => root.Q("serve-guide").style.opacity.value >= 1, .25), Is.True);
            yield return Inspect("Player serve at match ball", "serve-guide-lob", "serve-guide-drive", "rally-referee-matchball");
            // Like ZRefereeLayoutTests, expose the prebuilt tin label without changing its text.
            Find("rally-referee-tin").style.display = DisplayStyle.Flex;
            yield return Inspect("Referee tin call", "rally-referee-tin");
            for (int i = 0; i < StrokeOfTheMatch.MinCount; i++)
                hud.Strokes.OnStroke(applied: true, perfect: true, volley: false, boast: false);
            Assert.That(rally.Match.PointWon(PlayerId.Human), Is.True);
            yield return FinishMatch(PlayerId.Human);
            yield return Inspect("Stage victory and records", "match-result-title", "match-result-record",
                "match-result-career", "match-result-highlight");
            Click("match-result-menu");

            Click("menu-records");
            yield return Inspect("Populated records", "records-title", "records-drills-value");
            Click("records-back");

            rally.StyleOverride = RivalStyleId.Completo;
            Click("menu-play");
            vsNow += RallyText.VsInSeconds;
            yield return Inspect("Match against the all-rounder", "vs-plate-style", "rally-rival-style");
            rally.PointEnded += SeedVolleyOffer;
            yield return FinishMatch(PlayerId.Rival);
            rally.PointEnded -= SeedVolleyOffer;
            yield return Inspect("Defeat and volley offer", "match-result-title", "match-result-practice-volley");
            Click("match-result-practice-volley");
            yield return Inspect("Offered volley drill", "drill-bar-name", "drill-bar-count");
            yield return FinishDrill();
            yield return Inspect("Offered volley drill result", "drill-end-play", "drill-end-summary");

            if (overflow.Count > 0)
                TestContext.WriteLine("English overflow on " + phone + Environment.NewLine + string.Join(Environment.NewLine, overflow.OrderBy(x => x)));
            Assert.That(problems, Is.Empty, selected + Environment.NewLine + string.Join(Environment.NewLine, problems.OrderBy(x => x)));
        }

        [UnityTest]
        public IEnumerator SettingsRelabelTheMatchAndTheLinkedDrill()
        {
            SaveLanguagePreference();
            yield return BootPlayer(Language.Spanish);
            Assert.That(root.Q("drill-end-play"), Is.Null, "the linked action is detached when changing the language");
            Assert.That(root.Q("match-result-challenge"), Is.Null, "the challenge action is detached when changing the language");
            Assert.That(root.Q("match-result-practice-reception"), Is.Null, "the practice offer is detached when changing the language");

            Click("menu-settings");
            Click("settings-language-english");
            Assert.That(Find<Label>("settings-title").text, Is.EqualTo("Settings"));
            Click("settings-back");
            Assert.That(Find<Button>("menu-play").text, Is.EqualTo(Loc.Get("menu.play", Language.English)));
            Assert.That(Find<Button>("menu-challenge").text, Is.EqualTo("Accept challenge"));
            Click("menu-challenge");
            Assert.That(Find<Label>("challenge-title").text, Is.EqualTo("Challenge"));
            Click("challenge-back");

            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            Click("menu-play");
            Assert.That(PlayUntil(() => rally.Phase == RallyPhase.PointOver, 60), Is.True);
            Refresh();
            yield return null;
            var next = Find<Button>("rally-next");
            Assert.That(Shown(next), Is.True);
            Assert.That(next.text, Is.EqualTo("Next"));

            yield return FinishMatch(PlayerId.Rival);
            var offer = Find<Button>("match-result-practice-reception");
            var challenge = Find<Button>("match-result-challenge");
            Assert.That(Shown(offer), Is.True);
            Assert.That(Shown(challenge), Is.True);
            string offerText = offer.text;
            string challengeText = challenge.text;
            Click("match-result-challenge");
            string copiedText = Find<Label>("match-result-copied").text;
            Click("match-result-practice-reception");
            yield return FinishDrill();

            var playAgain = Find<Button>("drill-end-play");
            Assert.That(Shown(playAgain), Is.True);
            Assert.That(new[] { playAgain.text, offerText, challengeText, copiedText }, Is.EqualTo(new[]
            {
                "Play again",
                Loc.Get("result.practiceReception", Language.English),
                Loc.Get("result.challenge", Language.English),
                Loc.Get("challenge.copied", Language.English)
            }), "linked drill action, practice offer, challenge action and copy notice");
            Click("drill-end-play");
            Assert.That(rally.Active, Is.True);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
        }

        [UnityTest]
        public IEnumerator SettingsRelabelThePlayerPicker()
        {
            SaveLanguagePreference();
            yield return BootPlayer();
            Click("menu-player");
            var title = Find<Label>("picker-title");
            Assert.That(title.text, Is.EqualTo(Loc.Get("picker.title", Language.Spanish).ToUpperInvariant()));
            Click("picker-back");
            Click("menu-settings");
            Click("settings-language-english");
            Click("settings-back");
            Click("menu-player");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
            Assert.That(title.text, Is.EqualTo(Loc.Get("picker.title", Language.English).ToUpperInvariant()));
        }

        [UnityTest]
        public IEnumerator SettingsKeepTheSavedLanguageAndStopVibration()
        {
            SaveLanguagePreference();
            SaveHaptics();
            yield return BootPlayer();
            var backend = new RecordingHaptics();
            Haptics.Backend = backend;
            Haptics.Enabled = true;
            Haptics.Impact(HapticStyle.Firm);
            Assert.That(backend.Firm, Is.EqualTo(1), "the enabled setting reaches the backend");

            Click("menu-settings");
            Click("settings-language-english");
            Click("settings-vibration");
            Assert.That(Find<Button>("settings-vibration").text, Is.EqualTo(Loc.Get("settings.vibrationOff", Language.English)));
            Haptics.Impact(HapticStyle.Firm);
            Assert.That(backend.Firm, Is.EqualTo(1), "the player switch stops impacts with preset vibration enabled");
            Assert.That(PlayerPrefs.GetInt(Haptics.PlayerKey, -1), Is.Zero);
            Assert.That(PlayerPrefs.GetInt(LanguageSettings.Key, -1), Is.EqualTo((int)LanguageChoice.English));

            var firstFlow = flow;
            // Leave the running language in Spanish and the next launch's stored choice in English.
            Click("settings-language-spanish");
            PlayerPrefs.SetInt(LanguageSettings.Key, (int)LanguageChoice.English);
            PlayerPrefs.Save();
            yield return Shutdown();
            hapticsSessionPreference.SetValue(null, null);
            bootEnvironmentOverride = typeof(AppBootstrap).GetProperty("EditorOrBatchOverride", BindingFlags.Static | BindingFlags.NonPublic);
            previousBootEnvironment = bootEnvironmentOverride.GetValue(null);
            bootEnvironmentOverride.SetValue(null, false);
            yield return Boot(Phones[0], true);
            Assert.That(flow, Is.Not.SameAs(firstFlow));
            Assert.That(PlayerPrefs.GetInt(Haptics.PlayerKey, -1), Is.Zero);
            string menuText = Find<Button>("menu-play").text;
            Click("menu-settings");
            Assert.That(Loc.Current, Is.EqualTo(Language.English), "Awake applies the stored language");
            Assert.That(menuText, Is.EqualTo("Play"), "Start builds the menu in the boot language");
            Assert.That(Haptics.PlayerOn, Is.False, "Awake applies the stored vibration preference");
            Assert.That(Find<Button>("settings-vibration").text, Is.EqualTo(Loc.Get("settings.vibrationOff", Language.English)));
        }

        [UnityTest]
        public IEnumerator SavedVibrationDoesNotMuteTheEditor([Values(false, true)] bool batchMode)
        {
            SaveHaptics();
            yield return BootPlayer();
            PlayerPrefs.SetInt(Haptics.PlayerKey, 0);
            hapticsSessionPreference.SetValue(null, null);
            var read = typeof(Haptics).GetMethod("ReadPlayerPreference", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That((bool)read.Invoke(null, new object[] { true, batchMode }), Is.True,
                "The Editor ignores the stored value, including during interactive PlayMode");

            var backend = new RecordingHaptics();
            Haptics.Backend = backend;
            Haptics.Enabled = true;
            Haptics.Impact(HapticStyle.Firm);
            Assert.That(backend.Firm, Is.EqualTo(1));
            Haptics.PlayerOn = false;
            Haptics.Impact(HapticStyle.Firm);
            Assert.That(backend.Firm, Is.EqualTo(1), "A change made during this session still mutes impacts");
        }

        private void SaveLanguagePreference()
        {
            previousLanguagePreference = ReadPreference(LanguageSettings.Key);
            restoreLanguagePreference = true;
        }

        private void SaveHaptics()
        {
            previousHapticsPreference = ReadPreference(Haptics.PlayerKey);
            previousHapticsBackend = Haptics.Backend;
            previousHapticsEnabled = Haptics.Enabled;
            hapticsSessionPreference = typeof(Haptics).GetField("playerOn", BindingFlags.Static | BindingFlags.NonPublic);
            previousHapticsSession = hapticsSessionPreference.GetValue(null);
            Haptics.PlayerOn = true;
        }

        private void RestoreSettings()
        {
            if (bootEnvironmentOverride != null)
            {
                bootEnvironmentOverride.SetValue(null, previousBootEnvironment);
                bootEnvironmentOverride = null;
            }
            if (restoreLanguagePreference)
            {
                RestorePreference(LanguageSettings.Key, previousLanguagePreference);
                restoreLanguagePreference = false;
            }
            if (hapticsSessionPreference != null)
            {
                Haptics.Backend = previousHapticsBackend;
                Haptics.Enabled = previousHapticsEnabled;
                hapticsSessionPreference.SetValue(null, previousHapticsSession);
                hapticsSessionPreference = null;
                RestorePreference(Haptics.PlayerKey, previousHapticsPreference);
            }
        }

        private static int? ReadPreference(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;

        private static void RestorePreference(string key, int? value)
        {
            if (value.HasValue) PlayerPrefs.SetInt(key, value.Value);
            else PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        private IEnumerator FinishMatch(PlayerId winner)
        {
            Assert.That(PlayUntil(() => rally.Phase == RallyPhase.MatchOver, 180), Is.True, "The match finishes.");
            Assert.That(rally.Match.Winner, Is.EqualTo(winner));
            replayNow += ReplayRecorder.TailSeconds + .1;
            recorder.Capture(1f / 60f);
            hud.Tick(RallyHud.ResultInSeconds);
            Refresh();
            yield return null;
        }

        private bool PlayUntil(Func<bool> done, double seconds)
        {
            return Drive(() =>
            {
                replayNow += StepReal;
                if (replayNow - lastCapture >= 1d / 60d)
                {
                    recorder.Capture((float)(replayNow - lastCapture));
                    lastCapture = replayNow;
                }
                return done();
            }, seconds);
        }

        private IEnumerator FinishDrill()
        {
            var run = app.ShotDrill.Current;
            double repeat = app.Tuning.Applied.Get("practice.repeatSeconds") + .1;
            for (int ball = 1; ball <= run.Drill.Launches.Count; ball++)
            {
                Assert.That(Drive(() => !app.Host.IsRunning), Is.True, "The drill ball stops.");
                app.Practice.Tick(0);
                Assert.That(run.Played, Is.EqualTo(ball));
                if (!run.Finished) app.Practice.Tick(repeat);
            }
            flow.TickDrillEnd(0);
            flow.TickDrillEnd(repeat);
            yield return null;
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
        }

        private void SeedVolleyOffer(PointResult _)
        {
            if (rally.Phase != RallyPhase.MatchOver) return;
            // ZVolleyPracticeTests exercises actual volley orders and scoring. Supply that same tally here to reach the text variant.
            var field = typeof(RallyHud).GetField("missedStrokes", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            var tally = (MissedStrokeTally)field.GetValue(hud);
            tally.Reset();
            for (int i = 0; i < 3; i++)
            {
                tally.BeginPoint(PlayerId.Human, rally.SystemFaults);
                tally.Record(new ShotRecord { Result = nameof(ShotResult.Failed), LaunchId = i }, Opportunity.Volley, true, false);
                tally.EndPoint(PlayerId.Rival, PointEndCause.DoubleBounce, 1, ReceptionResult.Late, i, rally.SystemFaults);
            }
        }

        private IEnumerator Inspect(string screen, params string[] required)
        {
            Refresh();
            yield return null;
            yield return null;
            // The HUD's Update is off in this fixture: elements placed from layout (the referee under the serve guide)
            // become visible only on a Refresh that follows a laid-out frame, as ZRefereeTests.Settle does.
            Refresh();
            yield return null;
            foreach (string name in required)
                Assert.That(Shown(Find(name)), Is.True, screen + " / " + name + " must be visible");

            // Developer-only elements are not excluded by name: the player profile must keep them hidden.
            foreach (string name in DevOnly)
                if (Shown(root.Q(name))) problems.Add(screen + " / " + name + ": developer element is visible in the player profile");

            int read = 0;
            foreach (var element in root.Query<VisualElement>().ToList().OfType<TextElement>())
            {
                if (!Shown(element) || string.IsNullOrWhiteSpace(element.text)) continue;
                read++;
                string context = screen + " / " + ElementPath(element) + ": " + element.text;
                if (language == Language.English)
                {
                    string content = ProperNames.Aggregate(element.text, (value, name) => value.Replace(name, ""));
                    // Ajustes offers each language by its own name, so a player who reads only Spanish finds it.
                    if (element.name == "settings-language-spanish")
                        Assert.That(element.text, Is.EqualTo("Español"), context);
                    else if (SpanishText.IsMatch(content)) problems.Add(context);
                    NoteOverflow(element, context);
                }
                else
                {
                    var match = EnglishText.Select(pattern => pattern.Match(element.text)).FirstOrDefault(value => value.Success);
                    if (match != null) problems.Add(context + " [English: " + match.Value + "]");
                }
            }
            Assert.That(read, Is.GreaterThan(0), screen + " must expose player text");
        }

        private static string ElementPath(VisualElement element)
        {
            var names = new Stack<string>();
            for (var ancestor = element; ancestor != null; ancestor = ancestor.parent)
                names.Push(string.IsNullOrEmpty(ancestor.name) ? ancestor.GetType().Name : ancestor.name);
            return string.Join("/", names);
        }

        private static Regex[] EnglishPatterns()
        {
            var shared = new HashSet<string>(Loc.Keys.Select(key => Loc.Get(key, Language.Spanish)), StringComparer.OrdinalIgnoreCase);
            return Loc.Keys.Where(key => Loc.Has(key, Language.English))
                .Select(key => Loc.Get(key, Language.English))
                .Where(value => !shared.Contains(value)).Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(value => value.Length)
                .Select(value => new Regex(@"(?<![\p{L}\d¡¿])" +
                    string.Join(@"[^\n]+?", FormatSlot.Split(value).Select(Regex.Escape)) + @"(?![\p{L}\d])",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)).ToArray();
        }

        private void NoteOverflow(TextElement element, string context)
        {
            if (!root.worldBound.Overlaps(element.worldBound)) return;
            bool wraps = element.resolvedStyle.whiteSpace == WhiteSpace.Normal;
            var available = element.contentRect.size;
            var measured = element.MeasureTextSize(element.text, available.x,
                wraps ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined,
                0, VisualElement.MeasureMode.Undefined);
            if (measured.x > available.x + 1.5f || measured.y > available.y + 1.5f)
                overflow.Add(context + $" ({measured.x:F1}×{measured.y:F1} in {available.x:F1}×{available.y:F1})");
        }
    }
}
