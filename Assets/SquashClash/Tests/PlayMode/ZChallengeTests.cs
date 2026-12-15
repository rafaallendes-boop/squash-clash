using System;
using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZChallengeTests : ZDeviceFixture
    {
        private Language language, previousLanguage;
        private Action<string> previousCopy;
        private string copied;

        [SetUp]
        public void PreserveState()
        {
            previousLanguage = Loc.Current;
            previousCopy = ChallengeShare.Copy;
            copied = null;
            ChallengeShare.Copy = text => copied = text;
            ZCareerPrefs.SaveAndClear();
        }

        [OneTimeTearDown]
        public void RestorePrefs() => ZCareerPrefs.Restore();

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            SceneManager.sceneLoaded -= SelectLanguage;
            ChallengeShare.Copy = previousCopy;
            Loc.Current = previousLanguage;
            try { yield return Shutdown(); }
            finally { ZCareerPrefs.Restore(); }
        }

        private void SelectLanguage(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Main") return;
            Loc.Current = language;
            AppBootstrap.Instance.DevTools = false;
        }

        private IEnumerator OpenMenu(PhoneScreen screen, Language selected)
        {
            language = selected;
            SceneManager.sceneLoaded += SelectLanguage;
            yield return Boot(screen, true);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            rally.SetNewServe(false);
            yield return Settle();
            Assert.That(Loc.Current, Is.EqualTo(selected));
        }

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        private IEnumerator FinishWin(int human, int rival)
        {
            // Fill the real MatchScore point by point, as in ZCareerLayoutTests, then let the rally and HUD finish the game.
            for (int i = 0; i < rival; i++)
            {
                Assert.That(rally.Match.PointWon(PlayerId.Human), Is.True);
                Assert.That(rally.Match.PointWon(PlayerId.Rival), Is.True);
            }
            for (int i = rival; i < human; i++)
                Assert.That(rally.Match.PointWon(PlayerId.Human), Is.True);
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 600), Is.True);
            Assert.That(rally.Match.Human, Is.EqualTo(human));
            Assert.That(rally.Match.Rival, Is.EqualTo(rival));
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Settle();
        }

        [UnityTest]
        public IEnumerator Challenge_AcceptsALegacyShareMessageInSpanish() => AcceptLegacyMessage(Language.Spanish,
            "Te reto en Squash Clash: le gané 7–4 al Fondista (Media). Código: 32Y8SZXS");

        [UnityTest]
        public IEnumerator Challenge_AcceptsALegacyShareMessageInEnglish() => AcceptLegacyMessage(Language.English,
            "I challenge you in Squash Clash: I beat the Retriever 7–4 (Medium). Code: 32Y8SZXS");

        private IEnumerator AcceptLegacyMessage(Language selected, string message)
        {
            yield return OpenMenu(Phones[0], selected);
            Click("menu-challenge");
            yield return Settle();
            Find<TextField>("challenge-input").value = message;
            Click("challenge-play");
            yield return Settle();
            Assert.That(ChallengeCode.TryCreate(AiLevel.Medium, RivalStyleId.Fondista, 7, 4, 12, out var expected), Is.True);
            Assert.That(flow.ChallengePlaying, Is.EqualTo(expected));
            Assert.That(rally.Match, Is.Not.Null, "accepting the old message starts a real match");
            Assert.That(rally.Level, Is.EqualTo(expected.Level));
            Assert.That(rally.Style, Is.EqualTo(expected.Style));
        }

        [UnityTest]
        public IEnumerator Challenge_AcceptsSharesAndComparesAnExtendedScore()
        {
            yield return OpenMenu(Phones[0], Language.Spanish);
            Assert.That(ChallengeCode.TryCreate(AiLevel.Hard, RivalStyleId.Completo, 31, 29, 42, out var friend), Is.True);
            PlayerPrefs.SetInt(FirstRunFlow.RivalMatchesKey, 3);
            Click("menu-challenge");
            yield return Settle();
            var input = Find<TextField>("challenge-input");
            input.value = "incorrecto";
            Click("challenge-play");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Challenge));
            Assert.That(Shown(Find("challenge-error")), Is.True);
            input.value = friend.ShareText;
            Click("challenge-play");
            yield return Settle();
            Assert.That(flow.ChallengePlaying, Is.EqualTo(friend));
            Assert.That(rally.Level, Is.EqualTo(AiLevel.Hard));
            Assert.That(rally.Style, Is.EqualTo(RivalStyleId.Completo));
            Assert.That(PlayerPrefs.GetInt(FirstRunFlow.RivalMatchesKey), Is.EqualTo(3));
            long seed = rally.MatchSeed;

            yield return FinishWin(32, 30);
            Assert.That(Find<Label>("match-result-challenge-line").text,
                Is.EqualTo("Tu amigo: 31–29. Tú: 32–30. Perdiste el reto."));
            Assert.That(Shown(root.Q("match-result-challenge")), Is.True, "A 32–30 win can be shared.");
            Click("match-result-challenge");
            Assert.That(ChallengeCode.TryDecode(copied, out var shared), Is.True);
            Assert.That((shared.Human, shared.Rival, shared.MatchNumber), Is.EqualTo((32, 30, 42)));

            Click("match-result-menu");
            yield return Settle();
            Click("menu-challenge");
            yield return Settle();
            Find<TextField>("challenge-input").value = copied;
            Click("challenge-play");
            yield return Settle();
            Assert.That(flow.ChallengePlaying, Is.EqualTo(shared));
            Assert.That(rally.MatchSeed, Is.EqualTo(seed));
            yield return FinishWin(32, 30);
            Assert.That(Find<Label>("match-result-challenge-line").text,
                Is.EqualTo("Tu amigo: 32–30. Tú: 32–30. Empate en el reto."));
        }

        [UnityTest]
        public IEnumerator ShareInEditorWithoutCopyOverride_DoesNotShowCopiedNotice()
        {
            yield return OpenMenu(Phones[0], Language.Spanish);
            Assert.That(ChallengeCode.TryCreate(AiLevel.Medium, RivalStyleId.Completo, 7, 4, 1, out var friend), Is.True);
            Click("menu-challenge");
            yield return Settle();
            Find<TextField>("challenge-input").value = friend.ShareText;
            Click("challenge-play");
            yield return Settle();
            yield return FinishWin(7, 0);

            ChallengeShare.Copy = null;
            Assert.That(Shown(Find("match-result-challenge")), Is.True);
            Click("match-result-challenge");
            Assert.That(hud.ChallengeCopiedShown, Is.False, "An ignored share does not copy the challenge.");
        }

        [UnityTest]
        public IEnumerator SeededChallenge_PreservesTheLocalCounter(
            [Values(false, true)] bool hasSavedCounter,
            [Values(false, true)] bool needsPlayerConfirmation)
        {
            yield return OpenMenu(Phones[0], Language.Spanish);
            const int savedCounter = 3;
            const int friendCounter = 42;
            const string key = FirstRunFlow.RivalMatchesKey;
            if (hasSavedCounter)
            {
                PlayerPrefs.SetInt(key, savedCounter);
                rally.StyleCounter = 17;
                rally.RandomStyles = true;
            }
            else
            {
                Assert.That(rally.StyleCounter, Is.Zero, "No previous menu match");
                Assert.That(rally.RandomStyles, Is.False, "A fresh DEV match uses the fixed seed");
            }
            int localCounter = rally.StyleCounter;
            bool localRandomStyles = rally.RandomStyles;
            if (needsPlayerConfirmation) PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
            Assert.That(ChallengeCode.TryCreate(AiLevel.Hard, RivalStyleId.Completo, 7, 4, friendCounter, out var friend), Is.True);

            Click("menu-challenge");
            flow.AcceptChallenge(friend.Encode());
            if (needsPlayerConfirmation)
            {
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
                Click("picker-back");
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
                Assert.That(rally.StyleCounter, Is.EqualTo(localCounter), "Cancel before confirmation");
                Assert.That(PlayerPrefs.HasKey(key), Is.EqualTo(hasSavedCounter));
                Click("menu-challenge");
                flow.AcceptChallenge(friend.Encode());
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
                Click("picker-confirm");
            }
            Assert.That(flow.ChallengePlaying, Is.EqualTo(friend));
            long matchSeed = rally.MatchSeed;
            Assert.That(matchSeed, Is.EqualTo((long)(new RallyRng(rally.Seed * 1000003L + friendCounter).NextBits() >> 2)));
            if (hasSavedCounter)
            {
                yield return FinishWin(7, 0);
                Click("match-result-rematch");
                Assert.That(rally.MatchSeed, Is.EqualTo(matchSeed));
                Assert.That(flow.ChallengePlaying, Is.EqualTo(friend));
                yield return FinishWin(7, 0);
                Click("match-result-menu");
            }
            else
            {
                flow.OpenMenu();
            }
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(PlayerPrefs.HasKey(key), Is.EqualTo(hasSavedCounter), "Challenge must preserve whether the key exists");
            if (hasSavedCounter) Assert.That(PlayerPrefs.GetInt(key), Is.EqualTo(savedCounter));
            Assert.That(rally.StyleCounter, Is.EqualTo(localCounter), "Challenge must preserve the practice counter");

            app.DevTools = true;
            yield return Settle();
            Click("menu-practice");
            yield return Settle();
            Assert.That(Shown(Find("rally-match")), Is.True);
            Click("rally-match");
            Assert.That(rally.Active, Is.True);
            long expectedSeed = localRandomStyles
                ? (long)(new RallyRng(rally.Seed * 1000003L + localCounter).NextBits() >> 2)
                : rally.Seed;
            int expectedCounter = localRandomStyles ? localCounter + 1 : localCounter;
            Assert.That((rally.RandomStyles, rally.StyleCounter, rally.MatchSeed),
                Is.EqualTo((localRandomStyles, expectedCounter, expectedSeed)),
                "The next DEV match uses its own style setting, counter and seed");
        }

        [UnityTest]
        public IEnumerator InvalidCodeMessage_FitsTheSE([Values(Language.Spanish, Language.English)] Language selected)
        {
            yield return OpenMenu(Phones[0], selected);
            Click("menu-challenge");
            Find<TextField>("challenge-input").value = "incorrecto";
            Click("challenge-play");
            yield return Settle();

            var error = Find<Label>("challenge-error");
            Assert.That(Shown(error), Is.True);
            Assert.That(error.text, Is.EqualTo(selected == Language.Spanish
                ? "Código inválido. Revisa el código del mensaje."
                : "Invalid code. Check the code in the message."));
            AssertFits("challenge-layer", phone + " " + selected);
            var measured = error.MeasureTextSize(error.text, error.contentRect.width, VisualElement.MeasureMode.Exactly,
                0, VisualElement.MeasureMode.Undefined);
            Assert.That(error.contentRect.height, Is.GreaterThanOrEqualTo(measured.y - .5f));
            Assert.That(error.worldBound.yMax, Is.LessThanOrEqualTo(Find("challenge-play").worldBound.yMin + .5f));
        }

        [UnityTest]
        public IEnumerator FullResultAndCopyNotice_FitEveryPhone(
            [ValueSource(nameof(Phones))] PhoneScreen screen,
            [Values(Language.Spanish, Language.English)] Language selected)
        {
            yield return OpenMenu(screen, selected);
            string where = phone + " " + selected;
            AssertFits("menu-layer", where);
            Assert.That(ChallengeCode.TryCreate(AiLevel.Medium, RivalStyleId.Completo, 28, 30, 1, out var friend), Is.True);
            Click("menu-challenge");
            yield return Settle();
            AssertFits("challenge-layer", where);
            var input = Find<TextField>("challenge-input");
            Assert.That(Shown(input), Is.True);
            Assert.That(input.worldBound.height, Is.GreaterThanOrEqualTo(43.5f));
            Assert.That(input.worldBound.yMax, Is.LessThanOrEqualTo(Find("challenge-play").worldBound.yMin + .5f));
            input.value = friend.ShareText;
            Click("challenge-play");
            yield return Settle();
            hud.ReceptionPracticeMatch = rally.Match;
            yield return FinishWin(31, 29);

            // Fill the two optional labels with all five records and the longest stroke line, as in ZCompactResultCardTests.
            SetVisibleText("match-result-highlight", StrokeOfTheMatch.Line(0, 99, 0));
            SetVisibleText("match-result-record", Loc.Format("records.new", string.Join(" · ", new[]
            {
                Loc.Format("records.line.longestRally", Loc.Count("unit.strokes", 23)),
                Loc.Format("records.line.bestStreak", Loc.Count("unit.wins", 2)),
                Loc.Format("records.line.margin", Loc.Count("unit.points", 7)),
                Loc.Format("records.line.fastestWin", "4:12"),
                Loc.Format("records.line.pointStreak", Loc.Format("records.inARow", 12))
            })));
            Click("match-result-challenge");
            yield return Settle();
            var notice = Find<Label>("match-result-copied");
            Assert.That(Shown(notice), Is.True);
            Assert.That(notice.text, Is.EqualTo(Loc.Get("challenge.copied")));
            var needed = notice.MeasureTextSize(notice.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            Assert.That(needed.x, Is.LessThanOrEqualTo(notice.contentRect.width + 1.5f), where + " copy notice is cut");
            Assert.That(Shown(Find("match-result-challenge-line")), Is.True);
            Assert.That(Shown(Find("match-result-practice-reception")), Is.True);
            Assert.That(Find("match-result-card").worldBound.yMin, Is.GreaterThanOrEqualTo(Find("boot-header").worldBound.yMax));
            AssertFits("match-result", where);
        }

        private void SetVisibleText(string name, string text)
        {
            var label = Find<Label>(name);
            label.text = text;
            label.style.display = DisplayStyle.Flex;
        }
    }
}
