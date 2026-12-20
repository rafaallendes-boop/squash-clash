using System;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using UnityEngine;
namespace SquashClash.Core.Tests.Shot
{
    // «¡Suelta!» (spec 2026-12-20-assisted-rhythm-guide.md §2) follows the window the stroke itself applies: the opportunity it chooses
    // (OpportunityContract.Select) and the edges ContactContract.Decide applies, read without calling it. The oracle here is the
    // unchanged contract: the guide says «¡Suelta!» exactly when a release at that instant would be judged Perfect or Valid.
    public sealed class RhythmGuideContractTests
    {
        private static BodyFrame Body=>new BodyFrame(new Vector2(3.2f,5.5f),true,1.3f,.6f,.4f,1.1f,.3f);
        private static ContactEvent Event(SurfaceId surface,long step,float time,float height=.6f,float x=2.6f)
        {var normal=CourtDimensions.InwardNormal(surface);return new ContactEvent(surface,new Vector3(x,height,5.5f)-normal*.02f,Vector2.zero,normal,step,time,ContactTiming.Exact,Vector3.zero,false);}

        // The ContactContractTests fixture: 100 Hz, tempo 1, K = [100, 200], T* 150, second bounce in step 201.
        private sealed class Bounce
        {
            public readonly Trajectory Trajectory=new Trajectory();public readonly ClockMap Clock=new ClockMap();public readonly PresentedPlans Plans=new PresentedPlans();
            public Bounce(double kin=100,double kout=200,long star=150)
            {
                for(int i=0;i<=230;i++)Trajectory.States.Add(new BallState{Step=i,Position=new Vector3(2.6f,.6f,5.5f)});
                Trajectory.Contacts.Add(Event(SurfaceId.FrontWall,1,0,1.2f));Trajectory.Contacts.Add(Event(SurfaceId.Floor,101,0));Trajectory.Contacts.Add(Event(SurfaceId.Floor,201,0));
                Clock.Begin(1,0,0,1,1,100);
                var plan=new ContactPlan(true,SimTime.FromSteps(kin),SimTime.FromSteps(kout),star,new Vector3(2.6f,.6f,5.5f),StrokeSide.Drive,1,Body,new LegalSettings(.05f,2,100,0),CourtDimensions.Standard());
                Plans.Present(0,plan,star/100d);
            }
            public bool Open(double r,TimingSettings s,double early)=>RhythmGuide.ReleaseOpen(r,Plans,null,default,Clock,Trajectory,s,early,out _);
            public ContactDecision Decide(double r,TimingSettings s,double early)=>ContactContract.Decide(r,Plans,Clock,Trajectory,s,false,early);
        }
        private static bool Applies(ContactDecision d)=>d.Result==ShotResult.Perfect||d.Result==ShotResult.Valid;

        [Test] public void KOutOnTheSecondBounce_IsClosed_LikeTheContract()
        {
            var f=new Bounce();var timing=new TimingSettings(0,false,100);
            var d=f.Decide(2,timing,50);
            Assert.That(d.Result,Is.EqualTo(ShotResult.Failed),"fixture: K-out on the second bounce is late (k-out-exclusive)");
            Assert.That(d.Fail,Is.EqualTo(FailKind.Late));
            Assert.That(f.Open(2,timing,50),Is.False,"no «¡Suelta!» on a K-out the contract judges late");
            Assert.That(Applies(f.Decide(1.99,timing,50)),Is.True,"fixture: just before K-out applies");
            Assert.That(f.Open(1.99,timing,50),Is.True);
        }

        [Test] public void EarlySoft_OpensBeforeTheEarlyEdge_LikeTheContract()
        {
            var f=new Bounce();var timing=new TimingSettings(40,false,100,true);
            Assert.That(f.Decide(.9,timing,50).Result,Is.EqualTo(ShotResult.Valid),"fixture: the soft early policy contacts at K-in");
            Assert.That(f.Open(.9,timing,50),Is.True,"«¡Suelta!» wherever the soft early policy applies the stroke");
        }

