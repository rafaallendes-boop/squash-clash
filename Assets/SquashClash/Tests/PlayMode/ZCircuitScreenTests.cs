using System;
using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Circuit;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Titan;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Titan;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // «Circuito semanal», criterion 35 (spec docs/superpowers/specs/2026-12-22-circuito-temporada.md): with its fullest texts, the circuit's
    // screen and the result card of a lost semi-final fit on the smallest and on a usual phone, in both languages.
    public sealed class ZCircuitScreenTests : ZSidePointFixture
    {
        private static readonly DateTime Monday = new DateTime(2026, 12, 21);
        private static readonly int W = CircuitWeek.FromDate(Monday);

        private static CircuitSeason Played(int week, params bool[] results)
        {
            var season = CircuitSeason.Start(week);
            foreach (bool won in results) season.RecordHumanMatch(won);
            return season;
        }

        private IEnumerator OpenCircuit(int screen, Language language, CircuitSeason season)
        {
            yield return OpenMenu(Phones[screen], language);
            app.DevTools = false;
            Find("dev-toggle").style.display = DisplayStyle.None;
            flow.DailyLocalDate = () => Monday.AddDays(2);
            CircuitProgress.Save(season);
            Click("menu-daily");
            yield return Settle();
            AssertFits("daily-layer", phone + " " + language);
            Click("daily-circuit");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Circuit));
        }

        public enum Week { Monday, LostSemiFinal, Out }

        [UnityTest]
        public IEnumerator TheScreen_FitsWithItsFullestTexts([Values(0, 2)] int screen,
            [Values(Language.Spanish, Language.English)] Language language, [Values] Week week)
        {
            var season = week == Week.Monday ? Played(W - 1, true, true, true) :
                week == Week.LostSemiFinal ? Played(W, true, false) : Played(W, true, false, false);
            yield return OpenCircuit(screen, language, season);
            string where = phone + " " + language + " " + week;
            Assert.That(Shown(Find("circuit-report")), Is.EqualTo(week == Week.Monday), where);
            Assert.That(Shown(Find("circuit-projected")), Is.EqualTo(week != Week.Monday), where);
            Assert.That(Find<Label>("circuit-rematch").text, Is.EqualTo(Loc.Get(week == Week.Out ? "circuit.rematch.used" : "circuit.rematch.available")), where);
            AssertFits("circuit-layer", where);
            Assert.That(Find("circuit-ranking").worldBound.height, Is.GreaterThanOrEqualTo(59.5f), where + ": the ranking can be read");
        }

        [UnityTest]
        public IEnumerator TheCardOfALostSemiFinal_Fits([Values(Language.Spanish, Language.English)] Language language)
        {
            PlayerPrefs.SetString(TitanProfile.Key, new TitanSave { Name = "WWWWWWWWWWWW", Active = true }.Serialize());
            yield return OpenCircuit(0, language, Played(W, true));
            Click("circuit-play");
            yield return Settle();
            Assert.That(rally.Match, Is.Not.Null);
            while (!rally.Match.Finished) Assert.That(rally.Match.PointWon(PlayerId.Rival), Is.True);
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 600), Is.True, "the match ends");
            yield return OpenCard();
            string where = phone + " " + language;
            foreach (var name in new[] { "match-result-career", "match-result-titan", "match-result-next-stage", "match-result-rematch", "match-result-menu", "match-result-share" })
                Assert.That(Shown(Find(name)), Is.True, where + ": " + name);
            // Joaco Lagos plays the semi-final with Cote's persona, one of those with advice on the card.
            Assert.That(Find<Label>("match-result-persona").text, Is.EqualTo(Loc.Format("circuit.advice", CareerLadder.Stages[7].Scout)), where);
            Assert.That(Find<Label>("match-result-titan").text, Does.Contain(language == Language.Spanish ? "+35 del circuito" : "+35 from the circuit"));
            AssertFits("match-result", where);
        }
    }
}
