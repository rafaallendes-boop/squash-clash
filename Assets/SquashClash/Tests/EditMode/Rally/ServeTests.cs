using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using UnityEngine;
namespace SquashClash.Core.Tests.Rally
{
    // Serve kinds (design docs/superpowers/specs/2026-11-20-serve-design.md, revision 2): lob and drive, chosen by the server, behind the
    // DEV «Saque nuevo» switch. Turning it off restores the original automatic serve bit for bit.
    public sealed class ServeTests
    {
        private static RallyContext Context(bool on){var p=new RallyParams{ServeKindOn=on?1:0};return RallyFixtures.Context(p);}
        private struct Flight {public float FrontY,BounceX,BounceZ;public bool SideBefore;}
        private static Flight Fly(RallyContext ctx,BallState serve)
        {
            var f=new Flight{FrontY=float.NaN,BounceZ=float.NaN};bool front=false;
            foreach(var c in ctx.Predict(serve).Contacts)
            {
                if(c.Persistent)continue;
                if(!front){if(c.Surface==SurfaceId.FrontWall){front=true;f.FrontY=c.Point.y;}continue;}
                if(c.Surface==SurfaceId.Floor){f.BounceX=c.Point.x;f.BounceZ=c.Point.z;break;}
                if(c.Surface==SurfaceId.LeftWall||c.Surface==SurfaceId.RightWall)f.SideBefore=true;
            }
            return f;
        }
        // Every non-persistent contact of the serve up to its second floor bounce (Predict stops there), in order.
        private static List<ContactEvent> Contacts(RallyContext ctx,BallState serve)
            =>ctx.Predict(serve).Contacts.Where(c=>!c.Persistent).ToList();
        private static bool Same(BallState a,BallState b)=>a.Position==b.Position&&a.Velocity==b.Velocity&&a.Step==b.Step;

        [Test] public void NewServeIsEnabledByDefault()
            => Assert.That(new RallyParams().ServeKindOn, Is.EqualTo(1d));

