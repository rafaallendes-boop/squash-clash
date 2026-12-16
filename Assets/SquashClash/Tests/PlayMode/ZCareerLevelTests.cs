using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // «Camino a Los Ángeles», review of #190 (item 6, commit 376ecda1): a stage match plays at the stage's level, and when the stage ends (leaving through
    // the pause card, through the result card, or the court leaving the match mode) the court is given back the level chosen on «Dificultad», so the
    // DEV «Partido» reached through «Práctica (dev)» does not inherit it.
    public sealed class ZCareerLevelTests : ZFirstRunFixture
    {
        [SetUp] public void SavePrefs(){ZCareerPrefs.SaveAndClear();}
        // Safety net, see ZCareerPrefs: runs after the last UnityTearDown even when a shutdown assertion skipped the finally.
        [OneTimeTearDown] public void RestorePrefs(){ZCareerPrefs.Restore();}
        [UnityTearDown] public IEnumerator Cleanup()
        {
            // finally: a failing assertion while the world shuts down must not skip the restore.
            try{yield return Shutdown();}
            finally{ZCareerPrefs.Restore();}
        }
        // The player chose «Difícil»; stage 1 is «Fácil».
        private IEnumerator PlayStageOneWithHardChosen()
        {
            yield return Boot(true);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);rally.SetNewServe(false);
            flow.SelectLevel(AiLevel.Hard);
            Click("menu-career");Refresh();yield return null;
            Click("career-stage-1");Refresh();yield return null;
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(0));
            Assert.That(rally.Level,Is.EqualTo(CareerLadder.Stages[0].Level),"the stage plays at its own level");
            Assert.That(CareerLadder.Stages[0].Level,Is.EqualTo(AiLevel.Easy));
        }
        [UnityTest] public IEnumerator FirstCareerStage_WaitsForThePlayerChoice_AndCancellingClearsThePendingStart()
        {
            yield return Boot(true);
            const string choice = SquashClash.Runtime.Players.PlayerSelection.PublicPreferenceKey;
            PlayerPrefs.DeleteKey(choice);
            Click("menu-career");
            Click("career-stage-1");
            if(flow.Screen==FirstRunScreen.Tutorial)Click("tutorial-skip");
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Player));
            Assert.That(rally.Active,Is.False);
            Click("picker-next");
            Click("picker-back");
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(PlayerPrefs.HasKey(choice),Is.False);
            Click("menu-player");
            Click("picker-confirm");
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(rally.Active,Is.False,"a later confirmation must not start the abandoned stage");

            PlayerPrefs.DeleteKey(choice);
            Click("menu-career");
            Click("career-stage-1");
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Player));
            Click("picker-confirm");
            Assert.That(rally.Match,Is.Not.Null);
            Assert.That(flow.CareerStagePlaying,Is.Zero);
            Assert.That(rally.Level,Is.EqualTo(CareerLadder.Stages[0].Level));
        }
        // From the menu, «Práctica (dev)» then the DEV «Partido»: the level that match starts at.
        private IEnumerator DevMatchLevel(System.Action<AiLevel> got)
        {
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));
            Click("menu-practice");Refresh();yield return null;
            Assert.That(rally.Active,Is.False,"the court is free");
            app.Clock.Paused=false;Click("rally-match");Refresh();yield return null;
            Assert.That(rally.Active,Is.True,"the DEV match started");
            got(rally.Level);
        }
        [UnityTest] public IEnumerator LeavingByThePauseCard_GivesBackTheChosenLevel()
        {
            yield return PlayStageOneWithHardChosen();
            Click("rally-pause");Refresh();yield return null;
            Click("pause-menu");Refresh();yield return null;
            AiLevel level=AiLevel.Easy;yield return DevMatchLevel(l=>level=l);
            Assert.That(level,Is.EqualTo(AiLevel.Hard),"«Partido» starts at the level chosen on «Dificultad»");
        }
        [UnityTest] public IEnumerator LeavingByTheResultCard_GivesBackTheChosenLevel()
        {
            yield return PlayStageOneWithHardChosen();
            for(int i=0;i<rally.Match.Target;i++)rally.Match.PointWon(PlayerId.Rival);
            Assert.That(Drive(()=>rally.Phase==RallyPhase.MatchOver,600),Is.True);hud.Tick(RallyHud.ResultInSeconds);Refresh();yield return null;
            Click("match-result-menu");Refresh();yield return null;
            AiLevel level=AiLevel.Easy;yield return DevMatchLevel(l=>level=l);
            Assert.That(level,Is.EqualTo(AiLevel.Hard),"«Partido» starts at the level chosen on «Dificultad»");
        }
        [UnityTest] public IEnumerator TheCourtLeavingTheMatchMode_GivesBackTheChosenLevel()
        {
            yield return PlayStageOneWithHardChosen();
            rally.StopMode();Refresh();yield return null;
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(-1),"no stage is being played any more");
            Assert.That(rally.Level,Is.EqualTo(AiLevel.Hard));
        }
        [UnityTest] public IEnumerator JugarAfterAStage_PlaysAtTheChosenLevel()
        {
            yield return PlayStageOneWithHardChosen();
            flow.OpenMenu();Refresh();yield return null;
            Click("menu-play");Refresh();yield return null;
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(-1));
            Assert.That(rally.Level,Is.EqualTo(AiLevel.Hard),"Jugar plays at the chosen level, not the stage's");
        }
    }
}