        // Volley fixture (VolleyContactTests): volley K = [2, 6], split S = 7.5, bounce K = [9, 13.5], second bounce in step 14.
        private static readonly float[] Heights={1.6f,1.6f,1.6f,1.4f,1.1f,1f,1.2f,1.2f,1.2f,.3f,.6f,.6f,.6f,.6f,.6f,.6f};
        private sealed class Split
        {
            public readonly Trajectory Trajectory=new Trajectory();public readonly ClockMap Clock=new ClockMap();
            public readonly PresentedPlans BouncePlans=new PresentedPlans(),VolleyPlans=new PresentedPlans();public readonly VolleyOpportunity Volley;
            public Split()
            {
                for(int i=0;i<Heights.Length;i++)Trajectory.States.Add(new BallState{Step=i,Position=new Vector3(i>=6&&i<=8?6f:2.6f,Heights[i],5.5f),Velocity=Vector3.zero});
                Trajectory.Contacts.Add(Event(SurfaceId.FrontWall,3,0,1.6f));Trajectory.Contacts.Add(Event(SurfaceId.Floor,8,.005f,0f,6f));Trajectory.Contacts.Add(Event(SurfaceId.Floor,14,.005f,0f));
                Clock.Begin(1,0,0,1,1,100);
                var legal=new LegalSettings(.05f,2,100,0);
                var bounce=ContactPlanner.Plan(Trajectory,Body,CourtDimensions.Standard(),legal,1);
                Volley=VolleyPlanner.Plan(Trajectory,_=>Body,CourtDimensions.Standard(),legal,new VolleySettings(true,.6f,1.9f,.02,.01),bounce,0,1,7);
                BouncePlans.Present(0,bounce,bounce.TStarStep/100d);VolleyPlans.Present(0,Volley.Plan,Volley.Plan.TStarStep/100d);
            }
            public bool Open(double r,TimingSettings s,double early,out Opportunity used)=>RhythmGuide.ReleaseOpen(r,BouncePlans,VolleyPlans,Volley,Clock,Trajectory,s,early,out used);
            public ContactDecision Decide(double r,TimingSettings s,double early,out Opportunity used)=>OpportunityContract.Decide(r,BouncePlans,VolleyPlans,Volley,Clock,Trajectory,s,false,out used,early);
        }

        [Test] public void TheOpportunity_IsTheOneTheStrokeChooses_NotTheRingColour()
        {
            var f=new Split();var timing=new TimingSettings(40,false,100);
            Assert.That(f.Volley.Exists,Is.True,"fixture: a volley is offered");
            var d=f.Decide(.10,timing,50,out var chosen);
            Assert.That(chosen,Is.EqualTo(Opportunity.Bounce),"fixture: after S the stroke uses the bounce plan");
            Assert.That(d.Result,Is.EqualTo(ShotResult.Perfect),"fixture: T* of the bounce plan");
            Assert.That(f.Open(.10,timing,50,out var used),Is.True,"«¡Suelta!» on the bounce window even while a volley was offered");
            Assert.That(used,Is.EqualTo(Opportunity.Bounce));
            Assert.That(f.Open(.04,timing,50,out used),Is.True,"inside the volley window before S");
            Assert.That(used,Is.EqualTo(Opportunity.Volley));
            Assert.That(f.Open(.07,timing,50,out used),Is.False,"after the volley window, up to S, the stroke is late");
            Assert.That(used,Is.EqualTo(Opportunity.Volley));
        }

        private static readonly TimingSettings[] Timings=
        {
            new TimingSettings(40,false,100,false,0),
            new TimingSettings(40,true,100,false,0),
            new TimingSettings(0,false,100,false,0),
            new TimingSettings(40,false,100,true,0),
            new TimingSettings(40,false,100,false,20),
            new TimingSettings(40,true,60,true,35),
        };

        // Every half millisecond across the whole reception, for every timing mode and allowance: the guide and the contract agree.
        [Test] public void Sweep_TheGuideAgreesWithTheContract_OnTheBouncePlan([Values(0,25,50)] double early,[Values(0,1,2,3,4,5)] int timingIndex)
        {
            var f=new Bounce();var timing=Timings[timingIndex];
            for(int i=1500;i<=4300;i++)
            {
                double r=i/2000d;
                var d=f.Decide(r,timing,early);
                Assert.That(f.Open(r,timing,early),Is.EqualTo(Applies(d)),"release "+r+" judged "+d.Result+" ("+d.Reason+")");
            }
        }

        [Test] public void Sweep_TheGuideAgreesWithTheContract_AcrossTheVolleySplit([Values(0,25,50)] double early,[Values(0,1,2,3,4,5)] int timingIndex)
        {
            var f=new Split();var timing=Timings[timingIndex];
            for(int i=0;i<=320;i++)
            {
                double r=i/2000d;
                var d=f.Decide(r,timing,early,out var chosen);
                Assert.That(f.Open(r,timing,early,out var used),Is.EqualTo(Applies(d)),"release "+r+" judged "+d.Result+" ("+d.Reason+") on "+chosen);
                Assert.That(used,Is.EqualTo(chosen),"release "+r);
            }
        }

        // Presentation never throws: an allowance the contract would refuse simply keeps the window closed.
        [Test] public void AnAllowanceOutsideTheContract_KeepsTheWindowClosed()
        {
            var f=new Bounce();var timing=new TimingSettings(40,false,100);
            Assert.That(()=>f.Open(1.5,timing,51),Throws.Nothing);
            Assert.That(f.Open(1.5,timing,51),Is.False);
            Assert.That(f.Open(double.NaN,timing,50),Is.False);
        }
    }
}
