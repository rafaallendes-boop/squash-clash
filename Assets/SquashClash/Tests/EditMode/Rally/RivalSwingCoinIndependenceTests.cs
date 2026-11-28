using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using UnityEngine;
namespace SquashClash.Core.Tests.Rally
{
    // [EXPERIMENTO] set25b (28 nov; local branch, never shipped): the k = 1 coins (the return of the serve) of cells that share the human's seed
    // and the serve must not be the same coin.
    public class RivalSwingCoinIndependenceTests
    {
        private static RallyContext Context()=>RallyFixtures.Context(new RallyParams{RivalSwingReadLeadMs=100,RivalSwingMisreadP=.25,RivalSwingReadLongOnly=1,RivalSwingReadMinLevel=1});
        // The IntentBot of the deep-defense experiment, reduced: one stroke intention, its own timing generator (sigma 30 ms), an optional P.
        private sealed class IntentBrain : IRallyBrain
        {
            private readonly RallyContext ctx;private readonly RallyRng random;
            private readonly ShotLine line;private readonly ShotHeight height;private readonly ShotPower power;private readonly float? pOverride;
            public IntentBrain(RallyContext ctx,long seed,ShotLine line,ShotHeight height,ShotPower power,float? p){this.ctx=ctx;random=new RallyRng(seed);this.line=line;this.height=height;this.power=power;pOverride=p;}
            public int PerceptionSteps=>0;
            public Vector2 StanceNoise()=>Vector2.zero;
            public AiShot Decide(in AiObservation o,in ReceptionPlan own)
            {
                if(!own.Reachable||!own.Contact.Exists||own.Contact.TStarStep<0)return default;
                var at=own.Contact.PStar;var options=ShotOptions.Build(ctx,at);
                options.Sort((a,b)=>Distance(a).CompareTo(Distance(b)));
                double delta=random.NextGaussian(30);
                foreach(var option in options)
                {
                    float p=option.Line==line&&pOverride.HasValue?pOverride.Value:option.P;
                    if(RallyContact.Forecast(ctx,at,option.Aim,p).Good)return new AiShot(true,option,option.Aim,p,delta,false);
                }
                return new AiShot(true,options[0],options[0].Aim,options[0].P,delta,false);
            }
            private int Distance(ShotOption o)=>(o.Line==line?0:o.Line==ShotLine.Drop||line==ShotLine.Drop?8:4)+2*Math.Abs((int)o.Height-(int)height)+(o.Power==power?0:1);
        }
        private struct Cell{public AiLevel Level;public RivalStyleId Style;public float? P;public ShotHeight Height;public ShotPower Power;}
        // The coin of the first read of match m, the rival serving the first point (the return of the serve); null when there is none.
        private static SwingReadKind? FirstReturnCoin(RallyContext c,Cell cell,int m,long seed=20261126)
        {
            using(var sim=new RallySim(c,new IntentBrain(c,seed+2*m,ShotLine.Straight,cell.Height,cell.Power,cell.P),RivalAi.For(c,cell.Level,cell.Style,seed+1+2*m)))
            {
                var score=new MatchScore(7,2,PlayerId.Rival);
                sim.PlayPoint(score.Server,score.Box);
                foreach(var r in sim.SwingReads)if(r.RivalReception==1)return r.Kind;
                return null;
            }
        }
        // Over the matches where both cells have a coin: how many are the same, and how many pairs were compared.
        private static (int same,int pairs) Agreement(RallyContext c,Cell a,Cell b,int matches)
        {
            int same=0,pairs=0;
            for(int m=0;m<matches;m++)
            {
                var x=FirstReturnCoin(c,a,m);var y=FirstReturnCoin(c,b,m);
                if(!x.HasValue||!y.HasValue)continue;
                pairs++;if(x==y)same++;
            }
            return (same,pairs);
        }
        private static Cell Drive(float? p,AiLevel level=AiLevel.Medium,RivalStyleId style=RivalStyleId.Completo)=>new Cell{Level=level,Style=style,P=p,Height=ShotHeight.Mid,Power=ShotPower.Strong};
        // Two independent coins with p = .25 and the 50/50 kind agree in .75^2+2*.125^2 = .594 of the matches; 150 matches give a sd of about .04.
        // Sharing the coin gives 1.0. The limit .75 is +3.9 sd above independence.
        private static void AssertIndependent(Cell a,Cell b,string what)
        {
            var r=Agreement(Context(),a,b,150);
            Assert.That(r.pairs,Is.GreaterThan(100),what+": matches with a k = 1 read in both cells");
            Assert.That(r.same/(double)r.pairs,Is.LessThan(.75),what+": the same k = 1 coin in "+r.same+" of "+r.pairs+" matches (independent coins agree in about 59 %)");
        }
        [Test] public void K1Coin_SameServeAndSeed_DifferentHumanStroke_IsNotTheSameCoin()=>AssertIndependent(Drive(1f),Drive(.85f),"P = 1 against P = 0,85");
        [Test] public void K1Coin_SameServeAndSeed_MediumAgainstHard_IsNotTheSameCoin()=>AssertIndependent(Drive(.85f),Drive(.85f,AiLevel.Hard),"Medium against Hard");
        [Test] public void K1Coin_SameServeAndSeed_DifferentRivalStyle_IsNotTheSameCoin()=>AssertIndependent(Drive(.85f),Drive(.85f,AiLevel.Medium,RivalStyleId.Fondista),"Completo against Fondista");
    }
}
