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

        // CA-2: the real records of the iPhone (contact, aim Y and power as logged). Once the human aim X is bounded to the legal edge,
        // the very same contact resolves the stroke.
        [TestCase(3.8524909019470217f,.1931009441614151f,9.372702598571778f,.6123185157775879f,1f,TestName="PhoneRecord_20261213_1ceada0d_BoundedAim_ResolvesAtTheRealContact")]
        [TestCase(4.881910800933838f,.11412294954061508f,9.202522277832031f,2.057548999786377f,1f,TestName="PhoneRecord_20261116_22bb2d5_BoundedAim_ResolvesAtTheRealContact")]
        public void PhoneRecord_BoundedAim_ResolvesAtTheRealContact(float cx,float cy,float cz,float ay,float p)
        {
            var r=Solve(new Vector3(cx,cy,cz),new Vector2(MaxX(Cfg()),ay),p);
            Assert.That(r.Solution.Reason,Is.Not.EqualTo("target-or-contact-outside-court"));
            Assert.That(r.Solution.Solved,Is.True,r.Solution.Reason);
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
