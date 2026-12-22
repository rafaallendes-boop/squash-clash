using NUnit.Framework;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    // Match celebration (spec 2026-12-21-match-intro-vs-psa, §9): roles, curve and when it starts, holds and cuts. Who celebrates
    // is question P3, still open, so the audience is an input. The cup's order (P4) stays with the caller's «screen clear».
    public sealed class MatchCelebrationTests
    {
        private const float Frame = 1f / 60f;

        private static MatchScore Finished(PlayerId winner)
        {
            var match = new MatchScore(1, 1, PlayerId.Human);
            match.PointWon(winner);
            return match;
        }

        // Everything in order: the frame a celebration starts in.
        private static MatchCelebrationFrame Over(MatchScore match) => new MatchCelebrationFrame
        {
            Match = match, MatchOver = true, GreetingsFinished = true, ScreenClear = true, ClockRunning = true, Focused = true, ReplayActive = false
        };

        private static void Run(MatchCelebration celebration, MatchCelebrationFrame frame, double seconds)
        {
            for (int i = 0; i < (int)System.Math.Round(seconds / Frame); i++) celebration.Update(frame, Frame);
        }

        [TestCase(PlayerId.Human, true, MatchCelebrationRole.Winner)]
        [TestCase(PlayerId.Human, false, MatchCelebrationRole.Loser)]
        [TestCase(PlayerId.Rival, true, MatchCelebrationRole.Loser)]
        [TestCase(PlayerId.Rival, false, MatchCelebrationRole.Winner)]
        public void WhenTheWinnerCelebratesEachFigureHasItsRole(PlayerId winner, bool isHuman, MatchCelebrationRole role) =>
            Assert.That(MatchCelebration.RoleFor(winner, isHuman, MatchCelebrationAudience.AnyWinner), Is.EqualTo(role));

        [Test]
        public void WhenOnlyTheHumanCelebratesADefeatHasNoRoles()
        {
            Assert.That(MatchCelebration.RoleFor(PlayerId.Human, true, MatchCelebrationAudience.HumanWinnerOnly), Is.EqualTo(MatchCelebrationRole.Winner));
            Assert.That(MatchCelebration.RoleFor(PlayerId.Human, false, MatchCelebrationAudience.HumanWinnerOnly), Is.EqualTo(MatchCelebrationRole.Loser));
            Assert.That(MatchCelebration.RoleFor(PlayerId.Rival, true, MatchCelebrationAudience.HumanWinnerOnly), Is.EqualTo(MatchCelebrationRole.None));
            Assert.That(MatchCelebration.RoleFor(PlayerId.Rival, false, MatchCelebrationAudience.HumanWinnerOnly), Is.EqualTo(MatchCelebrationRole.None));
            Assert.That(MatchCelebration.RoleFor(null, true, MatchCelebrationAudience.AnyWinner), Is.EqualTo(MatchCelebrationRole.None));
        }

        [Test]
        public void ItStartsAtZeroAfterTheGreetingAndStopsAtTwoSeconds()
        {
            var celebration = new MatchCelebration();
            var match = Finished(PlayerId.Rival);
            var greeting = Over(match); greeting.GreetingsFinished = false;
            Run(celebration, greeting, 1);
            Assert.That(celebration.Active, Is.False, "not before the greeting is over");
            celebration.Update(Over(match), Frame);
            Assert.That(celebration.Active, Is.True);
            Assert.That(celebration.Elapsed, Is.Zero);
            Assert.That(celebration.Winner, Is.EqualTo(PlayerId.Rival));
            Run(celebration, Over(match), 1);
            Assert.That(celebration.Elapsed, Is.EqualTo(1).Within(1e-4));
            Assert.That(celebration.Finished, Is.False);
            Run(celebration, Over(match), 3);
            Assert.That(celebration.Elapsed, Is.EqualTo(2.0));
            Assert.That(celebration.Finished, Is.True);
            Assert.That(celebration.Active, Is.True, "the last pose holds");
        }

        // §9.1: every condition is needed to start.
        [TestCase("no match")]
        [TestCase("not match over")]
        [TestCase("unfinished match")]
        [TestCase("greeting running")]
        [TestCase("a screen on top")]
        [TestCase("clock stopped")]
        [TestCase("in the background")]
        [TestCase("watching the replay")]
        public void ItDoesNotStartWithout(string missing)
        {
            var celebration = new MatchCelebration();
            var frame = Over(Finished(PlayerId.Human));
            var broken = frame;
            switch (missing)
            {
                case "no match": broken.Match = null; break;
                case "not match over": broken.MatchOver = false; break;
                case "unfinished match": broken.Match = new MatchScore(7, 2, PlayerId.Human); break;
                case "greeting running": broken.GreetingsFinished = false; break;
                case "a screen on top": broken.ScreenClear = false; break;
                case "clock stopped": broken.ClockRunning = false; break;
                case "in the background": broken.Focused = false; break;
                case "watching the replay": broken.ReplayActive = true; break;
            }
            Run(celebration, broken, 1);
            Assert.That(celebration.Active, Is.False);
            celebration.Update(frame, Frame);
            Assert.That(celebration.Active, Is.True, "with it, it starts");
        }

        // §9.4: it stops with the clock and goes on from where it was, even if the first frame back is long.
        [TestCase("a screen on top")]
        [TestCase("clock stopped")]
        [TestCase("in the background")]
        [TestCase("watching the replay")]
        public void ItHoldsAndThenGoesOn(string hold)
        {
            var celebration = new MatchCelebration();
            var frame = Over(Finished(PlayerId.Human));
            Run(celebration, frame, .5);
            double before = celebration.Elapsed;
            var held = frame;
            switch (hold)
            {
                case "a screen on top": held.ScreenClear = false; break;
                case "clock stopped": held.ClockRunning = false; break;
                case "in the background": held.Focused = false; break;
                case "watching the replay": held.ReplayActive = true; break;
            }
            Run(celebration, held, 5);
            Assert.That(before, Is.GreaterThan(.4), "precondition");
            Assert.That(celebration.Active, Is.True);
            Assert.That(celebration.Elapsed, Is.EqualTo(before));
            celebration.Update(frame, 5);
            Assert.That(celebration.Elapsed, Is.EqualTo(before), "the time away does not count");
            celebration.Update(frame, Frame);
            Assert.That(celebration.Elapsed, Is.EqualTo(before + Frame).Within(1e-6));
        }

        // §9.3: rematch, «Volver al inicio» and «Siguiente etapa» all leave the finished match.
        [Test]
        public void ItCutsWhenTheFinishedMatchIsLeftAndPlaysOncePerMatch()
        {
            var celebration = new MatchCelebration();
            var first = Finished(PlayerId.Human);
            Run(celebration, Over(first), .5);
            Assert.That(celebration.Active, Is.True, "precondition");
            var left = Over(first); left.MatchOver = false;
            celebration.Update(left, Frame);
            Assert.That(celebration.Active, Is.False, "cut in that frame");
            Assert.That(celebration.Elapsed, Is.Zero);
            Assert.That(celebration.Winner, Is.Null);
            Run(celebration, Over(first), 1);
            Assert.That(celebration.Active, Is.False, "once per match");
            var second = Finished(PlayerId.Rival);
            celebration.Update(Over(second), Frame);
            Assert.That(celebration.Active, Is.True, "the rematch gets its own");
            Assert.That(celebration.Elapsed, Is.Zero);
            Assert.That(celebration.Winner, Is.EqualTo(PlayerId.Rival));
        }

        [Test]
        public void TheWinnerTurnsRaisesHoldsAndLowers()
        {
            Assert.That(MatchCelebration.GalleryTurn(0), Is.Zero);
            Assert.That(MatchCelebration.GalleryTurn(.2), Is.InRange(.01f, .99f));
            Assert.That(MatchCelebration.GalleryTurn(.35), Is.EqualTo(1f));
            Assert.That(MatchCelebration.GalleryTurn(2), Is.EqualTo(1f), "it stays facing the gallery");
            Assert.That(MatchCelebration.Raise(.35), Is.Zero);
            Assert.That(MatchCelebration.Raise(.47), Is.InRange(.01f, .99f));
            Assert.That(MatchCelebration.Raise(.60), Is.EqualTo(1f));
            Assert.That(MatchCelebration.Raise(1.60), Is.EqualTo(1f));
            Assert.That(MatchCelebration.Raise(1.80), Is.InRange(.01f, .99f));
            Assert.That(MatchCelebration.Raise(2.00), Is.Zero);
        }

        [Test]
        public void TheLoserPatsTheStringsThreeTimesAndLowersTheRacket()
        {
            Assert.That(MatchCelebration.RacketPresent(.35), Is.Zero);
            Assert.That(MatchCelebration.RacketPresent(.45), Is.EqualTo(1f));
            Assert.That(MatchCelebration.RacketPresent(.60), Is.EqualTo(1f));
            Assert.That(MatchCelebration.RacketPresent(1.10), Is.InRange(.01f, .99f));
            Assert.That(MatchCelebration.RacketPresent(1.60), Is.Zero);
            Assert.That(MatchCelebration.RacketPresent(2.00), Is.Zero, "still");

            Assert.That(MatchCelebration.Clap(.34), Is.Zero);
            Assert.That(MatchCelebration.Clap(.61), Is.Zero);
            int pats = 0; bool down = true;
            for (double t = .35; t <= .60; t += .001)
            {
                float value = MatchCelebration.Clap(t);
                Assert.That(value, Is.InRange(0f, 1f));
                if (down && value > .9f) { pats++; down = false; }
                else if (value < .1f) down = true;
            }
            Assert.That(pats, Is.EqualTo(3));
        }
    }
}
