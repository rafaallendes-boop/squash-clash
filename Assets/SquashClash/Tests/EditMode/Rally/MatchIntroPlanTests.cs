using NUnit.Framework;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    // Match intro (spec docs/superpowers/specs/2026-12-21-match-intro-vs-psa.md §6): which starts show the «VS» screen.
    // Rematch, «Continuar», tutorial, drills and DEV starts never ask the plan, so they have no row here (they are PlayMode criteria).
    public sealed class MatchIntroPlanTests
    {
        [Test]
        public void AClassicMatchHasTheClassicIntro() =>
            Assert.That(MatchIntroPlan.For(MatchIntroSource.Classic), Is.EqualTo(MatchIntroKind.Classic));

        [TestCase(3)]
        [TestCase(7)]
        [TestCase(11)]
        [TestCase(15)]
        public void CareerSubBossesHaveTheIntro(int number) =>
            Assert.That(For(number), Is.EqualTo(MatchIntroKind.MiniBoss));

        [TestCase(4)]
        [TestCase(8)]
        [TestCase(12)]
        [TestCase(16)]
        public void CareerBossesHaveTheIntro(int number) =>
            Assert.That(For(number), Is.EqualTo(MatchIntroKind.Boss));

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(9)]
        [TestCase(10)]
        [TestCase(13)]
        [TestCase(14)]
        public void TheOtherCareerStagesHaveNoIntro(int number)
        {
            Assert.That(CareerLadder.Stages[number - 1].IsBossMatch, Is.False, "precondition: a regular stage");
            Assert.That(For(number), Is.EqualTo(MatchIntroKind.None));
        }

        // P5 does not block: the spec's table says no.
        [TestCase(MatchIntroSource.Challenge)]
        [TestCase(MatchIntroSource.Daily)]
        [TestCase(MatchIntroSource.Circuit)]
        public void ChallengesAndTheDailyHaveNoIntro(MatchIntroSource source)
        {
            Assert.That(MatchIntroPlan.For(MatchIntroSource.Classic), Is.Not.EqualTo(MatchIntroKind.None), "the plan answers");
            Assert.That(MatchIntroPlan.For(source), Is.EqualTo(MatchIntroKind.None));
        }

        private static MatchIntroKind For(int number) => MatchIntroPlan.For(MatchIntroSource.Career, CareerLadder.Stages[number - 1]);
    }
}
