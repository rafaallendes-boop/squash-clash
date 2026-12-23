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
    // «Circuito semanal», increment 2, criteria 21 to 26 and 34 to 38 (spec docs/superpowers/specs/2026-12-22-circuito-temporada.md): the entry on the
    // «Desafío diario» screen, the circuit screen in both languages, a round's match, the result card and Monday's notice. The score is set
    // through MatchScore.PointWon, like ZCareerNextStageTests. ZCareerPrefs saves and restores the circuit's key with the rest.
    public sealed class ZCircuitFlowTests : ZFirstRunFixture
    {
        private static readonly DateTime Monday = new DateTime(2026, 12, 21);
        private static readonly int W = CircuitWeek.FromDate(Monday);
        private DateTime date;
        private Language priorLanguage;
        private int? priorChoice;

        [SetUp]
        public void SavePrefs()
        {
            ZCareerPrefs.SaveAndClear();
            priorLanguage = Loc.Current;
            priorChoice = PlayerPrefs.HasKey(LanguageSettings.Key) ? PlayerPrefs.GetInt(LanguageSettings.Key) : (int?)null;
        }

        [OneTimeTearDown] public void RestorePrefs() { ZCareerPrefs.Restore(); }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            // A test that never booted has no Game view size to give back.
            try { if (app != null) yield return Shutdown(); }
            finally
            {
                ZCareerPrefs.Restore();
                Loc.Current = priorLanguage;
                if (priorChoice.HasValue) PlayerPrefs.SetInt(LanguageSettings.Key, priorChoice.Value);
                else PlayerPrefs.DeleteKey(LanguageSettings.Key);
                PlayerPrefs.Save();
            }
        }

        private IEnumerator OpenCircuit(Language language = Language.Spanish)
        {
            yield return Boot(true);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            date = Monday.AddDays(2);
            flow.DailyLocalDate = () => date;
            Click("menu-settings");
            Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
            Click("settings-back");
            Refresh();
            yield return null;
            Click("menu-daily");
            Refresh();
            yield return null;
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Daily));
            Assert.That(Shown(Find<Button>("daily-circuit")), Is.True, "the daily screen offers the circuit");
            Click("daily-circuit");
            Refresh();
            yield return null;
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Circuit));
        }

        private void Finish(PlayerId winner)
        {
            for (int i = 0; i < rally.Match.Target; i++) rally.Match.PointWon(winner);
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 600), Is.True, "the match must end");
            Assert.That(rally.Match.Winner, Is.EqualTo(winner));
        }

        private IEnumerator KeepUpdating()
        {
            for (int i = 0; i < 30; i++) { hud.Tick(.1f); Refresh(); if (i % 10 == 0) yield return null; }
        }

        private static CircuitSeason Saved => CircuitSeason.Parse(PlayerPrefs.GetString(CircuitProgress.Key, ""));

        private static CircuitSeason Expected(params bool[] results)
        {
            var season = CircuitSeason.Start(W);
            foreach (bool won in results) season.RecordHumanMatch(won);
            return season;
        }

        private void AssertRound(CircuitSeason season)
        {
            var rival = CircuitRoster.Players[season.NextOpponent];
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Assert.That(flow.CircuitPlaying, Is.EqualTo(rival.Index));
            Assert.That(flow.CareerStagePlaying, Is.EqualTo(-1));
            Assert.That((rally.Level, rally.Style, rally.MatchSeed), Is.EqualTo((rival.Level, rival.Style, season.MatchSeed)));
            Assert.That(rally.Match.PointsPlayed, Is.Zero);
            Assert.That(rally.PersonaId, Is.EqualTo(season.NextPersona));
            Assert.That(rally.RivalPlayDifficulty, Is.EqualTo(RivalStyle.Difficulty(rally.Params, rival.Style, rival.Level)), "no boss factors");
        }

        private IEnumerator Tap(string name)
        {
            Click(name);
            Refresh();
            yield return null;
        }

        private IEnumerator PlayOut(PlayerId winner)
        {
            Finish(winner);
            yield return KeepUpdating();
        }

        private string CardLine => Find<Label>("match-result-career").text;

        private static void StoreTitan(bool active) => PlayerPrefs.SetString(TitanProfile.Key,
            new TitanSave { Name = "Nico", Active = active }.Serialize());

        // Criteria 21 and 22
        [UnityTest]
        public IEnumerator TheScreenShowsTheWeekThePlaceTheRivalAndTheRanking(
            [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return OpenCircuit(language);
            var expected = Expected();
            Assert.That(Find<Label>("circuit-title").text, Is.EqualTo(Loc.Get("circuit.title", language)));
            Assert.That(Find<Label>("circuit-week").text, Is.EqualTo(CircuitText.WeekLabel(W)));
            Assert.That(Find<Label>("circuit-standing").text, Is.EqualTo(CircuitText.Standing(expected)));
            Assert.That(Find<Label>("circuit-next").text, Is.EqualTo(CircuitText.NextLine(expected)));
            Assert.That(Shown(Find("circuit-report")), Is.False, "no Monday notice on a first visit");
            Assert.That(Shown(Find("circuit-projected")), Is.False, "no projection before the first match");
            for (int place = 1; place <= CircuitRoster.Count; place++)
            {
                var row = Find<Label>("circuit-row-" + place);
                Assert.That(row.text, Is.EqualTo(CircuitText.RankingRow(expected, place)), "row " + place);
                Assert.That(row.ClassListContains("sc-circuit-row--you"), Is.EqualTo(place == expected.HumanPosition), "row " + place);
            }
            var play = Find<Button>("circuit-play");
            Assert.That(play.text, Is.EqualTo(CircuitText.PlayText(expected)));
            Assert.That(play.enabledInHierarchy, Is.True);
            Assert.That(Find<Button>("circuit-back").text, Is.EqualTo(Loc.Get("common.back", language)));
            Assert.That(Find<Label>("circuit-rematch").text, Is.EqualTo(CircuitText.RematchLine(expected)));
            Assert.That(Find<Label>("circuit-prize").text, Is.EqualTo(CircuitText.PrizeLine));
            foreach (var name in new[] { "circuit-title", "circuit-week", "circuit-standing", "circuit-next", "circuit-rematch", "circuit-prize", "circuit-ranking", "circuit-play", "circuit-back" })
            {
                var element = Find(name);
                Assert.That(Shown(element), Is.True, name + " is shown");
                Rect box = element.worldBound, screen = root.worldBound;
                Assert.That(box.xMin >= screen.xMin - .5f && box.yMin >= screen.yMin - .5f && box.xMax <= screen.xMax + .5f && box.yMax <= screen.yMax + .5f,
                    Is.True, name + " stays on screen: " + box + " in " + screen);
            }
            Assert.That(Find("circuit-play").worldBound.yMin, Is.GreaterThanOrEqualTo(Find("circuit-ranking").worldBound.yMax - .5f),
                "the ranking scrolls above the buttons");
            Click("circuit-back");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Daily));
        }

        // Criterion 23
        [UnityTest]
        public IEnumerator PlayingARound_UsesTheRivalsLevelAndStyle_AndTheWeeksSeed()
        {
            yield return OpenCircuit();
            Click("circuit-play");
            Refresh();
            yield return null;
            AssertRound(Expected());
        }

        // Criterion 24
        [UnityTest]
        public IEnumerator Winning_SavesTheRound_AndSiguienteRondaStartsTheSemiFinal()
        {
            yield return OpenCircuit();
            Click("circuit-play");
            Refresh();
            yield return null;
            Finish(PlayerId.Human);
            yield return KeepUpdating();
            var after = Expected(true);
            Assert.That(Find<Label>("match-result-career").text, Is.EqualTo(CircuitText.ResultLine(CircuitMatchOutcome.Advanced, after)));
            Assert.That(Saved.HumanWins, Is.EqualTo(1));
            var next = Find<Button>("match-result-next-stage");
            Assert.That(Shown(next), Is.True);
            Assert.That(next.text, Is.EqualTo(Loc.Get("circuit.nextRound")));
            Click("match-result-next-stage");
            Refresh();
            yield return null;
            AssertRound(after);
        }

        // Criterion 34
        [UnityTest]
        public IEnumerator AfterALoss_TheCardOffersTheRematchThatCounts_AndItReplaysTheRound()
        {
            yield return OpenCircuit();
            yield return Tap("circuit-play");
            yield return PlayOut(PlayerId.Rival);
            var lost = Expected(false);
            Assert.That(CardLine, Is.EqualTo(CircuitText.ResultLine(CircuitMatchOutcome.Lost, lost)));
            var rematch = Find<Button>("match-result-next-stage");
            Assert.That(Shown(rematch), Is.True);
            Assert.That(rematch.text, Is.EqualTo("Jugar la revancha"));
            Assert.That(rematch.ClassListContains("sc-button--primary"), Is.True);
            Assert.That(Find<Button>("match-result-rematch").text, Is.EqualTo("Amistoso"));

            yield return Tap("match-result-next-stage");
            AssertRound(lost);
            yield return PlayOut(PlayerId.Human);
            var saved = Expected(false, true);
            Assert.That(CardLine, Is.EqualTo(CircuitText.ResultLine(CircuitMatchOutcome.Advanced, saved)));
            Assert.That(Find<Button>("match-result-next-stage").text, Is.EqualTo(CircuitText.NextRoundText));
            Assert.That(Saved.Serialize(), Is.EqualTo(saved.Serialize()));
        }

        // Criteria 34 and 35: left for later, the rematch waits on the circuit's screen.
        [UnityTest]
        public IEnumerator TheRematch_WaitsOnTheScreen_UntilItIsPlayed()
        {
            yield return OpenCircuit();
            yield return Tap("circuit-play");
            yield return PlayOut(PlayerId.Rival);
            yield return Tap("match-result-menu");
            yield return Tap("menu-daily");
            yield return Tap("daily-circuit");
            var lost = Expected(false);
            Assert.That(Find<Label>("circuit-next").text, Is.EqualTo(CircuitText.NextLine(lost)));
            Assert.That(Find<Label>("circuit-rematch").text, Is.EqualTo("Revancha de la semana: disponible"));
            Assert.That(Find<Button>("circuit-play").enabledInHierarchy, Is.True);
            yield return Tap("circuit-play");
            AssertRound(lost);
        }

        // Criterion 36
        [UnityTest]
        public IEnumerator TheSemiFinal_IsPlayedWithABossPersona_AtTheRivalsOwnDifficulty()
        {
            yield return OpenCircuit();
            yield return Tap("circuit-play");
            Assert.That(rally.PersonaId, Is.EqualTo(RivalPersonaId.None), "quarter-final");
            yield return PlayOut(PlayerId.Human);
            yield return Tap("match-result-next-stage");
            var semi = Expected(true);
            AssertRound(semi);
            Assert.That(rally.PersonaId, Is.Not.EqualTo(RivalPersonaId.None));
            Assert.That(rally.Stage, Is.Null, "no stage of the road");
            Assert.That(rally.PersonaRivalName, Is.EqualTo(CircuitRoster.Players[semi.NextOpponent].Name));
            var plain = RivalStyle.For(rally.Params, rally.Style);
            Assert.That(rally.RivalPlayStyle, Is.Not.EqualTo(plain), "he chooses as the boss does");
        }

        // The classic «VS» screen would announce a rival drawn for a classic match, not the circuit's.
        [UnityTest]
        public IEnumerator ARound_StartsWithoutTheClassicIntro()
        {
            bool wasOn = MatchIntroView.On;
            try
            {
                MatchIntroView.On = true;
                yield return OpenCircuit();
                yield return Tap("circuit-play");
                AssertRound(Expected());
            }
            finally { MatchIntroView.On = wasOn; }
        }

        // Criterion 37
        [UnityTest]
        public IEnumerator TheTitan_IsPaidTheRoundOnce_AndAFriendlyPaysOnlyTheMatch()
        {
            yield return OpenCircuit();
            app.DevTools = false;
            StoreTitan(true);
            yield return Tap("circuit-play");
            yield return PlayOut(PlayerId.Rival);
            Assert.That(Find<Label>("match-result-titan").text, Does.EndWith("+10 monedas y +10 del circuito"));
            Assert.That(TitanProfile.Load().CoinsEarned, Is.EqualTo(20));
            Assert.That(Saved.CoinsDue, Is.Zero);

            yield return Tap("match-result-rematch");
            yield return PlayOut(PlayerId.Rival);
            Assert.That(Find<Label>("match-result-titan").text, Does.Not.Contain("circuito"));
            Assert.That(TitanProfile.Load().CoinsEarned, Is.EqualTo(30), "a friendly pays the match only");
        }

        [UnityTest]
        public IEnumerator WithoutTheTitanInUse_ThePrizeWaitsForTheNextRound()
        {
            yield return OpenCircuit();
            app.DevTools = false;
            StoreTitan(false);
            yield return Tap("circuit-play");
            yield return PlayOut(PlayerId.Human);
            Assert.That(Shown(root.Q("match-result-titan")), Is.False);
            Assert.That(Saved.CoinsDue, Is.EqualTo(CircuitSeason.RoundCoins[2]));

            TitanProfile.SetActive(true);
            yield return Tap("match-result-next-stage");
            yield return PlayOut(PlayerId.Rival);
            Assert.That(Find<Label>("match-result-titan").text, Does.EndWith("+10 monedas y +35 del circuito"));
            Assert.That(TitanProfile.Load().CoinsEarned, Is.EqualTo(45));
        }

        // Criteria 25 and 26
        [UnityTest]
        public IEnumerator LosingTheRematch_EndsTheWeek_AndMondayBringsTheNoticeAndANewTournament()
        {
            yield return OpenCircuit();
            yield return Tap("circuit-play");
            yield return PlayOut(PlayerId.Rival);
            yield return Tap("match-result-next-stage");
            yield return PlayOut(PlayerId.Rival);
            var lost = Expected(false, false);
            Assert.That(Find<Label>("match-result-career").text, Is.EqualTo(CircuitText.ResultLine(CircuitMatchOutcome.Lost, lost)));
            Assert.That(Shown(root.Q<Button>("match-result-next-stage")), Is.False);
            Assert.That(Saved.RematchUsed, Is.True);

            Click("match-result-menu");
            Refresh();
            yield return null;
            Click("menu-daily");
            Refresh();
            yield return null;
            Click("daily-circuit");
            Refresh();
            yield return null;
            Assert.That(Find<Label>("circuit-next").text, Is.EqualTo(CircuitText.NextLine(lost)));
            Assert.That(Find<Button>("circuit-play").text, Is.EqualTo(CircuitText.PlayText(lost)));
            Assert.That(Find<Button>("circuit-play").enabledInHierarchy, Is.False, "nothing to play until Monday");
            Assert.That(Shown(Find("circuit-projected")), Is.True);
            Assert.That(Find<Label>("circuit-projected").text, Is.EqualTo(CircuitText.Projected(lost)));

            date = date.AddDays(7);
            Click("circuit-back");
            Refresh();
            yield return null;
            Click("daily-circuit");
            Refresh();
            yield return null;
            var monday = Expected(false, false);
            var report = monday.Advance(W + 1);
            Assert.That(Shown(Find("circuit-report")), Is.True);
            Assert.That(Find<Label>("circuit-report").text, Is.EqualTo(CircuitText.ReportLine(report)));
            Assert.That(Find<Label>("circuit-standing").text, Is.EqualTo(CircuitText.Standing(monday)));
            Assert.That(Find<Button>("circuit-play").enabledInHierarchy, Is.True);
            Assert.That(Saved.Week, Is.EqualTo(W + 1));
        }

        [UnityTest]
        public IEnumerator AFriendlyFromTheCard_IsNotTheRematch_AndDoesNotCount()
        {
            yield return OpenCircuit();
            Click("circuit-play");
            Refresh();
            yield return null;
            Finish(PlayerId.Rival);
            yield return KeepUpdating();
            string saved = PlayerPrefs.GetString(CircuitProgress.Key, "");
            Click("match-result-rematch");
            Refresh();
            yield return null;
            Finish(PlayerId.Human);
            yield return KeepUpdating();
            Assert.That(PlayerPrefs.GetString(CircuitProgress.Key, ""), Is.EqualTo(saved));
            Assert.That(Shown(root.Q<Label>("match-result-career")), Is.False);
            Assert.That(Shown(root.Q<Button>("match-result-next-stage")), Is.False);
        }

        [UnityTest]
        public IEnumerator TheCamino_StillOffersSiguienteEtapa()
        {
            yield return Boot(true);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            Click("menu-career");
            Refresh();
            yield return null;
            Click("career-stage-1");
            Refresh();
            yield return null;
            Assert.That(flow.CircuitPlaying, Is.EqualTo(-1));
            Finish(PlayerId.Human);
            yield return KeepUpdating();
            Assert.That(Find<Button>("match-result-next-stage").text, Is.EqualTo(CareerLadder.NextStageText));
        }

        [Test]
        public void TheCircuitSave_IsBackedUpWithTheOtherKeys()
        {
            Assert.That(ZCareerPrefs.AllKeys, Does.Contain(CircuitProgress.Key));
            Assert.That(ZPrefsBackup.Keys, Does.Contain(CircuitProgress.Key));
        }
    }
}
