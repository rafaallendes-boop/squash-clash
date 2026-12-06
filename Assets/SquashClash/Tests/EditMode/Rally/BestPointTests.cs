using System;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Rally;
namespace SquashClash.Core.Tests.Rally
{
    // Best point of the match (spec 2026-12-04-repeticion-mejor-punto, §3 and §8). Pure tally fed like StrokeOfTheMatch.
    public sealed class BestPointTests
    {
        private struct P
        {
            public bool Won;public int Shots,Perfects,Volleys;public bool BoastEnd;
            public P(bool won,int shots,int perfects=0,int volleys=0,bool boastEnd=false){Won=won;Shots=shots;Perfects=perfects;Volleys=volleys;BoastEnd=boastEnd;}
        }
        // Feeds one point; returns what OnPointEnded answered.
        private static bool Feed(BestPoint bp,P p)
        {
            for(int i=0;i<p.Perfects;i++)bp.OnStroke(true,true,false,false);
            for(int i=0;i<p.Volleys;i++)bp.OnStroke(true,false,true,false);
            if(p.BoastEnd)bp.OnStroke(true,false,false,true);
            return bp.OnPointEnded(p.Won,p.Shots);
        }
        private static BestPoint Run(params P[] points){var bp=new BestPoint();foreach(var p in points)Feed(bp,p);return bp;}

        [Test] public void NoPoints_HasNoSelection()
        {
            var bp=new BestPoint();
            Assert.That(bp.HasSelection,Is.False);Assert.That(bp.PointNumber,Is.EqualTo(0));
        }

        // Each case: the points fed, the expected 1-based point, the expected kind.
        private static IEnumerable<(string name,P[] pts,int number,BestPointKind kind)> Cases()
        {
            yield return ("single human win",new[]{new P(true,5)},1,BestPointKind.HumanWon);
            yield return ("perfects beat boast, volleys and shots",new[]{new P(true,30,1,9,true),new P(true,3,2)},2,BestPointKind.HumanWon);
            yield return ("more perfects on the earlier point win",new[]{new P(true,3,3),new P(true,30,2,9,true)},1,BestPointKind.HumanWon);
            yield return ("boast winner beats volleys and shots at equal perfects",new[]{new P(true,30,1,9),new P(true,4,1,0,true)},2,BestPointKind.HumanWon);
            yield return ("boast winner on the earlier point holds",new[]{new P(true,4,1,0,true),new P(true,30,1,9)},1,BestPointKind.HumanWon);
            yield return ("volleys beat shots at equal perfects and boast",new[]{new P(true,30,0,1),new P(true,5,0,2)},2,BestPointKind.HumanWon);
            yield return ("more volleys on the earlier point hold",new[]{new P(true,5,0,2),new P(true,30,0,1)},1,BestPointKind.HumanWon);
            yield return ("shots decide when the rest ties",new[]{new P(true,12),new P(true,8)},1,BestPointKind.HumanWon);
            yield return ("more shots on the later point win",new[]{new P(true,8),new P(true,12)},2,BestPointKind.HumanWon);
            yield return ("full tie: the later point wins",new[]{new P(true,7,1,2,true),new P(true,7,1,2,true)},2,BestPointKind.HumanWon);
            yield return ("full tie among three: the last one",new[]{new P(true,7),new P(true,7),new P(true,7)},3,BestPointKind.HumanWon);
            yield return ("a lost long point never beats a short human win",new[]{new P(true,2),new P(false,60,5,5)},1,BestPointKind.HumanWon);
            yield return ("a lost point never beats a human win before or after",new[]{new P(false,60),new P(true,2),new P(false,70)},2,BestPointKind.HumanWon);
            yield return ("fallback: longest rally of a match without human wins",new[]{new P(false,6),new P(false,14),new P(false,9)},2,BestPointKind.LongestRally);
            yield return ("fallback tie: the later point",new[]{new P(false,10),new P(false,10),new P(false,4)},2,BestPointKind.LongestRally);
            yield return ("fallback ignores perfects and volleys",new[]{new P(false,6,9,9),new P(false,7)},2,BestPointKind.LongestRally);
            yield return ("first human win replaces the fallback even if shorter",new[]{new P(false,40),new P(true,2)},2,BestPointKind.HumanWon);
            yield return ("fallback never comes back after a human win",new[]{new P(false,40),new P(true,2),new P(false,90)},2,BestPointKind.HumanWon);
        }
        [Test] public void LexicographicOrder_Table()
        {
            foreach(var c in Cases())
            {
                var bp=Run(c.pts);
                Assert.That(bp.HasSelection,Is.True,c.name);
                Assert.That(bp.PointNumber,Is.EqualTo(c.number),c.name);
                Assert.That(bp.Kind,Is.EqualTo(c.kind),c.name);
            }
        }
        [Test] public void Selection_ExposesTheCountsOfThePoint()
        {
            var bp=Run(new P(true,9,2,3,true),new P(true,50));
            Assert.That(bp.PointNumber,Is.EqualTo(1));
            Assert.That(bp.Perfects,Is.EqualTo(2));Assert.That(bp.Volleys,Is.EqualTo(3));
            Assert.That(bp.BoastWinner,Is.True);Assert.That(bp.Shots,Is.EqualTo(9));
        }
        [Test] public void Fallback_ExposesTheShotsOfTheLongestRally()
        {
            var bp=Run(new P(false,6),new P(false,14,0,1));
            Assert.That(bp.Kind,Is.EqualTo(BestPointKind.LongestRally));
            Assert.That(bp.PointNumber,Is.EqualTo(2));Assert.That(bp.Shots,Is.EqualTo(14));
        }

