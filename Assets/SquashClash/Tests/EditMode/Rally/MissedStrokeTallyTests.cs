using System;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;

namespace SquashClash.Core.Tests.Rally
{
    public sealed class MissedStrokeTallyTests
    {
        private object tally;

        [SetUp]
        public void SetUp()
        {
            // The RED can reach an assertion before the new Core type exists.
            var type = typeof(MatchScore).Assembly.GetType("SquashClash.Core.Rally.MissedStrokeTally");
            Assert.That(type, Is.Not.Null, "the match needs a pure tally of missed strokes");
            tally = Activator.CreateInstance(type);
        }

        private void Call(string method, params object[] args) => tally.GetType().GetMethod(method).Invoke(tally, args);
        private T Read<T>(string property) => (T)tally.GetType().GetProperty(property).GetValue(tally);
        private void Begin(PlayerId server = PlayerId.Human) => Call("BeginPoint", server, 0);

        private void Attempt(ShotResult result, Opportunity opportunity = Opportunity.Bounce, long launch = 1,
            bool chosen = false, bool boast = false, FailKind fail = FailKind.Air)
        {
            var record = new ShotRecord
            {
                LaunchId = launch,
                Result = result.ToString(),
                Applied = result == ShotResult.Valid || result == ShotResult.Perfect,
                Fail = fail.ToString()
            };
            Call("Record", record, opportunity, chosen, boast);
        }

        private void End(PointEndCause cause = PointEndCause.DoubleBounce, ReceptionResult? reception = ReceptionResult.NoSwing,
            long launch = 1, int shots = 1, int faults = 0, PlayerId winner = PlayerId.Rival)
        {
            Call("EndPoint", winner, cause, shots, reception, launch, faults);
        }

        private void Losses(int volley = 0, int bounce = 0, int boast = 0, int serve = 0, int receive = 0, int unattributed = 0)
        {
            Assert.That(new[] { Read<int>("VolleyLosses"), Read<int>("BounceLosses"), Read<int>("BoastLosses"),
                Read<int>("ServeLosses"), Read<int>("ReceptionLosses"), Read<int>("UnattributedLosses") },
                Is.EqualTo(new[] { volley, bounce, boast, serve, receive, unattributed }));
        }

        [TestCase(FailKind.Air, ReceptionResult.Air)]
        [TestCase(FailKind.Late, ReceptionResult.Late)]
        public void FailedVolleyOrder(FailKind fail, ReceptionResult reception)
        {
            Begin();
            Attempt(ShotResult.Failed, Opportunity.Volley, fail: fail);
            End(reception: reception);
            Losses(volley: 1);
        }

        [TestCase(PointEndCause.Tin)]
        [TestCase(PointEndCause.Out)]
        [TestCase(PointEndCause.NotUp)]
        public void AppliedVolleyThatLosesThePoint(PointEndCause cause)
        {
            Begin();
            Attempt(ShotResult.Valid, Opportunity.Volley);
            End(cause, null);
            Losses(volley: 1);
        }

