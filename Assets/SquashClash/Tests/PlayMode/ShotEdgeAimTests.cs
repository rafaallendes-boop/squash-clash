using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Input;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // Spec 2026-12-16-fix-borde-apuntado: the human front-wall aim X outside the solver band [r, W-r] is bounded to the nearest legal
    // edge before the solver, on the human stroke only. Aims already inside the band reach the causal layer unchanged.
    // Only the band the M2-4 control accepts (0 <= X <= W) is exercised here.
    public sealed class ShotEdgeAimTests
    {
        private AppBootstrap app;
        private ShotController controller;
        private double StepReal=>1d/app.Config.Physics.StepHz/app.Config.Tempo;
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return PlayModeTestWorld.ClearApp();yield return SceneManager.LoadSceneAsync("Main");yield return null;yield return null;
            app=AppBootstrap.Instance;app.GetComponent<ResumeOverlay>().Continue();app.Clock.Paused=false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults.With("timing.validLimit",1),"S2 fixture",app.Build.Label),new List<string>());
            app.Tuning.Set("launcher.repeatSeconds",0);
            bool wired=app.GetComponent<ShotController>()!=null;
            controller=app.GetComponent<ShotController>()??app.gameObject.AddComponent<ShotController>();
            if(!wired)controller.Initialize(app);
            var practice=app.GetComponent<PracticeMode>()??app.gameObject.AddComponent<PracticeMode>();
            if(!wired)practice.Initialize(app,controller);
            app.LaunchCurrent();app.Host.enabled=app.enabled=controller.enabled=practice.enabled=false;
        }
        [UnityTearDown] public IEnumerator Cleanup(){yield return PlayModeTestWorld.ClearApp();}
        private void At(double target)
        {
            for(int i=0;i<1500&&app.Host.ObservedRealTime+StepReal<target-1e-10;i++)app.Host.Advance(StepReal);
            double left=target-app.Host.ObservedRealTime;if(left>0)app.Host.Advance(left);
        }
        private double Star()
        {Assert.That(controller.Plan.Exists,Is.True,"practice must present a reachable plan");Assert.That(app.Host.ClockMap.TrySimToReal(controller.Plan.TStarStep,0,out var t),Is.True);return t;}
        private ShotRecord Submit(Vector2 aim,float p)
        {
            double time=Star();At(time);
            controller.Enqueue(new ClosedGesture(app.Host.LaunchId,Guid.NewGuid().ToString("N"),1,app.Host.LaunchRealTime+.01,time,true,GestureOutcome.Swing,aim,p,app.Host.ActiveConfig.Source,"fixture",time));
            controller.ProcessPending();Assert.That(controller.LastRecord,Is.Not.Null,"accepted order must be recorded");return controller.LastRecord;
        }
        private float MinX=>app.Host.ActiveConfig.Physics.BallRadius;
        private float MaxX=>(float)(app.Host.ActiveConfig.Court.Width-app.Host.ActiveConfig.Physics.BallRadius);
        private static void AssertResolved(ShotRecord r)
        {
            Assert.That(r.Reason,Is.Not.EqualTo("target-or-contact-outside-court"));
            Assert.That(r.Result,Is.Not.EqualTo("SystemFault"),r.Reason);
            Assert.That(r.Applied,Is.True,r.Reason);
        }

        // CA-2: the aim of the two SystemFault records of the iPhone (X, Y and power as logged), through the real human path.
        [TestCase(6.388468265533447f,2.057548999786377f,1f,TestName="PhoneRecordAim_20261116_22bb2d5_IsBoundedAndResolves")]
        [TestCase(6.38336181640625f,.6123185157775879f,1f,TestName="PhoneRecordAim_20261213_1ceada0d_IsBoundedAndResolves")]
        public void PhoneRecordAim_IsBoundedAndResolves(float ax,float ay,float p)
        {
            var r=Submit(new Vector2(ax,ay),p);
            AssertResolved(r);
            Assert.That(controller.LastCausal.Input.Aim.x,Is.EqualTo(MaxX),"bounded to the left-wall legal edge");
        }
        // CA-1: the band next to the left wall (x = W) that M2-4 accepts and the solver rejects.
        [TestCase(6.381f)] [TestCase(6.39f)] [TestCase(6.40f)]
        public void LeftWallBand_IsBoundedToTheLegalEdge(float ax)
        {
            var r=Submit(new Vector2(ax,1.2f),.5f);
            AssertResolved(r);
            Assert.That(controller.LastCausal.Input.Aim.x,Is.EqualTo(MaxX));
        }
        // CA-3: the symmetric band next to the right wall (x = 0).
        [TestCase(0f)] [TestCase(.01f)] [TestCase(.0199f)]
        public void RightWallBand_IsBoundedToTheLegalEdge(float ax)
        {
            var r=Submit(new Vector2(ax,1.2f),.5f);
            AssertResolved(r);
            Assert.That(controller.LastCausal.Input.Aim.x,Is.EqualTo(MinX));
        }
        // CA-4: aims already inside [r, W-r], the two edges included, reach the causal layer unchanged: the human causal result is
        // bit for bit the shared CausalQuality.Solve of the requested aim at the same contact.
        [TestCase(6.37f,.6123185157775879f,1f)] [TestCase(6.379f,2.057548999786377f,1f)] [TestCase(3.2f,1.2f,.5f)] [TestCase(.021f,1.2f,.5f)]
        [TestCase(6.38f,1.2f,.5f)] [TestCase(.02f,1.2f,.5f)]
        public void InsideBand_ReachesTheCausalLayerUnchanged(float ax,float ay,float p)
        {
            var aim=new Vector2(ax,ay);var r=Submit(aim,p);
            AssertResolved(r);
            var reference=controller.UsedCausalReference??controller.CausalReference;
            var direct=CausalQuality.Solve(reference,reference.BodyAt(r.ContactStep),new Vector3(r.ContactX,r.ContactY,r.ContactZ),aim,p,app.Host.ActiveConfig,new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
            Assert.That(controller.LastCausal.Input.Aim.x,Is.EqualTo(ax));
            Assert.That(controller.LastCausal.Input.Aim,Is.EqualTo(direct.Input.Aim));Assert.That(controller.LastCausal.Input.Speed,Is.EqualTo(direct.Input.Speed));
            Assert.That(controller.LastCausal.Solution.Velocity,Is.EqualTo(direct.Solution.Velocity));
            Assert.That(controller.LastCausal.Solution.TargetUsed,Is.EqualTo(direct.Solution.TargetUsed));
            Assert.That(controller.LastCausal.Solution.Reason,Is.EqualTo(direct.Solution.Reason));
        }
    }
}
