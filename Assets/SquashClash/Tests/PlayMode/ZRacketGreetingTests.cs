using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // Both drawn figures, driven by hand as ZPointReactionPoseTests does: CharacterView.Animate and then RacketGreetingPose.Apply,
    // with the components disabled and PointEndFreeze.Now fake. It keeps every part's pose before and after the greeting.
    internal sealed class GreetingFigures
    {
        public static readonly string[] Parts={"Torso","Head","ThighL","ThighR","ShinL","ShinR","ShoeL","ShoeR","UpperArmL","UpperArmR","ForearmL","ForearmR","Racket","Contact shadow"};
        // CharacterView never writes the rotation of these (nor the shadow's position), so their own base is the identity.
        public static bool KeepsItsRotation(string part)=>part=="ShoeL"||part=="ShoeR"||part=="Contact shadow";
        public struct Part {public Vector3 P;public Quaternion Q;}
        public readonly CharacterView[] Views;public readonly RacketGreetingPose[] Greets;public readonly Vector3[] ShadowRest=new Vector3[2];
        public readonly Dictionary<string,Part>[] Neutral=new Dictionary<string,Part>[2],Drawn=new Dictionary<string,Part>[2];
        private readonly AppBootstrap app;

        public GreetingFigures(AppBootstrap app)
        {
            this.app=app;
            var roots=new[]{app.Players.Human,app.Players.Rival};
            Views=roots.Select(r=>r.GetComponentInChildren<CharacterView>(true)).ToArray();
            Greets=roots.Select(r=>r.GetComponentInChildren<RacketGreetingPose>(true)).ToArray();
            for(int i=0;i<2;i++)
            {
                Assert.That(Greets[i],Is.Not.Null,"figure "+i+" has a RacketGreetingPose");
                ShadowRest[i]=Of(i,"Contact shadow").localPosition;
                Views[i].enabled=false;Greets[i].enabled=false;
                var reaction=roots[i].GetComponentInChildren<PointReactionPose>(true);if(reaction!=null)reaction.enabled=false;
            }
        }
        public Transform Of(int figure,string part){var t=Views[figure].transform.Find(part);Assert.That(t,Is.Not.Null,"figure part "+part);return t;}
        public Transform Body(int figure)=>figure==0?app.Players.Human:app.Players.Rival;
        private Dictionary<string,Part> Snap(int i)=>Parts.ToDictionary(name=>name,name=>{var t=Of(i,name);return new Part{P=t.localPosition,Q=t.localRotation};});
        // What a render frame does (the freeze holds CharacterView's pose, exactly as its LateUpdate does).
        public void Draw(float dt)
        {
            if(!PointEndFreeze.Active)foreach(var v in Views)v.Animate(dt);
            for(int i=0;i<2;i++){Neutral[i]=Snap(i);Greets[i].Apply(dt);Drawn[i]=Snap(i);}
        }
        public bool BothGreeting=>Greets[0].Greeting&&Greets[1].Greeting;
        private static Vector3 Flat(Vector3 v)=>new Vector3(v.x,0,v.z);
        // Angle between the horizontal front of a torso and the direction to the other player.
        public float TorsoOff(int i)=>Vector3.Angle(Flat(-Of(i,"Torso").forward),Flat(Body(1-i).position-Body(i).position));
        // How far the racket head sits above the top of the player's head (spec 4.3 a: Head.position.y + 0.17 m).
        public float RacketOverHead(int i)=>Of(i,"Racket").position.y-(Of(i,"Head").position.y+.17f);
        // The single yaw that turns this frame's figure, read from the torso.
        public Quaternion Turn(int i)
        {
            var q=Drawn[i]["Torso"].Q*Quaternion.Inverse(Neutral[i]["Torso"].Q);
            Assert.That(Quaternion.Angle(q,Quaternion.Euler(0,q.eulerAngles.y,0)),Is.LessThanOrEqualTo(.1f),"figure "+i+": the torso only turns about the vertical axis");
            return q;
        }
        public void AssertTurned(int i,string part,Quaternion turn,string why)
        {
            var n=Neutral[i][part];var d=Drawn[i][part];
            var position=part=="Contact shadow"?ShadowRest[i]:n.P;
            var rotation=KeepsItsRotation(part)?Quaternion.identity:n.Q;
            Assert.That(Vector3.Distance(d.P,turn*position),Is.LessThanOrEqualTo(1e-4f),why+": figure "+i+" "+part+" position");
            Assert.That(Quaternion.Angle(d.Q,turn*rotation),Is.LessThanOrEqualTo(.1f),why+": figure "+i+" "+part+" rotation");
        }
        // Weights 0 and every part exactly as CharacterView drew it.
        public void AssertUntouched(string why)
        {
            for(int i=0;i<2;i++)
            {
                Assert.That(Greets[i].Greeting,Is.False,why+": figure "+i+" greets");
                Assert.That(Greets[i].TurnWeight,Is.EqualTo(0f),why+": figure "+i+" turn weight");
                Assert.That(Greets[i].RacketWeight,Is.EqualTo(0f),why+": figure "+i+" racket weight");
                foreach(var part in Parts)
                {
                    Assert.That(Drawn[i][part].P.Equals(Neutral[i][part].P),Is.True,why+": figure "+i+" "+part+" position");
                    Assert.That(Drawn[i][part].Q.Equals(Neutral[i][part].Q),Is.True,why+": figure "+i+" "+part+" rotation");
                }
                AssertFigureTransform(i,why);
            }
        }
        // The Figure transform itself is never touched.
        public void AssertFigureTransform(int i,string why)
        {
            var figure=Views[i].transform;
            Assert.That(figure.localRotation,Is.EqualTo(Quaternion.identity),why+": figure "+i+" transform rotation");
            Assert.That(figure.localPosition,Is.EqualTo(new Vector3(0,-.9f,0)),why+": figure "+i+" transform position");
        }
    }

    // Racket greeting (spec 2026-12-02-tarjeta-compacta-saludo, PR 2): criteria (a), (b) and (c) of section 4.3. View only.
    public sealed class ZRacketGreetingTests : ZFirstRunFixture
    {
        private double t;private GreetingFigures figures;private SwingView swingView;private bool wasLeft;
        [Serializable] private sealed class Line {public string kind,payload;}
        [Serializable] private sealed class Payload {public string action,screen;}

        [UnitySetUp] public IEnumerator Setup()
        {
            wasLeft=Handedness.Left;
            yield return Boot(false);app.Clock.Paused=false;PointEndFreeze.Reset();RivalServeRitual.Reset();RacketGreetingPose.Enabled=true;t=1000;PointEndFreeze.Now=()=>t;
            yield return null;
            figures=new GreetingFigures(app);
            swingView=UnityEngine.Object.FindFirstObjectByType<SwingView>();Assert.That(swingView,Is.Not.Null);
        }
        [UnityTearDown] public IEnumerator Cleanup(){PointEndFreeze.Reset();RivalServeRitual.Reset();RacketGreetingPose.Enabled=true;Handedness.Left=wasLeft;return Shutdown();}

        // ---- harness ----
        private void Step(){app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();scape.Tick((float)StepReal);swingView.Tick(StepReal);t+=StepReal;figures.Draw(app.Clock.Paused?0:(float)StepReal);}
        private int Steps(double seconds)=>(int)Math.Ceiling(seconds/StepReal-1e-9);
        private void Run(double seconds){for(int i=0,n=Steps(seconds);i<n;i++)Step();}
        private bool Until(Func<bool> done,double seconds){for(int i=0,n=Steps(seconds);i<n;i++){if(done())return true;Step();}return done();}
        private void StartMatch(int target)
        {
            flow.ClosePractice();rally.Autopilot=true;rally.AutopilotTimingSigmaMs=0;rally.Level=AiLevel.Easy;rally.Seed=3;
            rally.SetParams(new RallyParams{MatchTarget=target,MatchMargin=1});Assert.That(rally.StartMatch(),Is.True);
        }
        private void ToMatchOver(){Assert.That(Until(()=>rally.Phase==RallyPhase.MatchOver,600),Is.True,"the match ends");}
        // The moment the greeting may start: match over, both bodies waiting, no swing running and the point-end freeze finished.
        private bool Ready=>rally.Phase==RallyPhase.MatchOver&&rally.Human.Phase==BodyPhase.Waiting&&rally.Rival.Phase==BodyPhase.Waiting&&
            !figures.Views[0].Swinging&&!figures.Views[1].Swinging&&!PointEndFreeze.Active;
        private void UntilGreeting(){Assert.That(Until(()=>figures.BothGreeting,20),Is.True,"premise: both figures are greeting");}
        private Payload[] ResultEvents()=>File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<Line>).Where(r=>r.kind=="menu")
            .Select(r=>JsonUtility.FromJson<Payload>(r.payload)).Where(p=>p.screen=="result").ToArray();
        private int ShownButtons()=>root.Query<Button>().ToList().Count(Shown);

        // ---- (a) ----
        [Test] public void Greets_FacesAndLifts_WithinTheCap()
        {
            StartMatch(1);ToMatchOver();
            bool started=false;
            for(int i=0,n=Steps(20);i<n&&!started;i++)
            {
                Step();bool ready=Ready;
                for(int f=0;f<2;f++)Assert.That(figures.Greets[f].Greeting,Is.EqualTo(ready),"figure "+f+" greets from the first frame with both bodies waiting, not before");
                started=ready;
            }
            Assert.That(started,Is.True,"both bodies ended up waiting");
            bool seen=false;float bestTorso=180,bestRacket=float.MinValue;
            for(double elapsed=0;elapsed<=RacketGreetingPose.Seconds+1e-9;elapsed+=StepReal)
            {
                float torso=Mathf.Max(figures.TorsoOff(0),figures.TorsoOff(1)),racket=Mathf.Min(figures.RacketOverHead(0),figures.RacketOverHead(1));
                bestTorso=Mathf.Min(bestTorso,torso);bestRacket=Mathf.Max(bestRacket,racket);
                seen|=torso<=15f&&racket>0;
                for(int f=0;f<2;f++)figures.AssertFigureTransform(f,"while greeting");
                Step();
            }
            Assert.That(seen,Is.True,"within 1.2 s both torsos face the other player (best "+bestTorso+" deg) with both rackets over the head (best "+bestRacket+" m)");
        }
        [Test] public void SettledPose_IsTheSamePoseTurned()
        {
            StartMatch(1);ToMatchOver();UntilGreeting();
            Run(RacketGreetingPose.Seconds);
            for(int i=0,n=Steps(3);i<n;i++)
            {
                for(int f=0;f<2;f++)
                {
                    Assert.That(figures.Greets[f].Greeting,Is.True,"figure "+f+" stays turned");
                    Assert.That(figures.Greets[f].TurnWeight,Is.EqualTo(1f),"figure "+f+" turn weight");
                    Assert.That(figures.Greets[f].RacketWeight,Is.EqualTo(0f),"figure "+f+" racket weight: it greets once");
                    var turn=figures.Turn(f);
                    Assert.That(Quaternion.Angle(turn,Quaternion.identity),Is.GreaterThan(30f),"figure "+f+" really turned away from the front wall");
                    Assert.That(figures.TorsoOff(f),Is.LessThanOrEqualTo(15f),"figure "+f+" faces the other player");
                    foreach(var part in GreetingFigures.Parts)figures.AssertTurned(f,part,turn,"settled, step "+i);
                    figures.AssertFigureTransform(f,"settled");
                }
                Step();
            }
        }
        // Design of section 4.2 (not one of the criteria): a rigid raise keeps the grip, the head looks ahead of the figure, the free arm only turns.
        [Test] public void RaisedRacket_KeepsTheGrip_AndTheHeadLooksAhead([Values(false,true)] bool leftHanded)
        {
            Handedness.Left=leftHanded;
            StartMatch(1);ToMatchOver();UntilGreeting();
            Assert.That(Until(()=>figures.Greets[0].RacketWeight>=.999f&&figures.Greets[1].RacketWeight>=.999f,RacketGreetingPose.Seconds),Is.True,"premise: racket weight is 1");
            for(int f=0;f<2;f++)
            {
                var turn=figures.Turn(f);var view=figures.Views[f];var racket=figures.Of(f,"Racket").position;
                float Wrist(string name){var arm=figures.Of(f,name);return Vector3.Distance(arm.TransformPoint(Vector3.up),racket);} // the wrist is the far end of the +Y bone
                bool left=Wrist("ForearmL")<Wrist("ForearmR");string holding=left?"ForearmL":"ForearmR",free=left?"ForearmR":"ForearmL";
                var n=figures.Neutral[f];var d=figures.Drawn[f];
                Vector3 InForearm(Dictionary<string,GreetingFigures.Part> pose)=>Quaternion.Inverse(pose[holding].Q)*(pose["Racket"].P-pose[holding].P);
                Quaternion AngleInForearm(Dictionary<string,GreetingFigures.Part> pose)=>Quaternion.Inverse(pose[holding].Q)*pose["Racket"].Q;
                Assert.That(Vector3.Distance(InForearm(d),InForearm(n)),Is.LessThanOrEqualTo(1e-4f),"figure "+f+": the hand does not let go of the racket");
                Assert.That(Quaternion.Angle(AngleInForearm(d),AngleInForearm(n)),Is.LessThanOrEqualTo(.1f),"figure "+f+": racket keeps its angle in the forearm");
                Assert.That(view.RacketHand,Is.EqualTo(f==0&&leftHanded?-1:1),"figure "+f+": the hand that holds the racket");
                figures.AssertTurned(f,free,turn,"free arm");
                Assert.That(Quaternion.Angle(d["Head"].Q,turn*Quaternion.Euler(-4,0,0)),Is.LessThanOrEqualTo(.1f),"figure "+f+": the head looks ahead of the figure, not at the ball");
            }
        }

        // ---- (a), negatives: guard ----
        [Test] public void NeverOutsideMatchOver()
        {
            flow.ClosePractice();rally.StopMode();Assert.That(rally.Active,Is.False);app.LaunchCurrent();
            for(int i=0,n=Steps(3);i<n;i++){Step();figures.AssertUntouched("practice, step "+i);}

            var seen=new HashSet<RallyPhase>();
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=0;rally.Level=AiLevel.Easy;rally.Seed=5;rally.AutoRestart=true;rally.StartMode();
            Assert.That(rally.Match,Is.Null,"a rally without a match");
            int pauses=0;RallyPhase before=rally.Phase;
            for(int i=0,n=Steps(600);i<n&&pauses<3;i++)
            {
                Step();figures.AssertUntouched("rally, step "+i);seen.Add(rally.Phase);
                if(before==RallyPhase.PointOver&&rally.Phase!=RallyPhase.PointOver)pauses++;before=rally.Phase;
            }
            Assert.That(seen,Is.SupersetOf(new[]{RallyPhase.HumanReception,RallyPhase.RivalReception,RallyPhase.PointOver}),"the rally went through its phases");

            rally.StopMode();seen.Clear();
            rally.SetParams(new RallyParams{MatchTarget=3,MatchMargin=1});rally.Seed=3;Assert.That(rally.StartMatch(),Is.True);
            for(int i=0,n=Steps(900);i<n&&rally.Phase!=RallyPhase.MatchOver;i++)
            {
                Step();if(rally.Phase==RallyPhase.MatchOver)break;
                figures.AssertUntouched("match, step "+i);seen.Add(rally.Phase);
            }
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.MatchOver),"the match ended");
            Assert.That(seen,Is.SupersetOf(new[]{RallyPhase.HumanReception,RallyPhase.RivalReception,RallyPhase.PointOver}),"the match went through its phases");
        }

        // ---- (b) ----
        [UnityTest] public IEnumerator LeavingCutsItAtOnce([Values(0d,.6,1.5)] double at,[Values("match-result-rematch","match-result-menu")] string button)
        {
            StartMatch(1);ToMatchOver();UntilGreeting();
            Run(at);Assert.That(figures.BothGreeting,Is.True,"premise: still greeting at "+at+" s");
            hud.Tick(RallyHud.ResultInSeconds);Refresh();yield return null;
            Click(button);
            Step(); // the first frame after the tap
            bool rematch=button=="match-result-rematch";string why=button+" at "+at+" s";
            for(int f=0;f<2;f++)
            {
                Assert.That(figures.Greets[f].Greeting,Is.False,why+": figure "+f+" stopped");
                Assert.That(figures.Greets[f].TurnWeight,Is.EqualTo(0f),why+": figure "+f+" turn weight");
                Assert.That(figures.Greets[f].RacketWeight,Is.EqualTo(0f),why+": figure "+f+" racket weight");
                foreach(var part in GreetingFigures.Parts)
                {
                    var d=figures.Drawn[f][part];
                    if(GreetingFigures.KeepsItsRotation(part))Assert.That(Quaternion.Angle(d.Q,Quaternion.identity),Is.LessThanOrEqualTo(.001f),why+": figure "+f+" "+part+" is back to the identity");
                    else Assert.That(d.Q.Equals(figures.Neutral[f][part].Q),Is.True,why+": figure "+f+" "+part+" rotation is CharacterView's");
                    var position=part=="Contact shadow"?figures.ShadowRest[f]:figures.Neutral[f][part].P;
                    Assert.That(Vector3.Distance(d.P,position),Is.LessThanOrEqualTo(1e-6f),why+": figure "+f+" "+part+" position");
                }
                figures.AssertFigureTransform(f,why);
            }
            if(!rematch){Assert.That(rally.Active,Is.False,why+": left the match");yield break;}
            Assert.That(rally.Phase,Is.Not.EqualTo(RallyPhase.MatchOver),why);
            Assert.That(figures.Body(0).localPosition,Is.EqualTo(new Vector3(rally.Human.Position.x,.9f,rally.Human.Position.y)),why+": human where the simulation has the body");
            Assert.That(figures.Body(1).localPosition,Is.EqualTo(new Vector3(rally.Rival.Position.x,.9f,rally.Rival.Position.y)),why+": rival where the simulation has the body");
            // The rematch ends and greets once again.
            ToMatchOver();UntilGreeting();
            Assert.That(Until(()=>figures.Greets[0].RacketWeight>=.999f&&figures.Greets[1].RacketWeight>=.999f,RacketGreetingPose.Seconds),Is.True,why+": the rematch lifts the racket again");
            Run(RacketGreetingPose.Seconds);
            for(int i=0,n=Steps(2);i<n;i++)
            {
                Step();
                for(int f=0;f<2;f++){Assert.That(figures.Greets[f].RacketWeight,Is.EqualTo(0f),why+": only once per match");Assert.That(figures.Greets[f].TurnWeight,Is.EqualTo(1f),why);}
            }
        }

        // ---- (c): guard ----
        [UnityTest] public IEnumerator AddsNoTimeOrTaps([Values(0d,.6)] double at,[Values("match-result-rematch","match-result-menu")] string button)
        {
            RacketGreetingPose.Enabled=false;
            StartMatch(1);ToMatchOver();
            if(at>0){Assert.That(Until(()=>Ready,20),Is.True,"both bodies end up waiting");Run(at);}
            hud.Tick(RallyHud.ResultInSeconds);Refresh();yield return null;yield return null;
            int without=ShownButtons();Assert.That(without,Is.GreaterThan(0));
            RacketGreetingPose.Enabled=true;
            if(at>0)Run(at);else figures.Draw((float)StepReal);
            Refresh();yield return null;yield return null;
            Assert.That(ShownButtons(),Is.EqualTo(without),"no button appears or disappears with the greeting");
            int events=ResultEvents().Length;
            Click(button);Refresh();
            if(button=="match-result-rematch")
            {
                Assert.That(rally.Phase,Is.Not.EqualTo(RallyPhase.MatchOver),"one tap leaves MatchOver");
                Assert.That((rally.HumanPoints,rally.RivalPoints),Is.EqualTo((0,0)),"0-0");
                Assert.That((rally.Match.Human,rally.Match.Rival),Is.EqualTo((0,0)),"0-0 in the new match");
            }
            else Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu),"one tap leaves to the menu");
            Assert.That(ResultEvents().Length,Is.EqualTo(events+1),"one result event");
            Assert.That(ResultEvents().Last().action,Is.EqualTo(button));
        }
    }

    // Criteria (d) and (e) of section 4.3, on the four phones of ZDeviceFixture, with a whole Demo match as in ZCompactResultCardTests.
    public sealed class ZRacketGreetingDeviceTests : ZDeviceFixture
    {
        private const string Longest="Golpe del partido: 99 dos paredes ganadores";
        private const string OneRecord="¡Nuevo récord! Rally más largo: 23 golpes";
        private const string FourRecords="¡Nuevo récord! Rally más largo: 23 golpes · Mejor racha: 1 victoria · Mayor diferencia: 7 puntos · Victoria más rápida: 4:12";
        private static readonly RivalStyleId[] Styles={RivalStyleId.Fondista,RivalStyleId.Definidor,RivalStyleId.Completo};
        private double t;private GreetingFigures figures;private SwingView swingView;

        [UnityTearDown] public IEnumerator Cleanup(){PointEndFreeze.Reset();RacketGreetingPose.Enabled=true;return Shutdown();}

        private IEnumerator Settle(){Refresh();yield return null;yield return null;Refresh();yield return null;}
        private void Step(){app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();scape.Tick((float)StepReal);swingView.Tick(StepReal);t+=StepReal;figures.Draw((float)StepReal);}
        private bool Until(Func<bool> done,double seconds){for(int i=0,n=(int)(seconds/StepReal);i<n;i++){if(done())return true;Step();}return done();}
        private void Run(double seconds){for(int i=0,n=(int)Math.Ceiling(seconds/StepReal);i<n;i++)Step();}
        private bool Waiting=>rally.Human!=null&&rally.Rival!=null&&rally.Human.Phase==BodyPhase.Waiting&&rally.Rival.Phase==BodyPhase.Waiting;

        // A Demo match taken to MatchOver, player view. The figures are drawn by hand from here on.
        private IEnumerator OpenResult(PhoneScreen screen,RivalStyleId? style)
        {
            yield return Boot(screen,true);rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;rally.StyleOverride=style;
            figures=new GreetingFigures(app);
            swingView=UnityEngine.Object.FindFirstObjectByType<SwingView>();Assert.That(swingView,Is.Not.Null);
            PointEndFreeze.Reset();t=1000;PointEndFreeze.Now=()=>t;
            Click("menu-play");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null,"the match must start");
            Assert.That(Drive(()=>rally.Phase==RallyPhase.MatchOver,1500),Is.True,"the demo match must finish");
            hud.Tick(RallyHud.ResultInSeconds);
            app.DevTools=false;Find("dev-toggle").style.display=DisplayStyle.None; // the player build has no DEV toggle
            yield return Settle();
        }
        // Forced texts: this is layout, not counting (same approach as ZCompactResultCardTests).
        private IEnumerator Content(string highlight,string record)
        {
            var h=Find<Label>("match-result-highlight");var r=Find<Label>("match-result-record");
            h.text=highlight;h.style.display=highlight.Length>0?DisplayStyle.Flex:DisplayStyle.None;
            r.text=record;r.style.display=record.Length>0?DisplayStyle.Flex:DisplayStyle.None;
            yield return Settle();
        }
        private Vector2 ToPanel(Vector3 world)
        {
            var camera=UnityEngine.Camera.main;var viewport=camera.rect;var panel=root.worldBound;var p=camera.WorldToViewportPoint(world);
            return new Vector2(panel.xMin+(viewport.x+p.x*viewport.width)*panel.width,panel.yMin+(1-viewport.y-p.y*viewport.height)*panel.height);
        }
        // A whole body (spec 3.4): every mesh piece of the figure except the contact shadow, projected to the panel.
        private Rect BodyBox(int figure)
        {
            float x0=float.MaxValue,y0=float.MaxValue,x1=float.MinValue,y1=float.MinValue;
            foreach(var part in figures.Views[figure].GetComponentsInChildren<MeshRenderer>().Where(m=>m.name!="Contact shadow"))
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
        private static bool Crosses(Rect a,Rect b)=>a.xMin<b.xMax&&b.xMin<a.xMax&&a.yMin<b.yMax&&b.yMin<a.yMax;
        private void AssertBodiesClear(string context)
        {
            var card=Find("match-result-card").worldBound;var header=Find("boot-header").worldBound;
            Assert.That(card.width,Is.GreaterThan(0),context+": the card is laid out");
            for(int i=0;i<2;i++)
            {
                var body=BodyBox(i);string who=context+" "+(i==0?"human":"rival")+" body "+body;
                Assert.That(Crosses(body,card),Is.False,who+" crosses the card "+card);
                Assert.That(Crosses(body,header),Is.False,who+" crosses the header "+header);
            }
        }
        // The pose holds while the layout settles: the figures only move when Step draws them.
        private IEnumerator ClearWithEveryContent(string where,string highlight,string record)
        {
            yield return Content(highlight,record);AssertBodiesClear(where+" (b1) the match");
            yield return Content(Longest,OneRecord);AssertBodiesClear(where+" (b2) longest + one record line");
            yield return Content(Longest,FourRecords);AssertBodiesClear(where+" (b3) longest + four records");
        }

        private string Card()
        {
            var layer=Find("match-result");
            var texts=string.Join("|",layer.Query<TextElement>().ToList().Select(e=>e.name+"="+e.text+" "+e.resolvedStyle.display));
            return texts+" #"+root.Query<VisualElement>().ToList().Count;
        }
        private Rect[] Boxes()=>new[]{"match-result-card","match-result-rematch","match-result-menu"}.Select(name=>Find(name).worldBound).ToArray();

        // ---- (d): guard ----
        [UnityTest] public IEnumerator CardIsTheSame([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            RacketGreetingPose.Enabled=false;
            yield return OpenResult(screen,null);
            Assert.That(Until(()=>Waiting,30),Is.True,"both bodies end up waiting");
            Run(1.5);yield return Settle();
            var text=Card();var boxes=Boxes();
            RacketGreetingPose.Enabled=true;
            foreach(double more in new[]{.6,1.0})
            {
                Run(more);yield return Settle();
                Assert.That(Card(),Is.EqualTo(text),phone+": same texts, same elements");
                var now=Boxes();
                for(int i=0;i<boxes.Length;i++)
                {
                    Assert.That(now[i].x,Is.EqualTo(boxes[i].x).Within(.5f),phone+" box "+i+" x");
                    Assert.That(now[i].y,Is.EqualTo(boxes[i].y).Within(.5f),phone+" box "+i+" y");
                    Assert.That(now[i].width,Is.EqualTo(boxes[i].width).Within(.5f),phone+" box "+i+" width");
                    Assert.That(now[i].height,Is.EqualTo(boxes[i].height).Within(.5f),phone+" box "+i+" height");
                }
            }
        }

        // ---- (e) ----
        [UnityTest] public IEnumerator GreetingIsVisible([ValueSource(nameof(Phones))] PhoneScreen screen,[ValueSource(nameof(Styles))] RivalStyleId style)
        {
            yield return OpenResult(screen,style);
            string highlight=Find<Label>("match-result-highlight").text,record=Find<Label>("match-result-record").text;
            if(Find("match-result-highlight").resolvedStyle.display==DisplayStyle.None)highlight="";
            if(Find("match-result-record").resolvedStyle.display==DisplayStyle.None)record="";
            Assert.That(Until(()=>figures.Greets[0].RacketWeight>=.999f&&figures.Greets[1].RacketWeight>=.999f,30),Is.True,"premise: racket weight is 1");
            yield return ClearWithEveryContent(phone+" "+style+" racket up",highlight,record);
            Run(RacketGreetingPose.Seconds);
            for(int i=0;i<2;i++){Assert.That(figures.Greets[i].TurnWeight,Is.EqualTo(1f),"settled turn");Assert.That(figures.Greets[i].RacketWeight,Is.EqualTo(0f),"settled racket");}
            yield return ClearWithEveryContent(phone+" "+style+" settled",highlight,record);
        }
    }
}
