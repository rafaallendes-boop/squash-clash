using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using UnityEngine;
using UnityEngine.UIElements;
using static SquashClash.Runtime.Menu.WorldTourText;

namespace SquashClash.Runtime.Menu
{
    public sealed partial class FirstRunFlow
    {
        private static WorldTourCatalog Tour => WorldTourCatalog.Default;
        private static CareerStage Opponent(int index) => Tour.Stages[index].Match;
        private static bool CanPlayStage(int index)
        {
            var progress = WorldTourStore.Load(Tour);
            return progress.Writable && progress.IsOpen(index);
        }

        private WorldTourView tourView;
        private int nextStage = -1;
        internal bool CareerNextStageReady => nextStage >= 0;
        internal string ResultCups { get; private set; }
        internal string ResultGoals { get; private set; }
        internal int ResultMask { get; private set; }
        internal int EarnedMask { get; private set; }

        private void BuildCareer()
        {
            career = new VisualElement { name = "career-layer" };
            career.AddToClassList("sc-menu-layer");
            career.AddToClassList("wt-page");
            career.style.display = DisplayStyle.None;
            root.Add(career);
            careerPoster = new CareerPresentation();
            root.Add(careerPoster.View);
        }

        public void OpenCareer()
        {
            if (app == null || Screen != FirstRunScreen.Menu || !rally.CanStart) return;
            // Load the catalogue and build the scrolling surface only when the player first visits.
            tourView ??= new WorldTourView(career, Tour, Add, CloseCareer, PlayStage);
            var progress = WorldTourStore.Load(Tour);
            tourView.Show(progress, WorldTourStore.Save(progress));
            Screen = FirstRunScreen.Career;
            app.UserEvents?.Menu("career", "open");
            Refresh();
        }

        public void CloseCareer()
        {
            if (Screen != FirstRunScreen.Career) return;
            Screen = FirstRunScreen.Menu;
            app.UserEvents?.Menu("menu", "open");
            Refresh();
        }

        public void PlayStage(int index)
        {
            if (app == null || Screen != FirstRunScreen.Career || !rally.CanStart || !CanPlayStage(index)) return;
            if (!TryOpenGuided(GuidedDestination.Stage, index)) StartMatch(false, index);
        }

        // The result card owns the counted-match boundary. Read its counters only once and
        // sum all completed games (the live scoreboard in a series contains the last game only).
        internal string CareerResult(MatchSummary summary, bool counted)
        {
            nextStage = -1;
            ResultGoals = ResultCups = "";
            ResultMask = EarnedMask = 0;
            if (app == null || careerStage < 0 || !counted) return "";
            var stage = Tour.Stages[careerStage];
            if (rally.Stage != stage.Match || rally.Level != stage.Match.Level || rally.Style != stage.Match.Style
                || rally.Match == null || !rally.Match.Finished) return "";

            var progress = WorldTourStore.Load(Tour);
            if (!progress.Writable || !progress.IsOpen(careerStage)) return WorldTourView.SaveError;
            int conceded = 0;
            foreach (var game in rally.Match.CompletedGames) conceded += game.Rival;
            var facts = new WorldFacts(summary.HumanWon, summary.Perfects, summary.Volleys, summary.BoastWinners,
                summary.PointStreak, conceded, rally.SidePoints.Forehand, rally.SidePoints.Backhand);
            bool priorWin = (progress.Cups(careerStage) & 1) != 0;
            int gate = FirstLockedTour(progress);
            int earned = progress.Record(careerStage, facts);
            if (!WorldTourStore.Save(progress)) return WorldTourView.SaveError;
            if (earned != 0) WorldTourStore.MirrorCareerWins(Tour, progress);
            ResultMask = progress.Cups(careerStage);
            EarnedMask = earned;
            int gained = Count(earned);
            ResultCups = (gained == 0 ? "" : "+" + gained + Local(gained == 1 ? " nueva   ·   " : " nuevas   ·   ", " new   ·   "))
                + Count(ResultMask) + Local("/3 copas", "/3 cups");
            ResultGoals = Goals(stage, ResultMask, facts);

            bool won = summary.HumanWon;
            bool title = stage.Match.IsBoss && won;
            var outcome = !won ? CareerOutcome.Lost : priorWin ? CareerOutcome.WonAgain :
                title && stage.Match.BestOfThree ? CareerOutcome.Champion : CareerOutcome.StageWon;
            app.UserEvents?.Menu("career", "stage-" + (careerStage + 1) + "-" + outcome.ToString().ToLowerInvariant());
            app.UserEvents?.Menu("world-tour", stage.Id + "-cups-" + earned + "-total-" + progress.TotalCups);
            var destination = Tour.Tours[stage.TourIndex];
            if (title && stage.Match.BestOfThree)
            {
                Screen = FirstRunScreen.CareerPoster;
                careerPoster.Show(stage.Match, true, () => { Screen = FirstRunScreen.None; Refresh(); },
                    tour: destination, cups: progress.TotalCups);
                Refresh();
            }

            // A replay can earn the last missing cup for a destination far ahead.
            if (won && gate >= 0 && progress.TourOpen(gate))
            {
                nextStage = Tour.Tours[gate].FirstIndex;
                return Local("Nuevo destino · ", "New destination · ") + Tour.Tours[gate].Name;
            }
            if (won && progress.IsOpen(careerStage + 1)) nextStage = careerStage + 1;
            if (title)
            {
                if (stage.LegacyNumber == 16)
                {
                    if (gate == stage.TourIndex + 1) ResultGoals += "\n" + Gate(Tour, progress, gate);
                    return CareerLadder.ChampionText;
                }
                if (gate == stage.TourIndex + 1) return Gate(Tour, progress, gate);
                return destination.Reward;
            }
            if (!won || priorWin)
                return Loc.Format(!won ? "career.lost" : "career.wonAgain", Title, careerStage + 1);
            if (nextStage < 0) return destination.Name;
            return Loc.Format("career.stageWon", careerStage + 1, nextStage + 1, Opponent(nextStage).Event);
        }

        internal static int FirstLockedTour(WorldTourProgress progress)
        {
            for (int i = 1; i < Tour.Tours.Count; i++) if (!progress.TourOpen(i)) return i;
            return -1;
        }

        public void PlayNextStage()
        {
            if (app == null || careerStage < 0 || !CareerNextStageReady || !rally.CanStart || !CanPlayStage(nextStage)) return;
            int next = nextStage;
            nextStage = -1;
            app.UserEvents?.Menu("career", "career-next-stage-" + (next + 1));
            StartMatch(false, next);
        }
    }
}
