using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Core.Tests.Config;
using SquashClash.Runtime.Ball;
using UnityEngine;
namespace SquashClash.Core.Tests.Shot
{
    // «¡Suelta!» (spec 2026-12-20-assisted-rhythm-guide.md §2) means the stroke would be applied, and the stroke does not stop at the
    // contract: ShotController.Process then plays a contact at or before the present step from the host's history, and rejects it as
    // NotEvaluable/history-expired once that state is older than rollback.historyMs. With admitted settings (latency +100 ms, history
    // 100 ms, ±120 ms) a release a quarter step after T* rounds to T*, whose state is already older than 100 ms. The oracle is the real
    // thing: a live BallSimulationHost, the unchanged contract, and the controller's own checks after it.
    public sealed class RhythmGuideHistoryTests
    {
        private readonly List<GameObject> roots=new List<GameObject>();
        [TearDown] public void Cleanup(){foreach(var root in roots)Object.DestroyImmediate(root);roots.Clear();}

        private sealed class Live
        {
            public BallSimulationHost Host;public EffectiveConfig Config;public ContactPlan Plan;public PresentedPlans Plans=new PresentedPlans();
            public TimingSettings Timing;public double StepReal;
            public double Real(long step){Assert.That(Host.ClockMap.TrySimToReal(step,0,out double real),Is.True);return real;}
            public void To(double time)
            {
                for(int i=0;i<100000&&Host.ObservedRealTime+StepReal<time;i++)Host.Advance(StepReal);
                double left=time-Host.ObservedRealTime;if(left>0)Host.Advance(left);
            }
            // ShotController.AuthoritativeTrajectory, as the stroke builds it at the release.
            public Trajectory Authoritative()
            {
                var t=new Trajectory();
                foreach(var predicted in Host.Prediction.States)t.States.Add(Host.TryGetHistoricalState(predicted.Step,out var actual)?actual:predicted);
                t.Contacts.AddRange(Host.CanonicalContacts);
                foreach(var e in Host.Prediction.Contacts)if(e.Step>Host.Current.Step)t.Contacts.Add(e);
                t.Exit=Host.Prediction.Exit;return t;
            }
            public ContactDecision Decide(double release,Trajectory authoritative,double early)=>
                OpportunityContract.Decide(release,Plans,null,default,Host.ClockMap,authoritative,Timing,false,out _,early);
            // ShotController.Process after the contract, with the same host: applied only past these two checks.
            public bool Applied(ContactDecision d,Trajectory authoritative,out string reason)
            {
                reason=d.Reason;
                if(d.Result!=ShotResult.Perfect&&d.Result!=ShotResult.Valid)return false;
                if(d.ContactStep<=Host.Current.Step&&!Host.TryGetHistoricalState(d.ContactStep,out _)){reason="history-expired";return false;}
                long offset=d.ContactStep-authoritative.States[0].Step;
                if(offset<0||offset>=authoritative.States.Count){reason="contact-state-unavailable";return false;}
                return true;
            }
            public bool Guide(double release,Trajectory authoritative,double early)=>
                RhythmGuide.ReleaseOpen(release,Plans,null,default,Host.ClockMap,authoritative,Timing,early,Host.Current.Step,
                    step=>Host.TryGetHistoricalState(step,out _),out _);
        }

