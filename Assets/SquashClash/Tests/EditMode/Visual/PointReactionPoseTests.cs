using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Visual;

namespace SquashClash.Core.Tests.Visual
{
    // Point-end reaction (spec 2026-12-01-reaccion-punto, section 4 f and section 3.3): the pure parts. RED-first: the skeleton returns zeros.
    public sealed class PointReactionPoseTests
    {
        private const double Inf=double.PositiveInfinity;
        private static double Ritual(double pause)=>RivalServeRitual.Start(pause);

        // ---- RoleFor (criterion f) ----
        [Test] public void RoleFor_HumanWon_HumanIsWinner_RivalIsLoser()
        {
            Assert.That(PointReactionPose.RoleFor(PlayerId.Human,true),Is.EqualTo(PointReactionPose.Role.Winner));
            Assert.That(PointReactionPose.RoleFor(PlayerId.Human,false),Is.EqualTo(PointReactionPose.Role.Loser));
        }
        [Test] public void RoleFor_RivalWon_RivalIsWinner_HumanIsLoser()
        {
            Assert.That(PointReactionPose.RoleFor(PlayerId.Rival,true),Is.EqualTo(PointReactionPose.Role.Loser));
            Assert.That(PointReactionPose.RoleFor(PlayerId.Rival,false),Is.EqualTo(PointReactionPose.Role.Winner));
        }
        [Test] public void RoleFor_NoWinner_NobodyReacts_Guard()
        {
            Assert.That(PointReactionPose.RoleFor(null,true),Is.EqualTo(PointReactionPose.Role.None));
            Assert.That(PointReactionPose.RoleFor(null,false),Is.EqualTo(PointReactionPose.Role.None));
        }

        // ---- the window (section 3.3) ----
        [Test] public void Start_IsTheFreezeLength_ClampedToAShortPause()
        {
            Assert.That(PointReactionPose.Start(2.5),Is.EqualTo(PointEndFreeze.Seconds).Within(1e-12));
            Assert.That(PointReactionPose.Start(.05),Is.EqualTo(.05).Within(1e-12));
        }
        [Test] public void End_MatchPauseWithTheRivalServing_StopsBeforeTheRitual()
        {
            Assert.That(PointReactionPose.End(2.5,Ritual(2.5)),Is.EqualTo(.9).Within(1e-9));
            Assert.That(PointReactionPose.End(2.5,Ritual(2.5)),Is.LessThanOrEqualTo(Ritual(2.5)));
        }
        [Test] public void End_MatchPauseWithTheHumanServing_IsTheCapAfterTheFreeze()
        {
            Assert.That(PointReactionPose.End(3,Inf),Is.EqualTo(.9).Within(1e-9));
            Assert.That(PointReactionPose.End(3,Inf),Is.LessThanOrEqualTo(3-PointReactionPose.NeutralBeforeServe));
        }
        [Test] public void End_RallyWithoutMatch_IsTheCapAfterTheFreeze()
        {
            Assert.That(PointReactionPose.End(1.6,Inf),Is.EqualTo(.9).Within(1e-9));
            Assert.That(PointReactionPose.End(1.6,Inf),Is.LessThanOrEqualTo(1.6-PointReactionPose.NeutralBeforeServe));
        }
        [Test] public void End_NeverLeavesLessThanTheNeutralMarginBeforeTheServe()
        {
            Assert.That(PointReactionPose.End(.6,Inf),Is.EqualTo(.5).Within(1e-9));
            Assert.That(PointReactionPose.End(.45,Inf),Is.EqualTo(.35).Within(1e-9));
        }
        [Test] public void End_NeverLasts_MoreThanTheCapOfTheWindow()
        {
            foreach(var pause in new[]{.6,1.6,2.5,3,10})
                Assert.That(PointReactionPose.End(pause,Inf)-PointReactionPose.Start(pause),Is.LessThanOrEqualTo(PointReactionPose.MaxSeconds+1e-9),"pause "+pause);
        }
        [Test] public void Plays_DefaultPauses_AllThree()
        {
            Assert.That(PointReactionPose.Plays(2.5,Ritual(2.5)),Is.True);
            Assert.That(PointReactionPose.Plays(3,Inf),Is.True);
            Assert.That(PointReactionPose.Plays(1.6,Inf),Is.True);
        }
        [Test] public void Plays_Omitted_WhenTheWindowIsShorterThanTheMinimum()
        {
            Assert.That(PointReactionPose.Plays(.45,Inf),Is.False,"0.1 to 0.35 s is a jerk, not a pose");
            Assert.That(PointReactionPose.Plays(.6,Inf),Is.True);
            Assert.That(PointReactionPose.Plays(1.6,Ritual(1.6)),Is.False,"a ritual that starts at 0.25 s leaves no room");
        }

        // ---- the envelope ----
        [Test] public void Envelope_IsZero_OutsideTheWindow_AndAtItsEdges()
        {
            double f=.1,e=.9;
            Assert.That(PointReactionPose.Envelope(0,f,e),Is.EqualTo(0f));
            Assert.That(PointReactionPose.Envelope(f-.001,f,e),Is.EqualTo(0f));
            Assert.That(PointReactionPose.Envelope(f,f,e),Is.EqualTo(0f).Within(1e-6f));
            Assert.That(PointReactionPose.Envelope(e,f,e),Is.EqualTo(0f).Within(1e-6f));
            Assert.That(PointReactionPose.Envelope(e+.001,f,e),Is.EqualTo(0f));
            Assert.That(PointReactionPose.Envelope(5,f,e),Is.EqualTo(0f));
        }
        [Test] public void Envelope_HoldsAtOne_InTheMiddle_AndNeverExceedsIt()
        {
            double f=.1,e=.9;
            Assert.That(PointReactionPose.Envelope(.5,f,e),Is.GreaterThanOrEqualTo(.99f));
            for(double t=0;t<1.2;t+=.005)Assert.That(PointReactionPose.Envelope(t,f,e),Is.InRange(0f,1f),"t="+t);
        }
        [Test] public void Envelope_RisesInsideTheRamp_AndFallsInsideTheLastRamp()
        {
            double f=.1,e=.9;
            float a=PointReactionPose.Envelope(f+.05,f,e),b=PointReactionPose.Envelope(f+.1,f,e),c=PointReactionPose.Envelope(f+PointReactionPose.RiseSeconds,f,e);
            Assert.That(a,Is.GreaterThan(0f));Assert.That(b,Is.GreaterThan(a));Assert.That(c,Is.GreaterThanOrEqualTo(.99f),"full at the end of the rise");
            float d=PointReactionPose.Envelope(e-.05,f,e),g=PointReactionPose.Envelope(e-PointReactionPose.FallSeconds,f,e);
            Assert.That(g,Is.GreaterThanOrEqualTo(.99f),"still full where the fall begins");Assert.That(d,Is.GreaterThan(0f).And.LessThan(g));
        }
        [Test] public void Envelope_ShortWindow_ReachesOne_WithoutOverlappingRamps()
        {
            double f=.1,e=.5;
            float peak=0;for(double t=f;t<=e;t+=.002)peak=System.Math.Max(peak,PointReactionPose.Envelope(t,f,e));
            Assert.That(peak,Is.GreaterThanOrEqualTo(.99f));Assert.That(PointReactionPose.Envelope(e,f,e),Is.EqualTo(0f).Within(1e-6f));
        }
    }
}
