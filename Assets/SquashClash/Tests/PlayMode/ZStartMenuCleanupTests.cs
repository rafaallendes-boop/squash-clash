using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // Start menu cleanup (docs/superpowers/specs/2026-12-20-start-menu-cleanup.md): Jugar, then the four ways to play in a
    // 2×2 grid of plates, the tin, then help and more as quiet text and the switches last. Nothing leaves the menu.
    public sealed class ZStartMenuCleanupTests : ZDeviceFixture
    {
        private static readonly PhoneScreen[] TargetPhones = Phones
            .Where(p => p.Name == "SE-375x667" || p.Name == "Pro-402x874").ToArray();
        private static readonly string[] Modes = { "menu-career", "menu-drill", "menu-daily", "menu-player" };
        private static readonly string[] Help = { "menu-howto", "menu-guided-rally", "menu-records" };
        private static readonly string[] More = { "menu-challenge", "menu-settings", "menu-credits" };
        private static readonly string[] Switches = { "menu-sound", "menu-music", "menu-hand" };
        private static readonly Color Line = new Color32(165, 54, 36, 255);

        private Language priorLanguage;
        private int? priorChoice;

        [SetUp]
        public void SaveLanguage()
        {
            priorLanguage = Loc.Current;
            priorChoice = PlayerPrefs.HasKey(LanguageSettings.Key) ? PlayerPrefs.GetInt(LanguageSettings.Key) : (int?)null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return Shutdown();
            Loc.Current = priorLanguage;
            if (priorChoice.HasValue) PlayerPrefs.SetInt(LanguageSettings.Key, priorChoice.Value);
            else PlayerPrefs.DeleteKey(LanguageSettings.Key);
        }

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        private IEnumerator Open(PhoneScreen screen, Language language)
        {
            yield return Boot(screen, true);
            app.DevTools = false;
            Click("menu-settings");
            Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
            Click("settings-back");
            yield return Settle();
            // The buttons fade their background in 0.08 s (Hud.uss); let the press on «Ajustes» finish fading.
            yield return new WaitForSecondsRealtime(.3f);
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
        }

        private Rect Box(string name) => Find(name).worldBound;

        // C1: all 15 public entries (Mi Titán since 23 Dec, Jugar, 4 plates, 6 links, 3 switches) stay on the start menu, shown, enabled, labelled, and open their screen.
        [UnityTest]
        public IEnumerator EveryEntryStaysAndOpensItsScreen(
            [ValueSource(nameof(TargetPhones))] PhoneScreen screen,
            [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return Open(screen, language);
            string where = phone + " " + language;
            foreach (var name in new[] { "menu-titan", "menu-play" }.Concat(Modes).Concat(Help).Concat(More).Concat(Switches))
            {
                var button = Find<Button>(name);
                Assert.That(Shown(button), Is.True, where + ": " + name + " is shown");
                Assert.That(button.enabledInHierarchy, Is.True, where + ": " + name + " is enabled");
                Assert.That(button.text, Is.Not.Empty, where + ": " + name + " has a label");
            }
            Assert.That(Find<Button>("menu-guided-rally").text, Is.EqualTo(Loc.Get("guidedRally.replay", language)));
            Assert.That(Find<Button>("menu-daily").text, Is.EqualTo(Loc.Get("daily.title", language)));

            var screens = new Dictionary<string, FirstRunScreen[]>
            {
                { "menu-titan", new[] { FirstRunScreen.TitanEditor, FirstRunScreen.Titan } },
                { "menu-career", new[] { FirstRunScreen.Career, FirstRunScreen.CareerPoster } },
                { "menu-player", new[] { FirstRunScreen.Player } },
                { "menu-drill", new[] { FirstRunScreen.Drills } },
                { "menu-daily", new[] { FirstRunScreen.Daily } },
                { "menu-howto", new[] { FirstRunScreen.Tutorial } },
                { "menu-records", new[] { FirstRunScreen.Records } },
                { "menu-challenge", new[] { FirstRunScreen.Challenge } },
                { "menu-settings", new[] { FirstRunScreen.Settings } },
                { "menu-credits", new[] { FirstRunScreen.Credits } },
            };
            foreach (var entry in screens)
            {
                Click(entry.Key);
                yield return Settle();
                Assert.That(entry.Value, Does.Contain(flow.Screen), where + ": " + entry.Key + " opens its screen");
                flow.OpenMenu();
                yield return Settle();
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu), where + ": back on the menu after " + entry.Key);
            }
            foreach (var name in Switches)
            {
                string before = Find<Button>(name).text;
                Click(name);
                yield return Settle();
                Assert.That(Find<Button>(name).text, Is.Not.EqualTo(before), where + ": " + name + " switches");
                Click(name);
                yield return Settle();
                Assert.That(Find<Button>(name).text, Is.EqualTo(before), where + ": " + name + " switches back");
            }
            Click("menu-play");
            yield return Settle();
            Assert.That(flow.Screen, Is.Not.EqualTo(FirstRunScreen.Menu), where + ": Jugar leaves the menu");
            flow.OpenMenu();
            yield return Settle();
            Click("menu-guided-rally");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.GuidedRally), where + ": the guided entry opens the guided practice");
        }

        // C2–C5: Jugar; the modes grid; the tin; help and more as quiet text; the switches last.
        [UnityTest]
        public IEnumerator TheMenuReadsInThreeTiersUnderTheTin(
            [ValueSource(nameof(TargetPhones))] PhoneScreen screen,
            [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return Open(screen, language);
            string where = phone + " " + language;
            var play = Box("menu-play");

            // C2: a 2×2 grid of equal plates under Jugar, as wide as Jugar.
            var grid = Find("menu-modes");
            Assert.That(grid, Is.Not.Null, where + ": the menu has a modes grid");
            Assert.That(Shown(grid), Is.True, where + ": the modes grid is shown");
            foreach (var name in Modes)
            {
                Assert.That(grid.Contains(Find(name)), Is.True, where + ": " + name + " is in the modes grid");
                var plate = Find<Button>(name);
                Assert.That(plate.worldBound.height, Is.EqualTo(48).Within(.5f), where + ": " + name + " height");
                Assert.That(plate.resolvedStyle.fontSize, Is.EqualTo(15), where + ": " + name + " type size");
                Assert.That(plate.resolvedStyle.unityTextAlign, Is.EqualTo(TextAnchor.MiddleLeft), where + ": " + name + " reads from its symbol");
                Assert.That(plate.resolvedStyle.backgroundColor.a, Is.GreaterThan(.9f), where + ": " + name + " is a filled plate");
            }
            Rect career = Box("menu-career"), drill = Box("menu-drill"), daily = Box("menu-daily"), player = Box("menu-player");
            Assert.That(grid.worldBound.xMin, Is.EqualTo(play.xMin).Within(.5f), where + ": grid left edge");
            Assert.That(grid.worldBound.width, Is.EqualTo(play.width).Within(.5f), where + ": grid width");
            Assert.That(career.yMin, Is.GreaterThanOrEqualTo(play.yMax), where + ": the grid is under Jugar");
            Assert.That(career.xMin, Is.EqualTo(play.xMin).Within(.5f), where + ": Camino top left");
            Assert.That(drill.xMax, Is.EqualTo(play.xMax).Within(.5f), where + ": Entrena top right");
            Assert.That(drill.yMin, Is.EqualTo(career.yMin).Within(.5f), where + ": Camino and Entrena share the top row");
            Assert.That(daily.xMin, Is.EqualTo(career.xMin).Within(.5f), where + ": Desafío diario bottom left");
            Assert.That(player.xMax, Is.EqualTo(drill.xMax).Within(.5f), where + ": Tu jugador bottom right");
            Assert.That(player.yMin, Is.EqualTo(daily.yMin).Within(.5f), where + ": Desafío diario and Tu jugador share the bottom row");
            Assert.That(daily.yMin, Is.GreaterThanOrEqualTo(career.yMax), where + ": two rows");
            foreach (var other in new[] { drill, daily, player })
                Assert.That(other.width, Is.EqualTo(career.width).Within(.5f), where + ": the plates are the same width");
            Assert.That(drill.xMin, Is.GreaterThan(career.xMax), where + ": two columns apart");

            // C3: the tin, edge to edge, between the grid and the help row.
            var tin = Find("menu-tin");
            Assert.That(tin, Is.Not.Null, where + ": the menu has a tin");
            Assert.That(Shown(tin), Is.True, where + ": the tin is shown");
            var layer = Box("menu-layer");
            Assert.That(tin.worldBound.xMin, Is.EqualTo(layer.xMin).Within(.5f), where + ": the tin starts at the left edge");
            Assert.That(tin.worldBound.xMax, Is.EqualTo(layer.xMax).Within(.5f), where + ": the tin ends at the right edge");
            Assert.That(tin.worldBound.height, Is.EqualTo(3).Within(.5f), where + ": the tin height");
            var color = tin.resolvedStyle.backgroundColor;
            Assert.That(Mathf.Abs(color.r - Line.r) + Mathf.Abs(color.g - Line.g) + Mathf.Abs(color.b - Line.b), Is.LessThan(.02f), where + ": the tin is the line colour");
            Assert.That(color.a, Is.EqualTo(1).Within(.01f), where + ": the tin is solid");
            Assert.That(tin.worldBound.yMin, Is.GreaterThanOrEqualTo(Mathf.Max(daily.yMax, player.yMax) - .5f), where + ": the tin is under the grid");

            // C4: help (with the guided entry next to «¿Cómo se juega?») and more, under the tin, quiet text.
            var links = Find("menu-links");
            var more = Find("menu-more");
            Assert.That(links.Children().Select(c => c.name).ToArray(), Is.EqualTo(Help), where + ": the help row");
            Assert.That(more.Children().Select(c => c.name).ToArray(), Is.EqualTo(More), where + ": the more row");
            Assert.That(links.worldBound.yMin, Is.GreaterThanOrEqualTo(tin.worldBound.yMax - .5f), where + ": help is under the tin");
            Assert.That(more.worldBound.yMin, Is.GreaterThanOrEqualTo(links.worldBound.yMax - .5f), where + ": more is under help");
            float plateType = Find<Button>("menu-career").resolvedStyle.fontSize;
            foreach (var name in Help.Concat(More))
            {
                var link = Find<Button>(name);
                Assert.That(link.resolvedStyle.backgroundColor.a, Is.EqualTo(0).Within(.01f), where + ": " + name + " has no plate");
                Assert.That(link.resolvedStyle.fontSize, Is.LessThan(plateType), where + ": " + name + " is quieter than the plates");
                Assert.That(link.worldBound.xMin, Is.GreaterThanOrEqualTo(play.xMin - .5f), where + ": " + name + " within Jugar's edges");
                Assert.That(link.worldBound.xMax, Is.LessThanOrEqualTo(play.xMax + .5f), where + ": " + name + " within Jugar's edges");
            }

            // C5: the switches come last, 46 u (panel units, spec §2.1).
            var audio = Find("menu-audio");
            Assert.That(audio.worldBound.yMin, Is.GreaterThanOrEqualTo(more.worldBound.yMax - .5f), where + ": the switches are under more");
            foreach (var name in Switches)
            {
                var button = Find<Button>(name);
                Assert.That(button.parent, Is.SameAs(audio), where + ": " + name + " in the switches row");
                Assert.That(button.worldBound.height, Is.EqualTo(46).Within(.5f), where + ": " + name + " height");
            }
            foreach (var button in Find("menu-layer").Query<Button>().ToList().Where(Shown))
                Assert.That(button.worldBound.yMax, Is.LessThanOrEqualTo(audio.worldBound.yMax + .5f), where + ": " + button.name + " is not under the switches");

            AssertFits("menu-layer", where);
        }

        // C8 (23 Dec): Mi Titán is a plate as wide as Jugar over the poster, clear of its drawing.
        [UnityTest]
        public IEnumerator MyTitanIsABarOverThePoster(
            [ValueSource(nameof(Phones))] PhoneScreen screen,
            [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return Open(screen, language);
            string where = phone + " " + language;
            var titan = Find<Button>("menu-titan");
            var play = Box("menu-play");
            Assert.That(Shown(titan), Is.True, where + ": shown");
            Assert.That(titan.worldBound.height, Is.EqualTo(48).Within(.5f), where + ": height");
            Assert.That(titan.worldBound.xMin, Is.EqualTo(play.xMin).Within(.5f), where + ": left edge");
            Assert.That(titan.worldBound.xMax, Is.EqualTo(play.xMax).Within(.5f), where + ": right edge");
            Assert.That(titan.worldBound.yMax, Is.LessThanOrEqualTo(Box("menu-art").yMin + .5f), where + ": over the drawing");
            Assert.That(titan.resolvedStyle.fontSize, Is.EqualTo(15), where + ": type size of the plates");
            Assert.That(titan.resolvedStyle.backgroundColor.a, Is.GreaterThan(.9f), where + ": a filled plate");
            AssertFits("menu-layer", where);
        }

        // C6 and C7: at most six rows of buttons under a poster drawn full width; no label is cut in either language.
        [UnityTest]
        public IEnumerator SixRowsUnderAFullPosterAndNoLabelIsCut(
            [ValueSource(nameof(TargetPhones))] PhoneScreen screen,
            [Values(Language.Spanish, Language.English)] Language language,
            [Values(0, 2)] int guidedState)
        {
            yield return Boot(screen, true, guidedState: guidedState);
            app.DevTools = false;
            Click("menu-settings");
            Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
            Click("settings-back");
            yield return Settle();
            string where = phone + " " + language + " guided " + guidedState;

            var art = Box("menu-art");
            var buttons = Find("menu-layer").Query<Button>().ToList().Where(Shown).ToArray();
            var above = buttons.Where(b => b.worldBound.yMin < art.yMax).Select(b => b.name).ToArray();
            Assert.That(above, Is.EqualTo(new[] { "menu-titan" }), where + ": only Mi Titán is over the poster");
            var rows = buttons.Where(b => !above.Contains(b.name)).Select(b => Mathf.Round(b.worldBound.yMin)).Distinct().Count();
            Assert.That(rows, Is.LessThanOrEqualTo(6), where + ": rows of buttons under the poster");
            Assert.That(art.height, Is.GreaterThanOrEqualTo(art.width * 160f / 390f - .5f), where + ": the poster is drawn full width " + art);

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
        }
    }
}
