using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Titan;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Titan;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // The start menu with the Titan at the front (docs/superpowers/specs/2026-12-24-menu-titan-al-frente.md): the Titan opens from its
    // whole drawing, then Jugar with the player, the next stage, three ways to play, the tin and help. It replaces the tests of the
    // 2026-12-20 cleanup, whose grid, second row of links and switches are gone from this screen.
    public sealed class ZTitanMenuTests : ZDeviceFixture
    {
        private static readonly PhoneScreen[] TargetPhones = Phones
            .Where(p => p.Name == "SE-375x667" || p.Name == "Pro-402x874").ToArray();
        private static readonly int[] RoadWon = { 0, 4, 15, 16 };
        private static readonly string[] Modes = { "menu-career", "menu-drill", "menu-daily" };
        private static readonly string[] Links = { "menu-howto", "menu-records", "menu-challenge" };
        private static readonly Color Line = new Color32(165, 54, 36, 255);

        private Language priorLanguage;
        private int? priorChoice;
        private bool introWasOn;

        [SetUp]
        public void Keep()
        {
            ZCareerPrefs.SaveAndClear();
            priorLanguage = Loc.Current;
            introWasOn = MatchIntroView.On;
            MatchIntroView.On = false;
            priorChoice = PlayerPrefs.HasKey(LanguageSettings.Key) ? PlayerPrefs.GetInt(LanguageSettings.Key) : (int?)null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return Shutdown();
            MatchIntroView.On = introWasOn;
            Loc.Current = priorLanguage;
            if (priorChoice.HasValue) PlayerPrefs.SetInt(LanguageSettings.Key, priorChoice.Value);
            else PlayerPrefs.DeleteKey(LanguageSettings.Key);
            ZCareerPrefs.Restore();
        }

        [OneTimeTearDown]
        public void Restore() => ZCareerPrefs.Restore();

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        private IEnumerator Open(PhoneScreen screen, Language language = Language.Spanish, bool titan = true, int won = 0)
        {
            yield return Boot(screen, true);
            app.DevTools = false;
            if (titan) Store("Nico");
            ZCareerPrefs.Seed(won);
            Click("menu-settings");
            Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
            Click("settings-back");
            yield return Settle();
            // The buttons fade their background in 0.08 s (Hud.uss).
            yield return new WaitForSecondsRealtime(.3f);
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
        }

        private static TitanSave Store(string name, int xp = 304, int coins = 120)
        {
            var save = new TitanSave
            {
                Name = name, Active = true, Xp = xp, CoinsEarned = coins, Matches = 7, Wins = 3, Look = TitanLook.Default
            };
            PlayerPrefs.SetString(TitanProfile.Key, save.Serialize());
            return save;
        }

        // The menu reads the saves when it shows, so a save changed under it needs a trip to another screen.
        private IEnumerator Reopen()
        {
            Click("menu-records");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Records), "fixture");
            flow.OpenMenu();
            yield return Settle();
        }

        private Rect Box(string name) => Find(name).worldBound;

        private IEnumerator Opens(string where, string name, params FirstRunScreen[] screens)
        {
            var button = Find<Button>(name);
            Assert.That(Shown(button), Is.True, where + ": " + name + " is shown");
            Assert.That(button.enabledInHierarchy, Is.True, where + ": " + name + " is enabled");
            Click(name);
            yield return Settle();
            Assert.That(screens, Does.Contain(flow.Screen), where + ": " + name + " opens its screen");
        }

        // M1: nothing is lost. Every way in of the old menu is on this one or one tap further, in Ajustes or in «Entrena tu golpe».
        [UnityTest]
        public IEnumerator EveryEntryOfTheOldMenuIsStillThere(
            [ValueSource(nameof(TargetPhones))] PhoneScreen screen,
            [Values(Language.Spanish, Language.English)] Language language,
            [Values(false, true)] bool titan)
        {
            yield return Open(screen, language, titan);
            string where = phone + " " + language + (titan ? " with" : " without") + " Titan";
            var screens = new Dictionary<string, FirstRunScreen[]>
            {
                { "menu-titan", new[] { titan ? FirstRunScreen.Titan : FirstRunScreen.TitanEditor } },
                // While the Titan is the one playing, «Tu jugador» opens its sheet (FirstRunFlow.OpenPlayer, 22 Dec).
                { "menu-player", new[] { titan ? FirstRunScreen.Titan : FirstRunScreen.Player } },
                { "menu-career", new[] { FirstRunScreen.Career, FirstRunScreen.CareerPoster } },
                { "menu-drill", new[] { FirstRunScreen.Drills } },
                { "menu-daily", new[] { FirstRunScreen.Daily } },
                { "menu-howto", new[] { FirstRunScreen.Tutorial } },
                { "menu-records", new[] { FirstRunScreen.Records } },
                { "menu-challenge", new[] { FirstRunScreen.Challenge } },
                { "menu-settings", new[] { FirstRunScreen.Settings } }
            };
            foreach (var entry in screens)
            {
                if (entry.Key != "menu-settings")
                    Assert.That(Find<Button>(entry.Key).text, Is.Not.Empty, where + ": " + entry.Key + " has a label");
                yield return Opens(where, entry.Key, entry.Value);
                flow.OpenMenu();
                yield return Settle();
            }

            // The other players stay one tap further than the Titan's sheet.
            if (titan)
            {
                yield return Opens(where, "menu-player", FirstRunScreen.Titan);
                yield return Opens(where, "titan-classics", FirstRunScreen.Player);
                flow.OpenMenu();
                yield return Settle();
            }

            // Ajustes: sound, music, hand and the credits, which return to it.
            yield return Opens(where, "menu-settings", FirstRunScreen.Settings);
            foreach (var name in new[] { "settings-sound", "settings-music", "settings-hand" })
            {
                Assert.That(Shown(Find(name)), Is.True, where + ": " + name + " is in Ajustes");
                string before = Find<Button>(name).text;
                Click(name);
                yield return Settle();
                Assert.That(Find<Button>(name).text, Is.Not.EqualTo(before), where + ": " + name + " switches");
                Click(name);
                yield return Settle();
                Assert.That(Find<Button>(name).text, Is.EqualTo(before), where + ": " + name + " switches back");
            }
            yield return Opens(where, "settings-credits", FirstRunScreen.Credits);
            yield return Opens(where, "credits-back", FirstRunScreen.Settings);
            yield return Opens(where, "settings-back", FirstRunScreen.Menu);

            // «Entrena tu golpe»: the guided practice.
            yield return Opens(where, "menu-drill", FirstRunScreen.Drills);
            Assert.That(Find<Button>("drills-guided-rally").text, Is.EqualTo(Loc.Get("guidedRally.replay", language)), where);
            yield return Opens(where, "drills-guided-rally", FirstRunScreen.GuidedRally);
            flow.OpenMenu();
            yield return Settle();
            Click("menu-play");
            yield return Settle();
            Assert.That(flow.Screen, Is.Not.EqualTo(FirstRunScreen.Menu), where + ": Jugar leaves the menu");
        }

        // M2: the order and the measures.
        [UnityTest]
        public IEnumerator TheTitanLeadsAndTheRestFollowsInOrder(
            [ValueSource(nameof(TargetPhones))] PhoneScreen screen,
            [Values(Language.Spanish, Language.English)] Language language,
            [Values(false, true)] bool titan)
        {
            yield return Open(screen, language, titan);
            string where = phone + " " + language + (titan ? " with" : " without") + " Titan";
            AssertFits("menu-layer", where);
            Rect layer = Box("menu-layer"), hero = Box("menu-hero"), plate = Box("menu-titan"), figure = Box("menu-figure");
            Rect play = Box("menu-play"), player = Box("menu-player"), next = Box("menu-next"), tin = Box("menu-tin");

            Assert.That(hero.height, Is.GreaterThanOrEqualTo(layer.height * .4f), where + ": the Titan takes the largest part of the screen");
            Assert.That(plate.xMin, Is.EqualTo(layer.xMin).Within(.5f), where + ": the plate starts at the left edge");
            Assert.That(plate.xMax, Is.EqualTo(layer.xMax).Within(.5f), where + ": the plate ends at the right edge");
            Assert.That(plate.yMax, Is.EqualTo(hero.yMax).Within(.5f), where + ": the plate closes the hero");
            Assert.That(figure.yMax, Is.GreaterThanOrEqualTo(plate.yMin), where + ": the Titan stands behind its plate, with no gap");
            Assert.That(figure.xMin, Is.GreaterThanOrEqualTo(layer.xMin), where + ": the drawing is on the screen");
            Assert.That(figure.xMax, Is.LessThanOrEqualTo(layer.xMax), where + ": the drawing is on the screen");

            Assert.That(play.yMin, Is.GreaterThanOrEqualTo(plate.yMax), where + ": Jugar is under the Titan");
            Assert.That(player.yMin, Is.EqualTo(play.yMin).Within(.5f), where + ": Tu jugador is beside Jugar");
            Assert.That(player.height, Is.EqualTo(play.height).Within(.5f), where + ": as tall as Jugar");
            Assert.That(player.xMin, Is.GreaterThan(play.xMax), where + ": to its right");
            Assert.That(play.width, Is.GreaterThan(1.5f * player.width), where + ": Jugar leads its row");
            Assert.That(next.yMin, Is.GreaterThanOrEqualTo(play.yMax), where + ": the next stage is under Jugar");
            Assert.That(next.xMin, Is.EqualTo(play.xMin).Within(.5f), where + ": the card starts with Jugar");
            Assert.That(next.xMax, Is.EqualTo(player.xMax).Within(.5f), where + ": and ends with the player");

            var modes = Modes.Select(Box).ToArray();
            Assert.That(Find("menu-modes").Children().Select(c => c.name).ToArray(), Is.EqualTo(Modes), where + ": three ways to play, no place for more");
            foreach (var mode in modes)
            {
                Assert.That(mode.yMin, Is.GreaterThanOrEqualTo(next.yMax), where + ": the modes are under the card");
                Assert.That(mode.yMin, Is.EqualTo(modes[0].yMin).Within(.5f), where + ": in one row");
                Assert.That(mode.width, Is.EqualTo(modes[0].width).Within(.5f), where + ": of equal plates");
                Assert.That(mode.height, Is.EqualTo(78).Within(.5f), where + ": of the same height");
            }
            Assert.That(modes[0].xMin, Is.EqualTo(play.xMin).Within(.5f), where + ": left edge of the row");
            Assert.That(modes[2].xMax, Is.EqualTo(player.xMax).Within(1f), where + ": right edge of the row");

            Assert.That(tin.yMin, Is.GreaterThanOrEqualTo(modes[0].yMax), where + ": the tin is under what is in play");
            Assert.That(tin.xMin, Is.EqualTo(layer.xMin).Within(.5f), where + ": the tin starts at the left edge");
            Assert.That(tin.xMax, Is.EqualTo(layer.xMax).Within(.5f), where + ": the tin ends at the right edge");
            var color = Find("menu-tin").resolvedStyle.backgroundColor;
            Assert.That(Mathf.Abs(color.r - Line.r) + Mathf.Abs(color.g - Line.g) + Mathf.Abs(color.b - Line.b), Is.LessThan(.02f), where + ": the line colour");
            Assert.That(Find("menu-links").Children().Select(c => c.name).ToArray(), Is.EqualTo(Links), where + ": the help row");
            foreach (var name in Links)
            {
                Assert.That(Box(name).yMin, Is.GreaterThanOrEqualTo(tin.yMax - .5f), where + ": " + name + " is under the tin");
                Assert.That(Find(name).resolvedStyle.backgroundColor.a, Is.EqualTo(0).Within(.01f), where + ": " + name + " has no plate");
            }
        }

        // M3: a tap anywhere on the drawing opens the Titan, and Ajustes keeps its corner.
        [UnityTest]
        public IEnumerator TheWholeDrawingOpensTheTitan([ValueSource(nameof(TargetPhones))] PhoneScreen screen, [Values(false, true)] bool titan)
        {
            yield return Open(screen, titan: titan);
            var button = Find<Button>("menu-titan");
            var gear = Find<Button>("menu-settings");
            Rect hero = Box("menu-hero"), figure = Box("menu-figure");
            void Lands(Vector2 point, Button expected)
            {
                var hit = root.panel.Pick(point);
                Assert.That(hit == expected || hit != null && expected.Contains(hit), Is.True,
                    phone + ": " + point + " lands on " + hit?.name + ", not on " + expected.name);
            }
            float top = gear.worldBound.yMax + 12;
            for (int row = 0; row <= 6; row++)
                for (int column = 0; column <= 6; column++)
                    Lands(new Vector2(Mathf.Lerp(hero.xMin + 2, hero.xMax - 2, column / 6f), Mathf.Lerp(top, hero.yMax - 2, row / 6f)), button);
            Lands(figure.center, button);
            Lands(gear.worldBound.center, gear);
            Click("menu-titan");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(titan ? FirstRunScreen.Titan : FirstRunScreen.TitanEditor));
        }

        // M3: a tap just off the edge of a plate still counts, as in the menu before (RAL-211).
        [UnityTest]
        public IEnumerator ATapJustOffAPlateStillCounts([ValueSource(nameof(TargetPhones))] PhoneScreen screen)
        {
            yield return Open(screen);
            foreach (var name in Modes.Append("menu-player"))
            {
                var button = Find<Button>(name);
                var box = button.worldBound;
                foreach (float y in new[] { box.yMin - 2, box.yMax + 2 })
                {
                    var hit = root.panel.Pick(new Vector2(box.center.x, y));
                    Assert.That(hit != null && (hit == button || button.Contains(hit)), Is.True, phone + ": " + name + " at " + y + " of " + box + " lands on " + hit?.name);
                }
            }
        }

        // M4: with a Titan the plate says who it is; without one it invites to create it.
        [UnityTest]
        public IEnumerator ThePlateTellsWhoTheTitanIsOrInvitesToCreateIt([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return Open(TargetPhones[0], language, titan: false);
            Assert.That(Find<Button>("menu-titan").text, Is.EqualTo(Loc.Get("titan.create", language)));
            Assert.That(Find<Label>("menu-titan-detail").text, Is.EqualTo(Loc.Get("titan.menu.new", language)));
            Assert.That(Shown(Find("menu-titan-purse")), Is.False, "no coins before there is a Titan");

            foreach (int coins in new[] { 0, 1, 120 })
            {
                var save = Store("Nico", coins: coins);
                yield return Reopen();
                Assert.That(Find<Button>("menu-titan").text, Is.EqualTo(Loc.Get("titan.mine", language)));
                Assert.That(Find<Label>("menu-titan-detail").text, Is.EqualTo(Loc.Format("titan.menu.detail", "Nico", save.Level)));
                Assert.That(Shown(Find("menu-titan-purse")), Is.True);
                Assert.That(Find<Label>("menu-titan-coins").text, Is.EqualTo(coins.ToString()));
                Assert.That(Find<Label>("menu-titan-unit").text,
                    Is.EqualTo(Loc.Get(coins == 1 ? "titan.menu.coins.one" : "titan.menu.coins.other", language)));
                float share = Box("menu-titan-xp").width / Box("menu-titan").width;
                Assert.That(share, Is.EqualTo(TitanLevel.Into(save.Xp) / (float)TitanLevel.Step(save.Level)).Within(.01f), "the bar is the way to the next level");
            }
        }

        // M4: the developer tools offer no Titan, so the chosen player stands in the hero.
        [UnityTest]
        public IEnumerator WithTheDeveloperToolsThePlayerStandsInTheHero()
        {
            yield return Open(TargetPhones[0]);
            app.DevTools = true;
            yield return Settle();
            Assert.That(Shown(Find("menu-titan")), Is.False);
            Assert.That(Shown(Find("menu-figure")), Is.True);
            Assert.That(Box("menu-figure").yMax, Is.EqualTo(Box("menu-hero").yMax).Within(.5f), "the drawing reaches the foot of the hero");
        }

        // M5: the card says the stage to play and against whom, and one tap starts it.
        [UnityTest]
        public IEnumerator TheCardStartsTheNextStage([ValueSource(nameof(RoadWon))] int won)
        {
            yield return Open(TargetPhones[0], won: won);
            var ladder = CareerProgress.Load();
            Assert.That(ladder.Won, Is.EqualTo(won), "fixture");
            Assert.That(Find<Button>("menu-next").text, Is.EqualTo(ladder.HomeTitle));
            Assert.That(Find<Label>("menu-next-rival").text, Is.EqualTo(ladder.HomeDetail));
            Assert.That(Find<Label>("menu-next-road").text, Is.EqualTo(CareerLadder.Title));
            Click("menu-next");
            yield return Settle();
            if (won == CareerLadder.Stages.Count)
            {
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Career).Or.EqualTo(FirstRunScreen.CareerPoster), "a finished road opens its stages");
                Assert.That(rally.Match, Is.Null);
                yield break;
            }
            // The final has its poster first, as from the list of stages.
            if (CareerLadder.Stages[won].IsBossMatch)
            {
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.CareerPoster));
                ZCareerPrefs.SkipPoster(root);
                yield return Settle();
            }
            Assert.That(flow.CareerStagePlaying, Is.EqualTo(won), "the stage starts straight away");
            Assert.That(rally.Match, Is.Not.Null);
        }

        // M5: the first time, the guided practice still comes before the stage.
        [UnityTest]
        public IEnumerator TheCardOpensTheGuideTheFirstTime()
        {
            yield return Boot(TargetPhones[0], true, guidedState: 0);
            app.DevTools = false;
            yield return Settle();
            Click("menu-next");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.GuidedRally));
            Click("guided-rally-skip");
            yield return Settle();
            Assert.That(flow.CareerStagePlaying, Is.Zero, "and then goes on to the stage");
        }

        // M6: no text is cut, with the longest content each place can hold.
        [UnityTest]
        public IEnumerator NoTextIsCut(
            [ValueSource(nameof(TargetPhones))] PhoneScreen screen,
            [Values(Language.Spanish, Language.English)] Language language,
            [ValueSource(nameof(RoadWon))] int won)
        {
            yield return Open(screen, language, won: won);
            Store(new string('W', TitanName.MaxLength), xp: 100000, coins: 9999);
            yield return Reopen();
            string where = phone + " " + language + " won " + won;
            AssertFits("menu-layer", where);
            foreach (var text in Find("menu-layer").Query<TextElement>().ToList().Where(Shown))
            {
                if (string.IsNullOrWhiteSpace(text.text)) continue;
                var size = text.contentRect.size;
                var width = text.resolvedStyle.whiteSpace == WhiteSpace.Normal
                    ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined;
                var needed = text.MeasureTextSize(text.text, size.x, width, 0, VisualElement.MeasureMode.Undefined);
                string what = $"{where} {text.name} '{text.text}' needs {needed}, has {size}";
                Assert.That(needed.x, Is.LessThanOrEqualTo(size.x + 1.5f), what);
                Assert.That(needed.y, Is.LessThanOrEqualTo(size.y + 1.5f), what);
            }
            Assert.That(Box("menu-titan-detail").xMax, Is.LessThanOrEqualTo(Box("menu-titan-purse").xMin), where + ": the name stays clear of the coins");
            foreach (var name in new[] { "menu-next-road", "menu-next-rival" })
                Assert.That(Box(name).xMax, Is.LessThanOrEqualTo(Box("menu-next-face").xMin), where + ": " + name + " stays clear of the rival's face");
        }

        // M8: the sky reaches the top of the screen, behind the inset, and ends with the hero.
        [UnityTest]
        public IEnumerator TheSkyFillsTheTopOfTheScreen([ValueSource(nameof(TargetPhones))] PhoneScreen screen)
        {
            yield return Open(screen);
            Rect sky = Box("menu-dusk"), layer = Box("menu-layer");
            Assert.That(sky.yMin, Is.EqualTo(root.worldBound.yMin).Within(.5f), phone + ": from the top of the screen");
            Assert.That(sky.xMin, Is.EqualTo(layer.xMin).Within(.5f), phone.ToString());
            Assert.That(sky.xMax, Is.EqualTo(layer.xMax).Within(.5f), phone.ToString());
            Assert.That(sky.yMax, Is.EqualTo(Box("menu-hero").yMax).Within(1f), phone + ": to the foot of the hero");
        }
    }
}
