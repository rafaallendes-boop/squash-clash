using NUnit.Framework;
using SquashClash.Core.Rally;
namespace SquashClash.Core.Tests.Rally
{
    // Spec 2026-11-30 (marca de iguales): the game is tied with both players at target-1 or more and no point can close it.
    public sealed class MatchScoreTiedTests
    {
        // Plays human-rival by alternating points first, then the rest; the order does not change the score.
        private static MatchScore At(int human,int rival,int target=7,int margin=2)
        {
            var score=new MatchScore(target,margin,PlayerId.Human);
            int shared=System.Math.Min(human,rival);
            for(int i=0;i<shared;i++){score.PointWon(PlayerId.Human);score.PointWon(PlayerId.Rival);}
            for(int i=shared;i<human;i++)score.PointWon(PlayerId.Human);
            for(int i=shared;i<rival;i++)score.PointWon(PlayerId.Rival);
            Assert.That(score.Human,Is.EqualTo(human));Assert.That(score.Rival,Is.EqualTo(rival));
            return score;
        }
        [TestCase(6,6)][TestCase(7,7)][TestCase(8,8)][TestCase(9,9)]
        public void TiedAtTarget_True_WhenBothReachedSixAndAreTied(int human,int rival)
            =>Assert.That(At(human,rival).TiedAtTarget,Is.True,human+"-"+rival);
        [TestCase(0,0)][TestCase(3,3)][TestCase(5,5)][TestCase(5,6)][TestCase(6,5)]
        [TestCase(6,7)][TestCase(7,6)][TestCase(8,7)][TestCase(7,8)][TestCase(9,8)]
        [TestCase(9,7)][TestCase(7,9)][TestCase(6,4)][TestCase(4,6)][TestCase(7,5)]
        public void TiedAtTarget_False_OutsideThePhase(int human,int rival)
            =>Assert.That(At(human,rival).TiedAtTarget,Is.False,human+"-"+rival);
        [Test] public void TiedAtTarget_FalseOnMatchBallAndWhenFinished()
        {
            var matchBall=At(7,6);Assert.That(matchBall.MatchBall,Is.True);Assert.That(matchBall.TiedAtTarget,Is.False,"7-6");
            var finished=At(9,7);Assert.That(finished.Finished,Is.True);Assert.That(finished.TiedAtTarget,Is.False,"9-7");
        }
        [Test] public void TiedAtTarget_UsesTheMatchTargetAndMargin_NotFixedNumbers()
        {
            Assert.That(At(10,10,11,2).TiedAtTarget,Is.True,"10-10 at 11 by 2");
            Assert.That(At(11,11,11,2).TiedAtTarget,Is.True,"11-11 at 11 by 2");
            Assert.That(At(6,6,11,2).TiedAtTarget,Is.False,"6-6 at 11 by 2");
            Assert.That(At(11,10,11,2).TiedAtTarget,Is.False,"11-10 at 11 by 2 is match ball");
        }
        [Test] public void TiedAtTarget_FalseWithMarginOne_WhereTheTieAtTargetMinusOneIsMatchBall()
            =>Assert.That(At(6,6,7,1).TiedAtTarget,Is.False,"6-6 at 7 by 1: one point closes it");
        [Test] public void TiedAtTarget_DoesNotChangeTheExistingScoreState()
        {
            var s=At(6,6);var before=(s.Finished,s.MatchBall,s.Server,s.Box,s.PointsPlayed,s.Winner);
            _=s.TiedAtTarget;
            Assert.That((s.Finished,s.MatchBall,s.Server,s.Box,s.PointsPlayed,s.Winner),Is.EqualTo(before));
            Assert.That(s.Finished,Is.False);Assert.That(s.MatchBall,Is.False);
        }
    }
}
