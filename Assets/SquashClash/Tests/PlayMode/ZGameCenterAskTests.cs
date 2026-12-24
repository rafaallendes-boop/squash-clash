using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // The card that asks about Game Center and its switch in Ajustes (docs/superpowers/specs/2026-12-24-aviso-game-center.md), with a Game
    // Center of the test's own in place of Apple's.
    public sealed class ZGameCenterAskTests : ZDeviceFixture
    {
        private sealed class FakeGameCenter : IGameCenterApi
        {
            public int SignIns, Sent;
            public bool SignedIn { get; private set; }
            public void SignIn(Action<bool> done) { SignIns++; SignedIn = true; done(true); }
            public void SendScore(LeaderboardScore score) => Sent++;
            public void SendProgress(string id, Action<bool> done) { Sent++; done(true); }
            public void OpenAchievements() { }
        }

        private static readonly PhoneScreen[] TargetPhones = Phones
            .Where(p => p.Name == "SE-375x667" || p.Name == "Pro-402x874").ToArray();

        private FakeGameCenter center;
        private ZPrefsBackup saved;
        private Language priorLanguage;
        private int? priorChoice;

        [SetUp]
        public void Keep()
        {
            saved = ZPrefsBackup.Capture();
            foreach (var key in ZPrefsBackup.Keys) PlayerPrefs.DeleteKey(key);
            priorLanguage = Loc.Current;
            priorChoice = PlayerPrefs.HasKey(LanguageSettings.Key) ? PlayerPrefs.GetInt(LanguageSettings.Key) : (int?)null;
            center = new FakeGameCenter();
            GameCenterService.UseForTests(center);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            try { yield return Shutdown(); }
            finally { PutBack(); }
        }

        [OneTimeTearDown]
        public void PutBack()
        {
            GameCenterService.UseForTests(null);
            if (saved == null) return;
            Loc.Current = priorLanguage;
            if (priorChoice.HasValue) PlayerPrefs.SetInt(LanguageSettings.Key, priorChoice.Value);
            else PlayerPrefs.DeleteKey(LanguageSettings.Key);
            saved.Restore();
            saved = null;
        }

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        private IEnumerator Open(PhoneScreen screen, Language language = Language.Spanish, int guidedState = 2)
        {
            yield return Boot(screen, true, guidedState);
            app.DevTools = false;
            Click("menu-settings");
            Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
            Click("settings-back");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
        }

        // What a finished match leaves, without playing one.
        private static void MatchReported() =>
            GameCenterService.Report(AchievementRules.ForMatch(new MatchAchievementFacts(true, AiLevel.Easy, false, 3, 4, 1, 0, false, 0)));

        private IEnumerator OpenCard(PhoneScreen screen, Language language = Language.Spanish)
        {
            yield return Open(screen, language);
            MatchReported();
            flow.OpenMenu();
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.GameCenter));
        }

        private static void AssertWhole(TextElement text, string where)
        {
            var size = text.contentRect.size;
            var need = text.MeasureTextSize(text.text, size.x, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
            Assert.That(need.x, Is.LessThanOrEqualTo(size.x + 1.5f), where + " " + text.name + " width");
            Assert.That(need.y, Is.LessThanOrEqualTo(size.y + 1.5f), where + " " + text.name + " height");
        }

        // A1: a match played from the menu, its result card, and the card on the way back. Nothing signs in before the yes.
        [UnityTest]
        public IEnumerator TheCardComesAfterTheFirstMatch_AndAYesSignsIn()
        {
            yield return Open(Phones[2]);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            rally.SetNewServe(false);
            Click("menu-play");
            yield return Settle();
            Assert.That(rally.Match, Is.Not.Null, "fixture: the match started");
            for (int i = 0; i < rally.Match.Target; i++) rally.Match.PointWon(PlayerId.Human);
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 600), Is.True, "the match must end");
            for (int i = 0; i < 90; i++) { hud.Tick(.1f); Refresh(); if (i % 10 == 0) yield return null; }
            Assert.That(Shown(Find("game-center-layer")), Is.False, "not over the result card");

            Click("match-result-menu");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.GameCenter));
            Assert.That(Shown(Find("game-center-card")), Is.True);
            Assert.That(Shown(Find("menu-layer")), Is.True, "the menu stays in view behind it");
            Assert.That(center.SignIns + center.Sent, Is.Zero, "nothing before the answer");

            Click("game-center-yes");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(Shown(Find("game-center-layer")), Is.False);
            Assert.That(center.SignIns, Is.EqualTo(1));
            Assert.That(center.Sent, Is.GreaterThan(0), "the first win was waiting");
            Click("menu-settings");
            yield return Settle();
            Assert.That(Find<Button>("settings-game-center").text, Is.EqualTo("Game Center: sí"));
        }

        // A2: «Ahora no» is an answer. It stays so on every later return to the menu, and Ajustes says it.
        [UnityTest]
        public IEnumerator ANo_IsNotAskedAgain()
        {
            yield return OpenCard(Phones[2]);
            Click("game-center-no");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            MatchReported();
            flow.OpenMenu();
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(center.SignIns + center.Sent, Is.Zero);
            Click("menu-records");
            yield return Settle();
            Assert.That(Shown(Find("records-achievements")), Is.False);
            Click("records-back");
            Click("menu-settings");
            yield return Settle();
            var toggle = Find<Button>("settings-game-center");
            Assert.That(toggle.text, Is.EqualTo("Game Center: no"));
            Assert.That(toggle.ClassListContains("sc-toggle--off"), Is.True);
        }

        // A3: neither the first menu nor the guided rally, still ahead, meets the card.
        [UnityTest]
        public IEnumerator TheFirstMenuAndTheGuidedRally_ComeWithoutTheCard()
        {
            yield return Open(Phones[2], guidedState: 0);
            Assert.That(Shown(Find("game-center-layer")), Is.False, "the first menu");
            MatchReported();
            flow.OpenMenu();
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu), "the guided rally is still ahead");
            Click("menu-play");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.GuidedRally));
            Assert.That(Shown(Find("game-center-layer")), Is.False, "the guided rally");
            Assert.That(center.SignIns + center.Sent, Is.Zero);
        }

        // A4: whole and inside the safe area, and nothing of the menu behind takes a touch.
        [UnityTest]
        public IEnumerator TheCardFits_AndCoversTheMenu(
            [ValueSource(nameof(TargetPhones))] PhoneScreen screen,
            [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return OpenCard(screen, language);
            string where = phone + " " + language;
            AssertFits("game-center-layer", where);
            Assert.That(Find<Label>("game-center-title").text, Is.EqualTo(language == Language.English ? "Use Game Center?" : "¿Usar Game Center?"));
            foreach (var name in new[] { "game-center-title", "game-center-text", "game-center-note", "game-center-yes", "game-center-no" })
                AssertWhole(Find<TextElement>(name), where);
            foreach (var name in new[] { "menu-titan", "menu-play", "menu-next", "menu-settings", "menu-records" })
            {
                var picked = root.panel.Pick(Find(name).worldBound.center);
                bool card = false;
                for (var e = picked; e != null; e = e.parent) card |= e.name == "game-center-layer";
                Assert.That(card, Is.True, where + ": " + name + " takes no touch under the card, got " + picked?.name);
            }
            Assert.That(flow.HoldSystemPause(), Is.True, where + ": an interruption adds no layer of its own");
        }

        // A5: the switch beside the credits, and what it does.
        [UnityTest]
        public IEnumerator TheSwitchInAjustes_FitsAndTurnsItOnAndOff(
            [ValueSource(nameof(TargetPhones))] PhoneScreen screen,
            [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return Open(screen, language);
            string where = phone + " " + language;
            Click("menu-settings");
            yield return Settle();
            var toggle = Find<Button>("settings-game-center");
            var credits = Find<Button>("settings-credits");
            string on = language == Language.English ? "Game Center: on" : "Game Center: sí";
            string off = language == Language.English ? "Game Center: off" : "Game Center: no";
            AssertFits("settings-layer", where);
            Assert.That(toggle.text, Is.EqualTo(off), "not asked yet reads as off");
            Assert.That(toggle.worldBound.yMin, Is.EqualTo(credits.worldBound.yMin).Within(1f), where + ": one row");
            Assert.That(toggle.worldBound.height, Is.EqualTo(credits.worldBound.height).Within(1f), where + ": one height");
            Click("settings-game-center");
            yield return Settle();
            Assert.That(toggle.text, Is.EqualTo(on));
            Assert.That(center.SignIns, Is.EqualTo(1));
            AssertFits("settings-layer", where + " on");
            Click("settings-game-center");
            yield return Settle();
            Assert.That(toggle.text, Is.EqualTo(off));
            MatchReported();
            Assert.That(center.Sent, Is.Zero, "off sends nothing");
        }

        // A6: a build without Game Center shows none of it, and Créditos keeps its whole row.
        [UnityTest]
        public IEnumerator WithoutGameCenter_NothingShows([ValueSource(nameof(TargetPhones))] PhoneScreen screen)
        {
            GameCenterService.UseForTests(null);
            yield return Open(screen);
            MatchReported();
            flow.OpenMenu();
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Click("menu-settings");
            yield return Settle();
            Assert.That(Shown(Find("settings-game-center")), Is.False);
            Assert.That(Find("settings-credits").worldBound.width, Is.EqualTo(Find("settings-body").contentRect.width).Within(1.5f));
            AssertFits("settings-layer", phone.ToString());
        }
    }
}
