using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // World Tour (spec 2026-12-11-camino-a-lima, section 6): what the spec left to verify in Unity. The menu with its extra button (player's and
    // developer's), the stage list (all destinations scroll: each plate is measured by the part the list shows, see ZDeviceFixture.Visible)
    // and the result card with the stage's line fit the safe area of every phone, the 16:9 SE included.
    // Thresholds are ZDeviceFixture's (AssertFits); nothing here relaxes them.
    public sealed class ZCareerLayoutTests : ZDeviceFixture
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
        // Awake has selected the editor's Spanish and Start builds the UI (labels read once): the language is set in between (as ZPlayerLocalizationTests does).
        private Language testLanguage;
        private void SelectLanguage(UnityEngine.SceneManagement.Scene scene,UnityEngine.SceneManagement.LoadSceneMode mode){if(scene.name=="Main")Loc.Current=testLanguage;}
        private IEnumerator Settle(){Refresh();yield return null;yield return null;Refresh();yield return null;}
        private bool InsideSafe(Rect r){var s=Safe;return r.xMin>=s.xMin-.5f&&r.xMax<=s.xMax+.5f&&r.yMin>=s.yMin-.5f&&r.yMax<=s.yMax+.5f;}
        private Rect ListWindow=>root.Q<ScrollView>("career-scroll").contentViewport.worldBound;
        [UnityTest] public IEnumerator Menu_WithWorldTour_FitsInsideTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(false,true)] bool dev)
        {
            yield return Boot(screen,true);
            app.DevTools=dev;yield return Settle();
            string where=phone+(dev?" dev":" prod");
            var button=Find<Button>("menu-career");
            Assert.That(Shown(button),Is.True,where+": World Tour is shown");
            Assert.That(button.text,Is.EqualTo("World Tour"));
            Assert.That(InsideSafe(button.worldBound),Is.True,where+": World Tour "+button.worldBound+" is inside the safe area "+Safe);
            var play=Find<Button>("menu-play");
            Assert.That(button.worldBound.yMin,Is.GreaterThanOrEqualTo(play.worldBound.yMax-.5f),where+": World Tour sits under «Jugar»");
            AssertFits("menu-layer",where);
            // Every button of the menu, the last one included, is whole inside the safe area.
            foreach(var b in Find("menu-layer").Query<Button>().ToList().Where(Shown))
                Assert.That(InsideSafe(b.worldBound),Is.True,where+": "+b.name+" "+b.worldBound+" is cut by the safe area "+Safe);
        }
        [UnityTest] public IEnumerator CareerList_WholeWithTitleGuideAndBack_FitsInsideTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(0,3,8,12,15,16)] int stagesWon)
        {
            ZCareerPrefs.Seed(stagesWon);
            yield return Boot(screen,true);
            app.DevTools=false;yield return Settle();
            Click("menu-career");yield return Settle();
            string where=phone+" "+stagesWon+" won";
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Career));
            AssertFits("career-layer",where);
            Assert.That(Find<Label>("career-title").text,Is.EqualTo("World Tour"));
            Assert.That(Find<Label>("career-progress").text,Is.EqualTo(stagesWon+"/"+(WorldTourCatalog.Default.Stages.Count*3)));
            foreach(var name in new[]{"career-title","career-progress","career-lead","career-back"})
            {
                Assert.That(Shown(Find(name)),Is.True,where+": "+name+" is shown");
                Assert.That(InsideSafe(Find(name).worldBound),Is.True,where+": "+name+" "+Find(name).worldBound+" is inside the safe area "+Safe);
            }
            Assert.That(InsideSafe(ListWindow),Is.True,where+": the list "+ListWindow+" is inside the safe area "+Safe);
            for(int i=1;i<=WorldTourCatalog.Default.Stages.Count;i++)
            {
                var row=Find<Button>("career-stage-"+i);
                Assert.That(Shown(row),Is.True,where+": stage "+i+" is shown");
                Assert.That(InsideSafe(Visible(row)),Is.True,where+": the part of stage "+i+" the list shows, "+Visible(row)+", is inside the safe area "+Safe);
            }
            Assert.That(Find("career-back").worldBound.yMin,Is.GreaterThanOrEqualTo(ListWindow.yMax-.5f),where+": «Volver» is under the list");
            Assert.That(ListWindow.yMin,Is.GreaterThanOrEqualTo(Find("career-lead").worldBound.yMax-.5f),where+": the list starts under the guide line");
        }
        [UnityTest] public IEnumerator ResultCard_WithTheStageLine_FitsInsideTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            // Stage 15 won: the line leading to the final («Se abre la etapa 16: Gran final.»).
            ZCareerPrefs.Seed(14);
            yield return Boot(screen,true);
            rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            app.DevTools=false;yield return Settle();
            Click("menu-career");yield return Settle();
            Click("career-stage-15");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.CareerPoster));
            ZCareerPrefs.SkipPoster(root);yield return Settle();
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(14),"the stage match started");
            for(int i=0;i<rally.Match.Target;i++)rally.Match.PointWon(PlayerId.Human);
            Assert.That(Drive(()=>rally.Phase==RallyPhase.MatchOver,600),Is.True,"the match must end");
            hud.Tick(RallyHud.ResultInSeconds);yield return Settle();
            string where=phone+" result";
            AssertFits("match-result",where);
            var line=Find<Label>("match-result-career");
            Assert.That(Shown(line),Is.True,where+": the stage line is shown");
            Assert.That(line.text,Is.EqualTo("¡Etapa 15 superada! Se abre la etapa 16: Gran final."));
            Assert.That(InsideSafe(line.worldBound),Is.True,where+": the stage line "+line.worldBound+" is inside the safe area "+Safe);
            foreach (var name in new[]{"world-result-cups","world-result-goals"})
            {
                var label=Find<Label>(name);
                Assert.That(Shown(label),Is.True,where+": "+name);
                Assert.That(InsideSafe(label.worldBound),Is.True,where+": "+name+" inside the safe area");
            }
            Assert.That(Find("match-result-card").worldBound.yMin,Is.GreaterThanOrEqualTo(Find("boot-header").worldBound.yMax),where+": the card does not cover the header");
        }
        // The foot button for missing cups and, once tapped, its question with two buttons, under the list of stages and above «Volver».
        [UnityTest] public IEnumerator CareerList_WithReplayAndItsPrompt_FitsInsideTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(false,true)] bool asking,[Values(Language.Spanish,Language.English)] Language language)
        {
            var previous=Loc.Current;testLanguage=language;UnityEngine.SceneManagement.SceneManager.sceneLoaded+=SelectLanguage;
            try
            {
            ZCareerPrefs.Seed(16);
            yield return Boot(screen,true);
            app.DevTools=false;yield return Settle();
            Click("menu-career");yield return Settle();
            if(asking){Click("career-restart");yield return Settle();}
            string where=phone+" "+language+(asking?" asking":" restart");
            AssertFits("career-layer",where);
            var names=asking?new[]{"career-restart-confirm","career-restart-yes","career-restart-no"}:new[]{"career-restart","career-back"};
            foreach(var name in names)
            {
                Assert.That(Shown(Find(name)),Is.True,where+": "+name+" is shown");
                Assert.That(InsideSafe(Find(name).worldBound),Is.True,where+": "+name+" "+Find(name).worldBound+" is inside the safe area "+Safe);
            }
            for(int i=1;i<=WorldTourCatalog.Default.Stages.Count;i++)
                Assert.That(InsideSafe(Visible(Find("career-stage-"+i))),Is.True,where+": the part of stage "+i+" the list shows is inside the safe area");
            foreach(var name in asking?new[]{"career-restart-yes","career-restart-no"}:new[]{"career-restart"})
                Assert.That(Find(name).worldBound.height,Is.GreaterThanOrEqualTo(43.5f),where+": "+name+" is a touch target of 44 pt or more");
            Assert.That(Find(asking?"career-restart-confirm":"career-restart").worldBound.yMin,Is.GreaterThanOrEqualTo(ListWindow.yMax-.5f),where+": it is under the list");
            if(!asking)Assert.That(Shown(Find("career-back")),Is.True,where+": «Volver» is beside it");
            }
            finally{UnityEngine.SceneManagement.SceneManager.sceneLoaded-=SelectLanguage;Loc.Current=previous;}
        }
        // The card with «Siguiente etapa»: all its buttons whole inside the safe area, the primary one a touch target.
        [UnityTest] public IEnumerator ResultCard_WithNextStage_FitsInsideTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(Language.Spanish,Language.English)] Language language)
        {
            var previous=Loc.Current;testLanguage=language;UnityEngine.SceneManagement.SceneManager.sceneLoaded+=SelectLanguage;
            try
            {
            ZCareerPrefs.Seed(14);
            yield return Boot(screen,true);
            rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            app.DevTools=false;yield return Settle();
            Click("menu-career");yield return Settle();
            Click("career-stage-15");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.CareerPoster));
            ZCareerPrefs.SkipPoster(root);yield return Settle();
            for(int i=0;i<rally.Match.Target;i++)rally.Match.PointWon(PlayerId.Human);
            Assert.That(Drive(()=>rally.Phase==RallyPhase.MatchOver,600),Is.True,"the match must end");
            hud.Tick(RallyHud.ResultInSeconds);yield return Settle();
            string where=phone+" "+language+" result with next stage";
            AssertFits("match-result",where);
            var next=Find<Button>("match-result-next-stage");
            Assert.That(Shown(next),Is.True,where+": shown");Assert.That(next.text,Is.EqualTo(Loc.Get("career.next",language)),where+": in the language under test");
            foreach(var b in Find("match-result-card").Query<Button>().ToList().Where(Shown))
                Assert.That(InsideSafe(b.worldBound),Is.True,where+": "+b.name+" "+b.worldBound+" is inside the safe area "+Safe);
            Assert.That(next.worldBound.height,Is.GreaterThanOrEqualTo(43.5f),where+": a touch target");
            Assert.That(Find("match-result-card").worldBound.yMin,Is.GreaterThanOrEqualTo(Find("boot-header").worldBound.yMax),where+": the card does not cover the header");
            }
            finally{UnityEngine.SceneManagement.SceneManager.sceneLoaded-=SelectLanguage;Loc.Current=previous;}
        }
    }
}
