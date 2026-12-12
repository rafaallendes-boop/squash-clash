using System;
using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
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
        private Language language, previous;

        private void UsePlayerProfile(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Main") return;
            Loc.Current = language;
            AppBootstrap.Instance.DevTools = false;
        }

        private IEnumerator OpenMenu(PhoneScreen screen, Language selected)
        {
            previous = Loc.Current;
            language = selected;
            SceneManager.sceneLoaded += UsePlayerProfile;
            yield return Boot(screen, true);
            SceneManager.sceneLoaded -= UsePlayerProfile;
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            PlayerPrefs.DeleteKey(PlayerSelection.PreferenceKey);
            Refresh();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            SceneManager.sceneLoaded -= UsePlayerProfile;
            Loc.Current = previous;
            yield return Shutdown();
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
            Assert.That(PlayerPrefs.HasKey(PlayerSelection.PreferenceKey), Is.False);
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
        public IEnumerator OpeningTheLabReflectsTheLastMenuSelection()
        {
            previous = Loc.Current;
            PlayerPrefs.SetString(PlayerSelection.PreferenceKey, PlayerCatalog.ReferenceId);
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
            Assert.That(Find<DropdownField>("player-mobility-profile").value, Is.EqualTo(PlayerCatalog.RetrieverId));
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
