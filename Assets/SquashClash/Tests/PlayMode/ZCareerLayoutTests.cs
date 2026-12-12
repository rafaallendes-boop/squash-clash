using System.Collections;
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
    // «Camino a Lima» (spec 2026-12-11-camino-a-lima, section 6): what the spec left to verify in Unity. The menu with its extra button (player's and
    // developer's), the 8-stage list and the result card with the stage's line fit the safe area of every phone, the 16:9 SE included.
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
        private IEnumerator Settle(){Refresh();yield return null;yield return null;Refresh();yield return null;}
        private bool InsideSafe(Rect r){var s=Safe;return r.xMin>=s.xMin-.5f&&r.xMax<=s.xMax+.5f&&r.yMin>=s.yMin-.5f&&r.yMax<=s.yMax+.5f;}
        [UnityTest] public IEnumerator Menu_WithCamino_FitsInsideTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(false,true)] bool dev)
        {
            yield return Boot(screen,true);
            app.DevTools=dev;yield return Settle();
            string where=phone+(dev?" dev":" prod");
            var button=Find<Button>("menu-career");
            Assert.That(Shown(button),Is.True,where+": «Camino a Lima» is shown");
            Assert.That(button.text,Is.EqualTo(CareerLadder.Title));
            Assert.That(InsideSafe(button.worldBound),Is.True,where+": «Camino a Lima» "+button.worldBound+" is inside the safe area "+Safe);
            var play=Find<Button>("menu-play");
            Assert.That(button.worldBound.yMin,Is.GreaterThanOrEqualTo(play.worldBound.yMax-.5f),where+": «Camino a Lima» sits under «Jugar»");
            AssertFits("menu-layer",where);
            // Every button of the menu, the last one included, is whole inside the safe area.
            foreach(var b in Find("menu-layer").Query<Button>().ToList().Where(Shown))
                Assert.That(InsideSafe(b.worldBound),Is.True,where+": "+b.name+" "+b.worldBound+" is cut by the safe area "+Safe);
        }
        [UnityTest] public IEnumerator CareerList_WholeWithTitleGuideAndBack_FitsInsideTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(0,3,7,8)] int stagesWon)
        {
            PlayerPrefs.SetString(CareerProgress.Key,CareerLadder.Version+":"+stagesWon);
            yield return Boot(screen,true);
            app.DevTools=false;yield return Settle();
            Click("menu-career");yield return Settle();
            string where=phone+" "+stagesWon+" won";
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Career));
            AssertFits("career-layer",where);
            foreach(var name in new[]{"career-title","career-lead","career-back"})
            {
                Assert.That(Shown(Find(name)),Is.True,where+": "+name+" is shown");
                Assert.That(InsideSafe(Find(name).worldBound),Is.True,where+": "+name+" "+Find(name).worldBound+" is inside the safe area "+Safe);
            }
            for(int i=1;i<=CareerLadder.Stages.Count;i++)
            {
                var row=Find<Button>("career-stage-"+i);
                Assert.That(Shown(row),Is.True,where+": stage "+i+" is shown");
                Assert.That(InsideSafe(row.worldBound),Is.True,where+": stage "+i+" "+row.worldBound+" is inside the safe area "+Safe);
            }
            Assert.That(Find("career-back").worldBound.yMin,Is.GreaterThanOrEqualTo(Find("career-stage-"+CareerLadder.Stages.Count).worldBound.yMax-.5f),where+": «Volver» is under the last stage");
            Assert.That(Find("career-stage-1").worldBound.yMin,Is.GreaterThanOrEqualTo(Find("career-lead").worldBound.yMax-.5f),where+": the list starts under the guide line");
        }
        [UnityTest] public IEnumerator ResultCard_WithTheStageLine_FitsInsideTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            // Stage 7 won: the longest line of the card («Se abre la etapa 8: Final sudamericana.»).
            PlayerPrefs.SetString(CareerProgress.Key,CareerLadder.Version+":6");
            yield return Boot(screen,true);
            rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            app.DevTools=false;yield return Settle();
            Click("menu-career");yield return Settle();
            Click("career-stage-7");yield return Settle();
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(6),"the stage match started");
            for(int i=0;i<rally.Match.Target;i++)rally.Match.PointWon(PlayerId.Human);
            Assert.That(Drive(()=>rally.Phase==RallyPhase.MatchOver,600),Is.True,"the match must end");
            hud.Tick(RallyHud.ResultInSeconds);yield return Settle();
            string where=phone+" result";
            AssertFits("match-result",where);
            var line=Find<Label>("match-result-career");
            Assert.That(Shown(line),Is.True,where+": the stage line is shown");
            Assert.That(line.text,Is.EqualTo("¡Etapa 7 superada! Se abre la etapa 8: Final sudamericana."));
            Assert.That(InsideSafe(line.worldBound),Is.True,where+": the stage line "+line.worldBound+" is inside the safe area "+Safe);
            Assert.That(Find("match-result-card").worldBound.yMin,Is.GreaterThanOrEqualTo(Find("boot-header").worldBound.yMax),where+": the card does not cover the header");
        }
    }
}
