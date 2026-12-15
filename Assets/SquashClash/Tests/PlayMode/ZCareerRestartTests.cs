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
    // «Empezar de nuevo» (13 dic): a foot button in the stage list, visible only with a stage won, with its confirmation in the same screen.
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
            if(stagesWon>0)PlayerPrefs.SetString(CareerProgress.Key,CareerLadder.Version+":"+stagesWon);
            yield return Boot(true);
            baseline=File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
            Refresh();yield return null;
            Click("menu-career");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Career));
        }
        private bool Visible(string name)=>Shown(root.Q<VisualElement>(name));
        private static int Won=>CareerProgress.Load().Won;
        [UnityTest] public IEnumerator Restart_IsHidden_WithNoStageWon()
        {
            yield return OpenList(0);
            Assert.That(root.Q<Button>("career-restart"),Is.Not.Null,"the button is built");
            Assert.That(Visible("career-restart"),Is.False);
        }
        [UnityTest] public IEnumerator Restart_ShowsWithAStageWon_AndAsksInTheSameScreen()
        {
            yield return OpenList(3);
            Assert.That(Visible("career-restart"),Is.True);
            Assert.That(Find<Button>("career-restart").text,Is.EqualTo("Empezar de nuevo"));
            Assert.That(Visible("career-restart-yes"),Is.False,"no confirmation yet");
            Click("career-restart");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Career),"still the same screen");
            Assert.That(Visible("career-restart-confirm"),Is.True);
            Assert.That(Find<Label>("career-restart-confirm").text,Is.EqualTo("¿Borrar tu avance del camino?"));
            Assert.That(Find<Button>("career-restart-yes").text,Is.EqualTo("Sí, empezar de nuevo"));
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
        [UnityTest] public IEnumerator Yes_ClearsTheLadder_SavesIt_RedrawsTheList_AndLeavesTheRecords()
        {
            yield return OpenList(5);
            PlayerPrefs.SetInt(PersonalRecords.LongestRallyKey,9);PlayerPrefs.SetInt(PersonalRecords.WinsKeyPrefix+"easy",4);PlayerPrefs.Save();
            Click("career-restart");Refresh();yield return null;
            Click("career-restart-yes");Refresh();yield return null;
            Assert.That(Won,Is.EqualTo(0),"saved at zero");
            Assert.That(PlayerPrefs.GetString(CareerProgress.Key,""),Is.EqualTo("1:0"));
            Assert.That(Find<Button>("career-stage-2").enabledSelf,Is.False,"stage 2 is locked again");
            Assert.That(Find<Button>("career-stage-1").enabledSelf,Is.True);
            Assert.That(Find<Label>("career-lead").text,Does.StartWith("Etapa 1 de 8"));
            Assert.That(Visible("career-restart"),Is.False,"nothing left to restart");Assert.That(Visible("career-restart-yes"),Is.False);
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
        [UnityTest] public IEnumerator CompleteLadder_CanBeRestarted()
        {
            yield return OpenList(8);
            Assert.That(Visible("career-restart"),Is.True);
            Click("career-restart");Refresh();yield return null;Click("career-restart-yes");Refresh();yield return null;
            Assert.That(Won,Is.EqualTo(0));
        }
    }
}
