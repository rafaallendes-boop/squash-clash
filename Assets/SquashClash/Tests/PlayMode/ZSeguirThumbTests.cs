using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Input;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // Spec 2026-12-01-seguir-pulgar: «Seguir» lives at the bottom centre of the safe area (the thumb zone) between points,
    // at least 44 pt on every phone, and it is gone while the player's pause card is open.
    public sealed class ZSeguirThumbTests : ZDeviceFixture
    {
        private static readonly bool[] Pauses={false,true};
        [Serializable] private sealed class Line {public string kind,payload;}
        [Serializable] private sealed class Payload {public string action,screen;}
        [UnityTearDown] public IEnumerator Cleanup()=>Shutdown();
        private IEnumerator Settle(){Refresh();yield return null;yield return null;Refresh();yield return null;}
        private static string Name(bool ownServe)=>ownServe?"own-serve pause":"normal pause";
        // A match with a point already played, stopped in the pause between points: the normal one, or the human's own serve with «Saque nuevo».
        private IEnumerator ReachPointOver(bool ownServe)
        {
            app.Tuning.Set("fatigue.enabled",0);app.Clock.Paused=false;
            rally.SetNewServe(ownServe);rally.Autopilot=true;rally.AutopilotTimingSigmaMs=0;rally.Level=AiLevel.Easy;rally.Seed=3;
            Assert.That(rally.StartMatch(),Is.True);
            Assert.That(Drive(()=>rally.Phase==RallyPhase.PointOver&&rally.PointsPlayed>=1&&(!ownServe||rally.Match.Server==PlayerId.Human),900),Is.True,"a pause between points");
            Assert.That(rally.HumanServePause,Is.EqualTo(ownServe),"the kind of pause");
            hud.Tick(RallyHud.BannerInSeconds);yield return Settle();
        }
        private float CourtBottomEdgeFromTop(){var note=controller.GetComponent<ShotNoteView>();return root.worldBound.yMin+root.layout.height-note.CourtBottomEdge();}
        private static bool IsNext(VisualElement picked,VisualElement next){for(var e=picked;e!=null;e=e.parent)if(e==next)return true;return false;}
        private Payload[] MenuEvents()=>File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<Line>).Where(r=>r.kind=="menu").Select(r=>JsonUtility.FromJson<Payload>(r.payload)).ToArray();

        // (a) and (e): bottom centre inside the safe area, 44 pt, clear of the banner and the referee card.
        [UnityTest] public IEnumerator Seguir_SitsAtTheBottomCentre_AtLeast44Pt_AndClearOfBannerAndReferee([ValueSource(nameof(Phones))] PhoneScreen screen,[ValueSource(nameof(Pauses))] bool ownServe)
        {
            yield return Boot(screen,false);yield return ReachPointOver(ownServe);
            string where=phone+" "+Name(ownServe);var next=Find("rally-next");var box=next.worldBound;var safe=Safe;
            Assert.That(Shown(next),Is.True,where+": Seguir is visible between points");
            Assert.That(box.xMin,Is.GreaterThanOrEqualTo(safe.xMin-.5f),where+" left "+box);Assert.That(box.xMax,Is.LessThanOrEqualTo(safe.xMax+.5f),where+" right "+box);
            Assert.That(box.yMax,Is.LessThanOrEqualTo(safe.yMax+.5f),where+": inside the safe area at the bottom "+box+" vs "+safe);
            Assert.That(box.yMin,Is.GreaterThanOrEqualTo(CourtBottomEdgeFromTop()-.5f),where+": below the court's near edge "+box);
            Assert.That(box.center.x,Is.EqualTo(safe.center.x).Within(.5f),where+": centred");
            float unitsPerPt=root.worldBound.height/phone.Height*(Mathf.Min(phone.Width,phone.Height)<1000?2:3);
            Assert.That(box.height,Is.GreaterThanOrEqualTo(44*unitsPerPt-.01f),where+": 44 pt high");
            Assert.That(box.width,Is.GreaterThanOrEqualTo(44*unitsPerPt-.01f),where+": 44 pt wide");
            var referee=Find("rally-referee-card");Assert.That(Shown(referee),Is.True,where+": the referee card shows");
            Assert.That(Apart(box,referee.worldBound),Is.True,where+": clear of the referee card "+referee.worldBound+" vs "+box);
            var banner=Find("rally-banner-card");
            if(!ownServe)Assert.That(Shown(banner),Is.True,where+": the point banner shows");
            if(Shown(banner))Assert.That(Apart(box,banner.worldBound),Is.True,where+": clear of the banner "+banner.worldBound+" vs "+box);
        }
        private static bool Apart(Rect a,Rect b)=>a.xMax<=b.xMin||b.xMax<=a.xMin||a.yMax<=b.yMin||b.yMax<=a.yMin;

        // (b) it left the header for good.
        [UnityTest] public IEnumerator Seguir_IsNotInTheHeader([ValueSource(nameof(Phones))] PhoneScreen screen,[ValueSource(nameof(Pauses))] bool ownServe)
        {
            yield return Boot(screen,false);yield return ReachPointOver(ownServe);
            var next=Find<Button>("rally-next");
            for(var e=next.parent;e!=null;e=e.parent)Assert.That(e.name,Is.Not.EqualTo("boot-header").And.Not.EqualTo("rally-hud"),phone+": Seguir is under "+e.name);
            Assert.That(Find("boot-header").Query<Button>().ToList().Any(b=>b.text=="Seguir"),Is.False,phone+": no Seguir button in the header");
            Assert.That(next.text,Is.EqualTo("Seguir"));
        }

        // (c) one tap: the filter swallows the touch, no gesture (the reticle only wakes with a gesture), one SkipWait.
        [UnityTest] public IEnumerator Seguir_Tap_SkipsOnce_AndStartsNoGesture([ValueSource(nameof(Phones))] PhoneScreen screen,[ValueSource(nameof(Pauses))] bool ownServe)
        {
            yield return Boot(screen,false);yield return ReachPointOver(ownServe);
            string where=phone+" "+Name(ownServe);var next=Find("rally-next");var c=next.worldBound.center;
            var finger=new Vector2((c.x-root.worldBound.xMin)/root.worldBound.width*Screen.width,(1-(c.y-root.worldBound.yMin)/root.worldBound.height)*Screen.height);
            var input=app.GetComponent<TouchInputAdapter>();var preview=app.GetComponent<GesturePreview>();
            Assert.That(input.UiBlocker(finger),Is.True,where+": a finger on Seguir is filtered out");
            Assert.That(preview.Active,Is.False,where+": no gesture");
            long launch=app.Host.LaunchId;int points=rally.PointsPlayed;int clicks=MenuEvents().Count(m=>m.action=="rally-next");
            Click("rally-next");Drive(()=>app.Host.LaunchId>launch,.5);
            Assert.That(app.Host.LaunchId,Is.EqualTo(launch+1),where+": exactly one launch");
            Assert.That(MenuEvents().Count(m=>m.action=="rally-next"),Is.EqualTo(clicks+1),where+": one menu event");
            Assert.That(rally.PointsPlayed,Is.EqualTo(points),where+": the next point started, none finished");
            Assert.That(preview.Active,Is.False,where+": still no gesture");
            if(ownServe){Assert.That(rally.LastServeType,Is.EqualTo(ServeType.Lob),where+": the lob, as if the bar ran out");Assert.That(rally.LastServeChosen,Is.False,where+": no serve was chosen");}
        }

        // (d) hidden everywhere else.
        [UnityTest] public IEnumerator Seguir_IsHiddenOutsideThePauseBetweenPoints([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen,true);yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));Assert.That(Shown(Find("rally-next")),Is.False,phone+": hidden in the menu");
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
            Click("menu-play");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null,"the match must start");
            Assert.That(Drive(()=>rally.Phase==RallyPhase.HumanReception,300),Is.True);yield return Settle();
            Assert.That(Shown(Find("rally-next")),Is.False,phone+": hidden in HumanReception");
            Assert.That(Drive(()=>rally.Phase==RallyPhase.RivalReception,300),Is.True);yield return Settle();
            Assert.That(Shown(Find("rally-next")),Is.False,phone+": hidden in RivalReception");
            Assert.That(Drive(()=>rally.Phase==RallyPhase.PointOver,300),Is.True);hud.Tick(RallyHud.BannerInSeconds);yield return Settle();
            Assert.That(Shown(Find("rally-next")),Is.True,phone+": shown in PointOver");
            Assert.That(Drive(()=>rally.Phase==RallyPhase.MatchOver,1500),Is.True);hud.Tick(RallyHud.ResultInSeconds);yield return Settle();
            Assert.That(Shown(Find("match-result-card")),Is.True,phone+": the result card shows");
            Assert.That(Shown(Find("rally-next")),Is.False,phone+": hidden in MatchOver");
            rally.StopMode();yield return Settle();
            Assert.That(rally.Active,Is.False);Assert.That(Shown(Find("rally-next")),Is.False,phone+": hidden in practice");
        }

        // (f) the player's pause card hides it; closing the pause brings it back.
        [UnityTest] public IEnumerator Seguir_IsHiddenWhileThePlayersPauseIsOpen([ValueSource(nameof(Phones))] PhoneScreen screen,[ValueSource(nameof(Pauses))] bool ownServe)
        {
            yield return Boot(screen,false);yield return ReachPointOver(ownServe);
            string where=phone+" "+Name(ownServe);var next=Find("rally-next");var spot=next.worldBound.center;
            Assert.That(Shown(next),Is.True,where+": visible before the pause");Assert.That(IsNext(root.panel.Pick(spot),next),Is.True,where+": clickable before the pause");
            Click("rally-pause");yield return Settle();
            Assert.That(flow.PauseVisible,Is.True,where+": the pause card is open");
            Assert.That(Shown(next),Is.False,where+": hidden with the pause open");
            Assert.That(IsNext(root.panel.Pick(spot),next),Is.False,where+": not clickable with the pause open");
            Click("pause-continue");yield return Settle();
            Assert.That(flow.PauseVisible,Is.False);Assert.That(rally.Phase,Is.EqualTo(RallyPhase.PointOver));
            Assert.That(Shown(next),Is.True,where+": back after the pause");Assert.That(IsNext(root.panel.Pick(next.worldBound.center),next),Is.True,where+": clickable again");
        }
    }
}
