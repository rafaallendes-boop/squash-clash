using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Audio;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using SquashClash.Runtime.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // Best-point replay, PR 5 (spec 2026-12-04-repeticion-mejor-punto, 4, 5.5 and 8): the «Ver repetición» button on the result card and the layer shown while
    // it plays. The criteria 1 to 7 of the brief are the tests below, in that order. A match the human plays without touching the screen is not the autopilot,
    // so the recorder takes it with no test seam and the human wins nothing: its best point is the longest rally. The loop is driven by hand (the recorder, the
    // player and the greeting poses are disabled and ticked from here), as ZReplayRecorderTests and ZReplayPlayerTests do.
    public sealed class ZReplayButtonTests : ZDeviceFixture
    {
        private const float Frame=1f/60f;
        private const string Longest="Golpe del partido: 99 dos paredes ganadores";
        private const string FourRecords="¡Nuevo récord! Rally más largo: 23 golpes · Mejor racha: 1 victoria · Mayor diferencia: 7 puntos · Victoria más rápida: 4:12";
        private const string OneRecord="¡Nuevo récord! Rally más largo: 23 golpes";
        private const string FiveRecords="¡Nuevo récord! Rally más largo: 23 golpes · Mejor racha: 2 victorias · Mayor diferencia: 7 puntos · Victoria más rápida: 4:12 · Racha de puntos: 12 seguidos";
        [Serializable] private sealed class Line {public string kind,payload;}
        [Serializable] private sealed class MatchPayload {public string matchId;}
        [Serializable] private sealed class SessionPayload {public string action;}
        [Serializable] private sealed class ReplayPayload {public string matchId,kind;public int point,shots;public bool opened,skipped,slow;}
        private Touchscreen touch;private ReplayRecorder rec;private ReplayPlayer player;private MusicPlayer music;private RacketGreetingPose[] poses;private CharacterView[] views;private SwingView swingView;
        private double now;private float acc;private int pointsWithWinner;
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(player!=null)player.Cut();
            if(touch!=null){InputSystem.RemoveDevice(touch);touch=null;}
            ReplayRecorder.Reset();PointEndFreeze.Reset();RacketGreetingPose.Enabled=true;
            return Shutdown();
        }
        private IEnumerator Settle(){Refresh();yield return null;yield return null;Refresh();yield return null;}

        // ---- harness ----
        private void StepMatch()
        {
            app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();scape.Tick((float)StepReal);swingView.Tick(StepReal);now+=StepReal;
            // What a render frame does: the figures' swings advance (the greeting waits for both to stand still).
            if(!PointEndFreeze.Active)foreach(var view in views)view.Animate((float)StepReal);
            Refresh();
            acc+=(float)StepReal;if(acc>=Frame){rec.Capture(acc);acc=0;}
        }
        private bool Until(Func<bool> done,double maxSeconds=1500)
        {
            int limit=(int)(maxSeconds/StepReal);
            for(int i=0;i<limit;i++){if(done())return true;StepMatch();}
            return done();
        }
        // A match to MatchOver, both bodies waiting and the recorder's tail closed. The greeting has NOT started: its poses are driven from the tests.
        private IEnumerator OpenResult(PhoneScreen screen,bool autopilot,bool playerView,bool recorderOn=true)
        {
            ReplayRecorder.Reset();ReplayRecorder.Enabled=recorderOn;
            yield return Boot(screen,true);rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            pointsWithWinner=0;rally.PointEnded+=point=>{if(point.Winner.HasValue)pointsWithWinner++;};
            rec=app.GetComponent<ReplayRecorder>();player=app.GetComponent<ReplayPlayer>();music=app.Music;
            rec.enabled=false;player.enabled=false;now=1000;acc=0;ReplayRecorder.Now=()=>now;PointEndFreeze.Reset();PointEndFreeze.Now=()=>now;
            poses=new[]{app.Players.Human.GetComponentInChildren<RacketGreetingPose>(true),app.Players.Rival.GetComponentInChildren<RacketGreetingPose>(true)};
            foreach(var pose in poses)pose.enabled=false;
            views=new[]{app.Players.Human.GetComponentInChildren<CharacterView>(true),app.Players.Rival.GetComponentInChildren<CharacterView>(true)};
            foreach(var view in views)view.enabled=false;
            swingView=UnityEngine.Object.FindFirstObjectByType<SwingView>();Assert.That(swingView,Is.Not.Null);
            rally.Autopilot=autopilot;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;rally.StyleOverride=null;
            Click("menu-play");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null,"the match must start");
            Assert.That(Until(()=>rally.Phase==RallyPhase.MatchOver),Is.True,"the match must finish");
            Assert.That(Until(()=>rally.Human.Phase==BodyPhase.Waiting&&rally.Rival.Phase==BodyPhase.Waiting,30),Is.True,"both bodies end up waiting");
            Assert.That(Until(()=>!rec.Recording,5),Is.True,"the last point's tail is closed");
            hud.Tick(RallyHud.ResultInSeconds);
            if(playerView){app.DevTools=false;Find("dev-toggle").style.display=DisplayStyle.None;}
            yield return Settle();
        }
        // The racket greeting, by hand: it begins on the first Apply and lasts RacketGreetingPose.Seconds.
        // CharacterView redraws the pose every frame and the greeting turns THAT pose, so each reading starts from a fresh drawing: otherwise consecutive
        // applications pile their turn up on one another (round 3 of the cross review).
        private void Greet(float seconds){foreach(var view in views)view.Animate(0f);foreach(var pose in poses)pose.Apply(seconds);Refresh();}
        private void FinishTheGreeting(){Greet(0f);Greet((float)RacketGreetingPose.Seconds+.1f);}
        private Button ReplayButton=>Find<Button>("match-result-replay");
        private Button Slow=>Find<Button>("match-replay-slow");
        private Button Skip=>Find<Button>("match-replay-skip");
        private bool ButtonShown=>Shown(Find("match-result-replay"));
        private IEnumerator OpenTheReplay()
        {
            Assert.That(ReplayButton.enabledSelf,Is.True,"the button is ready");
            Click("match-result-replay");yield return Settle();
            Assert.That(player.Playing,Is.True,"the replay plays");
        }
        private void WatchToTheEnd(){for(int i=0;i<6000&&player.Playing;i++){player.Tick(Frame);scape.Tick(Frame);Refresh();}Assert.That(player.Playing,Is.False,"the replay ended");}
        // What the card is, element by element: names, kinds, classes, texts, whether each is shown and enabled, and where it sits.
        private List<string> Snapshot()
        {
            var all=new List<string>{"layer "+Find("match-result").resolvedStyle.display};
            foreach(var e in Find("match-result").Query<VisualElement>().ToList())
                all.Add(e.name+"|"+e.GetType().Name+"|"+string.Join(" ",e.GetClasses())+"|"+((e as TextElement)?.text??"")+"|"+e.resolvedStyle.display+"|"+e.enabledSelf+"|"+Math.Round(e.worldBound.x,1)+","+Math.Round(e.worldBound.y,1)+","+Math.Round(e.worldBound.width,1)+","+Math.Round(e.worldBound.height,1));
            return all;
        }
        private IEnumerator Content(string highlight,string record)
        {
            var h=Find<Label>("match-result-highlight");var r=Find<Label>("match-result-record");
            h.text=highlight;h.style.display=highlight.Length>0?DisplayStyle.Flex:DisplayStyle.None;
            r.text=record;r.style.display=record.Length>0?DisplayStyle.Flex:DisplayStyle.None;
            yield return Settle();
        }
        private Line[] ReadLines()=>File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<Line>).ToArray();
        private static bool UserLine(Line line)=>line.kind!="frames"&&line.kind!="replay";
        private ReplayPayload[] ReplayLines()=>ReadLines().Where(l=>l.kind=="replay").Select(l=>JsonUtility.FromJson<ReplayPayload>(l.payload)).ToArray();

        // ---- (1) AssertFits with the button and with the layer, on every phone of ZDeviceFixture, DEV row included ----
        [UnityTest] public IEnumerator Card_WithTheButton_Fits([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(true,false)] bool playerView)
        {
            yield return OpenResult(screen,false,playerView);
            string where=phone+(playerView?" player":" dev");
            Assert.That(ButtonShown,Is.True,where+": the replay button shows");
            AssertFits("match-result",where+" greeting not over");
            FinishTheGreeting();yield return Settle();
            AssertFits("match-result",where+" greeting over");
            yield return Content(Longest,FourRecords);
            AssertFits("match-result",where+" longest + four records");
            Assert.That(Find("match-result-replay").worldBound.height,Is.GreaterThanOrEqualTo(44f),where+": finger sized");
            var toggle=Find("dev-toggle");
            if(!playerView)Assert.That(Shown(toggle),Is.True,"DEV row shows");
            if(Shown(toggle))Assert.That(Find("match-result-replay").worldBound.Overlaps(toggle.worldBound),Is.False,where+": not under dev-toggle");
        }
        [UnityTest] public IEnumerator Layer_Fits([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(true,false)] bool playerView)
        {
            yield return OpenResult(screen,false,playerView);FinishTheGreeting();yield return Settle();
            yield return OpenTheReplay();
            string where=phone+(playerView?" player":" dev");
            AssertFits("match-replay",where+" 1x");
            Click("match-replay-slow");yield return Settle();
            AssertFits("match-replay",where+" slow motion on");
            var toggle=Find("dev-toggle");
            if(Shown(toggle))foreach(var button in new[]{Slow,Skip})Assert.That(button.worldBound.Overlaps(toggle.worldBound),Is.False,where+": "+button.name+" is not under dev-toggle");
            Assert.That(Shown(Find("match-result")),Is.False,where+": the card is out of the way while the replay plays");
        }

        // ---- (2) hidden without a best point, shown with one, «Rally más largo» when it applies ----
        [UnityTest] public IEnumerator Button_IsHidden_WithoutABestPoint()
        {
            // The recorder's DEV switch is off: nothing is recorded, so there is no best point.
            yield return OpenResult(Phones[2],false,true,false);
            Assert.That(rec.Tally.HasSelection,Is.False,"not vacuous: there is no best point");
            Assert.That(ButtonShown,Is.False,"no best point, no button");
            Assert.That(Find("match-result-replay-row").resolvedStyle.display,Is.EqualTo(DisplayStyle.None),"and no empty row");
        }
        [UnityTest] public IEnumerator Button_IsShown_WithABestPoint_AndSaysRallyMasLargo_WhenTheHumanWonNothing()
        {
            yield return OpenResult(Phones[2],false,true);
            Assert.That(rec.Tally.HasSelection,Is.True,"not vacuous: the match has a best point");Assert.That(rec.Tally.Kind,Is.EqualTo(BestPointKind.LongestRally),"the human won nothing");
            Assert.That(ButtonShown,Is.True,"best point, button");
            Assert.That(ReplayButton.text,Is.EqualTo("Ver repetición"));
            Assert.That(Find<Label>("match-result-replay-kind").text,Is.EqualTo("Rally más largo"));
            Assert.That(Find<Label>("match-result-replay-point").text,Is.EqualTo("Punto "+rec.Tally.PointNumber+" · "+RallyHud.StrokesText(rec.Tally.Shots)));
            // Its own line, outside the card (layout decision of 6 dec): a pill of the result layer, on its own and never inside the card.
            var card=Find("match-result-card");var row=Find("match-result-replay-row");
            Assert.That(row.parent,Is.SameAs(Find("match-result")),"a pill of the result layer, not a line of the card");
            Assert.That(row.worldBound.Overlaps(card.worldBound),Is.False,"on its own: it shares no space with the card");
        }

        // ---- layout decision of 6 dec: the card is the one of main, the pill lives in the free strip between the header and the bodies ----
        private Transform FigureOf(bool human)=>(human?app.Players.Human:app.Players.Rival).GetComponentInChildren<CharacterView>(true).transform;
        private Vector2 ToPanel(Vector3 world)
        {
            var camera=UnityEngine.Camera.main;var viewport=camera.rect;var panel=root.worldBound;var p=camera.WorldToViewportPoint(world);
            return new Vector2(panel.xMin+(viewport.x+p.x*viewport.width)*panel.width,panel.yMin+(1-viewport.y-p.y*viewport.height)*panel.height);
        }
        // A whole body: the corners of every mesh piece of the figure but the contact shadow (as ZCompactResultCardTests does).
        private Rect BodyBox(bool human)
        {
            float x0=float.MaxValue,y0=float.MaxValue,x1=float.MinValue,y1=float.MinValue;
            foreach(var part in FigureOf(human).GetComponentsInChildren<MeshRenderer>().Where(m=>m.name!="Contact shadow"))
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
        [UnityTest] public IEnumerator TheCard_IsTheOneOfMain_WithOrWithoutThePill([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(true,false)] bool playerView)
        {
            yield return OpenResult(screen,false,playerView);FinishTheGreeting();yield return Settle();
            string where=phone+(playerView?" player":" dev");
            var card=Find("match-result-card");var row=Find("match-result-replay-row");
            Assert.That(ButtonShown,Is.True,where+": not vacuous: the pill shows");
            Assert.That(card.Q("match-result-replay-row"),Is.Null,where+": no replay element inside the card");
            var expected = new[]
            {
                "match-result-head", "match-result-kicker", "match-result-title", "match-result-score",
                "match-result-last", "match-result-summary", "match-result-duration", "match-result-longest",
                "match-result-highlight", "match-result-record", "match-result-rematch", "match-result-share",
                "match-result-menu", "match-result-leave", "match-result-challenge-row", "match-result-challenge", "match-result-copied"
            };
            var names = card.Query<VisualElement>().Where(e => e != card && !string.IsNullOrEmpty(e.name)).ToList().Select(e => e.name);
            Assert.That(names, Is.EqualTo(expected), where + ": named elements in the result card");
            Assert.That(card.Query<VisualElement>().Where(e=>e.name!=null&&e.name.StartsWith("match-result-replay")).ToList().Count,Is.EqualTo(0),where+": the card holds nothing of the replay");
            foreach(var content in new[]{("",""),(Longest,""),(Longest,FourRecords)})
            {
                yield return Content(content.Item1,content.Item2);
                var withPill=card.worldBound;
                row.style.display=DisplayStyle.None;yield return Settle();var without=card.worldBound;
                Assert.That(row.resolvedStyle.display,Is.EqualTo(DisplayStyle.None),where+": not vacuous: the pill stays hidden on the second reading");
                row.style.display=DisplayStyle.Flex;yield return Settle();
                Assert.That(withPill.height,Is.EqualTo(without.height).Within(.01f),where+": the card has the same height with the pill");
                Assert.That(withPill.yMin,Is.EqualTo(without.yMin).Within(.01f),where+": and the same place");
            }
        }
        // The pill is clear of both bodies (also with the racket up), the header, dev-toggle and the card, and is inside the safe area, in every state of the card.
        [UnityTest] public IEnumerator ThePill_IsInAFreeStrip_InEveryStateOfTheCard([ValueSource(nameof(Phones))] PhoneScreen screen,[Values(true,false)] bool playerView)
        {
            yield return OpenResult(screen,false,playerView);
            string where=phone+(playerView?" player":" dev");
            var states=new[]{("none","",""),("golpe",Longest,""),("record","",OneRecord),("golpe+record",Longest,OneRecord),("golpe+4records",Longest,FourRecords),("golpe+5records",Longest,FiveRecords)};
            foreach(var moment in new[]{"greeting not started","racket up","greeting over"})
            {
                if(moment=="greeting not started")foreach(var pose in poses)Assert.That(pose.Greeting,Is.False,where+": not vacuous: nobody greets yet");
                if(moment=="racket up")
                {
                    Greet(0f);Greet(.6f);
                    foreach(var pose in poses){Assert.That(pose.Greeting,Is.True,where+": the greeting runs");Assert.That(pose.RacketWeight,Is.GreaterThan(.99f),where+": not vacuous: the racket is fully up");}
                }
                if(moment=="greeting over")
                {
                    FinishTheGreeting();
                    foreach(var pose in poses){Assert.That(pose.Finished,Is.True,where+": the greeting is over");Assert.That(pose.TurnWeight,Is.GreaterThan(.99f),where+": the figures stay turned");}
                }
                foreach(var (name,highlight,record) in states)
                {
                    yield return Content(highlight,record);
                    string ctx=where+" "+moment+" "+name;
                    Assert.That(ButtonShown,Is.True,ctx+": the pill shows");
                    var pill=Find("match-result-replay-row").worldBound;
                    Assert.That(Find("match-result-replay").worldBound.height,Is.GreaterThanOrEqualTo(44f),ctx+": finger sized");
                    foreach(bool human in new[]{true,false})
                    {
                        var body=BodyBox(human);Assert.That(pill.Overlaps(body),Is.False,ctx+": the pill "+pill+" covers the "+(human?"human":"rival")+" body "+body);
                    }
                    Assert.That(pill.Overlaps(Find("boot-header").worldBound),Is.False,ctx+": not over the header");
                    Assert.That(pill.Overlaps(Find("match-result-card").worldBound),Is.False,ctx+": not over the card");
                    var toggle=Find("dev-toggle");if(Shown(toggle))Assert.That(pill.Overlaps(toggle.worldBound),Is.False,ctx+": not over dev-toggle");
                    var safe=Safe;
                    Assert.That(pill.xMin,Is.GreaterThanOrEqualTo(safe.xMin-.01f),ctx+": inside the safe area (left)");Assert.That(pill.xMax,Is.LessThanOrEqualTo(safe.xMax+.01f),ctx+": (right)");
                    Assert.That(pill.yMin,Is.GreaterThanOrEqualTo(safe.yMin-.01f),ctx+": (top)");Assert.That(pill.yMax,Is.LessThanOrEqualTo(safe.yMax+.01f),ctx+": (bottom)");
                    AssertFits("match-result",ctx);
                }
            }
        }
        [UnityTest] public IEnumerator TheLabel_IsMejorPunto_WhenTheBestPointIsOneTheHumanWon()
        {
            yield return OpenResult(Phones[2],false,true);
            // The tally is the recorder's own public tally: the point the human won becomes the selection (the buffer stays the one that was recorded).
            rec.Tally.Reset();Assert.That(rec.Tally.OnPointEnded(true,12),Is.True);
            Assert.That(rec.Tally.Kind,Is.EqualTo(BestPointKind.HumanWon));
            yield return Settle();
            Assert.That(Find<Label>("match-result-replay-kind").text,Is.EqualTo("Mejor punto"));
            Assert.That(Find<Label>("match-result-replay-point").text,Is.EqualTo("Punto 1 · 12 golpes"));
        }

        // ---- (3) «Saltar» gives the card back intact ----
        [UnityTest] public IEnumerator Skip_GivesTheCardBackIntact_AndSoDoesTheEnd()
        {
            yield return OpenResult(Phones[2],false,true);FinishTheGreeting();yield return Content(Longest,FourRecords);
            var before=Snapshot();var rectBefore=Find("match-result-card").worldBound;
            Assert.That(before.Count,Is.GreaterThan(10),"not vacuous: the snapshot has the card's elements");
            yield return OpenTheReplay();
            Assert.That(Shown(Find("match-replay")),Is.True);Assert.That(Shown(Find("match-result")),Is.False,"the card gives way to the layer");
            Click("match-replay-skip");yield return Settle();
            Assert.That(player.Playing,Is.False,"skipped");Assert.That(Shown(Find("match-replay")),Is.False,"the layer is gone");Assert.That(Shown(Find("match-result")),Is.True,"the card is back");
            Assert.That(Snapshot(),Is.EqualTo(before),"the same elements, texts, classes, state and place");
            Assert.That(Find("match-result-card").resolvedStyle.opacity,Is.EqualTo(1f).Within(.001f));
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.MatchOver),"the match is still over");
            // And once more, to the end this time.
            yield return OpenTheReplay();WatchToTheEnd();yield return Settle();
            Assert.That(Shown(Find("match-replay")),Is.False);Assert.That(Snapshot(),Is.EqualTo(before),"also after watching it to the end");
        }
        [UnityTest] public IEnumerator ARematchUnderTheReplay_CutsIt_AndTheCardDoesNotComeBack()
        {
            yield return OpenResult(Phones[2],false,true);FinishTheGreeting();yield return Settle();
            yield return OpenTheReplay();
            rally.Rematch();yield return Settle();
            Assert.That(player.Playing,Is.False,"a new point cuts the replay");Assert.That(Shown(Find("match-replay")),Is.False);
            Assert.That(rally.Phase,Is.Not.EqualTo(RallyPhase.MatchOver));Assert.That(Shown(Find("match-result")),Is.False,"the match is not over any more: no card");
            Assert.That(ReplayLines().Length,Is.EqualTo(1));Assert.That(ReplayLines()[0].skipped,Is.True,"cut counts as not seen to the end");
            // Round 1 of the cross review: the cut happens after the rematch's match-start changed the metrics' match id; the line belongs to the match it was opened on.
            var all=ReadLines();
            string ended=JsonUtility.FromJson<MatchPayload>(all.Last(l=>l.kind=="match-end").payload).matchId,started=JsonUtility.FromJson<MatchPayload>(all.Last(l=>l.kind=="match-start").payload).matchId;
            Assert.That(started,Is.Not.EqualTo(ended),"not vacuous: the rematch began another match");
            Assert.That(Array.FindLastIndex(all,l=>l.kind=="match-start"),Is.GreaterThan(Array.FindLastIndex(all,l=>l.kind=="match-end")),"not vacuous: the new match-start came after the match-end");
            Assert.That(ReplayLines()[0].matchId,Is.EqualTo(ended),"the line points at the previous match-end");Assert.That(ReplayLines()[0].matchId,Is.Not.EqualTo(started),"and not at the new match-start");
        }
        [UnityTest] public IEnumerator DemoSwitchedOnUnderAnOpenReplay_CutsIt_GivesTheCardBack_AndWritesOneLine()
        {
            yield return OpenResult(Phones[2],false,true);FinishTheGreeting();yield return Settle();
            yield return OpenTheReplay();Assert.That(Shown(Find("match-replay")),Is.True,"not vacuous: the layer is up");
            rally.Autopilot=true;yield return Settle();
            for(int i=0;i<30;i++){player.Tick(Frame);Refresh();}
            Assert.That(player.Playing,Is.False,"the Demo cuts the replay that is open");Assert.That(Shown(Find("match-replay")),Is.False,"the layer is gone");
            Assert.That(Shown(Find("match-result")),Is.True,"the card is back");Assert.That(rally.Phase,Is.EqualTo(RallyPhase.MatchOver));
            Assert.That(ButtonShown,Is.False,"and the Demo has no replay button");
            for(int i=0;i<600;i++){player.Tick(Frame);Refresh();}
            var lines=ReplayLines();Assert.That(lines.Length,Is.EqualTo(1),"one line, written once");Assert.That((lines[0].opened,lines[0].skipped),Is.EqualTo((true,true)),"a cut is not a replay seen to the end");
        }
        [UnityTest] public IEnumerator AnOrderlyClose_WithAnOpenReplay_WritesItsLine_BeforeTheSessionEnd()
        {
            yield return OpenResult(Phones[2],false,true);FinishTheGreeting();yield return Settle();
            yield return OpenTheReplay();Click("match-replay-slow");yield return Settle();
            Assert.That(ReplayLines().Length,Is.EqualTo(0),"not vacuous: the replay is still open");
            string path=app.Metrics.CurrentFilePath;
            // What closing the app does (AppBootstrap.OnDestroy): the file stays, and ClearApp would delete it, so the app is destroyed here.
            UnityEngine.Object.Destroy(app.gameObject);yield return null;yield return null;
            var lines=File.ReadAllLines(path).Select(JsonUtility.FromJson<Line>).ToArray();File.Delete(path);
            var replays=lines.Where(l=>l.kind=="replay").Select(l=>JsonUtility.FromJson<ReplayPayload>(l.payload)).ToArray();
            Assert.That(replays.Length,Is.EqualTo(1),"the replay that was open leaves its line");Assert.That((replays[0].opened,replays[0].skipped,replays[0].slow),Is.EqualTo((true,true,true)),"not seen to the end; slow motion was on");
            Assert.That(string.IsNullOrEmpty(replays[0].matchId),Is.False);
            Assert.That(lines.Last().kind,Is.EqualTo("app-session"));Assert.That(JsonUtility.FromJson<SessionPayload>(lines.Last().payload).action,Is.EqualTo("end"),"the end of the session is still the last line");
            Assert.That(Array.FindLastIndex(lines,l=>l.kind=="replay"),Is.LessThan(lines.Length-1),"and the replay line is before it");
        }

        // ---- (4) disabled until the greeting ends; hidden with the autopilot and the Demo ----
        [UnityTest] public IEnumerator Button_IsDisabled_UntilTheRacketGreetingEnds()
        {
            yield return OpenResult(Phones[2],false,true);
            Assert.That(ButtonShown,Is.True,"it shows from the start");Assert.That(ReplayButton.enabledSelf,Is.False,"but the greeting has not begun");
            Greet(0f);Assert.That(poses[0].Greeting,Is.True,"not vacuous: the greeting began");Assert.That(ReplayButton.enabledSelf,Is.False,"it is under way");
            Greet(.6f);Assert.That(poses[0].Greeting,Is.True);Assert.That(ReplayButton.enabledSelf,Is.False,"half way");
            Click("match-result-replay");Refresh();Assert.That(player.Playing,Is.False,"a tap on the disabled button does nothing");Assert.That(ReplayLines().Length,Is.EqualTo(0));
            Greet((float)RacketGreetingPose.Seconds);Assert.That(ReplayButton.enabledSelf,Is.True,"the greeting is over");
            Click("match-result-replay");yield return Settle();Assert.That(player.Playing,Is.True,"now it opens");
        }
        [UnityTest] public IEnumerator Button_IsEnabled_WhenTheGreetingIsSwitchedOff()
        {
            RacketGreetingPose.Enabled=false;
            yield return OpenResult(Phones[2],false,true);Refresh();
            Assert.That(poses[0].Greeting,Is.False,"not vacuous: there is no greeting to wait for");
            Assert.That(ReplayButton.enabledSelf,Is.True,"nothing to wait for");
        }
        [UnityTest] public IEnumerator Button_IsHidden_WithTheAutopilotAndTheDemo()
        {
            // A Demo match: the recorder keeps nothing and the HUD remembers the autopilot (spec 8.6).
            yield return OpenResult(Phones[2],true,true);FinishTheGreeting();yield return Settle();
            Assert.That(rally.Autopilot,Is.True);Assert.That(ButtonShown,Is.False,"the autopilot's match has no replay button");
        }
        [UnityTest] public IEnumerator Button_IsHidden_WhenTheDemoIsSwitchedOnOverTheResult()
        {
            yield return OpenResult(Phones[2],false,true);FinishTheGreeting();yield return Settle();
            Assert.That(ButtonShown,Is.True,"not vacuous: it shows before");
            rally.Autopilot=true;yield return Settle();
            Assert.That(ButtonShown,Is.False,"Demo: no button");
        }

        // ---- (5) «Cámara lenta» switches 1x and 0.5x ----
        [UnityTest] public IEnumerator SlowMotion_Alternates_OneAndHalfSpeed_DuringTheReplay()
        {
            yield return OpenResult(Phones[2],false,true);FinishTheGreeting();yield return Settle();
            yield return OpenTheReplay();
            Assert.That(player.Speed,Is.EqualTo(ReplayPlayer.NormalSpeed),"it starts at 1x");Assert.That(Slow.text,Is.EqualTo("Cámara lenta"));Assert.That(Slow.ClassListContains("sc-replay-slow--on"),Is.False);
            Click("match-replay-slow");yield return Settle();
            Assert.That(player.Speed,Is.EqualTo(ReplayPlayer.SlowSpeed),"on: 0.5x");Assert.That(Slow.ClassListContains("sc-replay-slow--on"),Is.True,"and it shows");Assert.That(player.Playing,Is.True);
            Click("match-replay-slow");yield return Settle();
            Assert.That(player.Speed,Is.EqualTo(ReplayPlayer.NormalSpeed),"off: back to 1x");Assert.That(Slow.ClassListContains("sc-replay-slow--on"),Is.False);
            Click("match-replay-slow");yield return Settle();
            Click("match-replay-skip");yield return Settle();
            yield return OpenTheReplay();
            Assert.That(player.Speed,Is.EqualTo(ReplayPlayer.NormalSpeed),"a new replay starts at 1x, whatever the last one used");Assert.That(Slow.ClassListContains("sc-replay-slow--on"),Is.False);
        }
        [UnityTest] public IEnumerator TheLayer_SaysWhichPointItIs()
        {
            yield return OpenResult(Phones[2],false,true);FinishTheGreeting();yield return Settle();
            int point=rec.Tally.PointNumber,shots=rec.Tally.Shots;
            yield return OpenTheReplay();
            Assert.That(Find<Label>("match-replay-title").text,Is.EqualTo("REPETICIÓN · Punto "+point+" · "+RallyHud.StrokesText(shots)));
        }

        // ---- (6) the music goes down while it plays and comes back; the end jingle does not sound again ----
        private float Settled(){for(int i=0;i<40;i++)music.Tick(.1f);return music.Volume(MusicTrack.Match);}
        private int Jingles=>scape.Requests(ScapeSound.PointWon)+scape.Requests(ScapeSound.PointLost);
        private int Contacts=>scape.Requests(ScapeSound.BounceFloor)+scape.Requests(ScapeSound.BounceWall)+scape.Requests(ScapeSound.FrontWall)+scape.Requests(ScapeSound.BounceGlass);
        [UnityTest] public IEnumerator Music_GoesDownWhileTheReplayPlays_AndComesBack_WhenSkippedOrEnded()
        {
            yield return OpenResult(Phones[2],false,true);FinishTheGreeting();yield return Settle();
            float full=Settled();
            Assert.That(music.Sounding(MusicTrack.Match),Is.True,"not vacuous: the match music is playing under the result");Assert.That(full,Is.GreaterThan(0f));
            yield return OpenTheReplay();
            float ducked=Settled();
            Assert.That(ducked,Is.GreaterThan(0f),"lower, not silent");Assert.That(ducked,Is.LessThanOrEqualTo(full*.5f),"clearly lower while it plays");
            Click("match-replay-skip");yield return Settle();
            Assert.That(Settled(),Is.EqualTo(full).Within(1e-3f),"back to where it was when it is skipped");
            yield return OpenTheReplay();Assert.That(Settled(),Is.LessThanOrEqualTo(full*.5f),"lower again");
            WatchToTheEnd();yield return Settle();
            Assert.That(Settled(),Is.EqualTo(full).Within(1e-3f),"back to where it was when it ends");
        }
        [UnityTest] public IEnumerator TheEndJingle_DoesNotSoundAgain_ButTheContactsDo()
        {
            // The jingle is scheduled when the point ends and needs the scape's own clock to be asked for (AudioScape.JingleDelay), so the scape is advanced
            // here: first until the match's own jingles were all asked for, then during the replay and after it.
            yield return OpenResult(Phones[2],false,true);FinishTheGreeting();yield return Settle();
            for(int i=0;i<120;i++)scape.Tick(Frame);
            Assert.That(pointsWithWinner,Is.GreaterThan(0),"not vacuous: the match had points");
            int jingles=Jingles,contacts=Contacts;
            Assert.That(jingles,Is.EqualTo(pointsWithWinner),"the jingle of every point of the match, the last one included, was asked for before the replay");
            yield return OpenTheReplay();WatchToTheEnd();yield return Settle();
            for(int i=0;i<120;i++)scape.Tick(Frame);
            Assert.That(Contacts,Is.GreaterThan(contacts),"not vacuous: the ball's contacts sound in the replay");
            Assert.That(Jingles,Is.EqualTo(jingles),"no point jingle in the replay, with the scape running during it and after it");
        }

        // ---- round 3 of the cross review of #161 ----
        private Vector2 ScreenPointOf(VisualElement element,float fx=.5f,float fy=.5f)
        {
            var b=element.worldBound;var all=root.worldBound;
            return new Vector2((b.xMin+b.width*fx)/all.width*Screen.width,Screen.height-(b.yMin+b.height*fy)/all.height*Screen.height);
        }
        private void SendTouch(UnityEngine.InputSystem.TouchPhase phase,Vector2 position,int id)
        {InputSystem.QueueStateEvent(touch,new TouchState{touchId=id,phase=phase,position=position},Math.Max(now,app.Host.ObservedRealTime));InputSystem.Update();}
        // A real finger (Touchscreen, the real adapter, the panel's real picking) on the pill never starts a gesture: not on the label, not on the background
        // between the label and the button, not on the button. A free point of the court is the positive control.
        [UnityTest] public IEnumerator AFingerOnThePill_NeverStartsAGesture_OnTheLabelTheBackgroundOrTheButton()
        {
            yield return OpenResult(Phones[2],false,true);FinishTheGreeting();yield return Settle();
            var input=app.GetComponent<TouchInputAdapter>();input.InputAreaOverride=new Rect(0,0,5000,5000);
            var received=new List<TouchPhaseKind>();var filtered=new List<(TouchPhaseKind,string)>();
            input.SampleReceived+=sample=>received.Add(sample.Phase);input.SampleFiltered+=(sample,why)=>filtered.Add((sample.Phase,why));
            touch=InputSystem.AddDevice<Touchscreen>();
            var row=Find("match-result-replay-row");
            var spots=new[]{("label",ScreenPointOf(Find("match-result-replay-kind"),.5f,.5f)),("point label",ScreenPointOf(Find("match-result-replay-point"),.3f,.5f)),("background",ScreenPointOf(row,.02f,.5f)),("background edge",ScreenPointOf(row,.5f,.04f)),("button",ScreenPointOf(Find("match-result-replay")))};
            int id=7;
            foreach(var (what,at) in spots)
            {
                var panelPoint=RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(at.x,Screen.height-at.y));
                var picked=root.panel.Pick(panelPoint);
                Assert.That(picked,Is.Not.Null,what+": the panel picks something under the finger");
                bool inPill=false;for(var e=picked;e!=null;e=e.parent)if(e==row)inPill=true;
                Assert.That(inPill,Is.True,what+": not vacuous: the finger is on the pill (picked "+picked.name+")");
                int before=received.Count,filteredBefore=filtered.Count;
                SendTouch(UnityEngine.InputSystem.TouchPhase.Began,at,id);SendTouch(UnityEngine.InputSystem.TouchPhase.Ended,at,id);id++;
                Assert.That(received.Count,Is.EqualTo(before),what+": no sample reaches the gesture");
                Assert.That(filtered.Count,Is.GreaterThan(filteredBefore),what+": the touch was filtered");Assert.That(filtered.Last().Item2,Is.EqualTo("suppressed-ui-or-contact"),what);
            }
            // Positive control: a point of the court, no UI on it, is let through (so the zeros above are the filter's doing and not a dead input).
            var free=(Vector2)UnityEngine.Camera.main.WorldToScreenPoint(new Vector3(3.2f,2.2f,0));
            var freePicked=root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(free.x,Screen.height-free.y)));
            Assert.That(freePicked==null||freePicked.name==""||!(freePicked is Button),Is.True,"not vacuous: the control point has no button");
            int beforeFree=received.Count;
            SendTouch(UnityEngine.InputSystem.TouchPhase.Began,free,id);SendTouch(UnityEngine.InputSystem.TouchPhase.Ended,free,id);
            Assert.That(received.Count,Is.GreaterThan(beforeFree),"control: a free point does reach the gesture ("+string.Join(",",filtered.Select(f=>f.Item2).Distinct())+")");
        }

        // The result and the replay layers keep their controls clear of each other and of the DEV controls in the dynamic states of the DEV HUD.
        // pickable: the finger on the control picks it. With the DEV panel open its own panel covers the middle of the screen over the controls at the foot,
        // by design (it is a DEV overlay), so there only what is outside it (the pill, up under the header) is asked to pick.
        private void AssertClear(string what,bool pickable,params string[] names)
        {
            var toggle=Find("dev-toggle");var bar=Find("dev-bar");
            foreach(var name in names)
            {
                var e=Find(name);Assert.That(Shown(e),Is.True,what+": "+name+" shows");
                if(Shown(toggle))Assert.That(e.worldBound.Overlaps(toggle.worldBound),Is.False,what+": "+name+" is under dev-toggle "+toggle.worldBound);
                if(Shown(bar))Assert.That(e.worldBound.Overlaps(bar.worldBound),Is.False,what+": "+name+" is under dev-bar "+bar.worldBound);
                if(!pickable)continue;
                var pickedAt=root.panel.Pick(e.worldBound.center);
                bool own=false;for(var p=pickedAt;p!=null;p=p.parent)if(p==e)own=true;
                Assert.That(own,Is.True,what+": the finger on "+name+" picks it (picked "+(pickedAt==null?"nothing":pickedAt.name)+")");
            }
        }
        [UnityTest] public IEnumerator DevPanelOpen_ThePillTheCardAndTheLayer_FitAndAreClearOfTheDevControls([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return OpenResult(screen,false,false);FinishTheGreeting();yield return Settle();
            string where=phone+" DEV panel open";
            var view=UnityEngine.Object.FindFirstObjectByType<SquashClash.DevPanel.DevPanelView>();Assert.That(view,Is.Not.Null);
            view.Toggle();yield return Settle();Assert.That(view.IsOpen,Is.True,"not vacuous: the panel is open");
            Assert.That(Shown(Find("dev-bar")),Is.True,"not vacuous: the bar shows with the panel open");
            AssertFits("match-result",where);AssertClear(where+" result",true,"match-result-replay");AssertClear(where+" result",false,"match-result-rematch");
            Assert.That(Find("match-result-replay-row").worldBound.yMin,Is.GreaterThanOrEqualTo(Find("boot-header").worldBound.yMax-.5f),where+": the pill is under the header");
            yield return OpenTheReplay();
            AssertFits("match-replay",where+" replay");AssertClear(where+" replay",false,"match-replay-slow","match-replay-skip");
            Assert.That(Find("match-replay-tag").worldBound.yMin,Is.GreaterThanOrEqualTo(Find("boot-header").worldBound.yMax-.5f),where+": the tag is under the header");
            Click("match-replay-skip");yield return Settle();
            AssertFits("match-result",where+" back");AssertClear(where+" back",true,"match-result-replay");AssertClear(where+" back",false,"match-result-rematch");
        }
        // «Pausa» → «Reanudar», and a header whose height changes with the result or the replay already open: the anchors follow the header, and what the
        // player reads and touches stays where the layers can be reached.
        [UnityTest] public IEnumerator PauseAndResume_LeaveTheResultAsItWas()
        {
            yield return OpenResult(Phones[2],false,false);FinishTheGreeting();yield return Settle();
            var before=Snapshot();
            Click("rally-pause");yield return Settle();Assert.That(app.Clock.Paused,Is.True,"not vacuous: it is paused");
            Assert.That(Find<Button>("rally-pause").text,Is.EqualTo("Reanudar"));
            Click("rally-pause");yield return Settle();Assert.That(app.Clock.Paused,Is.False);
            Assert.That(Snapshot(),Is.EqualTo(before),"the result is exactly as it was");
            AssertFits("match-result","after pause and resume");
        }
        [UnityTest] public IEnumerator AHeaderThatGrows_WithTheResultOrTheReplayOpen_DoesNotCoverThePillOrTheTag([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return OpenResult(screen,false,true);FinishTheGreeting();yield return Settle();
            string where=phone.ToString();
            var header=Find("boot-header");float small=header.worldBound.yMax;
            app.DevTools=true;Find("dev-toggle").style.display=DisplayStyle.Flex;yield return Settle();
            Assert.That(header.worldBound.yMax,Is.GreaterThan(small+1f),"not vacuous: the header grew ("+small+" to "+header.worldBound.yMax+")");
            Assert.That(Find("match-result-replay-row").worldBound.yMin,Is.GreaterThanOrEqualTo(header.worldBound.yMax-.5f),where+": the pill follows the header down");
            AssertClear(where+" result, header grown",true,"match-result-replay");
            yield return OpenTheReplay();
            app.DevTools=false;yield return Settle();
            app.DevTools=true;yield return Settle();
            Assert.That(Find("match-replay-tag").worldBound.yMin,Is.GreaterThanOrEqualTo(header.worldBound.yMax-.5f),where+": the tag follows the header (replay open)");
            Click("match-replay-skip");yield return Settle();
            Assert.That(Find("match-result-replay-row").worldBound.yMin,Is.GreaterThanOrEqualTo(header.worldBound.yMax-.5f),where+": back from «Saltar», the pill is under the header");
        }

        // ---- (7) one «replay» line per replay; the other lines do not change ----
        [UnityTest] public IEnumerator OneReplayLine_PerReplay_OpenedSkippedOrSeen_AndSlowMotion_AndNothingElseChanges()
        {
            yield return OpenResult(Phones[2],false,true);FinishTheGreeting();yield return Settle();
            var before=ReadLines().Where(UserLine).Select(l=>l.kind+"|"+l.payload).ToList();
            Assert.That(before.Count,Is.GreaterThan(3),"not vacuous: the match left lines");Assert.That(ReplayLines().Length,Is.EqualTo(0));
            int point=rec.Tally.PointNumber,shots=rec.Tally.Shots;
            // 1: opened and skipped, no slow motion.
            yield return OpenTheReplay();Assert.That(ReplayLines().Length,Is.EqualTo(0),"the line is written when the replay ends, not when it opens");
            Click("match-replay-skip");yield return Settle();
            var one=ReplayLines();Assert.That(one.Length,Is.EqualTo(1));
            Assert.That((one[0].opened,one[0].skipped,one[0].slow),Is.EqualTo((true,true,false)));Assert.That((one[0].kind,one[0].point,one[0].shots),Is.EqualTo(("longest",point,shots)));
            Assert.That(string.IsNullOrEmpty(one[0].matchId),Is.False);
            // 2: opened, slow motion used, seen to the end.
            yield return OpenTheReplay();Click("match-replay-slow");yield return Settle();WatchToTheEnd();yield return Settle();
            var two=ReplayLines();Assert.That(two.Length,Is.EqualTo(2),"one line per replay");
            Assert.That((two[1].opened,two[1].skipped,two[1].slow),Is.EqualTo((true,false,true)));Assert.That(two[1].matchId,Is.EqualTo(two[0].matchId));
            // 3: slow motion switched on and off again still counts as used.
            yield return OpenTheReplay();Click("match-replay-slow");Click("match-replay-slow");Click("match-replay-skip");yield return Settle();
            Assert.That(ReplayLines()[2].slow,Is.True,"slow motion was used");Assert.That(ReplayLines()[2].skipped,Is.True);
            // The other lines are the same ones, in the same order, with the same fields; the buttons of the replay add no menu line either.
            var after=ReadLines();
            Assert.That(after.Where(UserLine).Select(l=>l.kind+"|"+l.payload).ToList(),Is.EqualTo(before),"no existing line changed, moved or was added");
            Assert.That(after.Count(l=>l.kind=="replay"),Is.EqualTo(3));
        }
    }
}
