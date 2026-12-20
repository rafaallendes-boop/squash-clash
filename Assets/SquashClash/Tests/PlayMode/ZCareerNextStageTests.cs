using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // «Camino a Los Ángeles», 13 dic (spec 2026-12-11-camino-a-lima, section 8): «Siguiente etapa» on the result card after a counted win, and
    // «Empezar de nuevo» in the stage list. The score is set through MatchScore.PointWon (7-0), like ZCareerRecordTests.
    public sealed class ZCareerNextStageTests : ZFirstRunFixture
    {
        [Serializable] private sealed class Line {public string kind,payload;}
        [Serializable] private sealed class Payload {public string screen,action;}
        [SetUp] public void SavePrefs(){ZCareerPrefs.SaveAndClear();}
        [OneTimeTearDown] public void RestorePrefs(){ZCareerPrefs.Restore();}
        [UnityTearDown] public IEnumerator Cleanup()
        {
            try{yield return Shutdown();}
            finally{ZCareerPrefs.Restore();}
        }
        private int baseline;
        private List<string> Actions(string screen)=>File.ReadAllLines(app.Metrics.CurrentFilePath).Skip(baseline).Select(JsonUtility.FromJson<Line>)
            .Where(l=>l.kind=="menu").Select(l=>JsonUtility.FromJson<Payload>(l.payload)).Where(p=>p.screen==screen).Select(p=>p.action).ToList();
        private IEnumerator OpenCareerMenu(int stagesWon=0)
        {
            if(stagesWon>0)PlayerPrefs.SetString(CareerProgress.Key,CareerLadder.Version+":"+stagesWon);
            yield return Boot(true);
            baseline=File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);rally.SetNewServe(false);
            Refresh();yield return null;
        }
        private IEnumerator StartStage(int index)
        {
            Click("menu-career");Refresh();yield return null;
            Click("career-stage-"+(index+1));Refresh();yield return null;
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(index),"the stage match started");Assert.That(rally.Match,Is.Not.Null);
        }
        private void Finish(PlayerId winner)
        {
            for(int i=0;i<rally.Match.Target;i++)rally.Match.PointWon(winner);
            Assert.That(Drive(()=>rally.Phase==RallyPhase.MatchOver,600),Is.True,"the match must end");
            Assert.That(rally.Match.Winner,Is.EqualTo(winner));
        }
        private IEnumerator KeepUpdating()
        {
            for(int i=0;i<30;i++){hud.Tick(.1f);Refresh();if(i%10==0)yield return null;}
        }
        private bool NextShown=>Shown(root.Q<Button>("match-result-next-stage"));
        private static int Won=>CareerProgress.Load().Won;
        [UnityTest] public IEnumerator Win_OffersNextStage_AsThePrimaryButton_AndRematchBecomesSecondary()
        {
            yield return OpenCareerMenu();yield return StartStage(0);
            Finish(PlayerId.Human);yield return KeepUpdating();
            var next=root.Q<Button>("match-result-next-stage");
            Assert.That(next,Is.Not.Null,"the button exists");Assert.That(NextShown,Is.True,"and is shown");
            Assert.That(next.text,Is.EqualTo("Siguiente etapa"));
            Assert.That(next.ClassListContains("sc-button--primary"),Is.True,"primary");
            Assert.That(Find<Button>("match-result-rematch").ClassListContains("sc-button--primary"),Is.False,"«Revancha» is secondary now");
            var share=Find<Button>("match-result-share");
            Assert.That(Shown(share)&&share.enabledInHierarchy,Is.True,"a completed stage win can be shared");
            Click("match-result-share");yield return null;
            Assert.That(Shown(Find("match-result-share-notice")),Is.True,"the editor reports that the native share sheet is unavailable");
            Assert.That(NextShown,Is.True,"sharing keeps the next-stage action");
        }
        [UnityTest] public IEnumerator NextStage_StartsTheNextStageAtOnce_WithItsLevelAndStyle_AndRestoresTheOverrides()
        {
            yield return OpenCareerMenu(3);yield return StartStage(2);
            var levelBefore=flow.Level;
            Finish(PlayerId.Human);yield return KeepUpdating();
            Assert.That(NextShown,Is.True);
            Click("match-result-next-stage");Refresh();yield return null;
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(3),"stage 4 is on the court");
            Assert.That(rally.Phase,Is.Not.EqualTo(RallyPhase.MatchOver));
            Assert.That(rally.Level,Is.EqualTo(CareerLadder.Stages[3].Level));Assert.That(rally.Style,Is.EqualTo(CareerLadder.Stages[3].Style));
            Assert.That(rally.StyleOverride,Is.Null,"the style override is put back");
            Assert.That(flow.Level,Is.EqualTo(levelBefore),"the level chosen in «Dificultad» did not change");
            Assert.That(NextShown,Is.False,"the card is gone");
            Assert.That(Actions("career"),Does.Contain("career-next-stage-4"));
            // And the new stage counts: winning it opens stage 5.
            Finish(PlayerId.Human);yield return KeepUpdating();
            Assert.That(Won,Is.EqualTo(4),"stage 4 won");
            Assert.That(Find<Label>("match-result-career").text,Is.EqualTo("¡Etapa 4 superada! Se abre la etapa 5: Abierto de Cuyo."));
        }
        [UnityTest] public IEnumerator Defeat_DoesNotOfferNextStage()
        {
            yield return OpenCareerMenu(1);yield return StartStage(1);
            Finish(PlayerId.Rival);yield return KeepUpdating();
            Assert.That(NextShown,Is.False);
            Assert.That(Find<Button>("match-result-rematch").ClassListContains("sc-button--primary"),Is.True,"«Revancha» stays the primary action");
            Assert.That(Find<Label>("match-result-career").text,Does.Contain("vuelve a intentarlo"),"a stage card, so the missing button is not a missing card");
            Assert.That(Shown(Find<Button>("match-result-share")),Is.True,"a completed stage loss can be shared");
        }
        [UnityTest] public IEnumerator WinningTheFinal_DoesNotOfferNextStage_ButCrownsTheChampion()
        {
            yield return OpenCareerMenu(7);yield return StartStage(7);
            Finish(PlayerId.Human);yield return KeepUpdating();
            Assert.That(Find<Label>("match-result-career").text,Is.EqualTo("¡Campeón en Los Ángeles!"));
            Assert.That(NextShown,Is.False);
        }
        [UnityTest] public IEnumerator ReplayingAnOldStageAndWinning_OffersTheNextOne()
        {
            yield return OpenCareerMenu(3);yield return StartStage(0);
            Finish(PlayerId.Human);yield return KeepUpdating();
            Assert.That(Find<Label>("match-result-career").text,Does.Contain("ganada otra vez"));
            Assert.That(NextShown,Is.True,"stage 2 is open");
            Click("match-result-next-stage");Refresh();yield return null;
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(1));
            Assert.That(Won,Is.EqualTo(3),"nothing was lost or gained by replaying");
        }
        [UnityTest] public IEnumerator OrdinaryMatch_NeverOffersNextStage()
        {
            yield return OpenCareerMenu();
            Click("menu-play");Refresh();yield return null;
            Finish(PlayerId.Human);yield return KeepUpdating();
            Assert.That(NextShown,Is.False);
        }
        [UnityTest] public IEnumerator DemoStageMatch_NeverOffersNextStage()
        {
            yield return OpenCareerMenu();yield return StartStage(0);
            Click("rally-demo");Refresh();yield return null;
            Finish(PlayerId.Human);yield return KeepUpdating();
            Assert.That(NextShown,Is.False,"the autopilot played: it counts for nothing");
            Assert.That(root.Q<Button>("match-result-share"),Is.Null,"demo results cannot be shared");
        }
        [UnityTest] public IEnumerator NextStageButton_DoesNotStayOnTheNextCard()
        {
            yield return OpenCareerMenu();yield return StartStage(0);
            Finish(PlayerId.Human);yield return KeepUpdating();
            Assert.That(NextShown,Is.True);
            Click("match-result-rematch");Refresh();yield return null;
            Finish(PlayerId.Rival);yield return KeepUpdating();
            Assert.That(NextShown,Is.False,"a lost rematch card has no «Siguiente etapa»");
            Assert.That(Find<Button>("match-result-rematch").ClassListContains("sc-button--primary"),Is.True);
        }
    }
}
