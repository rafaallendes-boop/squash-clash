using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Input;
using SquashClash.Runtime.Rally;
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
        // Both runs: same level, preset, seed, style counter, autopilot sigma and the same test clock; only the plate switch differs.
        private IEnumerator Run(bool vsOn,List<string> trace)
        {
            yield return Begin(vsOn);
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
            var results=new List<string>();rally.PointEnded+=r=>results.Add(r.Winner+"/"+r.Cause+"/"+r.Shots+"/"+r.Reception);
            double tapAt=clock;Click("menu-play");Refresh();
            trace.Add("launch-step="+app.Host.Current.Step+" launch-id="+app.Host.LaunchId+" phase="+rally.Phase+" elapsed="+(clock-tapAt).ToString("R"));
            for(int i=0;i<200000&&results.Count<3;i++)StepSim();
            Assert.That(results.Count,Is.EqualTo(3),"three points must be played");
            trace.Add("steps="+app.Host.Current.Step+" elapsed="+(clock-tapAt).ToString("R"));trace.AddRange(results);
        }
        [UnityTest] public IEnumerator C2_AddsNoTime_SameSimStepSameElapsedSamePointResults_OnVsOff()
        {
            var on=new List<string>();var off=new List<string>();
            yield return Run(true,on);
            Assert.That(PlateShown||VsLines().Any(),Is.True,"the plate really ran in the first run");
            yield return Shutdown();
            yield return Run(false,off);
            Assert.That(VsLines().Any(),Is.False,"the switch is off: no plate line at all");
            Assert.That(on,Is.EqualTo(off),"same simulation step, same elapsed time, same PointResult sequence");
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
        [UnityTest] public IEnumerator C4_TapSuppressesGesture_UntilRelease_ThenNewBeganOpensGesture()
        {
            yield return Begin();
            var input=app.GetComponent<TouchInputAdapter>();input.InputAreaOverride=new Rect(0,0,5000,5000);
            var received=new List<TouchPhaseKind>();var filtered=new List<(TouchPhaseKind,string)>();
            input.SampleReceived+=s=>received.Add(s.Phase);input.SampleFiltered+=(s,why)=>filtered.Add((s.Phase,why));
            touch=InputSystem.AddDevice<Touchscreen>();
            yield return Play();
            var layer=Find("vs-plate-layer");Assert.That(PlateShown,Is.True);
            var c=layer.worldBound.center;
            var screenPoint=new Vector2(c.x/root.worldBound.width*Screen.width,Screen.height-c.y/root.worldBound.height*Screen.height);
            var panelPoint=RuntimePanelUtils.ScreenToPanel(root.panel,new Vector2(screenPoint.x,Screen.height-screenPoint.y));
            Assert.That(root.panel.Pick(panelPoint)?.name??"",Does.StartWith("vs-plate"),"the panel picks the real layer under the finger");
            void Send(UnityEngine.InputSystem.TouchPhase phase,Vector2 position)
            {InputSystem.QueueStateEvent(touch,new TouchState{touchId=7,phase=phase,position=position},clock);InputSystem.Update();}
            Send(UnityEngine.InputSystem.TouchPhase.Began,screenPoint);
            Tap(layer);
            Assert.That(PlateShown,Is.False,"the tap hid it in that frame");
            Send(UnityEngine.InputSystem.TouchPhase.Moved,screenPoint);
            for(int i=0;i<5000&&rally.Phase==RallyPhase.RivalReception;i++)StepSim();
            Assert.That(rally.Phase,Is.EqualTo(RallyPhase.HumanReception));
            Send(UnityEngine.InputSystem.TouchPhase.Moved,screenPoint);Send(UnityEngine.InputSystem.TouchPhase.Ended,screenPoint);
            Assert.That(received,Is.Empty,"no sample of that finger opens a gesture or an attempt");
            Assert.That(filtered.Count,Is.EqualTo(4),"Began, Moved, Moved and Ended are all filtered");
            Assert.That(filtered.All(f=>f.Item2=="suppressed-ui-or-contact"),Is.True);
            var free=new Vector2(Screen.width/2f,Screen.height*.3f);
            Send(UnityEngine.InputSystem.TouchPhase.Began,free);
            Assert.That(received,Is.EqualTo(new[]{TouchPhaseKind.Began}),"a new Began in HumanReception reaches the gesture");
            Assert.That(filtered.Count,Is.EqualTo(4));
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