        [TestCase(ServiceBox.Right)][TestCase(ServiceBox.Left)]
        public void Lob_IsHighOnTheFrontWall_TouchesTheSideWall_AndBouncesInTheBackQuarter(ServiceBox box)
        {
            var ctx=Context(true);var serve=ctx.Serve(box,ServeType.Lob);
            Assert.That(ServePlanner.Forecast(ctx,serve,box,out _),Is.True,"a legal serve");
            var f=Fly(ctx,serve);
            Assert.That(f.FrontY,Is.GreaterThanOrEqualTo(3.4f));Assert.That(f.SideBefore,Is.True,"side wall between the front wall and the bounce");
            Assert.That(f.BounceZ,Is.GreaterThanOrEqualTo(7.5f),"bounces in the back of the court (M3 minimum, serve-design 3)");
            float wall=box==ServiceBox.Right?ctx.Court.Width-f.BounceX:f.BounceX;Assert.That(wall,Is.LessThan(.5f),"next to the receiver's side wall");
        }
        // SP-58 criteria (decision of SC-Lead, 8 dic, delegated by Rafael): the second bounce ends within 0.5 m of the back wall in both
        // boxes, and the ball does not touch the glass before the second bounce (the stretch between the first and the second bounce counts).
        [TestCase(ServiceBox.Right)][TestCase(ServiceBox.Left)]
        public void Lob_SecondBounceEndsWithinHalfAMeterOfTheBackWall(ServiceBox box)
        {
            var ctx=Context(true);var floor=Contacts(ctx,ctx.Serve(box,ServeType.Lob)).Where(c=>c.Surface==SurfaceId.Floor).ToList();
            Assert.That(floor.Count,Is.GreaterThanOrEqualTo(2),"the serve bounces twice");
            Assert.That(ctx.Court.Length-floor[1].Point.z,Is.LessThanOrEqualTo(.5f),"second bounce, distance to the back wall");
        }
        [TestCase(ServiceBox.Right)][TestCase(ServiceBox.Left)]
        public void Lob_DoesNotTouchTheGlassBeforeTheSecondBounce(ServiceBox box)
        {
            var ctx=Context(true);int floors=0;var glass=new List<string>();
            foreach(var c in Contacts(ctx,ctx.Serve(box,ServeType.Lob)))
            {
                if(c.Surface==SurfaceId.Floor){if(++floors>=2)break;}
                else if(c.Surface==SurfaceId.BackWall)glass.Add("after floor bounce "+floors+" at z "+c.Point.z.ToString("0.000")+" height "+c.Point.y.ToString("0.000"));
            }
            Assert.That(glass,Is.Empty,"back wall contacts before the second bounce");
        }
        // Legality guard: the serve strikes the front wall above the service line (and below the out line) and lands in the service quarter.
        [TestCase(ServiceBox.Right)][TestCase(ServiceBox.Left)]
        public void Lob_IsLegal_AboveTheServiceLine_AndLandsInTheServiceQuarter(ServiceBox box)
        {
            var ctx=Context(true);var serve=ctx.Serve(box,ServeType.Lob);var court=ctx.Court;
            Assert.That(ServePlanner.Forecast(ctx,serve,box,out var bounce),Is.True,"the serve rules accept it");
            var contacts=Contacts(ctx,serve);var front=contacts.First(c=>c.Surface==SurfaceId.FrontWall);
            Assert.That(front.Point.y,Is.GreaterThan(court.ServiceLower),"above the service line");Assert.That(front.Point.y,Is.LessThan(court.FrontOutLower),"below the out line");
            float mid=court.Width*.5f;Assert.That(box==ServiceBox.Right?bounce.x>mid:bounce.x<mid,Is.True,"past the half-court line, in the opposite quarter");
            Assert.That(bounce.z,Is.GreaterThan(court.Length-court.ShortLineNearBackEdgeFromBack),"behind the short line");
        }
        // Control of the Python replica (docs/reviews/2026-12-08-diagnostico-saque-globo.md §4.2, evidence r2.tsv §3, rows 13.0): contact order,
        // positions within 0.01 m, step within 1 (plus the 3-decimal rounding of the tsv), and no glass until the second bounce, in both boxes.
        // Unity's figures (first bounce, second bounce, height over the T, glass) are written to the test output.
        private struct Expected{public SurfaceId Surface;public float X,Y,Z,T;public Expected(SurfaceId s,float x,float y,float z,float t){Surface=s;X=x;Y=y;Z=z;T=t;}}
        [Test] public void Lob_P1b_MatchesTheReplicaOfTheDiagnosis([Values(ServiceBox.Right,ServiceBox.Left)]ServiceBox box)
        {
            var expected=box==ServiceBox.Right
                ?new[]{new Expected(SurfaceId.FrontWall,3.6000f,4.400f,0f,.490f),new Expected(SurfaceId.LeftWall,6.4000f,1.1460f,6.8395f,1.543f),new Expected(SurfaceId.Floor,6.1825f,0f,7.6516f,1.679f),new Expected(SurfaceId.Floor,5.7455f,0f,9.4487f,2.500f)}
                :new[]{new Expected(SurfaceId.FrontWall,2.8000f,4.400f,0f,.490f),new Expected(SurfaceId.RightWall,0f,1.1460f,6.8395f,1.543f),new Expected(SurfaceId.Floor,.2175f,0f,7.6516f,1.679f),new Expected(SurfaceId.Floor,.6545f,0f,9.4487f,2.500f)};
            var ctx=Context(true);var contacts=Contacts(ctx,ctx.Serve(box,ServeType.Lob));
            TestContext.Out.WriteLine(box+" Unity: "+string.Join("; ",contacts.Select(c=>c.Step+" "+c.Surface+" ("+c.Point.x.ToString("0.0000")+","+c.Point.y.ToString("0.0000")+","+c.Point.z.ToString("0.0000")+")")));
            var floors=contacts.Where(c=>c.Surface==SurfaceId.Floor).ToList();
            if(floors.Count>=2)TestContext.Out.WriteLine(box+" first bounce z "+floors[0].Point.z.ToString("0.0000")+"; second bounce z "+floors[1].Point.z.ToString("0.0000")+", "+(ctx.Court.Length-floors[1].Point.z).ToString("0.0000")+" m from the back wall; glass contacts "+contacts.Count(c=>c.Surface==SurfaceId.BackWall));
            var tState=ctx.Predict(ctx.Serve(box,ServeType.Lob)).States;float tz=ctx.Court.Length-ctx.Court.ShortLineNearBackEdgeFromBack,height=float.NaN;
            for(int i=1;i<tState.Count;i++)if(tState[i-1].Position.z<tz&&tState[i].Position.z>=tz&&tState[i].Step>0){float k=(tz-tState[i-1].Position.z)/(tState[i].Position.z-tState[i-1].Position.z);height=Mathf.Lerp(tState[i-1].Position.y,tState[i].Position.y,k);break;}
            TestContext.Out.WriteLine(box+" height over the T (z "+tz.ToString("0.00")+"): "+height.ToString("0.000")+" m; contact order "+string.Join(" > ",contacts.Select(c=>c.Surface.ToString())));
            Assert.That(contacts.Count,Is.EqualTo(expected.Length),"contact order: front, side, floor, floor and no glass");
            for(int i=0;i<expected.Length;i++)
            {
                var c=contacts[i];var e=expected[i];string at=box+" contact "+i+" ("+e.Surface+")";
                Assert.That(c.Surface,Is.EqualTo(e.Surface),at+" surface");
                Assert.That(c.Point.x,Is.EqualTo(e.X).Within(.01f),at+" x");Assert.That(c.Point.y,Is.EqualTo(e.Y).Within(.01f),at+" y");Assert.That(c.Point.z,Is.EqualTo(e.Z).Within(.01f),at+" z");
                Assert.That(c.Step,Is.EqualTo(e.T*ctx.StepHz).Within(1.1),at+" step");
            }
        }
        [TestCase(ServiceBox.Right)][TestCase(ServiceBox.Left)]
        public void Drive_IsLowAndFast_WithoutTheSideWall(ServiceBox box)
        {
            var ctx=Context(true);var drive=ctx.Serve(box,ServeType.Drive);var lob=ctx.Serve(box,ServeType.Lob);
            Assert.That(ServePlanner.Forecast(ctx,drive,box,out _),Is.True,"a legal serve");
            var d=Fly(ctx,drive);
            Assert.That(d.FrontY,Is.LessThanOrEqualTo(2.6f));Assert.That(d.SideBefore,Is.False);
            // SP-58: the former «drive bounces 0.4 m shorter than the lob» (:50) is dropped, the lob now bounces before the drive.
            float hd=new Vector2(drive.Velocity.x,drive.Velocity.z).magnitude,hl=new Vector2(lob.Velocity.x,lob.Velocity.z).magnitude;
            Assert.That(hd,Is.GreaterThan(hl),"the drive is the faster one");
        }
        [Test] public void HumanServePauseDefaultsToThreeSeconds()
        {
            var pause = typeof(RallyParams).GetField("ServeKindHumanPauseSeconds");
            Assert.That(pause, Is.Not.Null);
            Assert.That(pause.GetValue(new RallyParams()), Is.EqualTo(3d));
            Assert.That(RivalAiTests.Projection(f => f.Name != "HumanServeEarlyMs" && !f.Name.StartsWith("ServeKind", StringComparison.Ordinal)),
                Is.EqualTo("b2311f168c30"));
        }

