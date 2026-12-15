using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Audio;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZPlayerPickerTests : ZDeviceFixture
    {
        private readonly Dictionary<string, int?> savedInts = new();
        private string savedLabProfile, savedPublicProfile;
        private bool previousSound;
        private float previousVolume;
        private Language language, previous;

        [SetUp]
        public void SavePreferences()
        {
            if (savedInts.Count != 0) return;
            previous = Loc.Current;
            previousSound = AudioScape.SoundOn;
            previousVolume = AudioListener.volume;
            savedLabProfile = ReadProfile(PlayerSelection.PreferenceKey);
            savedPublicProfile = ReadProfile(PlayerSelection.PublicPreferenceKey);
            foreach (string key in new[] { FirstRunFlow.TutorialSeenKey, AudioScape.SoundKey, MusicPlayer.MusicKey,
                Handedness.Key, FirstRunFlow.LevelKey, FirstRunFlow.RivalMatchesKey, FirstRunFlow.ReceivingPracticeSeenKey,
                MatchPlayerMobility.EnabledKey })
            {
                savedInts[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;
            }
        }

        private void UsePlayerProfile(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Main") return;
            Loc.Current = language;
            AppBootstrap.Instance.DevTools = false;
        }

        private IEnumerator OpenMenu(PhoneScreen screen, Language selected)
        {
            language = selected;
            SceneManager.sceneLoaded += UsePlayerProfile;
            yield return Boot(screen, true);
            SceneManager.sceneLoaded -= UsePlayerProfile;
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
            Refresh();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            SceneManager.sceneLoaded -= UsePlayerProfile;
            Loc.Current = previous;
            yield return Shutdown();
            RestorePreferences();
        }

        // Unity still runs fixture teardown if a nested shutdown assertion interrupted the case teardown.
        [OneTimeTearDown]
        public void RestorePreferences()
        {
            if (savedInts.Count == 0) return;
            AudioScape.SoundOn = previousSound;
            AudioListener.volume = previousVolume;
            foreach (var entry in savedInts)
            {
                if (entry.Value.HasValue) PlayerPrefs.SetInt(entry.Key, entry.Value.Value);
                else PlayerPrefs.DeleteKey(entry.Key);
            }
            RestoreProfile(PlayerSelection.PreferenceKey, savedLabProfile);
            RestoreProfile(PlayerSelection.PublicPreferenceKey, savedPublicProfile);
            PlayerPrefs.Save();
            savedInts.Clear();
        }

        private static string ReadProfile(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;

        private static void RestoreProfile(string key, string saved)
        {
            if (saved != null) PlayerPrefs.SetString(key, saved);
            else PlayerPrefs.DeleteKey(key);
        }

        [UnityTest]
        public IEnumerator EveryCardFitsAndCancelDoesNotSelect(
            [ValueSource(nameof(Phones))] PhoneScreen device, [Values(Language.Spanish, Language.English)] Language selected)
        {
            yield return OpenMenu(device, selected);
            Click("menu-player");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
            var camera = UnityEngine.Camera.main;
            var projection = camera.projectionMatrix;
            var world = camera.worldToCameraMatrix;
            var profiles = MatchPlayerMobility.Catalog.Players;
            var image = Find<Image>("picker-portrait");
            var target = image.image as RenderTexture;
            Assert.That(target != null && target.IsCreated(), Is.True);
            Assert.That(app.Clock.Paused, Is.True);
            var portrait = app.transform.Find("Player studio/Portrait").GetComponent<CharacterView>();
            foreach (var player in profiles)
            {
                Refresh();
                yield return null;
                yield return null;
                AssertFits("picker-layer", device + " " + selected + " " + player.Id);
                Assert.That(portrait.ProfileId, Is.EqualTo(player.Id));
                Assert.That(Find<Label>("picker-name").text, Is.EqualTo(Loc.Get("picker." + player.Id + ".name", selected).ToUpperInvariant()));
                Assert.That(Find<Label>("picker-style").text, Is.EqualTo(Loc.Get("picker." + player.Id + ".style", selected)));
                foreach (string id in new[]{"picker-strength-detail","picker-weakness-detail","picker-motion"})
                {
                    var label = Find<Label>(id);
                    float height = label.MeasureTextSize(label.text, label.contentRect.width, VisualElement.MeasureMode.Exactly,
                        0, VisualElement.MeasureMode.Undefined).y;
                    Assert.That(height, Is.LessThanOrEqualTo(label.contentRect.height + 1), label.text);
                }
                Assert.That(image.image, Is.SameAs(target));
                Assert.That(camera.projectionMatrix, Is.EqualTo(projection));
                Assert.That(camera.worldToCameraMatrix, Is.EqualTo(world));
                Click("picker-next");
            }
            Assert.That(portrait.ProfileId, Is.EqualTo(PlayerCatalog.ReferenceId));
            Click("picker-prev");
            Assert.That(portrait.ProfileId, Is.EqualTo(PlayerCatalog.TacticianId));
            Click("picker-back");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(PlayerPrefs.HasKey(PlayerSelection.PublicPreferenceKey), Is.False);
            Assert.That(target.IsCreated(), Is.False);
            yield return null;
            Assert.That(portrait == null, Is.True);
            Assert.That(rally.Active, Is.False);
        }

        [UnityTest]
        public IEnumerator FirstMatchUsesExactlyTheSelectedMovement(
            [Values(PlayerCatalog.ReferenceId, PlayerCatalog.RetrieverId, PlayerCatalog.FinisherId, PlayerCatalog.TacticianId)] string id)
        {
            yield return OpenMenu(Phones[0], Language.English);
            Assert.That(app.DevTools, Is.False);
            PlayerPrefs.SetInt(MatchPlayerMobility.EnabledKey, 0);
            Click("menu-play");
            yield return null;
            Assert.That(rally.Active, Is.False);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
            var profile = MatchPlayerMobility.Catalog.Resolve(id);
            foreach (var candidate in MatchPlayerMobility.Catalog.Players)
            {
                if (candidate.Id == id) break;
                Click("picker-next");
            }
            Click("picker-confirm");
            yield return null;
            Assert.That(rally.Match, Is.Not.Null);
            Assert.That(PlayerPicker.SavedId, Is.EqualTo(id));
            Assert.That(PlayerPrefs.GetString(PlayerSelection.PublicPreferenceKey), Is.EqualTo(id));
            Assert.That(app.Players.Human.GetComponentInChildren<CharacterView>(true).ProfileId, Is.EqualTo(id));
            Assert.That(app.transform.Find("Player studio"), Is.Null);
            var context = new RallyContext(EffectiveConfig.From(app.Tuning.Applied), rally.Params,
                new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
            CompareSteps(rally.Human, id == PlayerCatalog.ReferenceId ? context.Move : PlayerTrials.MovementFor(profile, context.Move));
            CompareSteps(rally.Rival, context.Move);
            rally.StopMode();
            Assert.That(rally.StartMode(), Is.True);
            CompareSteps(rally.Human, context.Move);
        }

        [UnityTest]
        public IEnumerator LabPreferenceDoesNotPickAPlayerInProduction()
        {
            yield return OpenMenu(Phones[0], Language.English);
            Assert.That(app.DevTools, Is.False);
            PlayerPrefs.SetString(PlayerSelection.PreferenceKey, PlayerCatalog.RetrieverId);
            PlayerPrefs.SetInt(MatchPlayerMobility.EnabledKey, 0);

            Assert.That(rally.StartMatch(), Is.True);
            var context = new RallyContext(EffectiveConfig.From(app.Tuning.Applied), rally.Params,
                new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
            CompareSteps(rally.Human, context.Move);
            rally.StopMode();

            Click("menu-play");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
            Assert.That(rally.Active, Is.False);
            Assert.That(PlayerPicker.SavedId, Is.EqualTo(PlayerCatalog.ReferenceId));
            Assert.That(Find<Label>("picker-name").text, Is.EqualTo(Loc.Get("picker.all-round.name").ToUpperInvariant()));
            Assert.That(PlayerPrefs.GetString(PlayerSelection.PreferenceKey), Is.EqualTo(PlayerCatalog.RetrieverId));
        }

        [UnityTest]
        public IEnumerator OpeningTheLabReflectsTheLastMenuSelection()
        {
            PlayerPrefs.SetString(PlayerSelection.PreferenceKey, PlayerCatalog.TacticianId);
            yield return Boot(Phones[0], true);
            Assert.That(app.DevTools, Is.True);
            Click("menu-player");
            yield return null;
            Click("picker-next");
            Click("picker-confirm");
            yield return null;
            var lab = UnityEngine.Object.FindFirstObjectByType<SquashClash.DevPanel.DevPanelView>();
            lab.Toggle();
            Assert.That(lab.IsOpen, Is.True);
            Assert.That(Find<Toggle>("player-mobility-enabled").value, Is.True);
            var profiles = Find<DropdownField>("player-mobility-profile");
            Assert.That(profiles.value, Is.EqualTo(PlayerCatalog.RetrieverId));
            profiles.value = PlayerCatalog.FinisherId;
            Assert.That(PlayerPrefs.GetString(PlayerSelection.PublicPreferenceKey), Is.EqualTo(PlayerCatalog.RetrieverId));
            lab.Toggle();
        }

        private static void CompareSteps(PlayerBody live, MoveSettings settings)
        {
            var body = live.Clone();
            var expected = new PlayerBody(body.Id, body.Position, settings);
            var target = body.Position + new Vector2(1.25f, 6f);
            foreach (var runner in new[]{body, expected})
            {
                runner.Teleport(body.Position);
                runner.MoveTo(target, 0, BodyPhase.Approaching, BodyPhase.Set);
            }
            for (int i=0; i<settings.StepHz*2; ++i)
            {
                body.Step();
                expected.Step();
                Assert.That(body.Position.Equals(expected.Position), Is.True, "position at step " + i);
                Assert.That(body.Velocity.Equals(expected.Velocity), Is.True, "velocity at step " + i);
            }
        }
    }
}
