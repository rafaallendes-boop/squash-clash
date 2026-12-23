using System;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Titan;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Titan;
using SquashClash.Runtime.Visual;
using UnityEngine;

namespace SquashClash.Runtime.Menu
{
    // The match intro in the flow (spec 2026-12-21-match-intro-vs-psa §4 to §6): it stands between a start and its launch. While it
    // presents there is no match; the launch is the same LaunchMatch as without it.
    public sealed partial class FirstRunFlow
    {
        private static readonly PlayerAttribute[] IntroBars = { PlayerAttribute.Endurance, PlayerAttribute.Power, PlayerAttribute.Control };
        private const float IntroTop = 10, IntroBottom = 23;
        // P1: what is left of a boss's four seconds once the «VS» has its own.
        private const float BossPosterSeconds = 1.8f;
        private readonly MatchIntroTimeline introTimeline = new MatchIntroTimeline();
        private MatchIntroView intro;
        private MatchIntroCard introCard;
        private MatchIntroStudio introStudio;
        private bool introStudioFailed;
        // What the player wears in this intro; null without a Titan in use.
        private TitanLook introLook;
        private Func<Transform, MatchIntroSide, MatchIntroSide, bool, int, int, MatchIntroStudio> openIntroStudio = MatchIntroStudio.Open;

        internal MatchIntroStudio IntroStudio => introStudio;
        internal double IntroElapsed => introTimeline.Elapsed;

        private void BuildMatchIntro()
        {
            intro = new MatchIntroView(TapMatchIntro);
            root.Add(intro.View);
        }

        // False: this start has no intro and goes on as before (§6).
        private bool PresentMatchIntro(bool fromPlay, int stage, ChallengeCode? challengeCode, DailyChallenge? daily)
        {
            if (!MatchIntroView.On) return false;
            var source = daily.HasValue ? MatchIntroSource.Daily : challengeCode.HasValue ? MatchIntroSource.Challenge :
                stage >= 0 ? MatchIntroSource.Career : launchCircuitPlayer >= 0 ? MatchIntroSource.Circuit : MatchIntroSource.Classic;
            var kind = MatchIntroPlan.For(source, stage >= 0 ? CareerLadder.Stages[stage] : null);
            // A boss shows its poster first and the «VS» follows it (PresentMatch).
            if (kind == MatchIntroKind.None || kind == MatchIntroKind.Boss) return false;
            if (kind == MatchIntroKind.MiniBoss)
            {
                ShowStageIntro(fromPlay, stage, challengeCode, daily);
                return true;
            }
            // §4.5: the rival LaunchMatch is about to draw, read without touching the counter.
            var style = rally.StyleOverride ?? RivalStyle.FromSeed(RallyDirector.SeedFor(rally.Seed, PlayerPrefs.GetInt(RivalMatchesKey, 0)));
            introCard = MatchIntroCard.Classic(MatchPlayerMobility.Catalog, MatchPlayerMobility.NextMatchProfile(app.DevTools), style,
                Level, MatchSetup.Format, CourtChoice.Current, IntroBars, IntroTitan?.Name);
            ShowMatchIntro(() => LaunchMatch(fromPlay, stage, challengeCode, daily));
            return true;
        }

        // The «VS» of a sub-boss or a boss: the stage's venue, event and rival, and its chapter's accent on the T.
        private void ShowStageIntro(bool fromPlay, int stage, ChallengeCode? challengeCode, DailyChallenge? daily)
        {
            var reached = CareerLadder.Stages[stage];
            introCard = MatchIntroCard.Career(MatchPlayerMobility.Catalog, MatchPlayerMobility.NextMatchProfile(app.DevTools), reached, IntroBars,
                IntroTitan?.Name);
            ShowMatchIntro(() => LaunchMatch(fromPlay, stage, challengeCode, daily), stage, CareerArt.Accent(reached.Chapter));
        }

        // Under the developer tools the lab's profile is what shows.
        private TitanSave IntroTitan => app.DevTools ? null : TitanProfile.InUse;

        private void ShowMatchIntro(Action launch, int stage = -1, Color? accent = null)
        {
            introLook = IntroTitan?.Look;
            DisposeIntroStudio();
            introStudioFailed = false;
            Screen = FirstRunScreen.MatchIntro;
            app.Clock.Paused = true;
            // The court is built under the opaque screen.
            app.SetCourtTheme(introCard.Court);
            introTimeline.Show(() => LaunchFromIntro(launch, stage));
            intro.Show(introCard, accent);
            intro.Paint(introTimeline);
            app.UserEvents?.Menu("intro", "shown");
            Refresh();
        }

        private void LaunchFromIntro(Action launch, int stage)
        {
            // The picture holds as it is and only the court is drawn from here on.
            ShowIntroFigures();
            introStudio?.StopRendering();
            // §5.4: what was possible when the screen appeared may not be any more.
            if (!rally.CanStart || stage >= 0 && !CareerProgress.Load().IsUnlocked(stage))
            {
                app.UserEvents?.Menu("intro", "cancelled");
                OpenMenu();
                return;
            }
            app.UserEvents?.Menu("intro", introTimeline.Exit == MatchIntroExit.Tapped ? "tapped" : "timeout");
            launch();
        }

        private void TapMatchIntro()
        {
            introTimeline.Tap();
            if (introTimeline.State != MatchIntroState.Idle) intro.Paint(introTimeline);
        }

        // One frame of the intro. It waits without the input focus and never adds more than the timeline's step (§5.5).
        internal void TickMatchIntro(float dt)
        {
            if (introTimeline.State == MatchIntroState.Idle) return;
            OpenIntroStudio();
            introTimeline.Advance(dt, app.DevHasInputFocus);
            if (introTimeline.State == MatchIntroState.Idle) { HideMatchIntro(); return; }
            intro.Paint(introTimeline);
            if (introTimeline.State == MatchIntroState.Presenting) ShowIntroFigures();
        }

        private void ShowIntroFigures() =>
            introStudio?.Show((float)introTimeline.Elapsed, introTimeline.PlayerEntry, introTimeline.CameraPush);

        // Once the scene has a size. Without a studio the screen keeps its texts and the match starts (§5.7).
        private void OpenIntroStudio()
        {
            if (introStudio != null || introStudioFailed || introTimeline.State != MatchIntroState.Presenting) return;
            var scene = intro.Scene.layout;
            float width = root.layout.width;
            if (!(scene.width > 0 && scene.height > 0 && width > 0)) return;
            float pixels = (safeArea != null ? safeArea.ScreenPixels.x : UnityEngine.Screen.width) / width;
            try
            {
                introStudio = openIntroStudio(transform, introCard.Player, introCard.Rival, Handedness.Left,
                    Mathf.RoundToInt(scene.width * pixels), Mathf.RoundToInt(scene.height * pixels));
                introStudio.Player.SetTitan(introLook);
                ShowIntroFigures();
                intro.SetScene(introStudio.Texture);
            }
            catch (Exception error)
            {
                introStudioFailed = true;
                Debug.LogWarning("[SquashClash] intro: no 3D studio, " + error.Message);
            }
        }

        // Out of the intro: before the launch nothing starts; after it only the screen goes.
        private void CancelMatchIntro()
        {
            if (introTimeline.State == MatchIntroState.Presenting) app.UserEvents?.Menu("intro", "cancelled");
            introTimeline.Cancel();
            HideMatchIntro();
        }

        private void HideMatchIntro()
        {
            intro?.Hide();
            DisposeIntroStudio();
        }

        private void DisposeIntroStudio()
        {
            introStudio?.Dispose();
            introStudio = null;
        }
    }
}
