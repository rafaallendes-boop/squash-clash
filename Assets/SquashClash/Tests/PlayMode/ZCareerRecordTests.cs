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
    // «World Tour», review of #190 (finding 5): a finished match writes to the ladder once, and only a stage match does. The count is read from the
    // metrics file («menu/career/stage-N-<outcome>», one line per registration) and from the saved ladder. The score is set through the public
    // MatchScore.PointWon on the running match (7-0): the point in play then ends on its own and the director closes the match.
    public sealed class ZCareerRecordTests : ZFirstRunFixture
    {
        [Serializable] private sealed class Line {public string kind,payload;}
        [Serializable] private sealed class Payload {public string screen,action;}
        [SetUp] public void SavePrefs(){ZCareerPrefs.SaveAndClear();}
        // Safety net, see ZCareerPrefs: runs after the last UnityTearDown even when a shutdown assertion skipped the finally.
        [OneTimeTearDown] public void RestorePrefs(){ZCareerPrefs.Restore();}
        [UnityTearDown] public IEnumerator Cleanup()
        {
            // finally: a failing assertion while the world shuts down must not skip the restore.
            try{yield return Shutdown();}
            finally{ZCareerPrefs.Restore();}
        }
        private int baseline;
        private List<string> CareerActions()=>File.ReadAllLines(app.Metrics.CurrentFilePath).Skip(baseline).Select(JsonUtility.FromJson<Line>)
            .Where(l=>l.kind=="menu").Select(l=>JsonUtility.FromJson<Payload>(l.payload)).Where(p=>p.screen=="career"&&p.action.StartsWith("stage-")).Select(p=>p.action).ToList();
        private IEnumerator OpenCareerMenu()
        {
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
        // The running match ends 7-0 for the winner.
        private void Finish(PlayerId winner)
        {
            for(int i=0;i<rally.Match.Target;i++)rally.Match.PointWon(winner);
            Assert.That(Drive(()=>rally.Phase==RallyPhase.MatchOver,600),Is.True,"the match must end");
            Assert.That(rally.Match.Winner,Is.EqualTo(winner));
        }
        // The HUD keeps refreshing, ticking and the host keeps stepping after the card is up: none of that may register again.
        private IEnumerator KeepUpdating()
        {
            for(int i=0;i<90;i++){hud.Tick(.1f);Refresh();if(i%10==0)yield return null;}
            Drive(()=>false,2);Refresh();yield return null;
        }
        private static int Won=>CareerProgress.Load().Won;
        private static int Cups=>WorldTourStore.Load(WorldTourCatalog.Default).TotalCups;
        [UnityTest] public IEnumerator Win_OpensTheNextStage_AndIsRecordedOnce()
        {
            yield return OpenCareerMenu();yield return StartStage(0);
            Finish(PlayerId.Human);
            yield return KeepUpdating();
            Assert.That(Won,Is.EqualTo(1),"stage 1 is won");
            Assert.That(Cups,Is.EqualTo(1),"only the win, no strokes or consecutive points recorded");
            Assert.That(CareerActions(),Is.EqualTo(new[]{"stage-1-stagewon"}),"one registration, however long the card stays up");
            Assert.That(Find<Label>("match-result-career").text,Is.EqualTo("¡Etapa 1 superada! Se abre la etapa 2: Abierto de verano."));
            Click("match-result-menu");Refresh();yield return null;
            Assert.That(CareerActions(),Is.EqualTo(new[]{"stage-1-stagewon"}),"going back to the menu registers nothing more");
            Assert.That(Won,Is.EqualTo(1));
        }
        [UnityTest] public IEnumerator Defeat_DoesNotAdvance_AndIsRecordedOnceAsLost()
        {
            yield return OpenCareerMenu();yield return StartStage(0);
            Finish(PlayerId.Rival);
            yield return KeepUpdating();
            Assert.That(Won,Is.EqualTo(0),"a defeat opens nothing");
            Assert.That(Cups,Is.Zero);
            Assert.That(CareerActions(),Is.EqualTo(new[]{"stage-1-lost"}),"one registration");
            Assert.That(Find<Label>("match-result-career").text,Is.EqualTo("World Tour · Etapa 1: vuelve a intentarlo."));
        }
        [UnityTest] public IEnumerator Rematch_OfAStage_IsRecordedAsAMatchOfItsOwn()
        {
            yield return OpenCareerMenu();yield return StartStage(0);
            Finish(PlayerId.Human);yield return KeepUpdating();
            Assert.That(CareerActions(),Is.EqualTo(new[]{"stage-1-stagewon"}));
            Click("match-result-rematch");Refresh();yield return null;
            Assert.That(rally.Phase,Is.Not.EqualTo(RallyPhase.MatchOver),"the rematch started");Assert.That(flow.CareerStagePlaying,Is.EqualTo(0),"the rematch repeats the stage");
            Finish(PlayerId.Rival);yield return KeepUpdating();
            Assert.That(CareerActions(),Is.EqualTo(new[]{"stage-1-stagewon","stage-1-lost"}),"the second match registers on its own");
            Assert.That(Won,Is.EqualTo(1),"a lost rematch takes nothing back");
            Assert.That(Cups,Is.EqualTo(1));
            Click("match-result-rematch");Refresh();yield return null;
            Finish(PlayerId.Human);yield return KeepUpdating();
            Assert.That(CareerActions(),Is.EqualTo(new[]{"stage-1-stagewon","stage-1-lost","stage-1-wonagain"}));
            Assert.That(Won,Is.EqualTo(1));
            Assert.That(Find<Label>("match-result-career").text,Is.EqualTo("World Tour · Etapa 1 ganada otra vez."));
            Assert.That(Cups,Is.EqualTo(1),"repeating the same win cannot duplicate the cup");
        }
        // Same level and style as stage 1 (Fácil, Fondista): the ladder must still not count it.
        [UnityTest] public IEnumerator Jugar_WithTheLevelAndStyleOfAStage_RegistersNothing()
        {
            yield return OpenCareerMenu();
            flow.SelectLevel(AiLevel.Easy);rally.StyleOverride=RivalStyleId.Fondista;
            try
            {
                Click("menu-play");Refresh();yield return null;
                Assert.That(flow.CareerStagePlaying,Is.EqualTo(-1),"Jugar is not a stage");
                Assert.That(rally.Level,Is.EqualTo(WorldTourCatalog.Default.Stages[0].Match.Level));Assert.That(rally.Style,Is.EqualTo(WorldTourCatalog.Default.Stages[0].Match.Style),"it does look like stage 1");
                Finish(PlayerId.Human);yield return KeepUpdating();
            }
            finally{rally.StyleOverride=null;}
            Assert.That(CareerActions(),Is.Empty);Assert.That(Won,Is.EqualTo(0));Assert.That(Cups,Is.Zero);
            Assert.That(root.Q("match-result-career"),Is.Null,"no ladder line on an ordinary match");
        }
        // The developer's «Partido» (no menu match) with the stage's level and style.
        [UnityTest] public IEnumerator DevMatch_WithTheLevelAndStyleOfAStage_RegistersNothing()
        {
            yield return OpenCareerMenu();
            rally.Level=AiLevel.Easy;rally.StyleOverride=RivalStyleId.Fondista;
            try
            {
                app.Clock.Paused=false;Click("rally-match");Refresh();yield return null;
                Assert.That(rally.Active,Is.True);Assert.That(flow.CareerStagePlaying,Is.EqualTo(-1));
                Assert.That(rally.Level,Is.EqualTo(AiLevel.Easy));Assert.That(rally.Style,Is.EqualTo(RivalStyleId.Fondista));
                Finish(PlayerId.Human);yield return KeepUpdating();
            }
            finally{rally.StyleOverride=null;}
            Assert.That(CareerActions(),Is.Empty);Assert.That(Won,Is.EqualTo(0));Assert.That(Cups,Is.Zero);
        }
        // «Demo: sí» in the middle of a stage match: the autopilot played, so the match counts for nothing (the card's own rule for records).
        [UnityTest] public IEnumerator Demo_InAStageMatch_RegistersNothing()
        {
            yield return OpenCareerMenu();yield return StartStage(0);
            Click("rally-demo");Refresh();yield return null;
            Assert.That(rally.Autopilot,Is.True,"the demo is on");
            Finish(PlayerId.Human);yield return KeepUpdating();
            Assert.That(CareerActions(),Is.Empty);Assert.That(Won,Is.EqualTo(0));Assert.That(Cups,Is.Zero);
            Assert.That(root.Q("match-result-career"),Is.Null);
        }
        private int CareerLines()=>root.Query<Label>("match-result-career").ToList().Count;
        // One scene, one card: the stage line shows on a stage card, never stays on an ordinary one, and a rematch does not repeat it.
        [UnityTest] public IEnumerator StageLine_FollowsEachCard_NeverStaysOnAnOrdinaryOne_AndIsNeverDuplicated()
        {
            yield return OpenCareerMenu();yield return StartStage(0);
            Finish(PlayerId.Human);yield return KeepUpdating();
            Assert.That(CareerLines(),Is.EqualTo(1),"stage card");
            Assert.That(Find<Label>("match-result-career").text,Is.EqualTo("¡Etapa 1 superada! Se abre la etapa 2: Abierto de verano."));
            Click("match-result-menu");Refresh();yield return null;
            Click("menu-play");Refresh();yield return null;
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(-1));
            Finish(PlayerId.Human);yield return KeepUpdating();
            Assert.That(CareerLines(),Is.EqualTo(0),"ordinary card after a stage card");
            Click("match-result-rematch");Refresh();yield return null;
            Finish(PlayerId.Rival);yield return KeepUpdating();
            Assert.That(CareerLines(),Is.EqualTo(0),"ordinary rematch");
            Click("match-result-menu");Refresh();yield return null;
            yield return StartStage(0);
            Finish(PlayerId.Rival);yield return KeepUpdating();
            Assert.That(CareerLines(),Is.EqualTo(1),"second stage card");
            Assert.That(Find<Label>("match-result-career").text,Is.EqualTo("World Tour · Etapa 1: vuelve a intentarlo."));
            Click("match-result-rematch");Refresh();yield return null;
            Finish(PlayerId.Rival);yield return KeepUpdating();
            Assert.That(CareerLines(),Is.EqualTo(1),"stage rematch: one line, not two");
            Assert.That(CareerActions(),Is.EqualTo(new[]{"stage-1-stagewon","stage-1-lost","stage-1-lost"}),"the ordinary matches registered nothing");
        }
        [UnityTest] public IEnumerator LeavingMidMatch_RegistersNothing()
        {
            yield return OpenCareerMenu();yield return StartStage(0);
            Assert.That(Drive(()=>rally.PointsPlayed>=1,300),Is.True,"a point was played");
            Click("rally-pause");Refresh();yield return null;
            Click("pause-menu");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));Assert.That(rally.Active,Is.False);
            yield return KeepUpdating();
            Assert.That(CareerActions(),Is.Empty,"an abandoned match is not a result");Assert.That(Won,Is.EqualTo(0));Assert.That(Cups,Is.Zero);
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(-1));
        }
    }
}
