using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // The rival line on each stage of World Tour (spec docs/superpowers/specs/2026-12-15-linea-rival-etapa.md, approved 15 dic, option P1-A):
    // criteria 6 to 11 of §3, on the real Main scene and the simulated phones. ZDeviceFixture and its thresholds are used as they are (criterion 12).
    // Tests that walk several cases in one boot collect what fails and assert once at the end, so one run names every failing case.
    public sealed class ZCareerScoutTests : ZDeviceFixture
    {
        [System.Serializable] private sealed class Line {public string kind,payload;}
        [System.Serializable] private sealed class Payload {public string screen,action;}
        public static PhoneScreen[] NarrowPhones=>Phones.Where(p=>!p.Name.StartsWith("SE-")).ToArray();
        private const float Epsilon=.01f;
        private static WorldTourCatalog Catalog=>WorldTourCatalog.Default;
        private static int Total=>Catalog.Stages.Count;
        private Language previousLanguage,testLanguage;
        private bool languagePending;
        [SetUp] public void SavePrefs(){ZCareerPrefs.SaveAndClear();}
        // Safety net, see ZCareerPrefs: runs after the last UnityTearDown even when a shutdown assertion skipped the finally.
        [OneTimeTearDown] public void RestoreAll(){RestoreLanguage();ZCareerPrefs.Restore();}
        [UnityTearDown] public IEnumerator Cleanup()
        {
            try{yield return Shutdown();}
            finally{RestoreLanguage();ZCareerPrefs.Restore();}
        }
        // Awake selects the editor's Spanish and Start builds the UI (labels read once): the language is set in between, as ZCareerLayoutTests does.
        private void SelectLanguage(Scene scene,LoadSceneMode mode){if(scene.name=="Main")Loc.Current=testLanguage;}
        private void RestoreLanguage()
        {
            SceneManager.sceneLoaded-=SelectLanguage;
            if(!languagePending)return;
            Loc.Current=previousLanguage;languagePending=false;
        }
        private IEnumerator BootIn(PhoneScreen screen,Language language,int? guidedState=2)
        {
            if(!languagePending){previousLanguage=Loc.Current;languagePending=true;}
            testLanguage=language;
            SceneManager.sceneLoaded-=SelectLanguage;SceneManager.sceneLoaded+=SelectLanguage;
            yield return Boot(screen,true,guidedState);
            rally.SetNewServe(false);
            app.DevTools=false;yield return Settle();
            Assert.That(Loc.Current,Is.EqualTo(language),"the screens were built in the language under test");
        }
        private IEnumerator Settle(){Refresh();yield return null;yield return null;Refresh();yield return null;}
        private bool InsideSafe(Rect r){var s=Safe;return r.xMin>=s.xMin-.5f&&r.xMax<=s.xMax+.5f&&r.yMin>=s.yMin-.5f&&r.yMax<=s.yMax+.5f;}
        // RAL-209: all stages scroll. A plate is measured by the part the list shows (ZDeviceFixture.Visible); the next stage's plate and its
        // line, where the list opens, are measured whole.
        private Rect ListWindow=>root.Q<ScrollView>("career-scroll").contentViewport.worldBound;
        private static bool Whole(Rect inner,Rect outer)=>inner.xMin>=outer.xMin-.5f&&inner.xMax<=outer.xMax+.5f&&inner.yMin>=outer.yMin-.5f&&inner.yMax<=outer.yMax+.5f;
        // Opens (or reopens) the stage list with that many stages won, and with the replay prompt up if asked.
        private IEnumerator OpenList(int won,bool asking=false)
        {
            if(flow.Screen==FirstRunScreen.Career){flow.CloseCareer();yield return Settle();}
            ZCareerPrefs.Seed(Mathf.Min(won,CareerLadder.Stages.Count));
            if (won>CareerLadder.Stages.Count)
            {
                var progress=WorldTourStore.Load(Catalog);
                for (int i=CareerLadder.Stages.Count;i<won;i++)
                    Assert.That(progress.Record(i,new WorldFacts(true,conceded:20)),Is.EqualTo(1));
                Assert.That(WorldTourStore.Save(progress),Is.True);
            }
            Click("menu-career");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Career),"the stage list is open");
            if(asking){Click("career-restart");yield return Settle();}
        }
        private static string PlateName(int index)=>"career-stage-"+(index+1);
        private static string ScoutName(int index)=>"career-stage-"+(index+1)+"-scout";
        private static string ExpectedScout(int index,Language language)
        {
            var stage = Catalog.Stages[index];
            if (stage.LegacyNumber == 0) return stage.Match.Scout;
            string key = "career.scout." + stage.LegacyNumber;
            Assert.That(Loc.Has(key,language),Is.True,key+" has no "+language+" text");
            return Loc.Get(key,language);
        }
        private Label Scout(int index)=>root.Q<Label>(ScoutName(index));
        private string Where(int won,bool asking=false)=>phone+" "+testLanguage+" "+won+" won"+(asking?" asking":"");
        private static void AssertNone(List<string> failures)
        {
            Assert.That(failures.Count,Is.Zero,failures.Count+" failure(s):\n"+string.Join("\n",failures));
        }

        // ---- Criterion 6: which plate shows a line.
        [UnityTest] public IEnumerator Criterion06_OnlyTheNextStagePlateShowsItsLine([Values(Language.Spanish,Language.English)] Language language)
        {
            yield return BootIn(Phones[2],language);
            var failures=new List<string>();
            for(int won=0;won<=Total;won++)
            {
                yield return OpenList(won);
                int next=won==Total?0:won;
                string where="criterion 6: "+Where(won);
                for(int i=0;i<Total;i++)
                {
                    var scout=Scout(i);
                    if(i!=next)
                    {
                        if(scout!=null&&Shown(scout))failures.Add(where+": "+ScoutName(i)+" is shown and stage "+(i+1)+" is not the next one");
                        continue;
                    }
                    if(scout==null){failures.Add(where+": "+ScoutName(i)+" is missing");continue;}
                    if(!Shown(scout))failures.Add(where+": "+ScoutName(i)+" is not shown");
                    string expectedText=ExpectedScout(i,language);
                    if(string.IsNullOrWhiteSpace(expectedText)||scout.text!=expectedText)failures.Add(where+": "+ScoutName(i)+" says «"+scout.text+"» and not «"+expectedText+"»");
                    if(!Find(PlateName(i)).Contains(scout))failures.Add(where+": "+ScoutName(i)+" is not a child of its plate");
                }
                int visible=Find("career-layer").Query<VisualElement>().ToList().Count(e=>!string.IsNullOrEmpty(e.name)&&e.name.EndsWith("-scout")&&Shown(e));
                int expected=next<0?0:1;
                if(visible!=expected)failures.Add(where+": "+visible+" lines are shown and "+expected+" expected");
            }
            AssertNone(failures);
        }

        // ---- Criterion 7: touching the line is touching the plate, with the real flow.
        // Four stages won, so the next plate is stage 5: a Definidor at Media.
        private const int TouchedStage=4;
        private int metricsBaseline;
        private int Logged(string screen,string action)=>File.ReadAllLines(app.Metrics.CurrentFilePath).Skip(metricsBaseline)
            .Select(JsonUtility.FromJson<Line>).Where(l=>l.kind=="menu").Select(l=>JsonUtility.FromJson<Payload>(l.payload))
            .Count(p=>p.screen==screen&&p.action==action);
        private IEnumerator OpenListToTouch()
        {
            yield return OpenList(TouchedStage);
            metricsBaseline=File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
        }
        // A finger at that point of the panel: the panel picks the element under it, and the down and the up go to the element it picked.
        // Unlike the fixture's Click, nothing here names the button.
        private void TouchAt(Vector2 point)
        {
            var plate=Find<Button>(PlateName(TouchedStage));
            var picked=root.panel.Pick(point);
            Assert.That(picked,Is.Not.Null,"criterion 7: the panel picks something at "+point);
            var owner=picked as Button??picked.GetFirstAncestorOfType<Button>();
            Assert.That(owner,Is.SameAs(plate),"criterion 7: at "+point+" the panel picked "+picked.GetType().Name+" '"+picked.name+"', which does not belong to "+plate.name);
            var touch=new Touch{fingerId=0,position=point,phase=UnityEngine.TouchPhase.Began,tapCount=1};
            using(var down=PointerDownEvent.GetPooled(touch,EventModifiers.None)){down.target=picked;picked.SendEvent(down);}
            touch.phase=UnityEngine.TouchPhase.Ended;
            using(var up=PointerUpEvent.GetPooled(touch,EventModifiers.None)){up.target=picked;picked.SendEvent(up);}
        }
        private void TouchTheLine()
        {
            var scout=Scout(TouchedStage);
            Assert.That(scout,Is.Not.Null,"criterion 7: "+ScoutName(TouchedStage)+" is missing");
            Assert.That(Shown(scout),Is.True,"criterion 7: "+ScoutName(TouchedStage)+" is shown");
            Assert.That(scout.pickingMode,Is.EqualTo(PickingMode.Ignore),"criterion 7 (P1-A): the line does not take the touch itself");
            TouchAt(scout.worldBound.center);
        }
        private void AssertLoggedOnce()
        {
            Assert.That(Logged("career",PlateName(TouchedStage)),Is.EqualTo(1),"criterion 7: one «career / "+PlateName(TouchedStage)+"» event, the same as today");
        }
        private void AssertStageMatchStarted()
        {
            var stage=Catalog.Stages[TouchedStage].Match;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None),"criterion 7: the court is on screen");
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(TouchedStage),"criterion 7: the match of stage 5 started");
            Assert.That(rally.Level,Is.EqualTo(stage.Level),"criterion 7: with the stage's level");
            Assert.That(rally.Style,Is.EqualTo(stage.Style),"criterion 7: and the stage's style");
        }
        [UnityTest] public IEnumerator Criterion07a_TutorialUnseen_TouchingTheLineOpensTheTutorialWithTheStagePending()
        {
            yield return BootIn(Phones[2],Language.Spanish,guidedState:null);
            Assert.That(FirstRunFlow.TutorialSeen,Is.False);
            yield return OpenListToTouch();
            TouchTheLine();yield return Settle();
            AssertLoggedOnce();
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(-1),"criterion 7 (a): no match yet");
            Click(ZGuidedRallyDriver.Skip);yield return Settle();
            AssertStageMatchStarted();
        }
        [UnityTest] public IEnumerator Criterion07b_PlayerUnconfirmed_TouchingTheLineAsksForThePlayerFirst()
        {
            yield return BootIn(Phones[2],Language.Spanish);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey,1);
            // PlayModeTestWorld puts this key back after the test.
            PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
            yield return OpenListToTouch();
            TouchTheLine();yield return Settle();
            AssertLoggedOnce();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Player),"criterion 7 (b): the player choice opens");
            Assert.That(Shown(Find("picker-layer")),Is.True,"criterion 7 (b): and is on screen");
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(-1),"criterion 7 (b): before the match");
            Assert.That(rally.Active,Is.False,"criterion 7 (b): no match is running");
        }
        [UnityTest] public IEnumerator Criterion07c_TutorialSeenAndPlayerConfirmed_TouchingTheLineStartsTheStage()
        {
            yield return BootIn(Phones[2],Language.Spanish);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey,1);
            yield return OpenListToTouch();
            TouchTheLine();yield return Settle();
            AssertLoggedOnce();
            AssertStageMatchStarted();
        }
        // Control for the three above: the same touch, on the plate as it is today. It passes without the feature, so a failure of (a), (b) or (c)
        // is not a touch helper that never reaches a button.
        [UnityTest] public IEnumerator Criterion07_Control_TheSameTouchOnThePlateStartsTheStage()
        {
            yield return BootIn(Phones[2],Language.Spanish);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey,1);
            yield return OpenListToTouch();
            TouchAt(Find(PlateName(TouchedStage)).worldBound.center);yield return Settle();
            AssertLoggedOnce();
            AssertStageMatchStarted();
        }

        // ---- The checks of criteria 8, 9 and 10 on the list as it is open now. Criterion 11 runs the three together.
        private void CheckCriterion8(int won,bool asking,List<string> failures)
        {
            string where="criterion 8: "+Where(won,asking);
            try{AssertFits("career-layer",where);}
            catch(AssertionException e){failures.Add(e.Message);}
            var names=new List<string>{"career-title","career-lead"};
            for(int i=0;i<Total;i++)names.Add(PlateName(i));
            if(asking)names.AddRange(new[]{"career-restart-confirm","career-restart-yes","career-restart-no"});
            else
            {
                names.Add("career-back");
                if(won>0)names.Add("career-restart");
            }
            if(asking)CheckLineHiddenWhileAsking(won,where,failures);
            else if(won<Total)names.Add(ScoutName(won));
            foreach(var name in names)
            {
                var element=root.Q(name);
                if(element==null){failures.Add(where+": "+name+" is missing");continue;}
                if(!Shown(element)){failures.Add(where+": "+name+" is not shown");continue;}
                var seen=Visible(element);
                if(!InsideSafe(seen))failures.Add(where+": "+name+" "+seen+" is not inside the safe area "+Safe);
            }
            if(!InsideSafe(ListWindow))failures.Add(where+": the list "+ListWindow+" is not inside the safe area "+Safe);
            if(!asking&&won<Total)
                foreach(var name in new[]{PlateName(won),ScoutName(won)})
                {
                    var element=root.Q(name);
                    if(element!=null&&!Whole(element.worldBound,ListWindow))failures.Add(where+": "+name+" "+element.worldBound+" is not whole in the list "+ListWindow);
                }
            if(won>0)
            {
                string foot=asking?"career-restart-confirm":"career-restart";
                float top=Find(foot).worldBound.yMin,last=ListWindow.yMax;
                if(!(top>=last-.5f))failures.Add(where+": "+foot+" starts at "+top+", above the bottom of the list "+last);
            }
        }
        // Criterion 8 as amended on 15 dic: while the replay prompt is up, the next stage's line is hidden. That its plate is back at
        // today's height is CheckPlateHeightWhileAsking, which needs frames of layout.
        private void CheckLineHiddenWhileAsking(int won,string where,List<string> failures)
        {
            var scout=Scout(won);
            if(scout!=null&&Shown(scout))failures.Add(where+": "+ScoutName(won)+" is shown while the question is up");
        }
        // Amendment 2 of 15 dic: the next stage's plate is compared with itself without the feature, on the same phone, language, place in the list
        // and stages won (the same plate as another one can round to a different pixel). For that reference the test takes the lines and their class
        // out itself, so it does not go through the hiding under test; then it puts both back as it found them.
        private IEnumerator CheckPlateHeightWhileAsking(int won,List<string> failures)
        {
            string where="criterion 8: "+Where(won,true);
            var plate=Find<Button>(PlateName(won));
            float height=plate.worldBound.height;
            var lines=new List<(VisualElement plate,VisualElement line,int index)>();
            for(int i=0;i<Total;i++)
            {
                var owner=Find(PlateName(i));
                var line=Scout(i);
                if(line!=null){lines.Add((owner,line,owner.IndexOf(line)));line.RemoveFromHierarchy();}
            }
            yield return Settle();
            float today=plate.worldBound.height;
            bool stillAsking=Shown(Find("career-restart-confirm"));
            foreach(var entry in lines)entry.plate.Insert(entry.index,entry.line);
            yield return Settle();
            if(!stillAsking)failures.Add(where+": the question went down while the plate without the line was measured");
            if(!(Mathf.Abs(height-today)<=.5f))failures.Add(where+": "+PlateName(won)+" is "+height+" u tall with the question up and "+today+" u as it is today, without the line");
        }
        // Rival and event now occupy distinct lines. Check both against the catalog, including
        // the event prefix of a champion, before comparing the second line to the scout below it.
        private TextElement CheckRowText(int index,string where,List<string> failures)
        {
            var plate=Find<Button>(PlateName(index));
            var stage=Catalog.Stages[index].Match;
            Label CheckLine(string suffix,string expected)
            {
                string id=plate.name+suffix;
                var zones=plate.Query<Label>(id).ToList().Where(Shown).ToList();
                string what=where+": "+id;
                if(zones.Count!=1){failures.Add(what+" has "+zones.Count+" visible labels");return null;}
                var zone=zones[0];
                if(zone.text!=expected)failures.Add(what+" draws «"+zone.text+"» instead of «"+expected+"»");
                if(zone.resolvedStyle.whiteSpace!=WhiteSpace.NoWrap)failures.Add(what+" must stay on a single line");
                if(zone.resolvedStyle.textOverflow==TextOverflow.Ellipsis)failures.Add(what+" uses an ellipsis");
                var free=zone.MeasureTextSize(expected,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
                var fitted=zone.MeasureTextSize(expected,zone.contentRect.width,VisualElement.MeasureMode.Exactly,0,VisualElement.MeasureMode.Undefined);
                if(!(Mathf.Abs(fitted.y-free.y)<=.5f))failures.Add(what+": a line breaks: "+free.y+" u tall without a width limit, "+fitted.y+" u in its "+zone.contentRect.width+" u");
                if(!(free.x<=zone.contentRect.width+1.5f))failures.Add(what+": the text is "+free.x+" u wide and its content "+zone.contentRect.width);
                if(!(zone.contentRect.height>=fitted.y))failures.Add(what+": the content area is "+zone.contentRect.height+" u tall and the text needs "+fitted.y);
                if(!Whole(zone.worldBound,plate.worldBound))failures.Add(what+" is outside its plate");
                return zone;
            }
            var rival=CheckLine("-rival",stage.Rival);
            var rowEvent=CheckLine("-event",(stage.IsBoss?"FINAL   /   ":"")+stage.Event+"  ·  "+stage.City);
            if(rival!=null&&rowEvent!=null&&!(rival.worldBound.yMax<=rowEvent.worldBound.yMin+.5f))
                failures.Add(where+": "+plate.name+" rival and event overlap");
            return rowEvent;
        }
        private void CheckCriterion9(int won,bool asking,List<string> failures)
        {
            string where="criterion 9: "+Where(won,asking);
            for(int i=0;i<Total;i++)
            {
                var zone=CheckRowText(i,where,failures);
                // With the question up the line is hidden, so there is nothing to end above (amendment of 15 dic).
                if(asking||i!=won||zone==null)continue;
                var scout=Scout(i);
                if(scout==null){failures.Add(where+": "+ScoutName(i)+" is missing, so the two lines cannot be shown to end above it");continue;}
                if(!Shown(scout)){failures.Add(where+": "+ScoutName(i)+" is not shown");continue;}
                var content=zone.LocalToWorld(zone.contentRect);
                if(!(content.yMax<=scout.worldBound.yMin+.5f))failures.Add(where+": the content area of RowText ends at "+content.yMax+" and "+ScoutName(i)+" starts at "+scout.worldBound.yMin);
            }
        }
        private void CheckCriterion10(int won,bool asking,List<string> failures)
        {
            string where="criterion 10: "+Where(won,asking)+": "+ScoutName(won);
            var plate=Find<Button>(PlateName(won));
            if(!(plate.worldBound.height>=43.5f))failures.Add(where+": the plate is "+plate.worldBound.height+" u tall, under 43.5");
            var scout=Scout(won);
            if(scout==null){failures.Add(where+" is missing");return;}
            Rect inner=scout.worldBound,outer=plate.worldBound;
            if(!(inner.xMin>=outer.xMin-Epsilon&&inner.xMax<=outer.xMax+Epsilon&&inner.yMin>=outer.yMin-Epsilon&&inner.yMax<=outer.yMax+Epsilon))
                failures.Add(where+" "+inner+" is not inside its plate "+outer);
            string expected=ExpectedScout(won,testLanguage);
            if(scout.text!=expected)failures.Add(where+" says «"+scout.text+"» and not «"+expected+"»");
            if(scout.resolvedStyle.whiteSpace!=WhiteSpace.NoWrap)failures.Add(where+" resolves white-space "+scout.resolvedStyle.whiteSpace+" and not NoWrap");
            if(scout.resolvedStyle.textOverflow==TextOverflow.Ellipsis)failures.Add(where+" uses an ellipsis");
            var need=scout.MeasureTextSize(scout.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
            if(!(need.x<=scout.contentRect.width+1.5f))failures.Add(where+" is cut: the text is "+need.x+" u wide and its content "+scout.contentRect.width);
            if(!(scout.contentRect.height>=need.y))failures.Add(where+" is squashed: the text is "+need.y+" u tall and its content "+scout.contentRect.height);
        }

        // ---- Criterion 8: the full matrix of phones, languages, stages won and the question closed or up.
        [UnityTest] public IEnumerator Criterion08_TheListFitsWithTheLine([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(Language.Spanish,Language.English)] Language language)
        {
            yield return BootIn(screen,language);
            var failures=new List<string>();
            foreach(int won in new[]{0,3,4,6,7,8,10,12,14,15,16,19})
                foreach(bool asking in new[]{false,true})
                {
                    if(asking&&won==0)continue;
                    yield return OpenList(won,asking);
                    CheckCriterion8(won,asking,failures);
                    if(asking)yield return CheckPlateHeightWhileAsking(won,failures);
                }
            AssertNone(failures);
        }
        // «Cancelar» takes the question down: the line comes back, with every check of the question closed.
        [UnityTest] public IEnumerator Criterion08_CancellingTheQuestionShowsTheLineAgain([Values(Language.Spanish,Language.English)] Language language)
        {
            yield return BootIn(Phones[0],language);
            var failures=new List<string>();
            const int won=3;
            yield return OpenList(won,true);
            CheckCriterion8(won,true,failures);
            yield return CheckPlateHeightWhileAsking(won,failures);
            Click("career-restart-no");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Career),"cancelling stays on the stage list");
            CheckCriterion8(won,false,failures);
            CheckCriterion9(won,false,failures);
            CheckCriterion10(won,false,failures);
            AssertNone(failures);
        }

        // ---- Criterion 9: the two original lines stay whole, on two lines, and end above the rival line.
        [UnityTest] public IEnumerator Criterion09_RowTextStaysWholeAndEndsAboveTheLine([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(Language.Spanish,Language.English)] Language language)
        {
            yield return BootIn(screen,language);
            var failures=new List<string>();
            foreach(int won in new[]{0,3,4,6,7,8,10,12,14,15,16,19})
            {
                yield return OpenList(won);
                CheckCriterion9(won,false,failures);
            }
            AssertNone(failures);
        }
        // Criterion 9, last point: the plates without a line meet the first three points. A guard: it passes without the feature, and if it
        // failed there it would be a problem that predates it, to take to Rafael. 0 won has the locked (longest) rows, 16 won the won ones.
        [UnityTest] public IEnumerator Criterion09_PlatesWithoutALine_KeepRowTextWholeOnTwoLines([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(Language.Spanish,Language.English)] Language language)
        {
            yield return BootIn(screen,language);
            var failures=new List<string>();
            foreach(int won in new[]{0,8,16})
            {
                yield return OpenList(won);
                int next=won==Total?0:won;
                for(int i=0;i<Total;i++)
                    if(i!=next)CheckRowText(i,"criterion 9: "+Where(won),failures);
            }
            AssertNone(failures);
        }

        // ---- Criterion 10: the line is whole inside its plate. P5 (approved): 13 px, Rubik Regular, a softer ink than the two lines above.
        [UnityTest] public IEnumerator Criterion10_TheLineIsWholeInsideItsPlate([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(Language.Spanish,Language.English)] Language language)
        {
            yield return BootIn(screen,language);
            var failures=new List<string>();
            foreach(int won in new[]{0,3,4,6,7,8,10,12,14,15,16,19})
            {
                yield return OpenList(won);
                CheckCriterion10(won,false,failures);
                var scout=Scout(won);
                if(scout==null)continue;
                string where="criterion 10 (P5): "+Where(won)+": "+ScoutName(won);
                var definition=scout.resolvedStyle.unityFontDefinition;
                string font=definition.fontAsset!=null?definition.fontAsset.name:definition.font!=null?definition.font.name:"";
                if(font!="Rubik-Regular SDF")failures.Add(where+" draws with '"+font+"' and not 'Rubik-Regular SDF'");
                if(!Mathf.Approximately(scout.resolvedStyle.fontSize,13f))failures.Add(where+" is "+scout.resolvedStyle.fontSize+" px and not 13");
                var zone=CheckRowText(won,where,new List<string>());
                if(zone!=null&&scout.resolvedStyle.color==zone.resolvedStyle.color)failures.Add(where+" has the same color as the two lines above it, "+scout.resolvedStyle.color);
            }
            AssertNone(failures);
        }

        // ---- Criterion 11: all rival lines, in both languages, pass 8, 9 and 10 on the narrowest panels and on the lowest one. With the question
        // up (SE only) the line is hidden: 8 in its open form and the points of 9 that do not measure the line; 10 does not apply.
        private IEnumerator AllLines(bool asking,List<string> failures)
        {
            for(int stage=asking?2:1;stage<=Total;stage++)
            {
                int won=stage-1;
                yield return OpenList(won,asking);
                CheckCriterion8(won,asking,failures);
                CheckCriterion9(won,asking,failures);
                if(!asking)CheckCriterion10(won,asking,failures);
                if(asking)yield return CheckPlateHeightWhileAsking(won,failures);
            }
        }
        [UnityTest] public IEnumerator Criterion11_AllLinesOnTheNarrowPanels([ValueSource(nameof(NarrowPhones))] PhoneScreen screen,[Values(Language.Spanish,Language.English)] Language language)
        {
            yield return BootIn(screen,language);
            var failures=new List<string>();
            yield return AllLines(false,failures);
            AssertNone(failures);
        }
        [UnityTest] public IEnumerator Criterion11_AllLinesOnTheSE([Values(Language.Spanish,Language.English)] Language language,[Values(false,true)] bool asking)
        {
            yield return BootIn(Phones[0],language);
            var failures=new List<string>();
            yield return AllLines(asking,failures);
            AssertNone(failures);
        }
    }
}