        // The practice launch toward the default body, through the real host, with the planner and the presentation of ShotController.
        private Live Start(double latencyMs,double historyMs,bool validLimit)
        {
            var source=ConfigFixtures.Default().With("timing.latencyCompMs",latencyMs).With("rollback.historyMs",historyMs)
                .With("timing.validLimit",validLimit?1:0).With("timing.validMs",120);
            var cfg=EffectiveConfig.From(source);
            var root=new GameObject("Rhythm guide history");roots.Add(root);
            var host=root.AddComponent<BallSimulationHost>();host.enabled=false;
            host.Initialize(new IBallSimulationFactory[]{new AnalyticBallSimulationFactory(0)},new SimClock(cfg.Physics.StepHz,cfg.Tempo));
            host.Launch(cfg);
            var legal=new LegalSettings((float)cfg.Source.Get("legal.minHeight"),(float)cfg.Source.Get("legal.maxHeight"),cfg.Physics.StepHz,cfg.Physics.Gravity,cfg.Physics.BallRadius,cfg.Court);
            var live=new Live{Host=host,Config=cfg,Timing=TimingSettings.From(cfg.Source),StepReal=1d/cfg.Physics.StepHz/cfg.Tempo};
            live.Plan=ContactPlanner.Plan(host.Prediction,BodyFrame.From(cfg.Source),cfg.Court,legal,1);
            Assert.That(live.Plan.Exists&&live.Plan.TStarStep>=0,Is.True,"fixture: the practice launch has a contact plan");
            live.Plans.Present(host.LaunchRealTime,live.Plan,live.Real(live.Plan.TStarStep));
            return live;
        }

        // The review's case: latency +100 ms, history 100 ms, ±120 ms, a release whose compensated instant is a quarter step after T*.
        [Test] public void AQuarterStepAfterTStar_WithHistoryExpired_IsNoRelease([Values(0,50)] double early)
        {
            var f=Start(100,100,true);
            double release=f.Real(f.Plan.TStarStep)+.1+f.StepReal/4;
            f.To(release);
            Assert.That(f.Host.ObservedRealTime,Is.EqualTo(release).Within(1e-9),"fixture: the host is at the release");
            var authoritative=f.Authoritative();
            var d=f.Decide(release,authoritative,early);
            Assert.That(d.Result,Is.EqualTo(ShotResult.Perfect).Or.EqualTo(ShotResult.Valid),"fixture: the contract applies it ("+d.Reason+")");
            Assert.That(d.ContactStep,Is.EqualTo(f.Plan.TStarStep),"fixture: it rounds to T*");
            Assert.That(f.Applied(d,authoritative,out string reason),Is.False,"fixture: the controller rejects it");
            Assert.That(reason,Is.EqualTo("history-expired"));
            Assert.That(f.Guide(release,authoritative,early),Is.False,"no «¡Suelta!» on a release the stroke rejects as history-expired");
        }

        // Every eighth of a step across the whole reception, for latency, history, ±V and allowance: «¡Suelta!» exactly when the stroke
        // would be applied, past the contract and the controller's history check. The review's settings must reach the expired case.
        [Test] public void Sweep_TheGuideAgreesWithTheStroke_PastTheHistoryCheck([Values(0,50,100)] double latencyMs,[Values(100,250)] double historyMs,
            [Values(false,true)] bool validLimit,[Values(0,50)] double early)
        {
            var f=Start(latencyMs,historyMs,validLimit);
            double end=f.Real((long)System.Math.Ceiling(f.Plan.KOut.Steps)+1)+latencyMs/1000+.05;
            int applied=0,expired=0,checkedInstants=0;
            for(int i=0;i<200000&&f.Host.IsRunning&&f.Host.ObservedRealTime<end;i++)
            {
                f.Host.Advance(f.StepReal/8);
                double now=f.Host.ObservedRealTime;
                var authoritative=f.Authoritative();
                var d=f.Decide(now,authoritative,early);
                bool stroke=f.Applied(d,authoritative,out string reason);
                if(stroke)applied++;else if(reason=="history-expired")expired++;
                checkedInstants++;
                Assert.That(f.Guide(now,authoritative,early),Is.EqualTo(stroke),"release "+now.ToString("R")+" judged "+d.Result+" ("+reason+"), contact "+d.ContactStep+", present "+f.Host.Current.Step);
            }
            Assert.That(checkedInstants,Is.GreaterThan(0),"fixture: the sweep ran");
            Assert.That(applied,Is.GreaterThan(0),"fixture: some releases are applied");
            if(latencyMs==100&&historyMs==100)Assert.That(expired,Is.GreaterThan(0),"fixture: the review's settings reach history-expired");
        }
    }
}
