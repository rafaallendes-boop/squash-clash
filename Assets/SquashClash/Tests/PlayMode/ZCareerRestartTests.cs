using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // The old reset control now proposes a replay of the first won stage with missing cups.
    public sealed class ZCareerRestartTests : ZFirstRunFixture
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
        private List<string> CareerTaps()=>File.ReadAllLines(app.Metrics.CurrentFilePath).Skip(baseline).Select(JsonUtility.FromJson<Line>)
            .Where(l=>l.kind=="menu").Select(l=>JsonUtility.FromJson<Payload>(l.payload)).Where(p=>p.screen=="career").Select(p=>p.action).ToList();
        private IEnumerator OpenList(int stagesWon)
        {
            if(stagesWon>0)ZCareerPrefs.Seed(stagesWon);
            yield return Boot(true);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey,1);rally.SetNewServe(false);
            baseline=File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
            Refresh();yield return null;
            Click("menu-career");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Career));
        }
        private bool Visible(string name)=>Shown(root.Q<VisualElement>(name));
        private static int Won=>CareerProgress.Load().Won;
        [UnityTest] public IEnumerator Replay_IsHidden_WithNoStageWon()
        {
            yield return OpenList(0);
            Assert.That(root.Q<Button>("career-restart"),Is.Not.Null,"the button is built");
            Assert.That(Visible("career-restart"),Is.False);
        }
        [UnityTest] public IEnumerator Replay_ShowsPendingGoals_AndAsksInTheSameScreen()
        {
            yield return OpenList(3);
            Assert.That(Visible("career-restart"),Is.True);
            Assert.That(Find<Button>("career-restart").text,Is.EqualTo("Copas pendientes"));
            Assert.That(Visible("career-restart-yes"),Is.False,"no confirmation yet");
            Click("career-restart");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Career),"still the same screen");
            Assert.That(Visible("career-restart-confirm"),Is.True);
            Assert.That(Find<Label>("career-restart-confirm").text,Is.EqualTo("Checho Valdivia   /   1 Perfecto  ·  3 puntos seguidos"));
            Assert.That(Find<Button>("career-restart-yes").text,Is.EqualTo("Repetir etapa"));
            Assert.That(Find<Button>("career-restart-no").text,Is.EqualTo("Cancelar"));
            Assert.That(Visible("career-restart"),Is.False,"the first button gives way to the question");
            Assert.That(Won,Is.EqualTo(3),"asking changes nothing");
        }
        [UnityTest] public IEnumerator Cancel_KeepsTheProgress_AndGoesBackToTheButton()
        {
            yield return OpenList(3);
            Click("career-restart");Refresh();yield return null;
            Click("career-restart-no");Refresh();yield return null;
            Assert.That(Won,Is.EqualTo(3));
            Assert.That(Visible("career-restart-yes"),Is.False);Assert.That(Visible("career-restart"),Is.True);
            Assert.That(Find<Button>("career-stage-4").enabledSelf,Is.True,"stage 4 is still open");
        }
        [UnityTest] public IEnumerator Yes_ReplaysWithoutChangingWinsCupsUnlocksOrRecords()
        {
            yield return OpenList(5);
            string before = PlayerPrefs.GetString(WorldTourStore.Key);
            string legacy = PlayerPrefs.GetString(CareerProgress.Key);
            Assert.That(Find<Label>("career-progress").text,Is.EqualTo("5/"+(WorldTourCatalog.Default.Stages.Count*3)));
            PlayerPrefs.SetInt(PersonalRecords.LongestRallyKey,9);PlayerPrefs.SetInt(PersonalRecords.WinsKeyPrefix+"easy",4);PlayerPrefs.Save();
            Click("career-restart");Refresh();yield return null;
            Click("career-restart-yes");Refresh();yield return null;
            Assert.That(flow.CareerStagePlaying,Is.Zero,"replay begins on the first incomplete stage");
            Assert.That(rally.Match,Is.Not.Null);
            Assert.That(Won,Is.EqualTo(5));
            Assert.That(PlayerPrefs.GetString(CareerProgress.Key),Is.EqualTo(legacy));
            Assert.That(PlayerPrefs.GetString(WorldTourStore.Key),Is.EqualTo(before));
            var progress = WorldTourStore.Load(WorldTourCatalog.Default);
            Assert.That(progress.TotalCups,Is.EqualTo(5));
            Assert.That(progress.IsOpen(5),Is.True);
            Assert.That(progress.TourOpen(1),Is.True);
            Assert.That(Visible("career-restart"),Is.False);
            Assert.That(Visible("career-restart-yes"),Is.False);
            Assert.That(PlayerPrefs.GetInt(PersonalRecords.LongestRallyKey,0),Is.EqualTo(9),"records are not touched");
            Assert.That(PlayerPrefs.GetInt(PersonalRecords.WinsKeyPrefix+"easy",0),Is.EqualTo(4));
            Assert.That(CareerTaps(),Does.Contain("career-restart").And.Contain("career-restart-yes"),"both taps are in the metrics");
        }
        [UnityTest] public IEnumerator TheQuestion_DoesNotSurviveLeavingTheList()
        {
            yield return OpenList(2);
            Click("career-restart");Refresh();yield return null;
            Assert.That(Visible("career-back"),Is.False,"«Volver» gives way to the question");
            flow.CloseCareer();Refresh();yield return null;
            Click("menu-career");Refresh();yield return null;
            Assert.That(Visible("career-restart-yes"),Is.False,"reopened: no pending question");
            Assert.That(Visible("career-restart"),Is.True);
            Assert.That(Won,Is.EqualTo(2));
        }
        [UnityTest] public IEnumerator Champion_CanReplayWithoutLosingAccessToEgypt()
        {
            yield return OpenList(16);
            Assert.That(Find<Button>("career-stage-17").enabledSelf,Is.True);
            Assert.That(Visible("career-restart"),Is.True);
            Click("career-restart");Refresh();yield return null;Click("career-restart-yes");Refresh();yield return null;
            Assert.That(flow.CareerStagePlaying,Is.Zero);
            Assert.That(Won,Is.EqualTo(16));
            Assert.That(WorldTourStore.Load(WorldTourCatalog.Default).IsOpen(16),Is.True);
        }

        [UnityTest] public IEnumerator ReplaySkipsMasteredStages()
        {
            yield return OpenList(2);
            flow.CloseCareer();
            var progress=WorldTourStore.Load(WorldTourCatalog.Default);
            Assert.That(progress.Record(0,new WorldFacts(true,perfects:1,pointStreak:3)),Is.EqualTo(6));
            Assert.That(WorldTourStore.Save(progress),Is.True);
            flow.OpenCareer();Refresh();yield return null;
            Click("career-restart");Refresh();yield return null;
            Assert.That(Find<Label>("career-restart-confirm").text,Is.EqualTo("Nico Araneda   /   2 pt. de Drive  ·  Cede hasta 4"));
            Click("career-restart-yes");Refresh();yield return null;
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(1));
            Assert.That(WorldTourStore.Load(WorldTourCatalog.Default).TotalCups,Is.EqualTo(4));
        }
    }
}
