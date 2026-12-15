using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using UnityEngine;

namespace SquashClash.Experiments.EditMode
{
    // Y2 (14 dic): effect of the deep defensive lob (#188) and of the follow of a deep opponent (#189) on a human who keeps hitting the deep
    // drive. Replaces the .NET harness numbers of the two PRs with a Unity run. Explicit, outside regression and AutoQA. The human plays, with
    // probability P, the straight or cross mid strong drive whose own forecast bounces deepest (else the newcomer's menu), with the given
    // release sigma. Three conditions on the same code: main parity (lob and follow off), lob only (#188), stack (#188 + #189).
    // Reports the human's point share, 100 matches per cell, Medium and Easy (and Hard to confirm it does not move).
    public sealed class DeepDriveEffectExperiment
    {
        private static readonly CultureInfo C=CultureInfo.InvariantCulture;
        private static readonly UTF8Encoding Utf8=new UTF8Encoding(false);
        private sealed class DeepDriver:IRallyBrain
        {
            private readonly RallyContext context;private readonly RallyRng random;private readonly double p,sigma;
            private readonly RivalStylesBaselineExperiment.NewcomerBot fallback;
            public DeepDriver(RallyContext context,double p,double sigmaMs,long seed){this.context=context;this.p=p;sigma=sigmaMs;random=new RallyRng(seed);fallback=new RivalStylesBaselineExperiment.NewcomerBot(context,sigmaMs,seed+7);}
            public int PerceptionSteps=>0;
            public Vector2 StanceNoise()=>Vector2.zero;
            public AiShot Decide(in AiObservation observation,in ReceptionPlan own)
            {
                if(!own.Reachable||!own.Contact.Exists||own.Contact.TStarStep<0)return default;
                if(random.NextDouble()>=p)return fallback.Decide(observation,own);
                double delta=random.NextGaussian(sigma);
                var options=ShotOptions.Build(context,own.Contact.PStar);
                bool found=false;ShotOption best=default;float bestZ=float.NegativeInfinity;
                foreach(var o in options)
                {
                    if(o.Line!=ShotLine.Straight&&o.Line!=ShotLine.Cross)continue;
                    if(o.Height!=ShotHeight.Mid||o.Power!=ShotPower.Strong)continue;
                    var f=RallyContact.Forecast(context,own.Contact.PStar,o.Aim,o.P);
                    if(f.Good&&f.FirstBounce.z>bestZ){bestZ=f.FirstBounce.z;best=o;found=true;}
                }
                if(!found)return fallback.Decide(observation,own);
                return new AiShot(true,best,best.Aim,best.P,delta,false);
            }
        }
        [Test,Explicit,Category("Experiments"),Timeout(14400000)]
        public void MeasureDeepDriveEffect()
        {
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            var preset=PresetCodec.LoadDefault(File.ReadAllText(Path.Combine(Application.dataPath,"SquashClash/Runtime/Resources/DefaultPreset.json")));
            Assert.That(preset.Hash,Is.EqualTo("207da8f2c636"));
            var factory=new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold);
            string dir=Path.Combine(root,"Logs/experiments/deep-drive-effect/"+(Environment.GetEnvironmentVariable("SC_DD_RUN")??"run"));
            Assert.That(Directory.Exists(dir),Is.False,"Never overwrite evidence.");Directory.CreateDirectory(dir);
            var conditions=new[]{("main-parity",new RallyParams{DefenseDeepLob=0,RivalFollowGain=0}),("lob-only",new RallyParams{RivalFollowGain=0}),("stack",new RallyParams())};
            var variants=new[]{("P1",1.0,30.0),("P085",.85,30.0),("sigma110",1.0,110.0)};
            using(var w=new StreamWriter(Path.Combine(dir,"cells.tsv"),false,Utf8))
            {
                w.WriteLine("hash\\tcondition\\tlevel\\tstyle\\tvariant\\tpoints\\thuman\\tshare\\tfaults".Replace("\\t","\t"));
                foreach(var level in new[]{AiLevel.Medium,AiLevel.Easy,AiLevel.Hard})
                foreach(var style in new[]{RivalStyleId.Fondista,RivalStyleId.Definidor,RivalStyleId.Completo})
                foreach(var (vname,pp,sig) in variants)
                foreach(var (cname,prm) in conditions)
                {
                    var ctx=new RallyContext(EffectiveConfig.From(preset),prm,factory);
                    int points=0,human=0,faults=0;long seeds=20261301+1000*(int)style;
                    for(int i=0;i<100;i++)
                    {
                        using(var sim=new RallySim(ctx,new DeepDriver(ctx,pp,sig,seeds+2*i),RivalAi.For(ctx,level,style,seeds+1+2*i)))
                        {
                            var score=new MatchScore(7,2,i%2==0?PlayerId.Human:PlayerId.Rival);int replays=0;
                            while(!score.Finished)
                            {
                                var o=sim.PlayPoint(score.Server,score.Box);faults+=o.SystemFaults;
                                if(o.Winner.HasValue){score.PointWon(o.Winner.Value);points++;if(o.Winner==PlayerId.Human)human++;}
                                else if(++replays>50)break;
                            }
                        }
                    }
                    w.WriteLine(string.Join("\t",new[]{ctx.Params.Hash,cname,level.ToString(),style.ToString(),vname,points.ToString(C),human.ToString(C),(points==0?0:human/(double)points).ToString("R",C),faults.ToString(C)}));w.Flush();
                }
            }
        }
    }
}
