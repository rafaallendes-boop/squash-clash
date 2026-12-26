using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Audio;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // Court looks (spec 2026-12-13-canchas, section 5): each match is built on its court, between matches only.
    public sealed class ZCourtThemeTests : ZFirstRunFixture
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
        private CourtView Court=>UnityEngine.Object.FindFirstObjectByType<CourtView>();
        private List<string> Actions(string screen)=>File.ReadAllLines(app.Metrics.CurrentFilePath).Skip(baseline).Select(JsonUtility.FromJson<Line>)
            .Where(l=>l.kind=="menu").Select(l=>JsonUtility.FromJson<Payload>(l.payload)).Where(p=>p.screen==screen).Select(p=>p.action).ToList();
        private IEnumerator OpenMenu(int stagesWon=0,CourtThemeId? chosen=null)
        {
            if(stagesWon>0)ZCareerPrefs.Seed(stagesWon);
            if(chosen.HasValue)CourtChoice.Set(chosen.Value);
            yield return Boot(true);
            baseline=File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);rally.SetNewServe(false);
            Refresh();yield return null;
        }
        private IEnumerator StartStage(int index)
        {
            Click("menu-career");Refresh();yield return null;
            Click("career-stage-"+(index+1));Refresh();yield return null;
            if (CareerLadder.Stages[index].IsBoss)
            {
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.CareerPoster));
                ZCareerPrefs.SkipPoster(root);Refresh();yield return null;
            }
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(index),"the stage match started");Assert.That(rally.Match,Is.Not.Null);
        }
        private IEnumerator StartPlay()
        {
            Click("menu-play");Refresh();yield return null;
            Assert.That(rally.Match,Is.Not.Null,"the match must start");
        }
        private void Finish(PlayerId winner)
        {
            for(int i=0;i<rally.Match.Target;i++)rally.Match.PointWon(winner);
            Assert.That(Drive(()=>rally.Phase==RallyPhase.MatchOver,600),Is.True,"the match must end");
        }
        private IEnumerator KeepUpdating()
        {
            for(int i=0;i<30;i++){hud.Tick(.1f);Refresh();if(i%10==0)yield return null;}
        }

        [UnityTest] public IEnumerator CareerStage_BuildsItsStretchCourt()
        {
            yield return OpenMenu(8);
            foreach(var pair in new[]{(0,CourtThemeId.Barrio),(4,CourtThemeId.Cobre),(8,CourtThemeId.Noche)})
            {
                flow.OpenMenu();Refresh();yield return null;
                yield return StartStage(pair.Item1);
                Assert.That(Court.Theme,Is.EqualTo(pair.Item2),"stage "+(pair.Item1+1));
                Assert.That(app.ActiveCourtTheme,Is.EqualTo(pair.Item2));
                Assert.That(Actions("court"),Does.Contain("theme-"+CourtThemes.Key(pair.Item2)),"the build is counted");
            }
        }

        [UnityTest] public IEnumerator NextStageButton_BuildsTheNextStagesCourt()
        {
            ZCareerPrefs.SeedAndesFinal();
            yield return OpenMenu();
            yield return StartStage(7);
            Assert.That(Court.Theme,Is.EqualTo(CourtThemeId.Cobre),"stage 8 is the last on Cobre");
            Finish(PlayerId.Human);yield return KeepUpdating();
            Assert.That(Shown(root.Q<Button>("match-result-next-stage")),Is.True);
            Click("match-result-next-stage");Refresh();yield return null;
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(8));
            Assert.That(Court.Theme,Is.EqualTo(CourtThemeId.Noche),"stage 9 plays at night");
        }

        [UnityTest] public IEnumerator PlayUsesTheChosenCourt_AndAChallengeToo()
        {
            yield return OpenMenu(0,CourtThemeId.Barrio);
            yield return StartPlay();
            Assert.That(Court.Theme,Is.EqualTo(CourtThemeId.Barrio),"Jugar");
            flow.OpenMenu();Refresh();yield return null;
            CourtChoice.Set(CourtThemeId.Cobre);
            Assert.That(ChallengeCode.TryCreate(AiLevel.Medium,RivalStyleId.Fondista,7,4,12,out var friend),Is.True);
            flow.OpenChallenge();Refresh();yield return null;
            flow.AcceptChallenge(friend.ShareText);Refresh();yield return null;
            Assert.That(flow.ChallengePlaying,Is.EqualTo(friend));
            Assert.That(Court.Theme,Is.EqualTo(CourtThemeId.Cobre),"a challenge uses the court chosen in Settings, not the last stage's");
        }

        [UnityTest] public IEnumerator NocheChosenAtTheStartOfTheRoad_PlaysNoche_AndAnUnknownValuePlaysCobre()
        {
            // 13 Dec: all three courts are open from the start (PO: «Abierta desde el inicio»).
            PlayerPrefs.SetString(CourtChoice.Key,"noche");
            yield return OpenMenu(0);
            yield return StartPlay();
            Assert.That(Court.Theme,Is.EqualTo(CourtThemeId.Noche),"Noche is open from the start of the road");
            flow.OpenMenu();Refresh();yield return null;
            PlayerPrefs.SetString(CourtChoice.Key,"luna");
            yield return StartPlay();
            Assert.That(Court.Theme,Is.EqualTo(CourtThemeId.Cobre),"an unknown value");
        }

        [UnityTest] public IEnumerator NoRebuildDuringAMatch()
        {
            yield return OpenMenu();
            yield return StartPlay();
            var geometry=Court.transform.Find("Geometry");
            Assert.That(geometry,Is.Not.Null);int id=geometry.GetInstanceID();
            CourtChoice.Set(CourtThemeId.Barrio);
            Drive(()=>false,3);Refresh();yield return null;
            Assert.That(Court.Theme,Is.EqualTo(CourtThemeId.Cobre),"the match keeps its court");
            Assert.That(Court.transform.Find("Geometry").GetInstanceID(),Is.EqualTo(id),"and does not rebuild it");
            flow.OpenMenu();Refresh();yield return null;
            Assert.That(Court.Theme,Is.EqualTo(CourtThemeId.Cobre),"the menu does not change it either");
            yield return StartPlay();
            Assert.That(Court.Theme,Is.EqualTo(CourtThemeId.Barrio),"the next match does");
        }

        [UnityTest] public IEnumerator Replay_ShowsTheCourtItWasPlayedOn()
        {
            yield return OpenMenu(6,CourtThemeId.Barrio);
            yield return StartPlay();
            Assert.That(Court.Theme,Is.EqualTo(CourtThemeId.Barrio));
            Finish(PlayerId.Human);yield return KeepUpdating();
            CourtChoice.Set(CourtThemeId.Noche);
            var replay=app.GetComponent<ReplayPlayer>();replay.enabled=false;
            // A best point the recorder kept (the recorder's own tests cover how one is made), as ZReplayDevTriggerTests does.
            var best=new ReplayBuffer(200,40f,16);
            for(int k=0;k<120;k++){best.Append(1f/60f,new Vector3(1,1,1+k*.01f),false);for(int f=0;f<2;f++)for(int p=0;p<ReplayBuffer.Parts;p++)best.SetPart(f,p,Vector3.zero,Quaternion.identity,Vector3.one);}
            var recorder=app.GetComponent<ReplayRecorder>();
            typeof(ReplayRecorder).GetProperty("Best").SetValue(recorder,best);
            // The match was ended by setting its score, so the recorder never saw the last point close: it is told there is nothing open.
            typeof(ReplayRecorder).GetProperty("Recording").SetValue(recorder,false);
            app.Clock.Paused=false;
            Assert.That(replay.PlayBest(),Is.True,"there is a point to replay");
            Refresh();yield return null;
            Assert.That(Court.Theme,Is.EqualTo(CourtThemeId.Barrio),"the replay plays on the court of the match");
            replay.Cut();
        }

        [UnityTest] public IEnumerator Applause_FollowsTheCrowd_UnderTheCeiling()
        {
            yield return OpenMenu();
            var applause=app.GetComponent<RallyApplause>();
            float ceiling=RallyApplause.Levels.Max();
            RallyApplause.Level=1;
            app.SetCourtTheme(CourtThemeId.Barrio);
            Assert.That(applause.Volume,Is.EqualTo(.09f*.6f).Within(1e-6f),"a sparse crowd claps softer");
            app.SetCourtTheme(CourtThemeId.Cobre);
            Assert.That(applause.Volume,Is.EqualTo(.09f).Within(1e-6f),"Cobre is the reference");
            app.SetCourtTheme(CourtThemeId.Noche);
            Assert.That(applause.Volume,Is.GreaterThan(.09f),"a full house claps louder");
            for(int level=0;level<RallyApplause.Levels.Count;level++)
                foreach(CourtThemeId id in Enum.GetValues(typeof(CourtThemeId)))
                {
                    RallyApplause.Level=level;app.SetCourtTheme(id);
                    Assert.That(applause.Volume,Is.LessThanOrEqualTo(ceiling+1e-6f),id+" at level "+level+": never above the loudest level the mix test already proves");
                    Assert.That(applause.Volume,Is.LessThanOrEqualTo(AudioScape.MaxVolume));
                }
            RallyApplause.Level=1;
        }
    }
}