        [Test]
        public void VolleyTakesPriorityOverBoast()
        {
            Begin();
            Attempt(ShotResult.Valid, Opportunity.Volley, boast: true);
            End(PointEndCause.Tin, null);
            Begin();
            Attempt(ShotResult.Valid, Opportunity.Bounce, boast: true);
            End(PointEndCause.Out, null);
            Losses(volley: 1, boast: 1);
            Assert.That(Read<int>("BounceAttempts"), Is.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void EarlierVolleyCannotClassifyFinalFlight(bool terminalBounceAttempt)
        {
            Begin();
            Attempt(ShotResult.Valid, Opportunity.Volley);
            if (terminalBounceAttempt)
                Attempt(ShotResult.Failed, launch: 2);
            End(launch: 2);
            Losses(bounce: 1);
            Assert.That(Read<int>("VolleyAttempts"), Is.EqualTo(1));
            Assert.That(Read<int>("BounceAttempts"), Is.EqualTo(terminalBounceAttempt ? 1 : 0));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void NoOrderCountsAsVolleyOnlyIfChosen(bool chosen)
        {
            Begin();
            Attempt(ShotResult.NoOrder, chosen: chosen);
            End();
            Losses(volley: chosen ? 1 : 0, bounce: chosen ? 0 : 1);
        }

        [Test]
        public void UnreachableBounceOrderAndUnreachableWithoutAnOrder()
        {
            Begin();
            Attempt(ShotResult.Unreachable);
            End(reception: ReceptionResult.Unreachable);
            Begin();
            Attempt(ShotResult.Unreachable, fail: FailKind.None);
            End(reception: ReceptionResult.Unreachable);
            Losses(bounce: 2);
        }

        [Test]
        public void DefensiveUnreachableVolley()
        {
            Begin();
            Attempt(ShotResult.Unreachable, Opportunity.Volley);
            End(reception: ReceptionResult.Unreachable);
            Losses(volley: 1);
        }

        [Test]
        public void FailedOwnServeHasNoAttempt()
        {
            Begin();
            End(PointEndCause.ServiceFault, null, shots: 0);
            Losses(serve: 1);
            Assert.That(Read<int>("TotalAttempts"), Is.Zero);
        }

        [TestCase(ShotResult.NoOrder, Opportunity.Bounce, true, ReceptionResult.NoSwing)]
        [TestCase(ShotResult.Failed, Opportunity.Volley, false, ReceptionResult.Air)]
        [TestCase(ShotResult.Failed, Opportunity.Bounce, false, ReceptionResult.Late)]
        [TestCase(ShotResult.NoOrder, Opportunity.Bounce, false, ReceptionResult.NoSwing)]
        [TestCase(ShotResult.Unreachable, Opportunity.Bounce, false, ReceptionResult.Unreachable)]
        [TestCase(ShotResult.NotEvaluable, Opportunity.Bounce, false, ReceptionResult.NotEvaluable)]
        public void UnreturnedServeTakesPriority(ShotResult result, Opportunity opportunity, bool chosen, ReceptionResult reception)
        {
            Begin(PlayerId.Rival);
            Attempt(result, opportunity, chosen: chosen);
            End(reception: reception, shots: 0);
            Losses(receive: 1);
            Assert.That(Read<int>("ExcludedAttempts"), Is.EqualTo(1));
        }

        [Test]
        public void VolleyIntoTheTinAfterReturningTheServe()
        {
            Begin(PlayerId.Rival);
            Attempt(ShotResult.Perfect, Opportunity.Volley);
            End(PointEndCause.Tin, null, shots: 1);
            Losses(volley: 1);
        }

        [Test]
        public void MixedPointsAndAttemptsAreAccountedForOnce()
        {
            Begin();
            Attempt(ShotResult.Valid, Opportunity.Volley, boast: true);
            Attempt(ShotResult.Failed, Opportunity.Bounce, launch: 2);
            End(launch: 2);

            Begin();
            Attempt(ShotResult.Valid, Opportunity.Bounce, boast: true);
            End(PointEndCause.Out, null);

            Begin();
            Attempt(ShotResult.Valid, Opportunity.Volley);
            End(PointEndCause.Tin, null);

            Begin();
            End(PointEndCause.ServiceFault, null, shots: 0);

            Begin(PlayerId.Rival);
            Attempt(ShotResult.NotEvaluable);
            End(reception: ReceptionResult.NotEvaluable, shots: 0);

            Begin();
            Attempt(ShotResult.Valid, Opportunity.Volley);
            Attempt(ShotResult.NoOrder, launch: 2);
            End(launch: 2, faults: 1);

            foreach (var shots in new[] { 0, 1 })
            {
                Begin(PlayerId.Rival);
                Attempt(ShotResult.SystemFault, Opportunity.Volley);
                End(reception: ReceptionResult.SystemFault, shots: shots);
            }

            Begin();
            Attempt(ShotResult.NotEvaluable);
            End(reception: ReceptionResult.NotEvaluable);

            Begin();
            Attempt(ShotResult.Valid, Opportunity.Volley);
            End(PointEndCause.Tin, null, winner: PlayerId.Human);

            Losses(volley: 1, bounce: 1, boast: 1, serve: 1, receive: 1, unattributed: 4);
            Assert.That(Read<int>("VolleyAttempts"), Is.EqualTo(3));
            Assert.That(Read<int>("BounceAttempts"), Is.EqualTo(3));
            Assert.That(Read<int>("ExcludedAttempts"), Is.EqualTo(5));
            Assert.That(Read<int>("TotalAttempts"), Is.EqualTo(11));
        }

        [TestCase(3, 5, 4, 40, 0, true)]
        [TestCase(2, 2, 0, 40, 0, false)]
        [TestCase(3, 6, 5, 10, 0, false)]
        [TestCase(3, 10, 5, 10, 0, false)]
        [TestCase(3, 3, 0, 0, 0, true)]
        [TestCase(3, 5, 1, 20, 5, true)]
        public void CutUsesLossRates(int lostVolley, int attemptedVolley, int lostBounce, int attemptedBounce,
            int missedServes, bool expected)
        {
            PlayAttempts(Opportunity.Volley, lostVolley, attemptedVolley);
            PlayAttempts(Opportunity.Bounce, lostBounce, attemptedBounce);
            for (int i = 0; i < missedServes; i++)
            {
                Begin(PlayerId.Rival);
                Attempt(ShotResult.Failed);
                End(shots: 0);
            }
            Assert.That(Read<bool>("Qualifies"), Is.EqualTo(expected));
        }

        private void PlayAttempts(Opportunity opportunity, int lost, int attempted)
        {
            for (int i = 0; i < attempted; i++)
            {
                Begin();
                Attempt(ShotResult.Valid, opportunity, boast: opportunity == Opportunity.Bounce);
                End(PointEndCause.Tin, null, winner: i < lost ? PlayerId.Rival : PlayerId.Human);
            }
        }

        [Test]
        public void ResetDropsPreviousMatchIncludingTheOpenPoint()
        {
            PlayAttempts(Opportunity.Volley, 3, 3);
            Begin(PlayerId.Rival);
            Attempt(ShotResult.NoOrder, chosen: true);
            Call("Reset");
            Losses();
            Assert.That(Read<int>("TotalAttempts"), Is.Zero);
            Assert.That(Read<bool>("Qualifies"), Is.False);
            Begin();
            End();
            Losses(bounce: 1);
            Assert.That(Read<int>("TotalAttempts"), Is.Zero);
        }
    }
}
