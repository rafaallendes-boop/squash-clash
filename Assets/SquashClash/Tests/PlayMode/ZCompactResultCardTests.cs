using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // Compact result card (spec 2026-12-02-tarjeta-compacta-saludo, PR 1): at the end of a match the card sits low and small so the
    // two bodies stay in view above it. Criteria (a)-(f) of section 3.4, on the four phones of ZDeviceFixture.
    public sealed class ZCompactResultCardTests : ZDeviceFixture
    {
        private const string Longest="Golpe del partido: 99 dos paredes ganadores";
        private const string OneRecord="¡Nuevo récord! Rally más largo: 23 golpes";
        private const string FourRecords="¡Nuevo récord! Rally más largo: 23 golpes · Mejor racha: 1 victoria · Mayor diferencia: 7 puntos · Victoria más rápida: 4:12";
        private const string FiveRecords="¡Nuevo récord! Rally más largo: 23 golpes · Mejor racha: 2 victorias · Mayor diferencia: 7 puntos · Victoria más rápida: 4:12 · Racha de puntos: 12 seguidos";
        private static readonly RivalStyleId[] Styles={RivalStyleId.Fondista,RivalStyleId.Definidor,RivalStyleId.Completo};
        [Serializable] private sealed class Line {public string kind,payload;}
        [Serializable] private sealed class Payload {public string action,screen;}
        [UnityTearDown] public IEnumerator Cleanup()=>Shutdown();
        private IEnumerator Settle(){Refresh();yield return null;yield return null;Refresh();yield return null;}
        private Payload[] MenuEvents()=>File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<Line>).Where(r=>r.kind=="menu").Select(r=>JsonUtility.FromJson<Payload>(r.payload)).ToArray();

        // A Demo match taken to MatchOver (as ZDeviceLayoutTests does) and then until both bodies stand waiting.
        private IEnumerator OpenResult(PhoneScreen screen,RivalStyleId? style,bool playerView)
        {
            yield return Boot(screen,true);rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;rally.StyleOverride=style;
            Click("menu-play");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null,"the match must start");
            Assert.That(Drive(()=>rally.Phase==RallyPhase.MatchOver,1500),Is.True,"the demo match must finish");
            hud.Tick(RallyHud.ResultInSeconds);yield return Settle();
            Assert.That(Drive(()=>rally.Human!=null&&rally.Rival!=null&&rally.Human.Phase==BodyPhase.Waiting&&rally.Rival.Phase==BodyPhase.Waiting,30),Is.True,"both bodies end up waiting");
            if(playerView){app.DevTools=false;Find("dev-toggle").style.display=DisplayStyle.None;} // the player build has no DEV toggle
            yield return Settle();
        }
        // Forced texts: this is layout, not counting (same approach as ZStrokeOfTheMatchLayoutTests).
        private IEnumerator Content(string highlight,string record)
        {
            var h=Find<Label>("match-result-highlight");var r=Find<Label>("match-result-record");
            h.text=highlight;h.style.display=highlight.Length>0?DisplayStyle.Flex:DisplayStyle.None;
            r.text=record;r.style.display=record.Length>0?DisplayStyle.Flex:DisplayStyle.None;
            yield return Settle();
        }
        private Transform FigureOf(bool human)=>(human?app.Players.Human:app.Players.Rival).GetComponentInChildren<CharacterView>(true).transform;
        // The panel position of a world point, the same projection RallyHud uses for its serve guide.
        private Vector2 ToPanel(Vector3 world)
        {
            var camera=UnityEngine.Camera.main;var viewport=camera.rect;var panel=root.worldBound;var p=camera.WorldToViewportPoint(world);
            return new Vector2(panel.xMin+(viewport.x+p.x*viewport.width)*panel.width,panel.yMin+(1-viewport.y-p.y*viewport.height)*panel.height);
        }
        private Rect BoxOf(IEnumerable<MeshRenderer> parts)
        {
            float x0=float.MaxValue,y0=float.MaxValue,x1=float.MinValue,y1=float.MinValue;
            foreach(var part in parts)
            {
                var b=part.bounds;
                for(int i=0;i<8;i++)
                {
                    var c=ToPanel(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                    x0=Mathf.Min(x0,c.x);x1=Mathf.Max(x1,c.x);y0=Mathf.Min(y0,c.y);y1=Mathf.Max(y1,c.y);
                }
            }
            return Rect.MinMaxRect(x0,y0,x1,y1);
        }
        // A whole body: every mesh piece of the figure except the contact shadow (the trail is a LineRenderer, not a mesh).
        private Rect BodyBox(bool human)=>BoxOf(FigureOf(human).GetComponentsInChildren<MeshRenderer>().Where(m=>m.name!="Contact shadow"));
        private Rect PartBox(bool human,params string[] names)=>BoxOf(FigureOf(human).GetComponentsInChildren<MeshRenderer>().Where(m=>names.Contains(m.name)));
        private static bool Crosses(Rect a,Rect b)=>a.xMin<b.xMax&&b.xMin<a.xMax&&a.yMin<b.yMax&&b.yMin<a.yMax;
        private void AssertBodiesClear(string context)
        {
            var card=Find("match-result-card").worldBound;var header=Find("boot-header").worldBound;
            foreach(bool human in new[]{true,false})
            {
                var body=BodyBox(human);string who=context+" "+(human?"human":"rival")+" body "+body;
                Assert.That(Crosses(body,card),Is.False,who+" crosses the card "+card);
                Assert.That(Crosses(body,header),Is.False,who+" crosses the header "+header);
            }
        }

        // (a) Low and small: centred, its bottom edge 8 u over the safe floor (above dev-toggle when that shows), 92 % wide.
        [UnityTest] public IEnumerator Card_SitsAtTheSafeBottom([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(true,false)] bool playerView)
        {
            yield return OpenResult(screen,null,playerView);
            var card=Find("match-result-card").worldBound;var panel=root.worldBound;var safe=Safe;
            string where=phone+(playerView?" player":" dev");
            Assert.That(card.center.x,Is.EqualTo(panel.center.x).Within(.5f),where+": centred");
            Assert.That(card.width,Is.EqualTo(.92f*panel.width).Within(1f),where+": 92 % of the panel");
            var toggle=Find("dev-toggle");
            if(Shown(toggle))Assert.That(card.yMax,Is.LessThanOrEqualTo(toggle.worldBound.yMin),where+": above dev-toggle");
            else Assert.That(card.yMax,Is.EqualTo(safe.yMax-8f).Within(1f),where+": 8 u over the safe floor");
            if(playerView)Assert.That(Shown(toggle),Is.False,where+": dev-toggle hidden in the player view");
        }

        // (b) Both bodies whole and clear of the card and the header: phone x rival style x content.
        [UnityTest] public IEnumerator BothBodies_AreClearOfTheCard([ValueSource(nameof(Phones))] PhoneScreen screen,[ValueSource(nameof(Styles))] RivalStyleId style)
        {
            yield return OpenResult(screen,style,true);
            string where=phone+" "+style;
            AssertBodiesClear(where+" (b1) the match");
            yield return Content(Longest,OneRecord);AssertBodiesClear(where+" (b2) longest + one record line");
            yield return Content(Longest,FourRecords);AssertBodiesClear(where+" (b3) longest + four records");
        }

        // (b), DEV: opens without hiding dev-toggle, requires it to show, then the same body checks as (b1) and (b2).
        [UnityTest] public IEnumerator BothBodies_AreClearOfTheCard_InDev([ValueSource(nameof(Phones))] PhoneScreen screen,[ValueSource(nameof(Styles))] RivalStyleId style)
        {
            yield return OpenResult(screen,style,false);
            string where=phone+" "+style;
            app.DevTools=true;yield return Content("","");
            Assert.That(Shown(Find("dev-toggle")),Is.True,where+": dev-toggle shows in DEV");
            AssertBodiesClear(where+" dev (b1)");
            yield return Content(Longest,OneRecord);AssertBodiesClear(where+" dev (b2)");
        }

        // (c) Worst case: five records and the longest stroke may cover legs and feet, never torso, head or racket.
        [UnityTest] public IEnumerator WorstCase_LeavesTorsoHeadAndRacketClear([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return OpenResult(screen,null,true);
            yield return Content(Longest,FiveRecords);
            var card=Find("match-result-card").worldBound;
            foreach(bool human in new[]{true,false})
                foreach(var part in new[]{"Torso","Head","Racket"})
                {
                    var box=PartBox(human,part);
                    Assert.That(Crosses(box,card),Is.False,phone+" "+(human?"human ":"rival ")+part+" "+box+" is under the card "+card);
                }
        }

        // (d) Everything shows, fits the safe area, and no button hides under dev-toggle.
        [UnityTest] public IEnumerator EverythingFits_InThePlayerView([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return OpenResult(screen,null,true);
            var contents=new[]{("",""),(Longest,OneRecord),(Longest,FourRecords),(Longest,FiveRecords)};
            foreach(var (highlight,record) in contents)
            {
                yield return Content(highlight,record);
                string context=phone+" ("+highlight.Length+","+record.Length+")";
                AssertFits("match-result",context);
                foreach(var name in new[]{"match-result-kicker","match-result-title","match-result-score","match-result-last","match-result-duration","match-result-longest"})
                    Assert.That(Shown(Find(name)),Is.True,context+": "+name);
                if(highlight.Length>0)Assert.That(Shown(Find("match-result-highlight")),Is.True,context+": highlight");
                if(record.Length>0)Assert.That(Shown(Find("match-result-record")),Is.True,context+": record");
                foreach(var name in new[]{"match-result-rematch","match-result-menu"})
                    Assert.That(Find(name).worldBound.height,Is.GreaterThanOrEqualTo(44f),context+": "+name+" is finger sized");
            }
        }

        // (d), DEV: opens without hiding dev-toggle; the card rises over it and no button sits under it.
        [UnityTest] public IEnumerator NoButtonHidesUnderTheDevToggle([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return OpenResult(screen,null,false);
            app.DevTools=true;yield return Content(Longest,OneRecord);
            var toggle=Find("dev-toggle");Assert.That(Shown(toggle),Is.True,"dev-toggle shows in DEV");
            AssertFits("match-result",phone+" dev");
            foreach(var button in Find("match-result-card").Query<Button>().ToList().Where(Shown))
                Assert.That(button.worldBound.Overlaps(toggle.worldBound),Is.False,phone+" dev: "+button.name+" is under dev-toggle");
        }

        // (e) The pause card shares .sc-result-card and must not change.
        [UnityTest] public IEnumerator PauseCard_IsUntouched([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen,true);rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
            Click("menu-play");yield return Settle();
            Click("rally-pause");yield return Settle();
            var card=Find("pause-card");var panel=root.worldBound;var safe=Safe;
            Assert.That(card.ClassListContains("sc-result-card--compact"),Is.False,phone+": no compact class");
            Assert.That(card.worldBound.center.x,Is.EqualTo(panel.center.x).Within(.5f),phone+": centred");
            Assert.That(card.worldBound.yMax,Is.LessThan(safe.yMax-30f),phone+": not pegged to the bottom");
            Assert.That(card.worldBound.width,Is.EqualTo(Mathf.Min(340f,.92f*panel.width)).Within(1f),phone+": width");
            Assert.That(card.resolvedStyle.paddingLeft,Is.EqualTo(16f).Within(.5f),phone+": padding");
            Assert.That(card.resolvedStyle.borderTopWidth,Is.EqualTo(6f).Within(.5f),phone+": top edge");
        }

        // (f) Nothing slower: tappable from the first Refresh, fully opaque at 0.28 s, same menu event.
        [UnityTest] public IEnumerator OneTap_FromTheFirstFrame([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen,true);rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
            Click("menu-play");yield return Settle();
            Assert.That(Drive(()=>rally.Phase==RallyPhase.MatchOver,1500),Is.True,"the demo match must finish");
            Refresh();
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.MatchOver));
            hud.Tick(RallyHud.ResultInSeconds);yield return null;yield return null;
            Assert.That(Find("match-result-card").resolvedStyle.opacity,Is.EqualTo(1f).Within(.001f),phone+": opaque at 0.28 s");
            int before=MenuEvents().Count(e=>e.screen=="result"&&e.action=="match-result-rematch");
            Click("match-result-rematch");Refresh();
            Assert.That(rally.Phase,Is.Not.EqualTo(RallyPhase.MatchOver),phone+": one tap leaves MatchOver");
            Assert.That(MenuEvents().Count(e=>e.screen=="result"&&e.action=="match-result-rematch"),Is.EqualTo(before+1),phone+": one result event");
        }
    }
}
