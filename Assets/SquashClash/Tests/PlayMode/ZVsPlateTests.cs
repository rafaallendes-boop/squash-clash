using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Input;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // Front 4, the «vs» plate (spec 2026-11-22-front-4-vs-plate §3 and §4), on ZFirstRunFixture. The plate's clock and the touch adapter's
    // clock are one test clock, so nothing here depends on how long the editor takes between frames.
    public sealed class ZVsPlateTests : ZFirstRunFixture
    {
        [Serializable] private sealed class Line {public string kind,payload;}
        [Serializable] private sealed class Payload {public string action,screen;}
        private double clock;private Touchscreen touch;
        [UnityTearDown] public IEnumerator Cleanup()
        {
            RallyHud.VsPlateOn=true;VsPlate.Now=()=>Time.unscaledTimeAsDouble;
            if(touch!=null){InputSystem.RemoveDevice(touch);touch=null;}
            yield return Shutdown();
        }
        private IEnumerator Begin(bool vsOn=true)
        {
            yield return Boot(true);
            RallyHud.VsPlateOn=vsOn;clock=1000;VsPlate.Now=()=>clock;app.GetComponent<TouchInputAdapter>().ReadRealTime=()=>clock;
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);rally.SetNewServe(true);
        }
        private IEnumerator Play(){Click("menu-play");Refresh();yield return null;Assert.That(rally.Match,Is.Not.Null,"the match must start");}
        private bool PlateShown=>Shown(root.Q("vs-plate-layer"));
        private void StepSim(bool advanceClock=true){if(advanceClock)clock+=StepReal;app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();scape.Tick((float)StepReal);Refresh();}
        // Production runs RallyHud.Update and RallyDirector.Update in no guaranteed order; this is the order that leaves the plate stale for a frame.
        // The test clock is held, as in C3b, so only the phase (never the 1.48 s timeout) can close the plate.
        private void StepSimHudFirst(){app.Host.Advance(StepReal);controller.ProcessPending();Refresh();rally.Tick();scape.Tick((float)StepReal);}
        // Event time that is never behind the clock or the host's observed real time, so CanBegin (eventTime >= LaunchRealTime) and the device's own ordering hold.
        private double EventTime=>Math.Max(clock,app.Host.ObservedRealTime);
        private void Send(UnityEngine.InputSystem.TouchPhase phase,Vector2 position,int id=7)
        {InputSystem.QueueStateEvent(touch,new TouchState{touchId=id,phase=phase,position=position},EventTime);InputSystem.Update();}
        // The screen point under the centre of the plate layer, checked against the panel's own picking.
        private Vector2 PlateScreenPoint()
        {
            var c=Find("vs-plate-layer").worldBound.center;
            return Covered(new Vector2(c.x/root.worldBound.width*Screen.width,Screen.height-c.y/root.worldBound.height*Screen.height));
        }
        // A point on the front wall (the court camera's own projection): a touch there maps to a real aim, so a gesture that opens on it is a gesture.
        private Vector2 FrontWallPoint()=>Covered((Vector2)UnityEngine.Camera.main.WorldToScreenPoint(new Vector3(3.2f,2.2f,0)));
        private Vector2 Covered(Vector2 screenPoint)
        {
            var panelPoint=RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(screenPoint.x,Screen.height-screenPoint.y));
            Assert.That(root.panel.Pick(panelPoint)?.name??"",Does.StartWith("vs-plate"),"the panel picks the real layer under the finger at "+screenPoint);
            return screenPoint;
        }
        private IEnumerable<Payload> VsLines()
        {
            return File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<Line>).Where(l=>l.kind=="menu")
                .Select(l=>JsonUtility.FromJson<Payload>(l.payload)).Where(p=>p.screen=="vs");
        }
        private void AssertOneShownAndOneClose(string reason)
        {
            var lines=VsLines().Select(p=>p.action).ToArray();
            Assert.That(lines,Is.EqualTo(new[]{"shown",reason}),"exactly one shown and one closing line, with the right reason");
        }
        private void Tap(VisualElement target)
        {
            using(var down=PointerDownEvent.GetPooled(new Event{type=EventType.MouseDown,button=0,mousePosition=target.worldBound.center})){down.target=target;target.SendEvent(down);}
            Refresh();
        }
        // Closes the plate by one of the four causes, with the others held back.
        private void Close(string reason)
        {
            switch(reason)
            {
                case "tapped":Tap(Find("vs-plate-layer"));break;
                case "timeout":clock+=1.5;Refresh();break;
                case "pause":Click("rally-pause");Refresh();break;
                case "phase":
                    for(int i=0;i<5000&&rally.Phase==RallyPhase.RivalReception;i++)StepSim(false);
                    Assert.That(rally.Phase,Is.Not.EqualTo(RallyPhase.RivalReception),"the serve must reach the player");break;
                default:Assert.Fail("unknown reason "+reason);break;
            }
        }
        [UnityTest] public IEnumerator C1_VisibleInFirstRivalReceptionFrame_WithTuVsRivalAndStyle()
        {
            yield return Begin();yield return Play();
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.RivalReception),"the first serve is in flight to the rival");
            Assert.That(PlateShown,Is.True,"the plate is shown in that first frame");
            Assert.That(Find<Label>("vs-plate-you").text,Is.EqualTo("TÚ"));
            Assert.That(Find<Label>("vs-plate-versus").text,Is.EqualTo("vs"));
            Assert.That(Find<Label>("vs-plate-rival-label").text,Is.EqualTo("RIVAL"));
            Assert.That(Find<Label>("vs-plate-style").text,Is.EqualTo(RivalStyle.Name(rally.Style)));
        }
        // What one run observed. Launches are recorded in the Host.Launched event itself (never after the click), results are the whole PointResult.
        private sealed class Trace
        {
            public readonly List<string> Launches = new List<string>(), Results = new List<string>();
            public readonly List<(int Point, int Launch, int Ticks, double Epoch, double Start, double Before, double After, double Limit)> Pauses =
                new List<(int, int, int, double, double, double, double, double)>();
            public string End;

            public void WritePauses(string label)
            {
                foreach (var pause in Pauses)
                    TestContext.WriteLine($"{label}: point={pause.Point} launch={pause.Launch} ticks={pause.Ticks} " +
                        $"epoch={pause.Epoch:R} start={pause.Start:R} waited={pause.Before:R}->{pause.After:R} limit={pause.Limit:R}");
            }
        }
        private static readonly FieldInfo PointWait = typeof(RallyDirector).GetField("waited", BindingFlags.Instance | BindingFlags.NonPublic);
        private static string R(float v)=>v.ToString("R");
        private static string Format(PointResult r)=>r.Winner+"/"+r.Cause+"/"+r.Shots+"/"+r.Reception+"/tin="+r.TinTouched;
        // Both runs: same level, preset, seed, style counter, autopilot sigma and the same test clock; only the plate switch differs. The whole match is played,
        // until MatchScore says it is finished (spec §3.2: «la secuencia de PointResult del partido»), never a prefix.
        // delayTapSteps, shiftSteps, seed and sigma exist only for the positive controls: they inject a difference the oracle must see.
        private IEnumerator Run(bool vsOn,Trace trace,int delayTapSteps=0,int shiftSteps=0,int seed=9,double sigma=30)
        {
            yield return Begin(vsOn);
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=sigma;rally.Seed=seed;
            double start=clock;
            clock+=delayTapSteps*StepReal;
            double tapAt=clock;
            app.Host.Launched+=_=>{var c=app.Host.Current;trace.Launches.Add("launch#"+app.Host.LaunchId+" step="+c.Step+" pos="+R(c.Position.x)+","+R(c.Position.y)+","+R(c.Position.z)+" vel="+R(c.Velocity.x)+","+R(c.Velocity.y)+","+R(c.Velocity.z)+" sinceJugar="+(clock-tapAt).ToString("R")+" sinceStart="+(clock-start).ToString("R"));};
            rally.PointEnded+=r=>trace.Results.Add(Format(r));
            Click("menu-play");Refresh();
            Assert.That(trace.Launches.Count,Is.GreaterThanOrEqualTo(1),"the first serve was launched by the click, and the event saw it");
            clock+=shiftSteps*StepReal;
            int pauseTicks = 0;
            double pauseStart = 0;
            for (int i = 0; i < 400000 && !rally.Match.Finished; i++)
            {
                bool inPause = rally.Phase == RallyPhase.PointOver;
                double pauseLimit = inPause ? rally.WaitBetweenPoints : 0;
                double epoch = inPause ? app.Host.LaunchRealTime : 0;
                double before = inPause ? (double)PointWait.GetValue(rally) : 0;
                if (inPause)
                {
                    if (pauseTicks == 0) pauseStart = app.Host.ObservedRealTime;
                    pauseTicks++;
                }
                StepSim();
                if (inPause && rally.Phase != RallyPhase.PointOver)
                {
                    trace.Pauses.Add((rally.PointsPlayed, trace.Launches.Count, pauseTicks, epoch, pauseStart,
                        before, (double)PointWait.GetValue(rally), pauseLimit));
                    pauseTicks = 0;
                }
            }
            Assert.That(rally.Match.Finished,Is.True,"the whole match must be played to its end");
            Assert.That(trace.Results.Count,Is.EqualTo(rally.Match.PointsPlayed),"one PointResult per point of the match");
            trace.End="steps="+app.Host.Current.Step+" sinceJugar="+(clock-tapAt).ToString("R")+" sinceStart="+(clock-start).ToString("R")+" score="+rally.Match.Human+"-"+rally.Match.Rival+" winner="+rally.Match.Winner;
        }
        [UnityTest] public IEnumerator C2_AddsNoTime_SameFirstLaunchSameLaunchesSameElapsedSamePointResults_OnVsOff()
        {
            var tin=new PointResult(PlayerId.Human,PointEndCause.Tin,5,null,true);var noTin=new PointResult(PlayerId.Human,PointEndCause.Tin,5,null,false);
            Assert.That(Format(tin),Is.Not.EqualTo(Format(noTin)),"control: the sequence compares the whole PointResult, TinTouched included (the old projection omitted it)");
            var on=new Trace();var off=new Trace();
            yield return Run(true,on);
            Assert.That(PlateShown||VsLines().Any(),Is.True,"the plate really ran in the first run");
            yield return Shutdown();
            yield return Run(false,off);
            on.WritePauses("plate on");
            off.WritePauses("plate off");
            Assert.That(VsLines().Any(),Is.False,"the switch is off: no plate line at all");
            Assert.That(off.Results.Count,Is.GreaterThanOrEqualTo(7),"a real match: at least the target of 7 points");
            Assert.That(on.Launches[0],Is.EqualTo(off.Launches[0]),"the very first launch, read in its own event: same id, same simulation step, same ball state, same time since «Jugar» and since the start");
            Assert.That(on.Launches,Is.EqualTo(off.Launches),"every launch of the whole match, in the event: same step and same elapsed");
            Assert.That(on.End,Is.EqualTo(off.End),"same final simulation step, elapsed time and final score");
            Assert.That(on.Results,Is.EqualTo(off.Results),"the whole PointResult sequence of the match, TinTouched included");
            // Positive controls on the same oracle: the trace must change when the first serve, the time or the inputs change.
            var late=new Trace();yield return Shutdown();yield return Run(false,late,delayTapSteps:1);
            Assert.That(late.Launches[0],Is.Not.EqualTo(off.Launches[0]),"control: a «Jugar» one simulation step later moves the very first serve's launch time, and the oracle sees it");
            var shifted=new Trace();yield return Shutdown();yield return Run(false,shifted,shiftSteps:1);
            Assert.That(shifted.Launches,Is.Not.EqualTo(off.Launches),"control: one added simulation step of delay after «Jugar» is seen in the launch elapsed times");
            Assert.That(shifted.End,Is.Not.EqualTo(off.End),"control: the elapsed time at the end differs by that step");
            var other=new Trace();yield return Shutdown();yield return Run(false,other,seed:10,sigma:60);
            Assert.That(other.Launches.Concat(other.Results).ToList(),Is.Not.EqualTo(off.Launches.Concat(off.Results).ToList()),"control: another seed and sigma change the launches or the results");
        }
        [UnityTest] public IEnumerator C3_ClosesInOneFrame_WhenClockAdvances1500ms()
        {
            yield return Begin();yield return Play();
            Assert.That(PlateShown,Is.True);
            clock+=1.5;Refresh();
            Assert.That(PlateShown,Is.False,"one frame with a 1.5 s jump closes it: the age is Now()-shownAt, not a sum of the clipped dt");
            AssertOneShownAndOneClose("timeout");
        }
        [UnityTest] public IEnumerator C3b_ClosesInTheSameFrame_WhenHumanReceptionStarts()
        {
            yield return Begin();yield return Play();
            Assert.That(PlateShown,Is.True);
            for(int i=0;i<5000&&rally.Phase==RallyPhase.RivalReception;i++){app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();Refresh();}
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.HumanReception));
            Assert.That(PlateShown,Is.False,"it never stays on in a hitting window; the clock was held, so this is the phase, not the time");
            AssertOneShownAndOneClose("phase");
        }
        // HUD before the director (the order the engine does not rule out): the plate is closed (phase) in the very frame HumanReception starts,
        // and the first touch of that reception reaches the gesture.
        [UnityTest] public IEnumerator C3c_HudRunsBeforeDirector_FirstTouchOfHumanReceptionOpensTheGesture()
        {
            yield return Begin();
            var input=app.GetComponent<TouchInputAdapter>();input.InputAreaOverride=new Rect(0,0,5000,5000);var preview=app.GetComponent<GesturePreview>();
            var received=new List<TouchPhaseKind>();var filtered=new List<(TouchPhaseKind,string)>();
            input.SampleReceived+=s=>received.Add(s.Phase);input.SampleFiltered+=(s,why)=>filtered.Add((s.Phase,why));
            touch=InputSystem.AddDevice<Touchscreen>();
            yield return Play();
            Assert.That(PlateShown,Is.True);
            var at=FrontWallPoint();
            for(int i=0;i<5000&&rally.Phase==RallyPhase.RivalReception;i++)StepSimHudFirst();
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.HumanReception));
            Assert.That(hud.VsPlateVisible,Is.False,"with the HUD first, the plate is already closed in the frame the phase changed");
            AssertOneShownAndOneClose("phase");
            Send(UnityEngine.InputSystem.TouchPhase.Began,at);
            Assert.That(filtered,Is.Empty,"the first touch of HumanReception is not filtered by a plate whose phase is over");
            Assert.That(received,Is.EqualTo(new[]{TouchPhaseKind.Began}));
            Assert.That(preview.Active,Is.True,"and the gesture really opens ("+preview.Status+")");
            Send(UnityEngine.InputSystem.TouchPhase.Ended,at);
        }
        // Spec §3.3, «si HumanReception empieza antes, la placa se oculta en ese mismo cuadro», whatever the order of HUD and director.
        // A pointer-down that the panel still delivers to the layer in that frame must not become a «tapped» line: the reason is the phase.
        [UnityTest] public IEnumerator C3d_PlateHidden_InTheFrameHumanReceptionStarts_InBothOrders_ReasonIsPhase([Values(false,true)] bool hudFirst)
        {
            yield return Begin();yield return Play();
            Assert.That(PlateShown,Is.True);
            for(int i=0;i<5000&&rally.Phase==RallyPhase.RivalReception;i++){if(hudFirst)StepSimHudFirst();else StepSim(false);}
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.HumanReception),"the frame HumanReception starts");
            Assert.That(hud.VsPlateVisible,Is.False,"hidden in that very frame (hudFirst="+hudFirst+")");
            Assert.That(PlateShown,Is.False);
            Tap(Find("vs-plate-layer"));
            AssertOneShownAndOneClose("phase");
        }
        // Real Touchscreen, real panel picking, no synthetic pointer event anywhere: the touch itself closes the plate, that finger stays suppressed
        // until Ended, and the next finger, on the very point the plate covered, opens a real gesture.
        [UnityTest] public IEnumerator C4_TapSuppressesGesture_UntilRelease_ThenNewBeganOpensGesture()
        {
            yield return Begin();
            var input=app.GetComponent<TouchInputAdapter>();input.InputAreaOverride=new Rect(0,0,5000,5000);var preview=app.GetComponent<GesturePreview>();
            var received=new List<TouchPhaseKind>();var filtered=new List<(TouchPhaseKind,string)>();
            input.SampleReceived+=s=>received.Add(s.Phase);input.SampleFiltered+=(s,why)=>filtered.Add((s.Phase,why));
            touch=InputSystem.AddDevice<Touchscreen>();
            yield return Play();
            Assert.That(PlateShown,Is.True);
            var covered=PlateScreenPoint();var frontWall=FrontWallPoint();
            Send(UnityEngine.InputSystem.TouchPhase.Began,covered);
            // Spec §3.4, «la placa se oculta en ese cuadro»: in the very frame the Began is processed, with no frame waited, from the integrated filter path.
            Assert.That(hud.VsPlateVisible,Is.False,"the Began closed the plate in its own frame");
            Assert.That(PlateShown,Is.False);
            AssertOneShownAndOneClose("tapped");
            // The panel hands that same real touch to the layer some frames later; it must add no second line, and the touch must not fall through to what is under the layer.
            Assert.That(root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(covered.x,Screen.height-covered.y)))?.name,Is.EqualTo("vs-plate-layer"),"until the panel delivers the touch, the layer still takes it");
            int frames=0;while(frames<10&&root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(covered.x,Screen.height-covered.y)))?.name=="vs-plate-layer"){yield return null;frames++;}
            Assert.That(root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(covered.x,Screen.height-covered.y)))?.name??"",Does.Not.StartWith("vs-plate"),"once the panel delivered the touch, the layer is gone (waited "+frames+" frames)");
            AssertOneShownAndOneClose("tapped");
            Send(UnityEngine.InputSystem.TouchPhase.Moved,covered);
            for(int i=0;i<5000&&rally.Phase==RallyPhase.RivalReception;i++)StepSim();
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.HumanReception));
            Send(UnityEngine.InputSystem.TouchPhase.Moved,covered);Send(UnityEngine.InputSystem.TouchPhase.Ended,covered);
            Assert.That(received,Is.Empty,"no sample of that finger opens a gesture or an attempt");
            Assert.That(preview.Active,Is.False);
            Assert.That(filtered.Select(f=>f.Item1).ToArray(),Is.EqualTo(new[]{TouchPhaseKind.Began,TouchPhaseKind.Moved,TouchPhaseKind.Moved,TouchPhaseKind.Ended}),"Began, Moved, Moved and Ended of the original finger");
            Assert.That(filtered.All(f=>f.Item2=="suppressed-ui-or-contact"),Is.True);
            Send(UnityEngine.InputSystem.TouchPhase.Began,frontWall,8);
            Assert.That(filtered.Count,Is.EqualTo(4),"the next finger is not filtered");
            Assert.That(received,Is.EqualTo(new[]{TouchPhaseKind.Began}),"a new Began in HumanReception, on a point the plate covered, reaches the gesture");
            Assert.That(preview.Active,Is.True,"and the gesture really opens ("+preview.Status+")");
            Send(UnityEngine.InputSystem.TouchPhase.Ended,frontWall,8);
        }
        // Spec §1, «lo que ocurra primero», and §3.7, one closing line with its own reason: the plate's age already reached the total (1.48 s) but no refresh
        // has run yet when the touch arrives. The age of the touch closure is evaluated with VsPlate.Now() there, so the reason is «timeout», never «tapped».
        // realTouch=true goes through the Touchscreen and the integrated filter; false through the layer's own pointer-down callback.
        [UnityTest] public IEnumerator C7b_TouchAfterTheAgeReachedTheTotal_LogsTimeoutAndNeverTapped([Values(true,false)] bool realTouch)
        {
            yield return Begin();
            var input=app.GetComponent<TouchInputAdapter>();input.InputAreaOverride=new Rect(0,0,5000,5000);
            touch=InputSystem.AddDevice<Touchscreen>();
            yield return Play();
            Assert.That(PlateShown,Is.True);
            var covered=PlateScreenPoint();
            clock+=1.5;
            Assert.That(hud.VsPlateVisible,Is.True,"no refresh ran: the plate is still up although its age (1.5 s) is past the total");
            if(realTouch)
            {
                Send(UnityEngine.InputSystem.TouchPhase.Began,covered);
                Assert.That(hud.VsPlateVisible,Is.False,"the touch closed it in its own frame");
                AssertOneShownAndOneClose("timeout");
                Send(UnityEngine.InputSystem.TouchPhase.Ended,covered);
            }
            else Tap(Find("vs-plate-layer"));
            for(int i=0;i<5;i++){clock+=2;Refresh();yield return null;}
            AssertOneShownAndOneClose("timeout");
        }
        // Just under the total a touch is still a tap (the boundary is the total itself, §3.1: 1.48 s).
        [UnityTest] public IEnumerator C7c_TouchJustBeforeTheTotal_StillLogsTapped()
        {
            yield return Begin();
            var input=app.GetComponent<TouchInputAdapter>();input.InputAreaOverride=new Rect(0,0,5000,5000);
            touch=InputSystem.AddDevice<Touchscreen>();
            yield return Play();
            var covered=PlateScreenPoint();
            clock+=1.4;
            Send(UnityEngine.InputSystem.TouchPhase.Began,covered);Send(UnityEngine.InputSystem.TouchPhase.Ended,covered);
            AssertOneShownAndOneClose("tapped");
        }
        private string PanelPick(Vector2 screenPoint)=>root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(screenPoint.x,Screen.height-screenPoint.y)))?.name??"";
        // Finding 11: after the touch closed the plate, the empty layer that keeps taking that one touch must not be the whole top area: another finger or a
        // control elsewhere (for example «Seguir») stays reachable. The layer shrinks to a small box around the touch that closed the plate.
        [UnityTest] public IEnumerator C4b_SwallowingLayerCoversOnlyTheTouchThatClosedThePlate()
        {
            yield return Begin();
            var input=app.GetComponent<TouchInputAdapter>();input.InputAreaOverride=new Rect(0,0,5000,5000);
            touch=InputSystem.AddDevice<Touchscreen>();
            yield return Play();
            var box=Find("vs-plate-layer").worldBound;var covered=PlateScreenPoint();
            Vector2 ToScreen(Vector2 w)=>new Vector2(w.x/root.worldBound.width*Screen.width,Screen.height-w.y/root.worldBound.height*Screen.height);
            var far=ToScreen(new Vector2(box.xMin+4,box.center.y));
            Assert.That(Mathf.Abs(box.center.x-(box.xMin+4)),Is.GreaterThan(150),"the plate layer is wide: a far point exists");
            Send(UnityEngine.InputSystem.TouchPhase.Began,covered);
            AssertOneShownAndOneClose("tapped");
            var layer=Find("vs-plate-layer");
            Assert.That(layer.style.width.value.value,Is.InRange(1f,96f),"the swallowing layer has its own small width, not the whole top area");
            Assert.That(layer.style.height.value.value,Is.InRange(1f,96f),"and its own small height");
            yield return null;
            if(PanelPick(covered)=="vs-plate-layer")Assert.That(PanelPick(far),Does.Not.StartWith("vs-plate"),"a point far from the closing touch is not taken by the layer");
            for(int i=0;i<30&&PanelPick(covered)=="vs-plate-layer";i++)yield return null;
            Assert.That(PanelPick(covered),Does.Not.StartWith("vs-plate"),"once the touch was delivered the layer is gone");
            Assert.That(layer.style.width.value.value,Is.EqualTo(0f),"and its box is reset (inline width cleared) for a later plate");
            AssertOneShownAndOneClose("tapped");
        }
        [UnityTest] public IEnumerator C5_PauseTap_PausesHidesAndLogsPause()
        {
            yield return Begin();yield return Play();
            Assert.That(PlateShown,Is.True);
            Click("rally-pause");Refresh();
            Assert.That(app.Clock.Paused,Is.True);Assert.That(hud.PausedByPlayer,Is.True);
            Assert.That(PlateShown,Is.False);
            AssertOneShownAndOneClose("pause");
            Click("pause-continue");Refresh();
            Assert.That(app.Clock.Paused,Is.False,"the pause screen's buttons keep working");
            Assert.That(VsLines().Count(),Is.EqualTo(2),"resuming adds no plate line");
        }
        [UnityTest] public IEnumerator C6_NotShown_OnRematch()
        {
            yield return Begin();yield return Play();Close("tapped");
            rally.Rematch();Refresh();
            Assert.That(PlateShown,Is.False,"the rematch keeps the rival: no plate");
            Assert.That(VsLines().Select(p=>p.action).ToArray(),Is.EqualTo(new[]{"shown","tapped"}));
        }
        [UnityTest] public IEnumerator C6b_NotShown_OnDevMatch()
        {
            yield return Begin();
            hud.StartMatch();Refresh();yield return null;
            Assert.That(rally.Match,Is.Not.Null);Assert.That(PlateShown,Is.False);Assert.That(VsLines().Any(),Is.False);
        }
        [UnityTest] public IEnumerator C6c_NotShown_InPractice()
        {
            yield return Begin();
            hud.ToggleMode();Refresh();yield return null;
            Assert.That(rally.Active,Is.True);Assert.That(PlateShown,Is.False);Assert.That(VsLines().Any(),Is.False);
        }
        [UnityTest] public IEnumerator C7_Metrics_OneShownAndOneCloseLine_PerReason([Values("tapped","timeout","phase","pause")] string reason)
        {
            yield return Begin();yield return Play();
            Assert.That(VsLines().Select(p=>p.action).ToArray(),Is.EqualTo(new[]{"shown"}));
            Close(reason);
            for(int i=0;i<5;i++){clock+=2;Refresh();}
            AssertOneShownAndOneClose(reason);
        }
    }
}
