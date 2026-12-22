using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // Boss notices (spec docs/superpowers/specs/2026-12-22-jefes-personalidad.md, §4.3 and §6). Points are ended on purpose (a crafted point
    // handed to the director) so that every rule is exercised without luck and without the autopilot, which shows no notice.
    public sealed class ZPersonaNoticeTests : ZDeviceFixture
    {
        private const string Note = "rally-persona-note", Line = "match-result-persona", StaminaKey = "sc.hints.stamina";
        private const int Pancho = 2, Santi = 3, Cote = 7, Nate = 11, Lucho = 15;
        private Language previousLanguage, testLanguage;
        private bool languagePending;
        private int? staminaHint;
        private bool introWasOn, celebrationWasOn;
        public static Language[] Languages = { Language.Spanish, Language.English };

        [SetUp] public void SavePrefs()
        {
            introWasOn = MatchIntroView.On; celebrationWasOn = MatchCelebrationPose.On;
            ZCareerPrefs.SaveAndClear();
            staminaHint = PlayerPrefs.HasKey(StaminaKey) ? PlayerPrefs.GetInt(StaminaKey) : (int?)null;
        }
        [OneTimeTearDown] public void RestoreAll() { RestoreLanguage(); ZCareerPrefs.Restore(); }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            try { yield return Shutdown(); }
            finally
            {
                MatchIntroView.On = introWasOn; MatchCelebrationPose.On = celebrationWasOn;
                RestoreLanguage(); ZCareerPrefs.Restore();
                if (staminaHint.HasValue) PlayerPrefs.SetInt(StaminaKey, staminaHint.Value); else PlayerPrefs.DeleteKey(StaminaKey);
            }
        }
        private void SelectLanguage(Scene scene, LoadSceneMode mode) { if (scene.name == "Main") Loc.Current = testLanguage; }
        private void RestoreLanguage()
        {
            SceneManager.sceneLoaded -= SelectLanguage;
            if (!languagePending) return;
            Loc.Current = previousLanguage; languagePending = false;
        }

        private IEnumerator Settle() { Refresh(); yield return null; yield return null; Refresh(); yield return null; }

        private IEnumerator BootGame(PhoneScreen screen, Language language = Language.Spanish, bool fatigue = false)
        {
            if (!languagePending) { previousLanguage = Loc.Current; languagePending = true; }
            testLanguage = language;
            SceneManager.sceneLoaded -= SelectLanguage; SceneManager.sceneLoaded += SelectLanguage;
            yield return Boot(screen, true);
            app.Tuning.Set("fatigue.enabled", fatigue ? 1 : 0); app.LaunchCurrent();
            app.DevTools = false;
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            yield return Settle();
        }

        private IEnumerator StartStage(int index)
        {
            if (index > 0) ZCareerPrefs.Seed(index);
            Click("menu-career"); yield return Settle();
            Click("career-stage-" + (index + 1)); yield return Settle();
            if (CareerLadder.Stages[index].IsBossMatch) { ZCareerPrefs.SkipPoster(root); yield return Settle(); }
            Assert.That(flow.CareerStagePlaying, Is.EqualTo(index), "the stage match started");
        }

        private IEnumerator Stage(int index, PhoneScreen? screen = null)
        {
            yield return BootGame(screen ?? Phones[2]);
            yield return StartStage(index);
        }

        private static ContactEvent Contact(SurfaceId surface, Vector3 point, long step)
            => new ContactEvent(surface, point, default, default, step, 0, default, default, false);

        // Ends the point in play with a winner for that side, its ball bouncing behind or in front of the short line.
        private void EndPointAs(PlayerId winner, bool longBall = false)
        {
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.HumanReception).Or.EqualTo(RallyPhase.RivalReception), "a point is in play");
            var court = app.Host.ActiveConfig.Court;
            var rules = new PointRules(court, (float)rally.Params.FootprintRadius);
            rules.Begin(winner, winner.Other());
            rules.OnBallContact(Contact(SurfaceId.FrontWall, new Vector3(court.Width * .5f, 2f, 0), 1));
            var bounce = new Vector3(court.Width * .25f, 0, longBall ? court.Length - 1f : 2f);
            rules.OnBallContact(Contact(SurfaceId.Floor, bounce, 2));
            rules.OnBallContact(Contact(SurfaceId.Floor, bounce, 3));
            Assert.That(rules.Winner, Is.EqualTo(winner), "the crafted point");
            controller.CloseReception();
            typeof(RallyDirector).GetProperty("Rules").SetValue(rally, rules);
            typeof(RallyDirector).GetMethod("EndPoint", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(rally, new object[] { ReceptionResult.NoSwing });
            Refresh();
            hud.Tick(RallyHud.BannerInSeconds);
            Refresh();
        }

        private void Resume()
        {
            rally.SkipWait(); rally.Tick(); Refresh();
            Assert.That(rally.Phase, Is.Not.EqualTo(RallyPhase.PointOver), "the next point started");
        }

        private string NoteText()
        {
            var note = Find<Label>(Note);
            return Shown(note) ? note.text : "";
        }

        // Ends a point, checks what the pause says, and that the mode announced is the one the next point is played with.
        private IEnumerator Play(PlayerId winner, bool longBall, string expected, RivalPersonaMode nextMode)
        {
            EndPointAs(winner, longBall);
            yield return Settle();
            Assert.That(NoteText(), Is.EqualTo(expected));
            Assert.That(rally.TryNextPersona(out var mode, out _), Is.True);
            Assert.That(mode, Is.EqualTo(nextMode), "announced");
            Resume();
            Assert.That(rally.PersonaMode, Is.EqualTo(nextMode), "played");
            Assert.That(NoteText(), Is.Empty, "the note leaves when the point starts");
        }

        private void ReadAs(double read)
        {
            var brain = (RivalAi)typeof(RallyDirector).GetField("rivalBrain", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(rally);
            brain.OpponentRead = read;
        }

        [UnityTest] public IEnumerator Santi_RunAndBrokenRun_AreAnnouncedForThePointToCome()
        {
            yield return Stage(Santi);
            yield return Play(PlayerId.Rival, false, "", RivalPersonaMode.Base);
            yield return Play(PlayerId.Rival, false, "Santi va en racha y se adueña de la T", RivalPersonaMode.Hot);
            yield return Play(PlayerId.Rival, false, "", RivalPersonaMode.Hot);
            // The mode change beats the weak spot.
            yield return Play(PlayerId.Human, true, "Le cortaste la racha a Santi", RivalPersonaMode.Base);
        }

        [UnityTest] public IEnumerator WeakSpot_IsSaidForDeepPointsOnly_AndTwiceAMatch()
        {
            yield return Stage(Santi);
            yield return Play(PlayerId.Human, false, "", RivalPersonaMode.Base);
            yield return Play(PlayerId.Human, true, "¡Ahí le duele! Al fondo", RivalPersonaMode.Base);
            yield return Play(PlayerId.Human, true, "¡Ahí le duele! Al fondo", RivalPersonaMode.Base);
            yield return Play(PlayerId.Human, true, "", RivalPersonaMode.Base);
        }

        [UnityTest] public IEnumerator Cote_GoesForBroke_TwoPointsDown()
        {
            yield return Stage(Cote);
            yield return Play(PlayerId.Human, true, "¡Ahí le duele! Al fondo", RivalPersonaMode.Base);
            yield return Play(PlayerId.Human, true, "Cote va al todo o nada", RivalPersonaMode.Reckless);
            yield return Play(PlayerId.Rival, false, "", RivalPersonaMode.Base);
        }

        [UnityTest] public IEnumerator Nate_ReadingAndLosingTheRead_AndTheWinnerHeDidNotRead()
        {
            yield return Stage(Nate);
            yield return Play(PlayerId.Human, false, "¡Ahí le duele! No supo leerte", RivalPersonaMode.Base);
            ReadAs(1);
            yield return Play(PlayerId.Rival, false, "Nate te está leyendo: varía", RivalPersonaMode.Reading);
            yield return Play(PlayerId.Human, true, "", RivalPersonaMode.Reading);
            ReadAs(0);
            yield return Play(PlayerId.Rival, false, "Nate ya no te lee", RivalPersonaMode.Base);
        }

        // The best-of-three final: every pause, the ones between games included, announces the mode the next point is really played with.
        [UnityTest] public IEnumerator Lucho_ThreeGames_EveryAnnouncedModeIsThePlayedOne()
        {
            yield return Stage(Lucho);
            var winners = new[] { PlayerId.Rival, PlayerId.Human, PlayerId.Rival };
            var seen = new System.Collections.Generic.List<string>();
            for (int game = 0; game < 3; game++)
                for (int point = 0; point < 7; point++)
                {
                    EndPointAs(winners[game], false);
                    if (rally.Phase == RallyPhase.MatchOver) break;
                    yield return Settle();
                    string text = NoteText();
                    if (text.Length > 0) seen.Add(text);
                    Assert.That(rally.TryNextPersona(out var mode, out int number), Is.True);
                    Resume();
                    Assert.That(rally.PersonaMode, Is.EqualTo(mode), "game " + (game + 1) + " point " + (point + 1));
                    Assert.That(rally.PersonaGame, Is.EqualTo(number));
                    Assert.That(number, Is.EqualTo(point == 6 ? game + 2 : game + 1));
                }
            Assert.That(seen, Is.EqualTo(new[]
            {
                "Bola de juego: Lucho no arriesga", "Lucho cambia de plan: sale al ataque",
                "Lucho se juega todo en este juego", "Bola de juego: Lucho no arriesga"
            }));
        }

        // A real match, with the rival choosing for itself: Nate's read moves only through his own decisions.
        [UnityTest] public IEnumerator Nate_RealPoints_AnnouncedModeIsThePlayedOne()
        {
            yield return Stage(Nate);
            rally.Autopilot = true;
            for (int point = 0; point < 12; point++)
            {
                Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver || rally.Phase == RallyPhase.MatchOver, 300), Is.True);
                if (rally.Phase == RallyPhase.MatchOver) break;
                Assert.That(rally.TryNextPersona(out var mode, out _), Is.True);
                Assert.That(NoteText(), Is.Empty, "no notice on autopilot");
                Assert.That(Drive(() => rally.Phase != RallyPhase.PointOver, 30), Is.True);
                Assert.That(rally.PersonaMode, Is.EqualTo(mode), "point " + (point + 1));
            }
        }

        [UnityTest] public IEnumerator TheNote_HidesOnPauseAndAutopilot_AndIgnoresTouches()
        {
            yield return Stage(Santi);
            EndPointAs(PlayerId.Human, true);
            yield return Settle();
            Assert.That(NoteText(), Is.Not.Empty);
            Assert.That(Find<Label>(Note).pickingMode, Is.EqualTo(PickingMode.Ignore));
            hud.TogglePause(); yield return Settle();
            Assert.That(NoteText(), Is.Empty, "paused");
            hud.TogglePause(); yield return Settle();
            Assert.That(NoteText(), Is.Not.Empty, "resumed");
            rally.Autopilot = true; yield return Settle();
            Assert.That(NoteText(), Is.Empty, "autopilot");
        }

        [UnityTest] public IEnumerator TheStaminaNote_Wins()
        {
            PlayerPrefs.DeleteKey(StaminaKey);
            // Past the first-match hint window: the crafted point ends a reception that offered a volley with none played, which
            // would arm the one-time volley hint, and a hint on the banner keeps the stamina note out of the pause.
            PlayerPrefs.SetInt(FirstMatchHints.WindowKey, 1);
            yield return BootGame(Phones[2], Language.Spanish, fatigue: true);
            rally.SetNewServe(false);
            yield return StartStage(Santi);
            EndPointAs(PlayerId.Rival);
            yield return Settle();
            Resume();
            var human = rally.HumanEnergy;
            human.Volley(human.Energy - rally.FatigueSettings.Onset + 1);
            EndPointAs(PlayerId.Rival);
            yield return Settle();
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.PointOver), "the pause after the tiring point");
            Assert.That(rally.HumanEnergy.Point.Start, Is.GreaterThanOrEqualTo(rally.FatigueSettings.Onset), "the point started fresh");
            Assert.That(rally.HumanEnergy.Point.Minimum, Is.LessThan(rally.FatigueSettings.Onset), "the point crossed the tiredness onset");
            Assert.That(app.DevHasInputFocus, Is.True, "the app has the focus");
            Assert.That(hud.Hints.Shown, Is.Null, "no first-match hint takes the pause");
            Assert.That(hud.VsPlateVisible, Is.False, "no VS plate over the pause");
            Assert.That(rally.TryNextPersona(out var mode, out _), Is.True, "the boss is read for the next point");
            Assert.That(mode, Is.EqualTo(RivalPersonaMode.Hot), "there is a boss notice to hold back");
            Assert.That(Shown(Find("rally-stamina-hint")), Is.True, "the stamina note is up");
            Assert.That(NoteText(), Is.Empty, "one note at a time");
        }

        [UnityTest] public IEnumerator OtherStages_AndTheQuickMatch_ShowNothing()
        {
            yield return Stage(0);
            EndPointAs(PlayerId.Human, true);
            yield return Settle();
            Assert.That(NoteText(), Is.Empty);
            Assert.That(rally.TryNextPersona(out _, out _), Is.False);
            flow.OpenMenu(); yield return Settle();
            Click("menu-play"); yield return Settle();
            EndPointAs(PlayerId.Human, true);
            yield return Settle();
            Assert.That(NoteText(), Is.Empty);
        }

        // A mini-boss plays with his habit and says nothing (§4.3): no weak-spot note for long winners, no card line on a win or a loss.
        [UnityTest] public IEnumerator AMiniBoss_ShowsNoNote_AndNoResultLine()
        {
            yield return Stage(Pancho);
            Assert.That(rally.PersonaId, Is.EqualTo(RivalPersonaId.Mover));
            yield return Play(PlayerId.Human, true, "", RivalPersonaMode.Base);
            yield return Play(PlayerId.Human, true, "", RivalPersonaMode.Base);
            yield return Finish(PlayerId.Human, 7);
            Assert.That(ResultLine(), Is.Empty, "win");
            Click("match-result-rematch"); yield return Settle();
            yield return Finish(PlayerId.Rival, 0);
            Assert.That(ResultLine(), Is.Empty, "loss");
        }

        [UnityTest] public IEnumerator Leaving_ClearsThePersona()
        {
            yield return Stage(Santi);
            yield return Play(PlayerId.Rival, false, "", RivalPersonaMode.Base);
            yield return Play(PlayerId.Rival, false, "Santi va en racha y se adueña de la T", RivalPersonaMode.Hot);
            rally.StopMode(); Refresh();
            Assert.That(rally.PersonaId, Is.EqualTo(RivalPersonaId.None));
            Assert.That(rally.PersonaMode, Is.EqualTo(RivalPersonaMode.Base));
            Assert.That(NoteText(), Is.Empty);
        }

        private void AssertNoteClear(string context)
        {
            var note = Find<Label>(Note);
            Assert.That(Shown(note), Is.True, context + ": the note is shown");
            var bounds = note.worldBound; var safe = Safe;
            Assert.That(bounds.xMin >= safe.xMin - .5f && bounds.xMax <= safe.xMax + .5f && bounds.yMin >= safe.yMin - .5f && bounds.yMax <= safe.yMax + .5f,
                Is.True, context + ": " + bounds + " is outside the safe area " + safe);
            foreach (var name in new[] { "boot-header", "rally-score", "rally-banner-card", "rally-referee-card", "serve-guide-line", "serve-guide-lob",
                "serve-guide-drive", "serve-guide-hint", "rally-next" })
            {
                var other = root.Q(name);
                if (other != null && Shown(other)) Assert.That(bounds.Overlaps(other.worldBound), Is.False, context + ": over " + name + " " + other.worldBound);
            }
        }

        [UnityTest] public IEnumerator TheNote_CoversNothing_InTheRivalServePause(
            [ValueSource(nameof(Phones))] PhoneScreen screen, [ValueSource(nameof(Languages))] Language language)
        {
            yield return BootGame(screen, language);
            yield return StartStage(Lucho);
            for (int point = 0; point < 5; point++) { EndPointAs(PlayerId.Rival); Resume(); }
            EndPointAs(PlayerId.Rival);
            yield return Settle();
            Assert.That(rally.RivalServePause, Is.True, "the rival serves next");
            Assert.That(Shown(Find("rally-banner-card")), Is.True, "the point banner is on screen");
            AssertNoteClear(screen + " " + language);
        }

        [UnityTest] public IEnumerator TheNote_CoversNothing_InTheServeGuidePause(
            [ValueSource(nameof(Phones))] PhoneScreen screen, [ValueSource(nameof(Languages))] Language language)
        {
            yield return BootGame(screen, language);
            yield return StartStage(Nate);
            EndPointAs(PlayerId.Human);
            // The guide fades in with the time spent in the pause: step the game, still well inside the pause.
            Assert.That(Drive(() => Find("serve-guide").style.opacity.value >= 1, .5), Is.True, "the serve guide faded in");
            yield return Settle();
            Assert.That(rally.HumanServePause, Is.True, "still in the player's serve pause");
            Assert.That(Shown(Find("serve-guide-drive")), Is.True, "the serve guide is on screen");
            AssertNoteClear(screen + " " + language);
        }

        private IEnumerator Finish(PlayerId winner, int longPoints)
        {
            for (int point = 0; point < 14; point++)
            {
                EndPointAs(winner, point < longPoints);
                if (rally.Phase == RallyPhase.MatchOver) break;
                Resume();
            }
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.MatchOver));
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Settle();
        }

        private string ResultLine()
        {
            var line = root.Q<Label>(Line);
            return line != null && Shown(line) ? line.text : "";
        }

        [UnityTest] public IEnumerator AWin_WithThreeDeepPoints_SaysHowYouBeatHim()
        {
            yield return Stage(Santi);
            yield return Finish(PlayerId.Human, 3);
            Assert.That(ResultLine(), Is.EqualTo("Le ganaste al fondo: 3 puntos"));
        }

        [UnityTest] public IEnumerator AWin_WithTwoDeepPoints_HasNoLine_AndTheRematchStartsFromZero()
        {
            yield return Stage(Santi);
            yield return Finish(PlayerId.Human, 2);
            Assert.That(ResultLine(), Is.Empty);
            Click("match-result-rematch"); yield return Settle();
            yield return Finish(PlayerId.Human, 2);
            Assert.That(ResultLine(), Is.Empty, "the tally belongs to one match");
        }

        [UnityTest] public IEnumerator AWin_AgainstNate_CountsTheWinnersHeDidNotRead()
        {
            yield return Stage(Nate);
            yield return Finish(PlayerId.Human, 0);
            Assert.That(ResultLine(), Is.EqualTo("No pudo leerte: 7 puntos"));
        }

        [UnityTest] public IEnumerator ALoss_GivesTheStagesAdvice_AndTheCardStillFits(
            [ValueSource(nameof(Phones))] PhoneScreen screen, [ValueSource(nameof(Languages))] Language language)
        {
            yield return BootGame(screen, language);
            yield return StartStage(Santi);
            yield return Finish(PlayerId.Rival, 0);
            string prefix = language == Language.English ? "For the rematch: " : "Para la revancha: ";
            Assert.That(ResultLine(), Is.EqualTo(prefix + CareerLadder.Stages[Santi].Scout));
            Assert.That(Shown(Find("match-result-rematch")), Is.True);
            Assert.That(Shown(Find("match-result-menu")), Is.True);
            AssertFits("match-result", screen + " " + language);
        }

        // As the app ships: the suite pins the match intro and the celebration off (MatchIntroSuitePin), so these two turn both on.
        private IEnumerator StartThroughTheVs(int index)
        {
            yield return BootGame(Phones[2]);
            MatchIntroView.On = true; MatchCelebrationPose.On = true;
            ZCareerPrefs.Seed(index);
            Click("menu-career"); Refresh(); yield return null;
            Click("career-stage-" + (index + 1)); Refresh(); yield return null;
            if (CareerLadder.Stages[index].IsBoss)
            {
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.CareerPoster), "the poster first");
                for (int i = 0; i < 240 && flow.Screen == FirstRunScreen.CareerPoster; i++) flow.TickCareerPoster(1f / 60);
            }
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro), "the «VS»");
            Refresh(); yield return null;
            for (int i = 0; i < 240 && flow.CareerStagePlaying != index; i++) flow.TickMatchIntro(1f / 60);
            Assert.That(flow.CareerStagePlaying, Is.EqualTo(index), "the stage match started");
            yield return Settle();
        }

        [UnityTest] public IEnumerator AsShipped_ABossAfterTheVs_AnnouncesHisRun_AndTheResultHasHisLine()
        {
            yield return StartThroughTheVs(Santi);
            Assert.That(rally.PersonaId, Is.EqualTo(RivalPersonaId.OwnsTheT));
            yield return Play(PlayerId.Rival, false, "", RivalPersonaMode.Base);
            yield return Play(PlayerId.Rival, false, "Santi va en racha y se adueña de la T", RivalPersonaMode.Hot);
            yield return Finish(PlayerId.Human, 3);
            Assert.That(ResultLine(), Is.EqualTo("Le ganaste al fondo: 3 puntos"));
            AssertFits("match-result", "as shipped");
        }

        [UnityTest] public IEnumerator AsShipped_AMiniBossAfterTheVs_HasItsHabit_AndNoNote()
        {
            yield return StartThroughTheVs(Pancho);
            Assert.That(rally.PersonaId, Is.EqualTo(RivalPersonaId.Mover));
            EndPointAs(PlayerId.Rival); yield return Settle();
            Assert.That(NoteText(), Is.Empty);
        }
    }
}
