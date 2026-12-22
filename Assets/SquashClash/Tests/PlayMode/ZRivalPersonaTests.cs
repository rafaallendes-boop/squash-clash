using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // Rival personalities (spec docs/superpowers/specs/2026-12-22-rivales-con-personalidad.md, §5, criterion 10): the boss's or mini-boss's match
    // plays with its persona from the first point; an ordinary stage has none. The stage is started as ZCareerNextStageTests does.
    public sealed class ZRivalPersonaTests : ZFirstRunFixture
    {
        [SetUp] public void SavePrefs(){ZCareerPrefs.SaveAndClear();}
        [OneTimeTearDown] public void RestorePrefs(){ZCareerPrefs.Restore();}
        [UnityTearDown] public IEnumerator Cleanup()
        {
            try{yield return Shutdown();}
            finally{ZCareerPrefs.Restore();}
        }
        private IEnumerator StartStage(int index)
        {
            if(index>0)ZCareerPrefs.Seed(index);
            yield return Boot(true);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);rally.SetNewServe(false);
            Refresh();yield return null;
            Click("menu-career");Refresh();yield return null;
            Click("career-stage-"+(index+1));Refresh();yield return null;
            if(CareerLadder.Stages[index].IsBossMatch)
            {
                Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.CareerPoster));
                ZCareerPrefs.SkipPoster(root);Refresh();yield return null;
            }
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(index),"the stage match started");Assert.That(rally.Match,Is.Not.Null);
        }
        [UnityTest] public IEnumerator Criterion10_SantiPlaysOnTheT_FromTheFirstPoint()
        {
            yield return StartStage(3);
            Assert.That(rally.PersonaId,Is.EqualTo(RivalPersonaId.OwnsTheT));
            Assert.That(rally.PersonaMode,Is.EqualTo(RivalPersonaMode.Base),"no run at 0-0");
            Assert.That(rally.RivalPlayStyle.Id,Is.EqualTo(RivalStyleId.Completo));
            Assert.That(rally.RivalPlayStyle.WaitBehindT,Is.EqualTo(0).Within(1e-12),"Santi waits on the T");
        }
        [UnityTest] public IEnumerator Criterion10_AMiniBoss_HasItsHabit_FromTheFirstPoint()
        {
            yield return StartStage(2);
            Assert.That(rally.PersonaId,Is.EqualTo(RivalPersonaId.Mover));
            Assert.That(rally.PersonaMode,Is.EqualTo(RivalPersonaMode.Base));
            Assert.That(rally.RivalPlayStyle.Id,Is.EqualTo(RivalStyleId.Fondista));
            Assert.That(rally.RivalPlayStyle.AwayWeight,Is.GreaterThan(RivalStyle.For(rally.Params,RivalStyleId.Fondista).AwayWeight),"Pancho moves you");
        }
        [UnityTest] public IEnumerator Criterion10_AnOrdinaryStage_HasNoPersona()
        {
            yield return StartStage(0);
            Assert.That(rally.PersonaId,Is.EqualTo(RivalPersonaId.None));
            var plain=RivalStyle.For(rally.Params,CareerLadder.Stages[0].Style);
            Assert.That(rally.RivalPlayStyle.WaitBehindT,Is.EqualTo(plain.WaitBehindT),"the stage style as before");
            Assert.That(rally.RivalPlayStyle.VolleyBias,Is.EqualTo(plain.VolleyBias));
        }
    }
}