        [Test] public void OnPointEnded_ReturnsTrueOnlyWhenThePointBecomesTheSelection()
        {
            var bp=new BestPoint();
            Assert.That(Feed(bp,new P(false,6)),Is.True,"first point seeds the fallback");
            Assert.That(Feed(bp,new P(false,5)),Is.False,"shorter lost point");
            Assert.That(Feed(bp,new P(false,6)),Is.True,"lost tie goes to the later point");
            Assert.That(Feed(bp,new P(true,2)),Is.True,"first human win replaces the fallback");
            Assert.That(Feed(bp,new P(false,80)),Is.False,"fallback never again");
            Assert.That(Feed(bp,new P(true,2)),Is.True,"human tie goes to the later point");
            Assert.That(Feed(bp,new P(true,1)),Is.False,"worse human win");
            Assert.That(Feed(bp,new P(true,1,1)),Is.True,"better human win");
        }

        [Test] public void Strokes_CountOnlyWhenApplied()
        {
            var bp=new BestPoint();
            bp.OnStroke(false,true,true,true);bp.OnStroke(false,true,false,false);
            bp.OnPointEnded(true,3);
            Assert.That(bp.Perfects,Is.EqualTo(0));Assert.That(bp.Volleys,Is.EqualTo(0));Assert.That(bp.BoastWinner,Is.False);
        }
        [Test] public void BoastWinner_NeedsAWonPointWhoseLastAppliedStrokeWasABoast()
        {
            var bp=new BestPoint();
            bp.OnStroke(true,false,false,true);bp.OnPointEnded(true,3);
            Assert.That(bp.BoastWinner,Is.True,"won, last applied stroke a boast");

            bp=new BestPoint();
            bp.OnStroke(true,false,false,true);bp.OnPointEnded(false,3);
            Assert.That(bp.BoastWinner,Is.False,"lost point");

            bp=new BestPoint();
            bp.OnStroke(true,false,false,true);bp.OnStroke(true,false,false,false);bp.OnPointEnded(true,3);
            Assert.That(bp.BoastWinner,Is.False,"a later applied stroke is not a boast");

            bp=new BestPoint();
            bp.OnStroke(true,false,false,true);bp.OnStroke(false,false,false,false);bp.OnPointEnded(true,3);
            Assert.That(bp.BoastWinner,Is.False,"an unapplied stroke leaves nothing pending");

            bp=new BestPoint();
            bp.OnStroke(true,false,false,false);bp.OnStroke(true,false,false,true);bp.OnPointEnded(true,3);
            Assert.That(bp.BoastWinner,Is.True,"a boast after other strokes");
        }
        [Test] public void PointCounters_StartFromZeroEachPoint()
        {
            var bp=new BestPoint();
            bp.OnStroke(true,true,true,true);bp.OnPointEnded(false,4);
            bp.OnPointEnded(true,2);
            Assert.That(bp.PointNumber,Is.EqualTo(2));
            Assert.That(bp.Perfects,Is.EqualTo(0));Assert.That(bp.Volleys,Is.EqualTo(0));Assert.That(bp.BoastWinner,Is.False);
        }

