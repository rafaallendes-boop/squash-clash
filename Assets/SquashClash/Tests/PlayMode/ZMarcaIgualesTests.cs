using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // Spec 2026-11-30 (marca de iguales): a silent diamond beside the score while the game is tied at 6-6, 7-7, 8-8...
    public sealed class ZMarcaIgualesTests : ZDeviceFixture
    {
        private const string Tie="rally-score-tie";
        private const float CenterTolerance=.5f;
        [UnityTearDown] public IEnumerator Cleanup()=>Shutdown();
        private IEnumerator Settle(){Refresh();yield return null;yield return null;Refresh();yield return null;}
        private IEnumerator StartMenuMatch()
        {
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
            Click("menu-play");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null,"the match must start");
        }
        // Adds points one by one to the match and mirrors them on the director's counters, which the score digits read.
        private void Win(string winners)
        {
            foreach(char c in winners)rally.Match.PointWon(c=='H'?PlayerId.Human:PlayerId.Rival);
            SetCounters(rally.Match.Human,rally.Match.Rival);
        }
        private void SetCounters(int human,int rival)
        {
            typeof(RallyDirector).GetProperty("HumanPoints").SetValue(rally,human);typeof(RallyDirector).GetProperty("RivalPoints").SetValue(rally,rival);
            hud.Refresh();
        }
        private VisualElement TieElement()=>Find(Tie);
        // Plays the points, lets the panel lay out, and checks whether the diamond is shown.
        private IEnumerator Expect(string winners,bool shown,string score){Win(winners);yield return Settle();Assert.That(Shown(TieElement()),Is.EqualTo(shown),score);}
        [UnityTest] public IEnumerator Diamond_FollowsTheScore_InAMenuMatch()
        {
            yield return Boot(Phones[2],true);yield return StartMenuMatch();
            Assert.That(Shown(TieElement()),Is.False,"0-0");
            yield return Expect("HRHRHRHRHR",false,"5-5");
            yield return Expect("R",false,"5-6");
            yield return Expect("H",true,"6-6");
            yield return Expect("H",false,"7-6 is match ball");
            yield return Expect("R",true,"7-7");
            yield return Expect("H",false,"8-7 is match ball");
            yield return Expect("R",true,"8-8");
            yield return Expect("H",false,"9-8 is match ball");
            yield return Expect("H",false,"10-8 is over");
            Assert.That(rally.Match.Finished,Is.True);
        }
        [UnityTest] public IEnumerator Diamond_IsHidden_InRallyModeWithoutAMatch_AndInPractice()
        {
            yield return Boot(Phones[2],false);
            Assert.That(rally.Active,Is.False);Assert.That(Shown(TieElement()),Is.False,"practice");
            Assert.That(rally.StartMode(),Is.True);yield return Settle();
            Assert.That(rally.Match,Is.Null,"Rally mode has no match score");
            SetCounters(6,6);yield return Settle();
            Assert.That(Shown(Find("rally-score")),Is.True,"the score row is shown in Rally mode");
            Assert.That(Shown(TieElement()),Is.False,"no target, no phase");
        }
        [UnityTest] public IEnumerator Diamond_IsHiddenAtOnce_AfterARematch()
        {
            yield return Boot(Phones[2],true);yield return StartMenuMatch();
            yield return Expect("HRHRHRHRHRHR",true,"6-6");
            rally.Rematch();hud.Refresh();yield return Settle();
            Assert.That(rally.HumanPoints+"-"+rally.RivalPoints,Is.EqualTo("0-0"));
            Assert.That(Shown(TieElement()),Is.False,"0-0 after the rematch");
        }
        [UnityTest] public IEnumerator Diamond_HasNoText_AndNoScoreTextSaysVentaja()
        {
            yield return Boot(Phones[2],true);yield return StartMenuMatch();
            Win("HRHRHRHRHRHR");yield return Settle();
            var tie=TieElement();
            Assert.That(tie is TextElement,Is.False,"the diamond is not a text element");Assert.That(tie.childCount,Is.EqualTo(0));
            Assert.That(tie.tooltip??"",Is.Empty);
            foreach(var label in Find("rally-score").Query<Label>().ToList())
                Assert.That((label.text??"").ToLowerInvariant(),Does.Not.Contain("ventaja"),label.name);
        }
        [UnityTest] public IEnumerator Diamond_FitsBesideTheScore_InEveryPhoneProfile([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen,true);yield return StartMenuMatch();
            Win("HRHRHRHRHR");yield return Settle();
            var score=Find("rally-score");
            List<VisualElement> Others()=>score.Query<VisualElement>().ToList().Where(e=>e.name!=Tie&&e!=score).ToList();
            var before=Others().Select(e=>e.worldBound).ToList();
            Assert.That(Shown(TieElement()),Is.False,"5-5");
            Win("RH");yield return Settle();
            var tie=TieElement();Assert.That(Shown(tie),Is.True,phone+" 6-6");
            var after=Others();Assert.That(after.Count,Is.EqualTo(before.Count));
            for(int i=0;i<before.Count;i++)
            {
                var a=before[i];var b=after[i].worldBound;
                Assert.That(new[]{b.xMin-a.xMin,b.yMin-a.yMin,b.width-a.width,b.height-a.height}.All(d=>Mathf.Abs(d)<=.5f),Is.True,phone+" "+after[i].name+" moved: "+a+" -> "+b);
            }
            var box=tie.worldBound;var safe=Safe;
            Assert.That(box.xMin>=safe.xMin-.5f&&box.xMax<=safe.xMax+.5f&&box.yMin>=safe.yMin-.5f&&box.yMax<=safe.yMax+.5f,Is.True,phone+" diamond "+box+" outside the safe area "+safe);
            foreach(var other in after.Where(Shown))
            {
                var o=other.worldBound;
                bool apart=box.xMax<=o.xMin+.5f||o.xMax<=box.xMin+.5f||box.yMax<=o.yMin+.5f||o.yMax<=box.yMin+.5f;
                Assert.That(apart,Is.True,phone+" diamond "+box+" overlaps "+(string.IsNullOrEmpty(other.name)?other.GetType().Name+" "+(other as TextElement)?.text:other.name)+" "+o);
            }
            // 30 nov 17:55 (PO): centred above the dash. Tolerance for the horizontal centre: 0.5 px; vertically the whole rotated box sits above the dash box, never touching it.
            var dash=score.Query<Label>().ToList().First(l=>l.text=="–").worldBound;
            Assert.That(Mathf.Abs(box.center.x-dash.center.x),Is.LessThanOrEqualTo(CenterTolerance),phone+" diamond "+box+" is not centred on the dash "+dash);
            Assert.That(box.yMax,Is.LessThanOrEqualTo(dash.yMin+.01f),phone+" diamond "+box+" is not above the dash "+dash);
            // Nothing else on screen is touched either: every shown element that is not an ancestor of the diamond stays clear of its box.
            var ancestors=new HashSet<VisualElement>();for(var a=tie.parent;a!=null;a=a.parent)ancestors.Add(a);
            float nearestAbove=float.NegativeInfinity;
            foreach(var other in root.Query<VisualElement>().ToList().Where(e=>e!=tie&&!ancestors.Contains(e)&&Shown(e)))
            {
                var o=other.worldBound;
                if(box.xMin<o.xMax&&o.xMin<box.xMax&&o.yMax<=box.yMin+.01f)nearestAbove=Mathf.Max(nearestAbove,o.yMax);
                bool clear=box.xMax<=o.xMin+.01f||o.xMax<=box.xMin+.01f||box.yMax<=o.yMin+.01f||o.yMax<=box.yMin+.01f;
                Assert.That(clear,Is.True,phone+" diamond "+box+" touches "+(string.IsNullOrEmpty(other.name)?other.GetType().Name+" "+(other as TextElement)?.text:other.name)+" "+o);
            }
            TestContext.WriteLine("MEASURE "+phone+" dash "+dash+" diamond "+box+" centre offset "+(box.center.x-dash.center.x).ToString("F3")+" clear above dash "+(dash.yMin-box.yMax).ToString("F3")+" nearest above "+(box.yMin-nearestAbove).ToString("F3"));
            AssertFits("boot-header",phone+" dev header with the diamond");
            app.DevTools=false;yield return Settle();
            Assert.That(Shown(TieElement()),Is.True,phone+" diamond in the player header");
            var dashClosed=score.Query<Label>().ToList().First(l=>l.text=="–").worldBound;var boxClosed=TieElement().worldBound;
            Assert.That(Mathf.Abs(boxClosed.center.x-dashClosed.center.x),Is.LessThanOrEqualTo(CenterTolerance),phone+" player header: diamond not centred on the dash");
            Assert.That(boxClosed.yMax,Is.LessThanOrEqualTo(dashClosed.yMin+.01f),phone+" player header: diamond not above the dash");
            AssertFits("boot-header",phone+" player header with the diamond");
        }
    }
}
