using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Core.Tests.Config;
using UnityEngine;
namespace SquashClash.Core.Tests.Shot
{
    // Spec 2026-12-16-fix-borde-apuntado. The human bound lives in ShotController (PlayMode ShotEdgeAimTests); these tests replay the two
    // iPhone records at their exact contact and guard that the causal path shared with the rival and RallySim never moves X.
    public sealed class HumanEdgeAimReplayTests
    {
        private Trajectory flight;private ContactPlan plan;private ClockMap clock;private BodyFrame body;
        [SetUp] public void Setup()
        {
            body=new BodyFrame(new Vector2(3.2f,5.5f),true,1.3f,.6f,.4f,1.1f,.3f);
            flight=new Trajectory();
            for(int i=0;i<=230;i++)flight.States.Add(new BallState{Step=i,Position=new Vector3(2.6f,.6f,5.5f+(i-150)*.01f),Velocity=new Vector3(0,0,1)});
            plan=new ContactPlan(true,new SimTime(100),new SimTime(200),150,flight.States[150].Position,StrokeSide.Drive,1,body,new LegalSettings(.05f,2,100,0),CourtDimensions.Standard());
            clock=new ClockMap();
        }
        private CausalReference Reference(){clock.Begin(1,0,0,1,1,100);return CausalQuality.Prepare(flight,plan,clock,new TimingSettings(40,true,100,false,0),0,1);}
        private static EffectiveConfig Cfg()=>EffectiveConfig.From(ConfigFixtures.Default());
        private CausalShotResult Solve(Vector3 contact,Vector2 aim,float p)
            =>CausalQuality.Solve(Reference(),body,contact,aim,p,Cfg(),new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
        // The solver's legal front-wall band for X, computed as ShotSolver does.
        private static float MaxX(EffectiveConfig c)=>(float)(c.Court.Width-c.Physics.BallRadius);

        // CA-2: replay the first solver call in ShotIntentSolver with the recorded contact, power and shot-causal input.
        // Both traces logged 28 m/s and only a zero timing vector. Change only the aim X to the exact legal edge.
        [TestCase(3.8524909019470215f,.1931009441614151f,9.372702598571777f,.6123185157775879f,1f,TestName="PhoneRecord_20261213_1ceada0d_BoundedAim_ResolvesAtTheRealContact")]
        [TestCase(4.881910800933838f,.11412294954061508f,9.202522277832031f,2.057548999786377f,1f,TestName="PhoneRecord_20261116_22bb2d5_BoundedAim_ResolvesAtTheRealContact")]
        public void PhoneRecord_BoundedAim_ResolvesAtTheRealContact(float cx,float cy,float cz,float ay,float p)
        {
            var path = Path.Combine(Application.dataPath, "SquashClash/Tests/Fixtures/P0-calib-1.json");
            Assert.That(PresetCodec.TryParse(File.ReadAllText(path), out var preset, out var error), Is.True, error);
            var cfg = EffectiveConfig.From(PresetCodec.Overlay(ConfigFixtures.Default(), preset, new List<string>()));
            var physics = cfg.Physics;
            var aim = new Vector2(MaxX(cfg), ay);
            var request = new ShotRequest(new Vector3(cx, cy, cz), aim, p);
            var factory = new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold);
            const float speed = 28f;
            var solution = ShotSolver.Solve(request, speed, speed, (float)cfg.Source.Get("shot.vCap"),
                physics.Gravity, physics.BallRadius, cfg.Court, factory, physics);

            Assert.That(solution.Solved, Is.True, solution.Reason);
            Assert.That(solution.TargetUsed.x, Is.EqualTo(6.38f));
        }
        // Out of scope (the rival and RallySim stay bit for bit): the shared causal layer keeps passing the requested X through unchanged.
        [TestCase(6.388468265533447f)] [TestCase(6.38336181640625f)] [TestCase(6.40f)] [TestCase(0f)] [TestCase(.01f)]
        public void SharedCausalPath_NeverMovesTheRequestedX(float ax)
        {
            var r=Solve(new Vector3(3.8524909019470217f,.1931009441614151f,9.372702598571778f),new Vector2(ax,.6123185157775879f),1);
            Assert.That(r.Input.Aim.x,Is.EqualTo(ax));
        }
    }
}
