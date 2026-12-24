using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Shot;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    public sealed partial class FirstRunFlow
    {
        private enum GuidedDestination { Menu, Drills, Play, Stage, Challenge, Daily }

        private GuidedTutorial guided;
        private Button drillsGuided;
        private GuidedDestination guidedDestination;
        private int guidedStage;
        private ChallengeCode? guidedChallenge;
        private DailyChallenge? guidedDaily;

        private void RelabelGuidedEntry()
        {
            int progress = GuidedRallyProgress.Initialize();
            drillsGuided.text = Loc.Get(progress == 1 || progress == 2 ? "guidedRally.replay" : "guidedRally.start");
        }

        // Skipping it or going back returns to the chooser it was opened from.
        private void OpenGuidedFromDrills()
        {
            if (Screen == FirstRunScreen.Drills) OpenGuided(GuidedDestination.Drills, -1, null);
        }

        private bool TryOpenGuided(GuidedDestination destination, int stage = -1, ChallengeCode? challengeCode = null, DailyChallenge? daily = null)
        {
            if (GuidedRallyProgress.Initialize() != 0) return false;
            OpenGuided(destination, stage, challengeCode, daily);
            return true;
        }

        private void OpenGuided(GuidedDestination destination, int stage, ChallengeCode? challengeCode, DailyChallenge? daily = null)
        {
            guidedDestination = destination;
            guidedStage = stage;
            guidedChallenge = challengeCode;
            guidedDaily = daily;
            Screen = FirstRunScreen.GuidedRally;
            app.Clock.Paused = true;
            Refresh();
            StartGuidedSession();
        }

        private void StartGuidedSession()
        {
            if (Screen != FirstRunScreen.GuidedRally) return;
            guided.Begin(SkipGuided, AbandonGuided, OnForeignGuidedLaunch, () => GuidedRallyProgress.Complete(null),
                StartGuidedSession, GoFromGuidedToMatch, BackFromGuided);
        }

        private void AbandonGuided()
        {
            if (Screen == FirstRunScreen.GuidedRally) OpenMenu();
        }

        private void OnForeignGuidedLaunch()
        {
            if (!rally.Active)
            {
                AbandonGuided();
                return;
            }
            CloseGuided();
            Screen = FirstRunScreen.None;
            Refresh();
        }

        private void SkipGuided()
        {
            if (Screen == FirstRunScreen.GuidedRally)
                GuidedRallyProgress.Skip(() => LeaveGuided(guidedDestination));
        }

        private void GoFromGuidedToMatch()
        {
            if (Screen != FirstRunScreen.GuidedRally || guided.Step != GuidedStep.Summary) return;
            LeaveGuided(guidedDestination == GuidedDestination.Menu || guidedDestination == GuidedDestination.Drills
                ? GuidedDestination.Play : guidedDestination);
        }

        private void BackFromGuided()
        {
            if (Screen == FirstRunScreen.GuidedRally && guided.Step == GuidedStep.Summary)
                LeaveGuided(guidedDestination == GuidedDestination.Drills ? GuidedDestination.Drills : GuidedDestination.Menu);
        }

        private void LeaveGuided(GuidedDestination destination)
        {
            int stage = guidedStage;
            var code = guidedChallenge;
            var daily = guidedDaily;
            CloseGuided();
            if (destination == GuidedDestination.Menu || !rally.CanStart ||
                (destination == GuidedDestination.Stage && !CareerProgress.Load().IsUnlocked(stage)))
            {
                OpenMenu();
                return;
            }

            Screen = FirstRunScreen.Menu;
            switch (destination)
            {
                case GuidedDestination.Drills: ShowDrillChooser(); break;
                case GuidedDestination.Play: PlayWithSavedSettings(); break;
                case GuidedDestination.Stage: StartMatch(false, stage); break;
                case GuidedDestination.Challenge: StartMatch(false, challengeCode: code); break;
                case GuidedDestination.Daily: StartMatch(false, daily: daily); break;
            }
        }

        private void CloseGuided()
        {
            guided.End();
            guidedDestination = GuidedDestination.Menu;
            guidedStage = -1;
            guidedChallenge = null;
            guidedDaily = null;
        }
    }
}
