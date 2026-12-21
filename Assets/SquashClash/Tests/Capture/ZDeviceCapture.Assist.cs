using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Capture
{
    // «Golpe asistido», rhythm guide (spec 2026-12-20-assisted-rhythm-guide.md): the guide over the ring (Apunta, ¡Suelta!, compact,
    // Espera el bote), the diagnosis in the point banner, the Settings note and the graduation offer on the result card, on the SE and a Pro.
    // Run: scripts/capture.sh <set> <dir> ZDeviceCapture.AssistScreens
    public sealed partial class ZDeviceCapture
    {
        private const string AssistKey="sc.shot.assisted",AssistWinsKey="sc.shot.assisted.wins";
        private static readonly Phone[] AssistPhones=
        {
            new Phone("se-375x667",750,1334,0,0,1,false),
            new Phone("pro-402x874",1206,2622,186,102,2,true),
            new Phone("promax-430x932",1290,2796,177,102,2,true)
        };
        private void HostTo(double time){while(app.Host.ObservedRealTime+StepReal<time)Step(1);double left=time-app.Host.ObservedRealTime;if(left>0){app.Host.Advance(left);controller.ProcessPending();rally.Tick();}}
        private double HostReal(SimTime t){Assert.That(app.Host.ClockMap.TrySimToReal(t.Step,t.Fraction,out double real),Is.True);return real;}
        // The ring and the guide drawn at the host's present (the controller's own late update is off in this fixture).
        private void DrawCue(){app.GetComponent<TimingRingView>().Tick(app.Host.ObservedRealTime);app.GetComponent<ReceptionCaptionView>().Tick();hud.Refresh();}
        private bool Ahead(double lead)
        {
            if(rally.Phase!=RallyPhase.HumanReception||controller.AttemptConsumed||controller.VolleyShown)return false;
            var plan=controller.Plan;
            return plan.Exists&&plan.TStarStep>=0&&app.Host.ClockMap.TrySimToReal(plan.KIn.Step,plan.KIn.Fraction,out double kin)&&kin-lead>app.Host.ObservedRealTime;
        }
        private bool Until(Func<bool> done,double seconds){int limit=(int)(seconds/StepReal);for(int i=0;i<limit;i++){if(done())return true;Step(1);}return done();}
        private void Release(double at)
        {
            HostTo(at);
            controller.Enqueue(new ClosedGesture(app.Host.LaunchId,"capture",1,Math.Max(app.Host.LaunchRealTime,at-.05),at,true,GestureOutcome.Swing,new Vector2(3.2f,2.2f),.5f,controller.Snapshot.Reception,"capture",at));
            controller.ProcessPending();
        }
        private void Perfect(){Assert.That(Until(()=>Ahead(StepReal*2),60),Is.True);Release(HostReal(new SimTime(controller.Plan.TStarStep,0)));Until(()=>controller.LastRecord.Applied||controller.LastRecord.Result=="SystemFault",5);}

        [UnityTest] public IEnumerator AssistScreens()
        {
            Application.targetFrameRate=60;
            string set=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET");if(string.IsNullOrEmpty(set))set="assist";
            string dir=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR");
            if(string.IsNullOrEmpty(dir))dir=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Logs","capture");
            directory=Path.Combine(dir,set);Directory.CreateDirectory(directory);
            int? assist=PlayerPrefs.HasKey(AssistKey)?PlayerPrefs.GetInt(AssistKey):(int?)null,wins=PlayerPrefs.HasKey(AssistWinsKey)?PlayerPrefs.GetInt(AssistWinsKey):(int?)null;
            bool seen=PlayerPrefs.GetInt("sc.firstRun.tutorialSeen",0)==1;
            try
            {
                foreach(var each in AssistPhones)
                {
                    phone=each;index=0;PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
                    // Settings with the note.
                    PlayerPrefs.SetInt(AssistKey,1);
                    yield return Boot();Click("menu-settings");yield return null;yield return Shoot("settings");
                    yield return Shutdown();
                    // A practice rally: Apunta, then ¡Suelta! inside the window.
                    bootWithoutMenu=true;yield return Boot();bootWithoutMenu=false;
                    app.Clock.Paused=false;rally.AutoRestart=true;Assert.That(rally.StartMode(),Is.True);
                    Assert.That(Until(()=>Ahead(.15),30),Is.True);
                    DrawCue();yield return Shoot("guide-aim");
                    HostTo(HostReal(new SimTime(controller.Plan.TStarStep,0))-.012);DrawCue();yield return Shoot("guide-release");
                    // Three perfect strokes: compact.
                    Release(HostReal(new SimTime(controller.Plan.TStarStep,0)));Until(()=>controller.LastRecord.Applied,5);Perfect();Perfect();
                    Assert.That(Until(()=>Ahead(.15),60),Is.True);DrawCue();yield return Shoot("guide-compact");
                    HostTo(HostReal(new SimTime(controller.Plan.TStarStep,0))-.012);DrawCue();yield return Shoot("guide-compact-release");
                    Release(HostReal(new SimTime(controller.Plan.TStarStep,0)));Until(()=>controller.LastRecord.Applied,5);
                    // An early release: the diagnosis in the pause.
                    rally.AutoRestart=false;
                    Assert.That(Until(()=>Ahead(.1),60),Is.True);Release(HostReal(controller.Plan.KIn)-.08);
                    Assert.That(Until(()=>rally.Phase==RallyPhase.PointOver,30),Is.True);
                    hud.Refresh();hud.Tick(RallyHud.BannerInSeconds);for(int i=0;i<4;i++)yield return null;
                    yield return Shoot("banner-diagnosis");
                    yield return Shutdown();
                    // The rival's serve: Espera el bote.
                    bootWithoutMenu=true;yield return Boot();bootWithoutMenu=false;
                    app.Clock.Paused=false;rally.Autopilot=false;rally.RandomStyles=false;rally.Seed=1;rally.Level=AiLevel.Medium;rally.StyleOverride=RivalStyleId.Fondista;
                    rally.SetParams(new RallyParams{HumanServeEarlyMs=25});Assert.That(rally.StartMatch(),Is.True);
                    Assert.That(Until(()=>rally.Phase==RallyPhase.HumanReception&&rally.Rules.Serving&&!controller.VolleyShown&&app.GetComponent<TimingRingView>().Visible,60),Is.True);
                    Until(()=>rally.Rules.FloorBounces>0||app.Host.ObservedRealTime>app.Host.LaunchRealTime+.45,2);
                    DrawCue();yield return Shoot("guide-wait-bounce");
                    yield return Shutdown();
                    // Two assisted wins in a row: the offer on the result card, then after the tap.
                    PlayerPrefs.DeleteKey(AssistWinsKey);
                    bootWithoutMenu=true;yield return Boot();bootWithoutMenu=false;
                    app.Clock.Paused=false;rally.Autopilot=false;rally.RandomStyles=false;rally.Seed=3;rally.Level=AiLevel.Medium;rally.StyleOverride=RivalStyleId.Fondista;
                    rally.SetNewServe(false);rally.SetParams(new RallyParams{MatchTarget=1,MatchMargin=1});Assert.That(rally.StartMatch(),Is.True);
                    int run=0;
                    for(int match=0;match<24&&run<2;match++)
                    {
                        if(match>0){rally.Rematch();hud.Refresh();}
                        Assert.That(Until(()=>{if(rally.Phase==RallyPhase.MatchOver)return true;if(Ahead(StepReal*2))Release(HostReal(new SimTime(controller.Plan.TStarStep,0)));return false;},120),Is.True);
                        run=rally.Match.Winner==PlayerId.Human?run+1:0;hud.Refresh();
                    }
                    Assert.That(run,Is.EqualTo(2));
                    hud.Tick(RallyHud.ResultInSeconds);for(int i=0;i<24;i++)yield return null;
                    yield return Shoot("result-offer");
                    Click("match-result-assist-off");for(int i=0;i<4;i++)yield return null;
                    yield return Shoot("result-offer-taken");
                    yield return Shutdown();
                }
            }
            finally
            {
                if(assist.HasValue)PlayerPrefs.SetInt(AssistKey,assist.Value);else PlayerPrefs.DeleteKey(AssistKey);
                if(wins.HasValue)PlayerPrefs.SetInt(AssistWinsKey,wins.Value);else PlayerPrefs.DeleteKey(AssistWinsKey);
                if(seen)PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);else PlayerPrefs.DeleteKey("sc.firstRun.tutorialSeen");
                PlayerPrefs.Save();
            }
            Debug.Log("[SquashClash] assist capture set="+set+" files="+written.Count+" dir="+directory);
        }
    }
}
