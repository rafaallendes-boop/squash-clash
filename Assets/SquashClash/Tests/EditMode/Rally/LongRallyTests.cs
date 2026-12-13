using NUnit.Framework;
using SquashClash.Core.Rally;
namespace SquashClash.Core.Tests.Rally
{
    // Spec 2026-12-10-aplauso-rally-largo, criterion (a): the long-rally cut is the PO's literal «12 golpes», counted as PointRules.Shots
    // (legal racket contacts of both players, the serve not included), and only a point with a winner is a closed rally.
    public sealed class LongRallyTests
    {
        [Test] public void IsLong_FromTwelveShots_ForEitherWinner()
        {
            Assert.That(LongRally.ApplauseShots,Is.EqualTo(12),"the PO's literal cut");
            foreach(var winner in new[]{PlayerId.Human,PlayerId.Rival})
            {
                Assert.That(LongRally.IsLong(winner,11),Is.False,winner+": 11 strokes is not long");
                Assert.That(LongRally.IsLong(winner,12),Is.True,winner+": 12 strokes is long");
                Assert.That(LongRally.IsLong(winner,13),Is.True,winner+": 13 strokes is long");
                Assert.That(LongRally.IsLong(winner,200),Is.True,winner+": 200 strokes is long");
            }
        }
        [Test] public void IsNotLong_UnderTwelve_OrWithoutAWinner()
        {
            foreach(var winner in new[]{PlayerId.Human,PlayerId.Rival})
            {
                for(int shots=0;shots<12;shots++)Assert.That(LongRally.IsLong(winner,shots),Is.False,winner+" with "+shots+" strokes");
                // Control: the same winner one stroke later gives a long result, so the zeros above are the threshold and not a rule that never fires.
                Assert.That(LongRally.IsLong(winner,12),Is.True,winner+" with 12 strokes (control)");
            }
            Assert.That(LongRally.IsLong(null,12),Is.False,"no winner («Sin punto»), 12 strokes");
            Assert.That(LongRally.IsLong(null,200),Is.False,"no winner (the 200-stroke cap), 200 strokes");
            Assert.That(LongRally.IsLong(null,0),Is.False,"no winner, no strokes");
        }
    }
}
