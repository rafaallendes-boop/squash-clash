using SquashClash.Core.Circuit;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    // «Circuito semanal» (spec docs/superpowers/specs/2026-12-22-circuito-temporada.md, increment 2). The start menu keeps its fourteen entries
    // and its rows (spec 2026-12-20-start-menu-cleanup), so the circuit opens from the «Desafío diario» screen: the day's challenge and the
    // week's tournament side by side. The screen shows the week's event, Monday's notice, the human's place, the next rival, the place the
    // week would leave them in and the whole ranking. «Jugar» starts the round against that rival (its level, style and a seed of the week),
    // through the same StartMatch as every other match. The result card writes the round (CareerResult) and offers «Siguiente ronda».
    public sealed partial class FirstRunFlow
    {
        private VisualElement circuitLayer;
        private Label circuitWeek, circuitReport, circuitStanding, circuitNext, circuitRematch, circuitPrize, circuitProjected;
        private Label[] circuitRows;
        private Button circuitPlay, dailyCircuit;
        private CircuitSeason circuitSeason;
        private CircuitWeekReport circuitReportPending;
        private int circuitPlaying = -1, circuitWeekPlaying, launchCircuitPlayer = -1;
        // The match on court is the round itself; once its result is in, every other match against that rival is a friendly.
        private bool circuitRoundOpen, circuitCoinsOpen;

        // The circuit rival of the match on court (a roster index), or -1.
        internal int CircuitPlaying => circuitPlaying;
        // What the result card's «Siguiente…» button reads.
        internal string NextStageText => circuitPlaying < 0 ? CareerLadder.NextStageText :
            circuitSeason.CanRematch ? CircuitText.PlayText(circuitSeason) : CircuitText.NextRoundText;
        private int CircuitToday => CircuitWeek.FromDate(ReadDailyDate());

        private void BuildCircuit()
        {
            circuitLayer = new VisualElement { name = "circuit-layer" };
            circuitLayer.AddToClassList("sc-menu-layer");
            circuitLayer.AddToClassList("sc-credits");
            circuitLayer.AddToClassList("sc-wall");
            circuitLayer.style.display = DisplayStyle.None;
            root.Add(circuitLayer);

            circuitLayer.Add(Decor("circuit-outline", "sc-menu-outline"));
            Named(circuitLayer, "circuit-title", CircuitText.Title, "sc-credits-title");
            circuitLayer.Add(Decor("circuit-rule", "sc-menu-rule"));
            var body = Row(circuitLayer, "circuit-body", "sc-credits-body");
            circuitWeek = Text("", "sc-credits-section");
            circuitWeek.name = "circuit-week";
            body.Add(circuitWeek);
            circuitReport = Text("", "sc-credits-lead");
            circuitReport.name = "circuit-report";
            body.Add(circuitReport);
            circuitStanding = Text("", "sc-credits-lead");
            circuitStanding.name = "circuit-standing";
            body.Add(circuitStanding);
            circuitNext = Text("", "sc-credits-text");
            circuitNext.name = "circuit-next";
            circuitNext.AddToClassList("sc-circuit-next");
            body.Add(circuitNext);
            circuitRematch = Text("", "sc-credits-text");
            circuitRematch.name = "circuit-rematch";
            body.Add(circuitRematch);
            circuitPrize = Text(CircuitText.PrizeLine, "sc-credits-fine");
            circuitPrize.name = "circuit-prize";
            body.Add(circuitPrize);
            circuitProjected = Text("", "sc-credits-fine");
            circuitProjected.name = "circuit-projected";
            body.Add(circuitProjected);
            var ranking = new ScrollView(ScrollViewMode.Vertical) { name = "circuit-ranking", verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ranking.AddToClassList("sc-circuit-ranking");
            body.Add(ranking);
            circuitRows = new Label[CircuitRoster.Count];
            for (int i = 0; i < circuitRows.Length; i++)
            {
                circuitRows[i] = Text("", "sc-circuit-row");
                circuitRows[i].name = "circuit-row-" + (i + 1);
                ranking.Add(circuitRows[i]);
            }
            circuitPlay = Add(circuitLayer, "circuit-play", "", PlayCircuit);
            circuitPlay.AddToClassList("sc-button--primary");
            circuitPlay.AddToClassList("sc-drills-action");
            Add(circuitLayer, "circuit-back", Loc.Get("common.back"), CloseCircuit).AddToClassList("sc-drills-action");
            circuitLayer.Add(Decor("circuit-tin", "sc-menu-tin"));
        }

        // The «Desafío diario» screen's entry, between its own two buttons.
        private void AddCircuitEntry(VisualElement layer, VisualElement before)
        {
            dailyCircuit = Add(layer, "daily-circuit", CircuitText.OpenText, OpenCircuit);
            dailyCircuit.AddToClassList("sc-drills-action");
            dailyCircuit.RemoveFromHierarchy();
            layer.Insert(layer.IndexOf(before), dailyCircuit);
        }

        public void OpenCircuit()
        {
            if (app == null || Screen != FirstRunScreen.Daily || !rally.CanStart) return;
            LoadCircuit();
            Screen = FirstRunScreen.Circuit;
            app.UserEvents?.Menu("circuit", "open");
            Refresh();
        }

        public void CloseCircuit()
        {
            if (Screen != FirstRunScreen.Circuit) return;
            circuitReportPending = null;
            ShowDaily(ReadDailyDate());
        }

        // Loading closes every week the phone did not open; what that did waits on the screen until the player leaves it.
        private void LoadCircuit()
        {
            circuitSeason = CircuitProgress.Load(CircuitToday, out var report);
            if (report != null) circuitReportPending = report;
            ShowCircuit();
        }

        private void ShowCircuit()
        {
            var season = circuitSeason;
            circuitWeek.text = CircuitText.WeekLabel(season.Week);
            bool notice = circuitReportPending != null;
            circuitReport.style.display = notice ? DisplayStyle.Flex : DisplayStyle.None;
            circuitReport.text = notice ? CircuitText.ReportLine(circuitReportPending) : "";
            circuitStanding.text = CircuitText.Standing(season);
            circuitNext.text = CircuitText.NextLine(season);
            circuitRematch.text = CircuitText.RematchLine(season);
            circuitPrize.text = CircuitText.PrizeLine; // It carries numbers, so a language change does not relabel it.
            circuitProjected.style.display = season.HumanEntered ? DisplayStyle.Flex : DisplayStyle.None;
            circuitProjected.text = CircuitText.Projected(season);
            var order = season.Ranking();
            for (int i = 0; i < circuitRows.Length; i++)
            {
                circuitRows[i].text = CircuitText.RankingRow(season, i + 1);
                circuitRows[i].EnableInClassList("sc-circuit-row--you", order[i] == CircuitRoster.HumanIndex);
            }
            circuitPlay.text = CircuitText.PlayText(season);
        }

        private void PlayCircuit()
        {
            if (app == null || Screen != FirstRunScreen.Circuit || !rally.CanStart || circuitSeason == null) return;
            // The week changed while the screen was open: show the new week before playing anything.
            if (circuitSeason.Week != CircuitToday) { LoadCircuit(); shownKey = -1; Refresh(); return; }
            int rival = circuitSeason.NextOpponent;
            if (rival < 0) return;
            circuitReportPending = null;
            if (TryOpenGuided(GuidedDestination.Circuit, circuitPlayer: rival)) return;
            StartMatch(false, circuitPlayer: rival);
        }

        // LaunchMatch's check: the round is still the one to play this week. Null (and the menu) when it is not.
        private CircuitSeason CircuitRoundToLaunch(int rival)
        {
            var season = CircuitProgress.Load(CircuitToday, out var report);
            if (report != null) circuitReportPending = report;
            circuitSeason = season;
            return season.NextOpponent == rival ? season : null;
        }

        // The semi-final and the final are played with a boss's persona (spec, §7.2); null in the quarter-finals.
        private static PersonaRival CircuitPersona(CircuitSeason season, CircuitPlayer rival) => season.NextPersona == RivalPersonaId.None ? null
            : new PersonaRival(season.NextPersona, rival.Name, CircuitText.Scout(season.NextPersona), rival.Style, rival.Level);

        // The result card's line for a counted circuit match, written once: the round goes into the save and «Siguiente ronda» opens when
        // there is one, or «Jugar la revancha» after a loss. A friendly from the card, or a match the week moved past, leaves the save alone and
        // returns "".
        private string CircuitResult(bool humanWon, bool counted)
        {
            int rival = circuitPlaying;
            circuitCoinsOpen = false;
            if (!counted || !circuitRoundOpen) return "";
            circuitRoundOpen = false;
            var player = CircuitRoster.Players[rival];
            if (rally.Level != player.Level || rally.Style != player.Style) return "";
            var season = CircuitProgress.Load(CircuitToday, out var report);
            if (report != null) circuitReportPending = report;
            circuitSeason = season;
            if (season.Week != circuitWeekPlaying || season.NextOpponent != rival) return "";
            int round = season.HumanWins;
            var outcome = season.RecordHumanMatch(humanWon);
            CircuitProgress.Save(season);
            app.UserEvents?.Menu("circuit", "round-" + (round + 1) + "-" + outcome.ToString().ToLowerInvariant());
            CareerNextStageReady = season.NextOpponent >= 0;
            circuitCoinsOpen = true;
            return CircuitText.ResultLine(outcome, season);
        }

        // The Titan's coins for the round the card just wrote, once (spec, §7.3). Called only to pay a Titan in use; otherwise they wait in the
        // save. Marked as paid before they are handed over, so closing the app in between never pays twice.
        internal int TakeCircuitCoins()
        {
            if (!circuitCoinsOpen) return 0;
            circuitCoinsOpen = false;
            int coins = circuitSeason.TakeCoins();
            if (coins > 0) CircuitProgress.Save(circuitSeason);
            return coins;
        }

        // «Siguiente ronda» or «Jugar la revancha» on the result card: the week's next match, at once. A week that moved on goes back to the menu.
        private void PlayNextCircuitRound()
        {
            if (app == null || !CareerNextStageReady || !rally.CanStart) return;
            CareerNextStageReady = false;
            var season = CircuitProgress.Load(CircuitToday, out var report);
            circuitSeason = season;
            if (report != null || season.NextOpponent < 0) { circuitReportPending = report; OpenMenu(); return; }
            app.UserEvents?.Menu("circuit", "next-round-" + (season.HumanWins + 1));
            StartMatch(false, circuitPlayer: season.NextOpponent);
        }

        private void RefreshCircuit(bool can)
        {
            circuitLayer.style.display = Screen == FirstRunScreen.Circuit ? DisplayStyle.Flex : DisplayStyle.None;
            dailyCircuit.SetEnabled(can);
            circuitPlay.SetEnabled(can && circuitSeason != null && circuitSeason.NextOpponent >= 0);
        }
    }
}
