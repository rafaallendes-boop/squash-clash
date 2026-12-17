using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZGuidedStaminaTests : ZFirstRunFixture
    {
        private const string Key = "sc.hints.stamina";
        private const string Note = "rally-stamina-hint";
        private double now;
        private int? previous;
        private Language language;
        private int? languageChoice;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            previous = PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetInt(Key) : (int?)null;
            language = Loc.Current;
            languageChoice = PlayerPrefs.HasKey(LanguageSettings.Key) ? PlayerPrefs.GetInt(LanguageSettings.Key) : (int?)null;
            PlayerPrefs.DeleteKey(Key);
            FirstMatchHints.ResetForTests();
            yield return Boot(true);
            now = 100;
            StaminaHint.Now = () => now;
            FirstMatchHints.Now = () => now;
            app.DevTools = false;
            app.Tuning.Set("fatigue.enabled", 1);
            app.LaunchCurrent();
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            StaminaHint.Now = null;
            FirstMatchHints.ResetForTests();
            yield return Shutdown();
            if (previous.HasValue) PlayerPrefs.SetInt(Key, previous.Value);
            else PlayerPrefs.DeleteKey(Key);
            Loc.Current = language;
            if (languageChoice.HasValue) PlayerPrefs.SetInt(LanguageSettings.Key, languageChoice.Value);
            else PlayerPrefs.DeleteKey(LanguageSettings.Key);
        }

        private void StartPublic(bool newServe = true)
        {
            rally.SetNewServe(newServe);
            Click("menu-play");
            Refresh();
            Assert.That(rally.Match, Is.Not.Null);
        }

        private void CrossOnset()
        {
            Assert.That(Drive(() => rally.Phase == RallyPhase.HumanReception, 300), Is.True);
            var human = rally.HumanEnergy;
            Assert.That(human.Energy, Is.GreaterThanOrEqualTo(rally.FatigueSettings.Onset));
            human.Volley(human.Energy - rally.FatigueSettings.Onset + 1);
            Refresh();
            Assert.That(Shown(root.Q(Note)), Is.False, "live play is not an eligible pause");
        }

        private void Pause()
        {
            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver && rally.LastPoint.HasValue, 300), Is.True);
            hud.Tick(RallyHud.BannerInSeconds);
            Refresh();
        }

        [UnityTest]
        public IEnumerator CrossingKeepsTheStaminaNoteHiddenWhileTheServeHintIsShown()
        {
            StartPublic();
            CrossOnset();
            Pause();
            yield return null;

            Assert.That(rally.PointsPlayed, Is.EqualTo(1));
            Assert.That(hud.Hints.Shown, Is.EqualTo(HintId.Serve), "H0 occupies the first pause");
            Assert.That(hud.Hints.ShownWhere, Is.EqualTo(HintWhere.Banner));
            Assert.That(Shown(Find("rally-banner-hint")), Is.True);
            var note = Find<Label>(Note);
            Assert.That(Shown(note), Is.False);

            now += 2;
            Refresh();
            Assert.That(Shown(note), Is.False);
            Assert.That(PlayerPrefs.HasKey(Key), Is.False, "the occupied pause does not count as exposure");
        }

        [UnityTest]
        public IEnumerator CrossingDefersToAnExistingHintAndOnlySeenPreventsLaterMatches()
        {
            // H0 has priority on the first rival serve pause. Make the explicitly armed volley the banner hint.
            PlayerPrefs.SetInt(FirstMatchHints.ServeKey, 1);
            StartPublic();
            var note = Find<Label>(Note);
            hud.Hints.ArmForTests(HintId.Volley);
            CrossOnset();
            Pause();
            Assert.That(hud.Hints.Shown == HintId.Volley || rally.HumanServePause, Is.True, "the first pause is occupied");
            yield return null;
            Assert.That(Shown(note), Is.False);
            now += 2;
            Refresh();
            Assert.That(PlayerPrefs.HasKey(Key), Is.False);
            var ordinary = rally.Params.MatchPauseSeconds;
            Assert.That(Drive(() => rally.Phase != RallyPhase.PointOver, 300), Is.True);
            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver && !rally.HumanServePause &&
                rally.LastPoint.HasValue && hud.Hints.Shown == null, 300), Is.True);
            hud.Tick(RallyHud.BannerInSeconds);
            Refresh();
            yield return null;
            yield return null;
            Assert.That(Shown(note), Is.True);
            Assert.That(Shown(Find("rally-energy-human")), Is.True);
            Assert.That(note.pickingMode, Is.EqualTo(PickingMode.Ignore));
            Assert.That(note.text, Is.EqualTo(Loc.Get("hint.stamina")));
            flow.ChooseLanguage(LanguageChoice.English);
            Refresh();
            Assert.That(note.text, Is.EqualTo(Loc.Get("hint.stamina", Language.English)));
            Assert.That(rally.WaitBetweenPoints, Is.EqualTo(ordinary));
            now += .5;
            Refresh();
            flow.OpenMenu();
            Assert.That(PlayerPrefs.GetInt(Key, 0), Is.Zero);

            StartPublic(false);
            CrossOnset();
            Pause();
            yield return null;
            Assert.That(Shown(note), Is.True, "another public match can earn the note");
            now += 1;
            Refresh();
            Assert.That(PlayerPrefs.GetInt(Key, 0), Is.EqualTo(2));
            now += 3;
            Refresh();
            yield return null;
            Assert.That(Shown(note), Is.False);

            flow.OpenMenu();
            StartPublic(false);
            CrossOnset();
            Pause();
            Assert.That(Shown(note), Is.False);
        }

        [UnityTest]
        public IEnumerator RematchDevPlayAndPracticeDoNotClaimThePublicStaminaHint()
        {
            StartPublic(false);
            var note = Find<Label>(Note);
            rally.Rematch();
            CrossOnset();
            Pause();
            yield return null;
            Assert.That(Shown(note), Is.False);
            flow.OpenMenu();
            app.DevTools = true;
            Click("menu-practice");
            Click("rally-match");
            CrossOnset();
            Pause();
            yield return null;
            Assert.That(Shown(note), Is.False);
            flow.OpenMenu();
            Click("menu-practice");
            yield return null;
            Assert.That(Shown(note), Is.False);
            Assert.That(PlayerPrefs.GetInt(Key, 0), Is.Zero);
        }
    }
}
