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
    // Follow a deep opponent (review 2026-12-11-rival-alcanza): after its own deep shot the rival recovers deeper than its wait, by
    // min(RivalFollowMax, RivalFollowGain * (bounce z - RivalFollowFromZ)) m, scaled by its read of how often the opponent's rally shots
    // first bounce at or beyond RivalFollowReadZ (serves excluded). Switched off (RivalFollowGain 0, or the level gated off), it recovers
    // bit for bit like branch feat/globo-defensivo 96a64cc, whose Recovery is frozen below as the reference; the read never changes a decision.
    public sealed class RivalDeepCoverTests
    {
        private static readonly RivalStyleId[] Styles={RivalStyleId.Fondista,RivalStyleId.Definidor,RivalStyleId.Completo};
        private static readonly AiLevel[] Levels={AiLevel.Easy,AiLevel.Medium,AiLevel.Hard};
        private static RallyContext Context(Action<RallyParams> edit=null){var p=new RallyParams();edit?.Invoke(p);return RallyFixtures.Context(p);}
        private static BallState Struck(RallyContext c,Vector3 from,float wallX,float wallY,float speed)
        {
            var center=Ballistics.CenterForContact(SurfaceId.FrontWall,new Vector3(wallX,wallY,0),c.Physics.BallRadius);
            return new BallState{Position=from,Velocity=Ballistics.SolveCenterTo(from,center,speed,c.Physics.Gravity)};
        }
        // The first floor contact, as Recovery reads it.
        private static float FirstFloor(RallyContext c,in BallState b)
        {
            foreach(var x in c.Predict(b).Contacts)if(x.Surface==SurfaceId.Floor)return x.Point.z;
            return float.NaN;
        }
        // The first floor bounce after the front wall, as the read looks at it.
        private static float BounceAfterFront(RallyContext c,in BallState b)
        {
            bool front=false;
            foreach(var x in c.Predict(b).Contacts)
            {
                if(x.Persistent)continue;
                if(x.Surface==SurfaceId.FrontWall){front=true;continue;}
                if(front&&x.Surface==SurfaceId.Floor)return x.Point.z;
            }
            return float.NaN;
        }
        // Strokes from the back and the middle at the front wall, kept when the front wall comes first (both views then agree).
        private static List<(BallState ball,float z)> Strokes(RallyContext c)
        {
            var list=new List<(BallState,float)>();
            foreach(var from in new[]{new Vector3(1.2f,.7f,7.8f),new Vector3(5.2f,.9f,8.4f),new Vector3(3.2f,1f,6.5f),new Vector3(2.4f,.8f,4.2f)})
            foreach(float wallX in new[]{1.5f,3.2f,4.8f})
            foreach(float wallY in new[]{.6f,1f,1.5f,2f,2.5f,3f,3.5f,4f,4.5f})
            foreach(float speed in new[]{5f,8f,11f,14f,17f,20f})
            {
                var b=Struck(c,from,wallX,wallY,speed);float z=BounceAfterFront(c,b);
                if(!float.IsNaN(z)&&z==FirstFloor(c,b))list.Add((b,z));
            }
            return list;
        }
        // The point rules' verdict on a shot just struck (the striker's faults through its first bounce after the front wall, over the top
        // included), with that bounce's z: the reference for «a legal shot» (review of #189, item 4).
        private static PointEndCause Verdict(RallyContext c,in BallState b,out float bounceZ)
        {
            bounceZ=float.NaN;var t=c.Predict(b);var rules=new PointRules(c.Court,(float)c.Params.FootprintRadius);rules.Begin(PlayerId.Human,PlayerId.Rival);
            long overTop=long.MaxValue;foreach(var st in t.States)if(st.Position.y>c.Court.WallHeight){overTop=st.Step;break;}
            foreach(var x in t.Contacts)
            {
                if(x.Step>overTop)return PointEndCause.Out;
                rules.OnBallContact(x);
                if(rules.Closed)return rules.Cause;
                if(rules.FloorBounces==1){bounceZ=x.Point.z;return PointEndCause.None;}
            }
            return overTop<long.MaxValue?PointEndCause.Out:PointEndCause.NotUp;
        }
        // Shots that already lost the point (tin, out, or a bounce before the front wall) whose first floor contact after the front wall is
        // deep: the read must not count them.
        private static List<(BallState ball,PointEndCause cause,float z)> IllegalDeep(RallyContext c)
        {
            var list=new List<(BallState,PointEndCause,float)>();
            foreach(var from in new[]{new Vector3(1.2f,.7f,7.8f),new Vector3(5.2f,.9f,8.4f),new Vector3(3.2f,1f,6.5f),new Vector3(2.4f,1.2f,4.2f)})
            {
                foreach(float wallX in new[]{.1f,1.5f,3.2f,4.8f,6.3f})
                foreach(float wallY in new[]{.2f,.35f,4.7f,5f,5.5f})
                foreach(float speed in new[]{8f,11f,14f,17f,20f,24f})
                {
                    var b=Struck(c,from,wallX,wallY,speed);var cause=Verdict(c,b,out _);float z=BounceAfterFront(c,b);
                    if(cause!=PointEndCause.None&&!float.IsNaN(z)&&z>=c.Params.RivalFollowReadZ+.3f)list.Add((b,cause,z));
                }
                // Straight down at the floor first, then up to the front wall.
                foreach(float floorZ in new[]{2f,3f,4f})
                foreach(float speed in new[]{14f,18f,22f,26f})
                {
                    var target=new Vector3(from.x,c.Physics.BallRadius,Mathf.Min(floorZ,from.z-.5f));
                    var b=new BallState{Position=from,Velocity=Ballistics.SolveCenterTo(from,target,speed,c.Physics.Gravity)};
                    var cause=Verdict(c,b,out _);float z=BounceAfterFront(c,b);
                    if(cause!=PointEndCause.None&&!float.IsNaN(z)&&z>=c.Params.RivalFollowReadZ+.3f)list.Add((b,cause,z));
                }
            }
            return list;
        }
        private static AiObservation Received(RallyContext c,in BallState ball,int shots)
            =>new AiObservation(ball,c.WaitPosition(PlayerId.Rival),Vector2.zero,new Vector2(3.6f,5.2f),Vector2.zero,shots,0,false);
        private static AiObservation After(RallyContext c,in BallState ball)
            =>new AiObservation(ball,new Vector2(3.2f,8f),Vector2.zero,new Vector2(3,5),Vector2.zero,4,0,true);
        // The same plan shape as RivalAiTests: bounce window 100..140 with T* 120, arrival 90.
        private static ReceptionPlan OwnPlan(RallyContext c,double slack,Vector3 point)
        {
            var stance=new Vector2(point.x+(point.x<c.Court.Width*.5f?.6f:-.6f),point.z);
            var plan=new ContactPlan(true,new SimTime(100),new SimTime(140),120,point,StrokeSide.Drive,1,c.FrameAt(stance),c.Legal,c.Court);
            return new ReceptionPlan(true,stance,stance,plan,90,slack,Mathf.Clamp01((float)(slack/c.Params.SlackCapS)),"planned");
        }
        // Every field of the decision, floats by their bits, the option's zone and side-wall point included (review of #189, item 7).
        private static string Fields(in AiShot s)
            =>string.Join(" ",s.Swing,s.Option.Line,s.Option.Height,s.Option.Power,Bits(s.Option.Aim),Bits(s.Option.P),Bits(s.Option.Zone),Bits(s.Option.Side),
                Bits(s.Aim),Bits(s.P),BitConverter.DoubleToInt64Bits(s.DeltaMs).ToString("x16"),s.Defensive,s.Volley,Bits(s.Side));
        private static string Bits(float v)=>BitConverter.SingleToInt32Bits(v).ToString("x8");
        private static string Bits(Vector2 v)=>Bits(v.x)+","+Bits(v.y);
        private static string Bits(SideAim a)=>a.Exists?a.Wall+":"+Bits(a.Z)+","+Bits(a.Y):"-";
        // A volley window 60..78 with T* 70 on top of the bounce plan, as in DefenseDeepLobTests.
        private static ReceptionPlan WithVolley(RallyContext c,ReceptionPlan own,Vector3 point)
        {
            var stance=new Vector2(point.x+(point.x<c.Court.Width*.5f?.6f:-.6f),point.z);
            var v=new ContactPlan(true,new SimTime(60),new SimTime(78),70,point,StrokeSide.Drive,1,c.FrameAt(stance),c.Legal,c.Court);
            return own.WithVolley(new VolleyOpportunity(v,90,"offered"));
        }
        // Branch feat/globo-defensivo 96a64cc, RivalAi.Recovery, frozen (Wait and Style are unchanged by this feature).
        private static Vector2 BranchRecovery(RallyContext c,RivalAi ai,in AiObservation afterOwnStroke)
        {
            var wait=ai.Wait;double depth=ai.Style.CoverDepth;
            if(depth==0)return wait;
            foreach(var x in c.Predict(afterOwnStroke.Ball).Contacts)
            {
                if(x.Surface!=SurfaceId.Floor)continue;
                if(x.Point.z>=c.Params.StyleCoverBounceZ)return wait;
                float lx=Mathf.Lerp(c.T.x,x.Point.x,.3f);
                return c.ClampBody(new Vector2(lx,depth<0?c.T.y:Mathf.Min(wait.y,x.Point.z+(float)depth)));
            }
            return wait;
        }

        [Test] public void Defaults_FollowOnAtEveryLevel()
        {
            var p=new RallyParams();
            Assert.That((p.RivalFollowGain,p.RivalFollowFromZ,p.RivalFollowMax,p.RivalFollowRead,p.RivalFollowReadZ,p.RivalFollowPrior,p.RivalFollowReadFloor,p.RivalFollowEasy,p.RivalFollowHard),
                Is.EqualTo((2d,6d,1.5,.2,6.5,.6,.75,1d,1d)));
            Assert.That(typeof(RallyParams).GetFields().Where(f=>f.Name.StartsWith("RivalFollow",StringComparison.Ordinal)).Select(f=>f.Name),
                Is.EquivalentTo(new[]{"RivalFollowGain","RivalFollowFromZ","RivalFollowMax","RivalFollowRead","RivalFollowReadZ","RivalFollowPrior","RivalFollowReadFloor","RivalFollowEasy","RivalFollowHard"}),
                "the hash projections leave out every RivalFollow* field by its prefix");
            var c=Context();Assert.That(RivalAi.For(c,AiLevel.Medium,RivalStyleId.Fondista,3).OpponentRead,Is.EqualTo(.6),"a new rival starts from the prior");
        }
        // The strokes the tests use cover every recovery branch: short, mid, deep below the cap and deep at the cap.
        [Test] public void Fixture_CoversShortMidAndDeepOwnStrokes()
        {
            var c=Context();var s=Strokes(c);
            Assert.That(s.Count(x=>x.z<c.Params.StyleCoverBounceZ),Is.GreaterThan(2),"short");
            Assert.That(s.Count(x=>x.z>=c.Params.StyleCoverBounceZ&&x.z<c.Params.RivalFollowFromZ),Is.GreaterThan(2),"mid");
            Assert.That(s.Count(x=>x.z>c.Params.RivalFollowFromZ+.05&&x.z<c.Params.RivalFollowFromZ+.7),Is.GreaterThan(0),"deep below the cap");
            Assert.That(s.Count(x=>x.z>c.Params.RivalFollowFromZ+.8),Is.GreaterThan(2),"deep at the cap");
        }
        // Gain 0, or the level gated off: no read, the branch's recovery bit for bit (also with the read forced to 1), every style and cover.
        [Test] public void SwitchedOff_RecoversBitForBitLikeTheBranch_AndNeverReads()
        {
            var cases=new List<(string name,Action<RallyParams> edit,AiLevel[] levels)>
            {
                ("gain 0",p=>p.RivalFollowGain=0,Levels),
                ("easy gated",p=>p.RivalFollowEasy=0,new[]{AiLevel.Easy}),
                ("hard gated",p=>p.RivalFollowHard=0,new[]{AiLevel.Hard}),
            };
            foreach(var (name,edit,levels) in cases)
            foreach(double cover in new[]{-1d,0d,1.2})
            {
                var c=Context(p=>{edit(p);p.StyleFondoCoverDepth=cover;p.StyleShooterCoverDepth=cover;p.StyleAllRoundCoverDepth=cover;});
                var strokes=Strokes(c);
                foreach(var level in levels)
                foreach(var style in Styles)
                {
                    var ai=RivalAi.For(c,level,style,41);var own=OwnPlan(c,.35,new Vector3(3.2f,.8f,8f));
                    foreach(var s in strokes.Where(x=>x.z>=c.Params.RivalFollowReadZ).Take(6))ai.Decide(Received(c,s.ball,3),own);
                    Assert.That(ai.OpponentRead,Is.EqualTo(c.Params.RivalFollowPrior),name+" "+level+" "+style+": no read");
                    foreach(double read in new[]{c.Params.RivalFollowPrior,1d})
                    {
                        ai.OpponentRead=read;
                        foreach(var s in strokes)
                            Assert.That(Bits(ai.Recovery(After(c,s.ball))),Is.EqualTo(Bits(BranchRecovery(c,ai,After(c,s.ball)))),name+" "+level+" "+style+" cover "+cover+" read "+read+" bounce "+s.z);
                    }
                }
            }
        }
        // On, the only change is after an own stroke that bounces at or beyond RivalFollowFromZ: everything else is the branch's recovery.
        [Test] public void On_OnlyOwnDeepStrokesChangeTheRecovery()
        {
            foreach(double cover in new[]{-1d,0d,1.2})
            {
                var c=Context(p=>{p.StyleFondoCoverDepth=cover;p.StyleShooterCoverDepth=cover;p.StyleAllRoundCoverDepth=cover;});
                foreach(var level in Levels)
                foreach(var style in Styles)
                {
                    var ai=RivalAi.For(c,level,style,5);ai.OpponentRead=1;
                    foreach(var s in Strokes(c).Where(x=>x.z<c.Params.RivalFollowFromZ))
                        Assert.That(ai.Recovery(After(c,s.ball)),Is.EqualTo(BranchRecovery(c,ai,After(c,s.ball))),level+" "+style+" cover "+cover+" bounce "+s.z);
                }
            }
        }
        // The read: an exponential average from the prior, weight RivalFollowRead per rally shot received, 1 when the opponent's shot first
        // bounces at or beyond RivalFollowReadZ after the front wall; serves (Shots 0) are not read.
        [Test] public void Read_RisesWithDeepRallyShots_FallsWithShortOnes_AndIgnoresServes()
        {
            var c=Context();var s=Strokes(c);
            var deep=s.First(x=>x.z>=c.Params.RivalFollowReadZ+.3).ball;var shallow=s.First(x=>x.z<c.Params.RivalFollowReadZ-.3).ball;
            foreach(var level in Levels)
            foreach(var style in Styles)
            {
                var ai=RivalAi.For(c,level,style,9);var own=OwnPlan(c,.35,new Vector3(3.2f,.8f,8f));
                ai.Decide(Received(c,deep,0),own);
                Assert.That(ai.OpponentRead,Is.EqualTo(.6),level+" "+style+": a deep serve is not read");
                ai.Decide(Received(c,deep,1),own);
                Assert.That(ai.OpponentRead,Is.EqualTo(.6+.2*(1-.6)).Within(1e-12),level+" "+style+": a deep rally shot");
                ai.Decide(Received(c,deep,3),own);
                Assert.That(ai.OpponentRead,Is.EqualTo(.68+.2*(1-.68)).Within(1e-12),level+" "+style+": another one");
                ai.Decide(Received(c,shallow,5),own);
                Assert.That(ai.OpponentRead,Is.EqualTo(.744*.8).Within(1e-12),level+" "+style+": a short rally shot");
                ai.Decide(Received(c,shallow,0),own);
                Assert.That(ai.OpponentRead,Is.EqualTo(.744*.8).Within(1e-12),level+" "+style+": a short serve is not read");
            }
        }
        // Review of #189, item 4: a shot that already lost the point (tin, out, bounce before the front wall) is not read, however deep it
        // lands; the next legal deep shot is read as usual.
        [Test] public void Read_IgnoresShotsThatAlreadyLostThePoint()
        {
            var c=Context();var illegal=IllegalDeep(c);var legal=Strokes(c).First(x=>x.z>=c.Params.RivalFollowReadZ+.3&&Verdict(c,x.ball,out _)==PointEndCause.None).ball;
            Assert.That(illegal.Count(x=>x.cause==PointEndCause.Out),Is.GreaterThan(0),"deep shots that are out");
            Assert.That(illegal.Count(x=>x.cause==PointEndCause.NotUp),Is.GreaterThan(0),"deep shots that bounce before the front wall");
            TestContext.WriteLine("illegal deep shots: "+string.Join(", ",illegal.GroupBy(x=>x.cause).Select(g=>g.Key+" "+g.Count())));
            foreach(var level in Levels)
            foreach(var style in Styles)
            {
                var ai=RivalAi.For(c,level,style,11);var own=OwnPlan(c,.35,new Vector3(3.2f,.8f,8f));int shots=1;
                foreach(var x in illegal)
                {
                    ai.Decide(Received(c,x.ball,shots++),own);
                    Assert.That(ai.OpponentRead,Is.EqualTo(c.Params.RivalFollowPrior),level+" "+style+": a "+x.cause+" shot bouncing at "+x.z+" is not read");
                }
                ai.Decide(Received(c,legal,shots),own);
                Assert.That(ai.OpponentRead,Is.EqualTo(c.Params.RivalFollowPrior+c.Params.RivalFollowRead*(1-c.Params.RivalFollowPrior)).Within(1e-12),level+" "+style+": a legal deep shot is read");
            }
        }
        // The read never changes a decision: the same seed decides the same shots with the follow on and off.
        [Test] public void Read_NeverChangesADecision()
        {
            var on=Context();var off=Context(p=>p.RivalFollowGain=0);var s=Strokes(on);
            var balls=s.Where((x,i)=>i%7==0).Select(x=>x.ball).ToArray();
            foreach(var level in Levels)
            foreach(var style in Styles)
            foreach(double slack in new[]{.02,.35})
            {
                var a=RivalAi.For(on,level,style,13);var b=RivalAi.For(off,level,style,13);
                var ownA=OwnPlan(on,slack,new Vector3(1f,.8f,8.6f));var ownB=OwnPlan(off,slack,new Vector3(1f,.8f,8.6f));
                for(int i=0;i<balls.Length;i++)
                    Assert.That(Fields(a.Decide(Received(on,balls[i],1+i),ownA)),Is.EqualTo(Fields(b.Decide(Received(off,balls[i],1+i),ownB))),level+" "+style+" slack "+slack+" decision "+i);
            }
        }
        // The same with a volley offered on top of the bounce (review of #189, item 7): the read changes no volley decision either.
        [Test] public void Read_NeverChangesAVolleyDecision()
        {
            var on=Context();var off=Context(p=>p.RivalFollowGain=0);var s=Strokes(on);
            var balls=s.Where((x,i)=>i%7==0).Select(x=>x.ball).ToArray();int volleys=0;
            foreach(var level in Levels)
            foreach(var style in Styles)
            foreach(double slack in new[]{.02,.35})
            {
                var a=RivalAi.For(on,level,style,13);var b=RivalAi.For(off,level,style,13);
                var at=new Vector3(1f,.8f,8.6f);var volleyAt=new Vector3(1.1f,1.2f,7.4f);
                var ownA=WithVolley(on,OwnPlan(on,slack,at),volleyAt);var ownB=WithVolley(off,OwnPlan(off,slack,at),volleyAt);
                for(int i=0;i<balls.Length;i++)
                {
                    var x=a.Decide(Received(on,balls[i],1+i),ownA);if(x.Volley)volleys++;
                    Assert.That(Fields(x),Is.EqualTo(Fields(b.Decide(Received(off,balls[i],1+i),ownB))),level+" "+style+" slack "+slack+" decision "+i);
                }
            }
            Assert.That(volleys,Is.GreaterThan(0),"some decisions take the volley");
        }
        // After an own deep stroke the rival recovers deeper than its wait by the excess times the gain, capped at RivalFollowMax, in
        // proportion to how far the read is above RivalFollowReadFloor: nothing at or below it, all of it at 1.
        [Test] public void Recovery_AfterOwnDeepStroke_IsDeeperInProportionToTheRead_AndCapped()
        {
            var c=Context();var s=Strokes(c);var p=c.Params;
            var capped=s.First(x=>x.z>p.RivalFollowFromZ+.8);var below=s.First(x=>x.z>p.RivalFollowFromZ+.05&&x.z<p.RivalFollowFromZ+.7);
            foreach(var level in Levels)
            foreach(var style in Styles)
            {
                var ai=RivalAi.For(c,level,style,17);var wait=ai.Wait;
                foreach(double read in new[]{0,.6,.75})
                {
                    ai.OpponentRead=read;
                    Assert.That(ai.Recovery(After(c,capped.ball)),Is.EqualTo(wait),level+" "+style+" read "+read+": at or below the floor, the wait");
                }
                ai.OpponentRead=1;
                var full=ai.Recovery(After(c,capped.ball));
                Assert.That(full.x,Is.EqualTo(wait.x),level+" "+style);
                Assert.That(full.y-wait.y,Is.EqualTo(p.RivalFollowMax).Within(1e-5),level+" "+style+": capped at RivalFollowMax (bounce "+capped.z+")");
                var part=ai.Recovery(After(c,below.ball));
                Assert.That(part.y-wait.y,Is.EqualTo(p.RivalFollowGain*(below.z-p.RivalFollowFromZ)).Within(1e-5),level+" "+style+": gain times the excess (bounce "+below.z+")");
                Assert.That(part.y-wait.y,Is.GreaterThan(0));Assert.That(part.y-wait.y,Is.LessThan(p.RivalFollowMax));
                ai.OpponentRead=.875;
                Assert.That(ai.Recovery(After(c,capped.ball)).y-wait.y,Is.EqualTo(.5*p.RivalFollowMax).Within(1e-5),level+" "+style+": half way above the floor, half the depth");
                ai.OpponentRead=.8125;
                Assert.That(ai.Recovery(After(c,below.ball)).y-wait.y,Is.EqualTo(.25*p.RivalFollowGain*(below.z-p.RivalFollowFromZ)).Within(1e-5),level+" "+style+": a quarter");
            }
        }
        // Review of #189, item 6: like RallyDirector (ResetScore), a RallySim reused for another match starts the rival's read from the prior,
        // as it starts the energy again; within a match the read goes on from point to point.
        [Test] public void RallySim_PlayMatch_StartsTheReadFromThePrior_LikeRallyDirector()
        {
            var c=Context();var rival=RivalAi.For(c,AiLevel.Medium,RivalStyleId.Fondista,3);
            var human=new ReadSpy(new BotBrain(c,30,1,ShotLine.Straight,ShotHeight.Mid,ShotPower.Strong),()=>rival.OpponentRead);
            using(var sim=new RallySim(c,human,rival))
            {
                human.Mark=true;var first=sim.PlayMatch(PlayerId.Rival);
                Assert.That(human.Seen.Single(),Is.EqualTo(c.Params.RivalFollowPrior),"the first match starts from the prior");
                Assert.That(first.Points.Count,Is.GreaterThan(1));
                Assert.That(rival.OpponentRead,Is.Not.EqualTo(c.Params.RivalFollowPrior),"the deep drives moved the read during the match");
                human.Mark=true;sim.PlayMatch(PlayerId.Rival);
                Assert.That(human.Seen.Count,Is.EqualTo(2));
                Assert.That(human.Seen[1],Is.EqualTo(c.Params.RivalFollowPrior),"the next match starts from the prior again");
            }
        }
        // A human brain that records the rival's read at its first reception after Mark is set (the serve's: the rival has read nothing yet).
        private sealed class ReadSpy : IRallyBrain
        {
            private readonly IRallyBrain inner;private readonly Func<double> read;
            public readonly List<double> Seen=new List<double>();public bool Mark;
            public ReadSpy(IRallyBrain inner,Func<double> read){this.inner=inner;this.read=read;}
            public int PerceptionSteps=>inner.PerceptionSteps;
            public Vector2 StanceNoise()=>inner.StanceNoise();
            public AiShot Decide(in AiObservation observation,in ReceptionPlan own){if(Mark){Seen.Add(read());Mark=false;}return inner.Decide(observation,own);}
        }
        // The game builds a new rival every point: one that takes the previous rival's OpponentRead goes on with the same read and recovers alike.
        [Test] public void OpponentRead_CarriedIntoANewRival_ContinuesTheRead()
        {
            var c=Context();var s=Strokes(c);var p=c.Params;
            var deep=s.First(x=>x.z>=p.RivalFollowReadZ+.3).ball;var shallow=s.First(x=>x.z<p.RivalFollowReadZ-.3).ball;var own=OwnPlan(c,.35,new Vector3(3.2f,.8f,8f));
            var capped=s.First(x=>x.z>p.RivalFollowFromZ+.8).ball;
            var first=RivalAi.For(c,AiLevel.Medium,RivalStyleId.Definidor,21);
            int shots=1;foreach(var b in new[]{deep,deep,shallow,deep,deep,deep})first.Decide(Received(c,b,shots++),own);
            double carried=first.OpponentRead;
            Assert.That(carried,Is.GreaterThan(p.RivalFollowReadFloor),"the first point leaves a read above the floor");
            var next=RivalAi.For(c,AiLevel.Medium,RivalStyleId.Definidor,21+7919);next.OpponentRead=carried;
            var fresh=RivalAi.For(c,AiLevel.Medium,RivalStyleId.Definidor,21+7919);
            Assert.That(next.Recovery(After(c,capped)),Is.EqualTo(first.Recovery(After(c,capped))),"the carried read recovers like the previous rival");
            Assert.That(fresh.Recovery(After(c,capped)),Is.EqualTo(fresh.Wait),"a fresh rival starts from the prior, below the floor");
            first.Decide(Received(c,deep,shots),own);next.Decide(Received(c,deep,1),own);fresh.Decide(Received(c,deep,1),own);
            Assert.That(next.OpponentRead,Is.EqualTo(first.OpponentRead),"the read goes on from the carried value");
            Assert.That(next.OpponentRead,Is.EqualTo(carried+p.RivalFollowRead*(1-carried)).Within(1e-12));
            Assert.That(fresh.OpponentRead,Is.EqualTo(p.RivalFollowPrior+p.RivalFollowRead*(1-p.RivalFollowPrior)).Within(1e-12));
        }
    }
}
