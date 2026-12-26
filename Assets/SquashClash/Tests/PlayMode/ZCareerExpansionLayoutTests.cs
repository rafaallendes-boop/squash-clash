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
    // RAL-209 (spec docs/superpowers/specs/2026-12-21-camino-los-angeles-expansion.md, §5 and §6 criterion 7): the full World Tour scrolls,
    // shows the road's progress and opens on the stage to play, inside the safe area of every simulated phone, in both languages.
    // ZDeviceFixture's thresholds are used as they are.
    public sealed class ZCareerExpansionLayoutTests : ZDeviceFixture
    {
        private static WorldTourCatalog Catalog => WorldTourCatalog.Default;
        private static int Total => Catalog.Stages.Count;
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
            ZCareerPrefs.Seed(Mathf.Min(won,CareerLadder.Stages.Count));
            if (won > CareerLadder.Stages.Count)
            {
                var progress = WorldTourStore.Load(Catalog);
                for (int i=CareerLadder.Stages.Count; i<won; i++)
                    Assert.That(progress.Record(i,new WorldFacts(true,conceded:20)),Is.EqualTo(1));
                Assert.That(WorldTourStore.Save(progress),Is.True);
            }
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
            Assert.That(Total,Is.GreaterThanOrEqualTo(20),"the 16 legacy stages and the Egypt expansion");
            foreach(int won in new[]{0,3,8,12,15,16,19})
            {
                yield return OpenList(won);
                string where=phone+" "+language+" "+won+" won";
                var scroll=Scroll();
                var window=scroll.contentViewport.worldBound;
                Assert.That(Within(scroll.worldBound,Safe),Is.True,where+": the list "+scroll.worldBound+" is inside the safe area "+Safe);
                for(int n=1;n<=Total;n++)Assert.That(scroll.contentContainer.Contains(Find("career-stage-"+n)),Is.True,where+": stage "+n+" scrolls");
                for(int c=1;c<=Catalog.Tours.Count;c++)
                {
                    var band=Find("career-chapter-"+c);
                    Assert.That(scroll.contentContainer.Contains(band),Is.True,where+": chapter "+c+" scrolls");
                    var tour=Catalog.Tours[c-1];
                    int inChapter=Mathf.Clamp(won-tour.FirstIndex,0,tour.Count);
                    Assert.That(Find<Label>("career-chapter-"+c+"-count").text,Is.EqualTo(inChapter+"/"+tour.Count),where+": chapter "+c+" count");
                    Assert.That(Find<Label>("career-chapter-"+c+"-name").text,Is.EqualTo(tour.Name));
                    Assert.That(Find<Label>("career-chapter-"+c+"-story").text,Is.EqualTo(inChapter==tour.Count?tour.Reward:tour.Tagline));
                }
                Assert.That(Find<Label>("career-progress").text,Is.EqualTo(won+"/"+(Total*3)),where+": the road's progress");
                int focus=won;
                var plate=Find("career-stage-"+(focus+1));
                var head=Find("career-chapter-"+(Catalog.Stages[focus].TourIndex+1));
                Assert.That(plate.ClassListContains("wt-focus"),Is.True,where+": the next rival is focused");
                Assert.That(Within(plate.worldBound,window),Is.True,where+": stage "+(focus+1)+" "+plate.worldBound+" is whole in the list "+window);
                Assert.That(Within(head.worldBound,window),Is.True,where+": its chapter heading "+head.worldBound+" is whole in the list "+window);
                Assert.That(Find("career-back").worldBound.yMin,Is.GreaterThanOrEqualTo(window.yMax-.5f),where+": «Volver» is under the list");
                Assert.That(Find("career-meter").worldBound.yMax,Is.LessThanOrEqualTo(window.yMin+.5f),where+": the road's meter is above the list");
                AssertFits("career-layer",where);
            }
        }

        [UnityTest] public IEnumerator EveryPlate_ScrollsWhollyIntoTheList([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(Language.Spanish,Language.English)] Language language)
        {
            yield return BootIn(screen,language);
            Assert.That(Total,Is.GreaterThanOrEqualTo(20),"the 16 legacy stages and the Egypt expansion");
            yield return OpenList(4);
            var scroll=Scroll();
            for(int n=1;n<=Total;n++)
            {
                var plate=Find<Button>("career-stage-"+n);
                scroll.ScrollTo(plate);yield return Settle();
                string where=phone+" "+language+" stage "+n;
                Assert.That(Within(plate.worldBound,scroll.contentViewport.worldBound),Is.True,where+": "+plate.worldBound+" whole in the list "+scroll.contentViewport.worldBound);
                Assert.That(plate.worldBound.height,Is.GreaterThanOrEqualTo(43.5f),where+": a touch target");
                AssertFits("career-layer",where);
            }
        }

        // RAL-209 r1 (Codex's review): a finger that drags on the plate to play scrolls the list and never starts the stage, also at the ends of
        // the list, where the offset cannot move, and in its middle. A still tap on the same plate does start it, so the events reach the button.
        private static readonly PhoneScreen[] DragPhones={Phones[0],Phones[2]};
        private static void Finger(VisualElement at,Vector2 point,UnityEngine.TouchPhase phase,Vector2 delta)
        {
            var touch=new Touch{fingerId=0,position=point,deltaPosition=delta,phase=phase,tapCount=1};
            EventBase e=phase==UnityEngine.TouchPhase.Began?PointerDownEvent.GetPooled(touch,EventModifiers.None)
                :phase==UnityEngine.TouchPhase.Moved?PointerMoveEvent.GetPooled(touch,EventModifiers.None)
                :(EventBase)PointerUpEvent.GetPooled(touch,EventModifiers.None);
            using(e){e.target=at;at.SendEvent(e);}
        }
        [UnityTest] public IEnumerator ADragOnThePlateToPlay_NeverStartsTheStage([ValueSource(nameof(DragPhones))] PhoneScreen screen,[Values(0,8,15,19)] int won)
        {
            yield return BootIn(screen,Language.Spanish);
            yield return OpenList(won);
            string where=phone+" "+won+" won";
            var plate=Find<Button>("career-stage-"+(won+1));
            var box=plate.worldBound;
            // At the start the finger drags down (the list is at its top); otherwise it drags up.
            float step=won==0?6:-6;
            var point=new Vector2(box.center.x,won==0?box.yMin+6:box.yMax-6);
            var picked=root.panel.Pick(point);
            Assert.That(picked==plate||plate.Contains(picked),Is.True,where+": precondition, the finger lands on stage "+(won+1));
            float before=Scroll().scrollOffset.y;
            Finger(picked,point,UnityEngine.TouchPhase.Began,Vector2.zero);yield return null;
            for(int i=0;i<6;i++){point.y+=step;Finger(picked,point,UnityEngine.TouchPhase.Moved,new Vector2(0,step));yield return null;}
            Assert.That(plate.worldBound.Contains(point),Is.True,where+": precondition, the finger is still on stage "+(won+1)+" when it lifts ("+point+" in "+plate.worldBound+")");
            Finger(picked,point,UnityEngine.TouchPhase.Ended,Vector2.zero);
            yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Career),where+": a drag of 36 points (the list went from "+before+" to "+Scroll().scrollOffset.y+") does not start stage "+(won+1));
            // The control: a still tap on the same plate starts it.
            box=plate.worldBound;point=box.center;picked=root.panel.Pick(point);
            Finger(picked,point,UnityEngine.TouchPhase.Began,Vector2.zero);yield return null;
            Finger(picked,point,UnityEngine.TouchPhase.Ended,Vector2.zero);
            yield return Settle();
            Assert.That(flow.Screen,Is.Not.EqualTo(FirstRunScreen.Career),where+": a still tap starts stage "+(won+1));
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
