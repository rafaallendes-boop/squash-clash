using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // First match guidance and the manual cards from the menu.
    public sealed class ZFirstRunTutorialTests : ZFirstRunFixture
    {
        [UnitySetUp] public IEnumerator Setup()=>Boot(true,guidedState:null);
        [UnityTearDown] public IEnumerator Cleanup()=>Shutdown();
        private bool Seen=>PlayerPrefs.GetInt("sc.firstRun.tutorialSeen",0)==1;
        [UnityTest] public IEnumerator FirstPlay_ShowsTheTutorialOnce_ThenStartsTheMatch()
        {
            Assert.That(Seen,Is.False);
            using var run=new ZGuidedRallyDriver(app,Refresh);
            Click("menu-play");Refresh();yield return null;
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            Assert.That(Shown(Find("menu-layer")),Is.False);
            Assert.That(rally.Active,Is.False,"the match waits for the tutorial");Assert.That(app.Clock.Paused,Is.True);
            Assert.That(PlayerPrefs.GetInt(ZGuidedRallyDriver.Key),Is.Zero);
            run.CompleteWithFourFailedSwings();
            Assert.That(PlayerPrefs.GetInt(ZGuidedRallyDriver.Key),Is.EqualTo(1));
            Assert.That(Seen,Is.False);
            Click(ZGuidedRallyDriver.GoToMatch);Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None));
            Assert.That(rally.Active,Is.True);Assert.That(rally.Match,Is.Not.Null);Assert.That(app.Clock.Paused,Is.False);
            Assert.That(Shown(Find("tutorial-layer")),Is.False,"no tutorial element stays on screen during play");
            Assert.That(Shown(root.Q(ZGuidedRallyDriver.Layer)),Is.False);
            // Second time: straight to the match.
            flow.OpenMenu();Refresh();Click("menu-play");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None));Assert.That(rally.Match,Is.Not.Null);
            Assert.That(Shown(Find("tutorial-layer")),Is.False);
            Assert.That(Shown(root.Q(ZGuidedRallyDriver.Layer)),Is.False);
        }
        [UnityTest] public IEnumerator Skip_StartsTheMatch_AndCountsAsSeen()
        {
            Click("menu-play");Refresh();
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            Assert.That(Find<Button>(ZGuidedRallyDriver.Skip).text,Is.EqualTo("Saltar"));
            Click(ZGuidedRallyDriver.Skip);Refresh();yield return null;
            Assert.That(PlayerPrefs.GetInt(ZGuidedRallyDriver.Key),Is.EqualTo(2));
            Assert.That(Seen,Is.False);
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None));Assert.That(rally.Match,Is.Not.Null);
        }
        [UnityTest] public IEnumerator HowToPlay_ReopensTheTutorial_AndReturnsToTheMenu()
        {
            rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            Click("menu-howto");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Tutorial));Assert.That(Find<Label>("tutorial-step").text,Is.EqualTo("1 de 5"));
            Click("tutorial-next");Click("tutorial-next");Click("tutorial-next");Click("tutorial-next");Refresh();
            Assert.That(Find<Button>("tutorial-next").text,Is.EqualTo("Listo"));
            Click("tutorial-next");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));Assert.That(Shown(Find("menu-layer")),Is.True);
            Assert.That(rally.Active,Is.False);Assert.That(app.Clock.Paused,Is.True);
            // Skipping from the menu's tutorial also goes back to the menu.
            Click("menu-howto");Refresh();Click("tutorial-skip");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));Assert.That(rally.Active,Is.False);
        }
        [UnityTest] public IEnumerator Steps_CoverAimingPullingTheTimingRingAndTheVolley()
        {
            Assert.That(FirstRunFlow.TutorialSteps,Is.EqualTo(5));
            Click("menu-howto");Refresh();yield return null;
            var title=Find<Label>("tutorial-title");var body=Find<Label>("tutorial-body");var results=Find("tutorial-results");
            Assert.That(title.text,Is.EqualTo("Apunta"));
            Assert.That(body.text,Does.Contain("Apoya el dedo").And.Contain("pared del frente"));
            Assert.That(Shown(results),Is.False);
            Click("tutorial-next");Refresh();yield return null;
            Assert.That(title.text,Is.EqualTo("Carga y suelta"));
            Assert.That(body.text,Does.Contain("hacia abajo").And.Contain("Suelta"));
            Click("tutorial-next");Refresh();yield return null;
            Assert.That(title.text,Is.EqualTo("Suelta a tiempo"));
            Assert.That(body.text,Does.Contain("anillo").And.Contain("triángulo"));
            Assert.That(Shown(results),Is.True);
            Assert.That(Find<Label>("tutorial-result-perfect").text,Does.StartWith("Perfecto"));
            Assert.That(Find<Label>("tutorial-result-valid").text,Does.StartWith("Válido"));
            Assert.That(Find<Label>("tutorial-result-failed").text,Does.StartWith("Fallido"));
            // 19 nov (PO): the volley, last: the amber ring before the bounce.
            Click("tutorial-next");Refresh();yield return null;
            Assert.That(title.text,Is.EqualTo("Volea"));
            Assert.That(body.text,Does.Contain("ámbar").And.Contain("bote").And.Contain("aire"));
            Assert.That(Shown(results),Is.False,"the result list belongs to the timing step");
            // 21 nov: the two-wall shot (boast), last: the visible side wall, near where you will hit, not on the serve.
            Click("tutorial-next");Refresh();yield return null;
            Assert.That(title.text,Is.EqualTo("Dos paredes"));
            Assert.That(body.text,Does.Contain("pared lateral").And.Contain("frente").And.Contain("saque").And.Contain("Tócala bajo").And.Contain("frontis").And.Contain("más o menos"));
            Assert.That(Shown(results),Is.False);
        }
        [UnityTest] public IEnumerator NewServeAddsTheSixthStepWhenTheTutorialOpens()
        {
            rally.SetNewServe(true);
            Click("menu-howto");
            Assert.That(Find<Label>("tutorial-step").text, Is.EqualTo("1 de 6"));
            rally.SetNewServe(false);
            for (int i = 0; i < 5; i++) Click("tutorial-next");
            Assert.That(Find<Label>("tutorial-step").text, Is.EqualTo("6 de 6"));
            Assert.That(Find<Label>("tutorial-title").text, Is.EqualTo("Saque"));
            Assert.That(Find<Label>("tutorial-body").text, Is.EqualTo("Empiezas sacando tú. Toca el frontis: arriba de la línea, globo; abajo, drive. Si no tocas, globo. Cada rally es un punto y saca quien lo gana. Partido a 7, con 2 de ventaja."));
            Assert.That(Find<Button>("tutorial-next").text, Is.EqualTo("Listo"));
            Click("tutorial-next");
            Click("menu-howto");
            Assert.That(Find<Label>("tutorial-step").text, Is.EqualTo("1 de 5"));
            yield return null;
        }
        [UnityTest] public IEnumerator ServeStepUsesTheSavedMatchFormatInBothLanguages()
        {
            var previousLanguage = Loc.Current;
            bool hadFormat = PlayerPrefs.HasKey(MatchSetup.FormatKey);
            int previousFormat = PlayerPrefs.GetInt(MatchSetup.FormatKey);
            try
            {
                rally.SetNewServe(true);
                var p = rally.Params.Clone(); p.MatchTarget = 9; p.MatchMargin = 3; rally.SetParams(p);
                foreach (var (language, format, rules) in new[]
                {
                    (Language.Spanish, MatchFormat.Eleven, "Partido a 11, con 2 de ventaja."),
                    (Language.English, MatchFormat.BestOfThree, "Best of 3 games to 7, win each game by 2.")
                })
                {
                    Loc.Current = language;
                    MatchSetup.Format = format;
                    Click("menu-howto");
                    for (int i = 0; i < 5; i++) Click("tutorial-next");
                    Assert.That(Find<Label>("tutorial-body").text, Does.EndWith(rules));
                    yield return null;
                    Click("tutorial-next");
                }
            }
            finally
            {
                Loc.Current = previousLanguage;
                if (hadFormat) PlayerPrefs.SetInt(MatchSetup.FormatKey, previousFormat);
                else PlayerPrefs.DeleteKey(MatchSetup.FormatKey);
                PlayerPrefs.Save();
            }
        }

        [UnityTest] public IEnumerator EveryStep_FitsThePortraitScreen_WithFingerSizedButtons()
        {
            const int steps=6;
            Click("menu-howto");Refresh();
            for(int step=0;step<steps;step++)
            {
                yield return null;yield return null;
                var card=Find("tutorial-card").worldBound;
                foreach(var e in ShownUnder("tutorial-layer"))
                {
                    Assert.That(e.worldBound.xMin,Is.GreaterThanOrEqualTo(root.worldBound.xMin-.5f),step+" "+e.name);Assert.That(e.worldBound.xMax,Is.LessThanOrEqualTo(root.worldBound.xMax+.5f),step+" "+e.name);
                    Assert.That(e.worldBound.yMin,Is.GreaterThanOrEqualTo(root.worldBound.yMin-.5f),step+" "+e.name);Assert.That(e.worldBound.yMax,Is.LessThanOrEqualTo(root.worldBound.yMax+.5f),step+" "+e.name);
                }
                var text=Find("tutorial-body").worldBound;
                Assert.That(text.yMax,Is.LessThanOrEqualTo(Find("tutorial-next").worldBound.yMin+.5f),"step "+step+": the text does not run under the buttons");
                Assert.That(text.xMin,Is.GreaterThanOrEqualTo(card.xMin));Assert.That(text.xMax,Is.LessThanOrEqualTo(card.xMax));
                foreach(var name in new[]{"tutorial-next","tutorial-skip"})Assert.That(Find(name).worldBound.height,Is.GreaterThanOrEqualTo(44),name);
                if(step<steps-1){Click("tutorial-next");Refresh();}
            }
        }
    }
}