        [Test] public void Off_EveryKindIsTodaysAutomaticServe_AndNothingIsChosen()
        {
            var ctx=Context(false);var rival=RivalAi.For(ctx,AiLevel.Medium,RivalStyleId.Definidor,3);
            Assert.That(ctx.ServeKindOn,Is.False,"explicitly use the original serve");
            foreach(ServiceBox box in Enum.GetValues(typeof(ServiceBox)))
            {
                foreach(ServeType type in Enum.GetValues(typeof(ServeType)))Assert.That(Same(ctx.Serve(box,type),ctx.Serve(box)),Is.True,box+" "+type);
                Assert.That(ctx.ServeTypeOf(rival,box),Is.EqualTo(ServeType.Auto));
            }
        }
        [Test] public void On_TheServerBrainChooses_AndABrainWithoutAChoiceServesTheLob()
        {
            var ctx=Context(true);var bot=new BotBrain(ctx,30,1);
            Assert.That(ctx.ServeTypeOf(bot,ServiceBox.Right),Is.EqualTo(ServeType.Lob));
            var lob=ctx.Serve(ServiceBox.Right,ServeType.Lob);var drive=ctx.Serve(ServiceBox.Right,ServeType.Drive);
            Assert.That(Same(lob,drive),Is.False);Assert.That(Same(lob,ctx.Serve(ServiceBox.Right)),Is.False,"not today's serve");
            Assert.That(Same(ctx.Serve(ServiceBox.Right,ServeType.Auto),ctx.Serve(ServiceBox.Right)),Is.True);
        }
        [TestCase(RivalStyleId.Fondista,.25)][TestCase(RivalStyleId.Completo,.5)][TestCase(RivalStyleId.Definidor,.75)]
        public void Rival_DriveShare_FollowsItsStyle(RivalStyleId style,double share)
        {
            var ctx=Context(true);var ai=RivalAi.For(ctx,AiLevel.Medium,style,11);
            Assert.That(ai.ServeDriveShare,Is.EqualTo(share));
            int drives=0;const int n=4000;
            for(int i=0;i<n;i++){var t=ctx.ServeTypeOf(ai,i%2==0?ServiceBox.Right:ServiceBox.Left);Assert.That(t,Is.Not.EqualTo(ServeType.Auto));if(t==ServeType.Drive)drives++;}
            Assert.That(drives/(double)n,Is.EqualTo(share).Within(.03));
        }
        [Test] public void Rival_ServeChoice_UsesItsOwnStream_SoItsStrokeDrawsNeverChange()
        {
            var ctx=Context(true);var a=RivalAi.For(ctx,AiLevel.Medium,RivalStyleId.Completo,5);var b=RivalAi.For(ctx,AiLevel.Medium,RivalStyleId.Completo,5);
            for(int i=0;i<200;i++){if(i%3==0)b.ChooseServe(ServiceBox.Left);Assert.That(b.StanceNoise(),Is.EqualTo(a.StanceNoise()),"draw "+i);}
        }
        [Test] public void RallySim_On_RecordsEachServeKind_AndTheBotServesTheLob()
        {
            var ctx=Context(true);int lob=0,drive=0;
            using(var sim=new RallySim(ctx,new BotBrain(ctx,30,2),RivalAi.For(ctx,AiLevel.Medium,RivalStyleId.Definidor,3)))
            {
                var match=sim.PlayMatch(PlayerId.Rival);
                foreach(var p in match.Points)
                {
                    if(p.Server==PlayerId.Human)Assert.That(p.ServeType,Is.EqualTo(ServeType.Lob));
                    else if(p.ServeType==ServeType.Drive)drive++;else if(p.ServeType==ServeType.Lob)lob++;
                    Assert.That(p.Cause,Is.Not.EqualTo(PointEndCause.ServiceFault),"the fixed serves are legal");
                }
            }
            Assert.That(lob,Is.GreaterThan(0));Assert.That(drive,Is.GreaterThan(0));
        }
        [Test] public void RallySim_Off_EveryServeIsAuto()
        {
            var ctx=Context(false);
            using(var sim=new RallySim(ctx,new BotBrain(ctx,30,2),RivalAi.For(ctx,AiLevel.Medium,RivalStyleId.Definidor,3)))
                Assert.That(sim.PlayMatch(PlayerId.Rival).Points.All(p=>p.ServeType==ServeType.Auto),Is.True);
        }
    }
}