        [Test] public void Reset_ClearsSelectionCountersAndPointNumbering()
        {
            var bp=Run(new P(true,9,2,3,true));
            bp.OnStroke(true,true,true,true); // half-fed point
            bp.Reset();
            Assert.That(bp.HasSelection,Is.False);Assert.That(bp.PointNumber,Is.EqualTo(0));
            Assert.That(bp.Perfects,Is.EqualTo(0));Assert.That(bp.Volleys,Is.EqualTo(0));
            Assert.That(bp.BoastWinner,Is.False);Assert.That(bp.Shots,Is.EqualTo(0));
            Assert.That(Feed(bp,new P(false,3)),Is.True);
            Assert.That(bp.PointNumber,Is.EqualTo(1),"numbering restarts");
            Assert.That(bp.Kind,Is.EqualTo(BestPointKind.LongestRally),"human-won memory is cleared");
            Assert.That(bp.Perfects,Is.EqualTo(0),"the half-fed stroke did not leak into the new match");
        }

        // The selection is always the point that just ended or the previous selection: two buffers are enough in PR 3.
        [Test] public void Selection_IsAlwaysTheLastPointOrThePreviousSelection_AndMatchesABruteForceOracle()
        {
            var rng=new Random(1234);
            for(int match=0;match<300;match++)
            {
                var bp=new BestPoint();
                var pts=new List<P>();
                int n=1+rng.Next(12);
                for(int k=1;k<=n;k++)
                {
                    var p=new P(rng.Next(3)>0,1+rng.Next(6),rng.Next(3)==0?rng.Next(3):0,rng.Next(3)==0?rng.Next(3):0,rng.Next(4)==0);
                    pts.Add(p);
                    int before=bp.HasSelection?bp.PointNumber:0;
                    bool became=Feed(bp,p);
                    Assert.That(bp.HasSelection,Is.True);
                    if(became)Assert.That(bp.PointNumber,Is.EqualTo(k),"became the selection: it is the point that just ended");
                    else Assert.That(bp.PointNumber,Is.EqualTo(before),"kept: it is the previous selection");
                    Assert.That(bp.PointNumber==k||bp.PointNumber==before,Is.True);
                }
                int expected=Oracle(pts,out var kind);
                Assert.That(bp.PointNumber,Is.EqualTo(expected),"match "+match);
                Assert.That(bp.Kind,Is.EqualTo(kind),"match "+match);
            }
        }
        // Whole-match recomputation. A point is a boast winner only when it was won and ended on a boast.
        private static int Oracle(List<P> pts,out BestPointKind kind)
        {
            int best=-1;
            for(int i=0;i<pts.Count;i++)
            {
                if(!pts[i].Won)continue;
                if(best<0||Key(pts[i]).CompareTo(Key(pts[best]))>=0)best=i;
            }
            if(best>=0){kind=BestPointKind.HumanWon;return best+1;}
            for(int i=0;i<pts.Count;i++)if(best<0||pts[i].Shots>=pts[best].Shots)best=i;
            kind=BestPointKind.LongestRally;return best+1;
        }
        private static (int,int,int,int) Key(P p)=>(p.Perfects,p.BoastEnd?1:0,p.Volleys,p.Shots);
    }
}
