using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // RAL-209 (spec docs/superpowers/specs/2026-12-21-camino-los-angeles-expansion.md, §5 and §6 criterion 7): the sixteen-stage list scrolls,
    // shows the road's progress and opens on the stage to play, inside the safe area of every simulated phone, in both languages.
    // ZDeviceFixture's thresholds are used as they are.
    public sealed class ZCareerExpansionLayoutTests : ZDeviceFixture
    {
        private const int Total = 16;
        private Language previousLanguage,testLanguage;private bool languagePending;
        [SetUp] public void SavePrefs(){ZCareerPrefs.SaveAndClear();}
        [OneTimeTearDown] public void RestoreAll(){RestoreLanguage();ZCareerPrefs.Restore();}
        [UnityTearDown] public IEnumerator Cleanup()
        {
            try{yield return Shutdown();}
            finally{RestoreLanguage();ZCareerPrefs.Restore();}
        }
        private void SelectLanguage(Scene scene,LoadSceneMode mode){if(scene.name=="Main")Loc.Current=testLanguage;}
        private void RestoreLanguage()
        {
            SceneManager.sceneLoaded-=SelectLanguage;
            if(!languagePending)return;
            Loc.Current=previousLanguage;languagePending=false;
        }
        private IEnumerator BootIn(PhoneScreen screen,Language language)
        {
            if(!languagePending){previousLanguage=Loc.Current;languagePending=true;}
            testLanguage=language;
            SceneManager.sceneLoaded-=SelectLanguage;SceneManager.sceneLoaded+=SelectLanguage;
            yield return Boot(screen,true);
            app.DevTools=false;yield return Settle();
            Assert.That(Loc.Current,Is.EqualTo(language));
        }
        private IEnumerator Settle(){Refresh();yield return null;yield return null;Refresh();yield return null;}
        private static bool Within(Rect inner,Rect outer)=>inner.xMin>=outer.xMin-.5f&&inner.xMax<=outer.xMax+.5f&&inner.yMin>=outer.yMin-.5f&&inner.yMax<=outer.yMax+.5f;
        private IEnumerator OpenList(int won)
        {
            if(flow.Screen==FirstRunScreen.Career){flow.CloseCareer();yield return Settle();}
            ZCareerPrefs.Seed(won);
            Click("menu-career");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Career));
        }
        private ScrollView Scroll()
        {
            var scroll=root.Q<ScrollView>("career-scroll");
            Assert.That(scroll,Is.Not.Null,"the stage list is a ScrollView named career-scroll (spec §5)");
            return scroll;
        }

        [UnityTest] public IEnumerator TheList_Scrolls_ShowsTheProgress_AndOpensOnTheOpenStage([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(Language.Spanish,Language.English)] Language language)
        {
            yield return BootIn(screen,language);
            Assert.That(CareerLadder.Stages.Count,Is.EqualTo(Total),"sixteen stages");
            foreach(int won in new[]{0,3,8,12,15,16})
            {
                yield return OpenList(won);
                string where=phone+" "+language+" "+won+" won";
                var scroll=Scroll();
                var window=scroll.contentViewport.worldBound;
                Assert.That(Within(scroll.worldBound,Safe),Is.True,where+": the list "+scroll.worldBound+" is inside the safe area "+Safe);
                for(int n=1;n<=Total;n++)Assert.That(scroll.contentContainer.Contains(Find("career-stage-"+n)),Is.True,where+": stage "+n+" scrolls");
                for(int c=1;c<=4;c++)
                {
                    var band=Find("career-chapter-"+c);
                    Assert.That(scroll.contentContainer.Contains(band),Is.True,where+": chapter "+c+" scrolls");
                    int inChapter=Mathf.Clamp(won-(c-1)*4,0,4);
                    Assert.That(Find<Label>("career-chapter-"+c+"-count").text,Is.EqualTo(inChapter+"/4"),where+": chapter "+c+" count");
                }
                Assert.That(Find<Label>("career-progress").text,Is.EqualTo(won+"/"+Total),where+": the road's progress");
                int focus=won==Total?Total-1:won;
                var plate=Find("career-stage-"+(focus+1));
                var head=Find("career-chapter-"+CareerLadder.Stages[focus].Chapter);
                Assert.That(Within(plate.worldBound,window),Is.True,where+": stage "+(focus+1)+" "+plate.worldBound+" is whole in the list "+window);
                Assert.That(Within(head.worldBound,window),Is.True,where+": its chapter heading "+head.worldBound+" is whole in the list "+window);
                Assert.That(Find("career-back").worldBound.yMin,Is.GreaterThanOrEqualTo(window.yMax-.5f),where+": «Volver» is under the list");
                Assert.That(Find("career-meter").worldBound.yMax,Is.LessThanOrEqualTo(window.yMin+.5f),where+": the road's meter is above the list");
                AssertFits("career-layer",where);
            }
        }

        [UnityTest] public IEnumerator EveryPlate_ScrollsWhollyIntoTheList([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return BootIn(screen,Language.Spanish);
            Assert.That(CareerLadder.Stages.Count,Is.EqualTo(Total),"sixteen stages");
            yield return OpenList(4);
            var scroll=Scroll();
            for(int n=1;n<=Total;n++)
            {
                var plate=Find<Button>("career-stage-"+n);
                scroll.ScrollTo(plate);yield return Settle();
                string where=phone+" stage "+n;
                Assert.That(Within(plate.worldBound,scroll.contentViewport.worldBound),Is.True,where+": "+plate.worldBound+" whole in the list "+scroll.contentViewport.worldBound);
                Assert.That(plate.worldBound.height,Is.GreaterThanOrEqualTo(43.5f),where+": a touch target");
                AssertFits("career-layer",where);
            }
        }

        [UnityTest] public IEnumerator TheMeter_MarksWonOpenAndLockedStages()
        {
            yield return BootIn(Phones[2],Language.Spanish);
            yield return OpenList(5);
            var meter=Find("career-meter");
            var marks=meter.Query(className:"sc-career-mark").ToList();
            Assert.That(marks.Count,Is.EqualTo(Total),"one mark per stage");
            for(int i=0;i<Total;i++)
            {
                Assert.That(marks[i].ClassListContains("sc-career-mark--won"),Is.EqualTo(i<5),"mark "+(i+1)+" won");
                Assert.That(marks[i].ClassListContains("sc-career-mark--next"),Is.EqualTo(i==5),"mark "+(i+1)+" open");
            }
        }
    }
}
