using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
namespace SquashClash.Core.Shot
{
    // Assisted rhythm guide (spec 2026-12-20-assisted-rhythm-guide.md). Presentation only: nothing here decides a contact.
    public enum RhythmStep { Aim, WaitBounce, Charge, Release }
    public enum RhythmMiss { None, Early, Late, NoCharge }
    public static class RhythmGuide
    {
        public const int GoodToCompact=3,MissesToFull=2,WinsToGraduate=2;
        // The window wins, then the finger, then the bounce still to come.
        public static RhythmStep StepFor(bool waitBounce,bool holding,bool releaseOpen)=>
            releaseOpen?RhythmStep.Release:holding?RhythmStep.Charge:waitBounce?RhythmStep.WaitBounce:RhythmStep.Aim;
        public static int Dots(RhythmStep step)=>step==RhythmStep.Release?3:step==RhythmStep.Charge?2:1;
        public static string TextKey(RhythmStep step)=>step switch
        {
            RhythmStep.WaitBounce=>"rhythm.waitBounce",
            RhythmStep.Charge=>"rhythm.charge",
            RhythmStep.Release=>"rhythm.release",
            _=>"rhythm.aim"
        };
        // The time edges alone, in real time: not before K-in minus the early allowance, not after K-out, and inside ±V when the valid
        // limit is on. Latency is compensated once, and the early edge is written in the event clock exactly as the contract writes it.
        // The guide reads the full window below; this is only its time part.
        public static bool ReleaseOpen(double nowReal,double kInReal,double kOutReal,double targetReal,double earlyMs,TimingSettings timing)
        {
            double corrected=nowReal-timing.LatencyCompMs/1000;
            if(nowReal<(kInReal-earlyMs/1000)+timing.LatencyCompMs/1000)return false;
            if(corrected>kOutReal)return false;
            return !timing.ValidLimitOn||corrected>=targetReal-timing.ValidMs/1000&&corrected<=targetReal+timing.ValidMs/1000;
        }
        // «¡Suelta!»: would a release at releaseReal be applied (Perfect or Valid)? The reading the stroke makes (ShotController →
        // OpportunityContract.Decide → ContactContract.Decide), repeated without calling the contract and with the same inputs: the
        // opportunity whose segment holds the release (OpportunityContract.Select, on the same offered volley), the plan visible at the
        // release, then the contract's checks in its order: the clock, the plan, the early edge (the allowance in the event clock, or the
        // soft early policy), K-out, the authoritative geometry (so a K-out on the second bounce stays closed), ±V and a legal contact
        // step. Pure and without side effects; an allowance the contract would refuse keeps it closed instead of throwing.
        // RhythmGuideContractTests sweeps it against the contract itself.
        public static bool ReleaseOpen(double releaseReal,PresentedPlans bounce,PresentedPlans volleyPlans,in VolleyOpportunity volley,ClockMap clock,
            Trajectory authoritative,TimingSettings s,double earlyAllowanceMs,out Opportunity used)
            =>ReleaseOpen(releaseReal,bounce,volleyPlans,volley,clock,authoritative,s,earlyAllowanceMs,out used,out _);
        // The same reading, with the step the contract would contact (ContactDecision.ContactStep); -1 when it would not be applied.
        public static bool ReleaseOpen(double releaseReal,PresentedPlans bounce,PresentedPlans volleyPlans,in VolleyOpportunity volley,ClockMap clock,
            Trajectory authoritative,TimingSettings s,double earlyAllowanceMs,out Opportunity used,out long contactStep)
        {
            contactStep=-1;
            used=volleyPlans==null?Opportunity.Bounce:OpportunityContract.Select(releaseReal,clock,s,volley);
            var plans=used==Opportunity.Volley?volleyPlans:bounce;
            if(double.IsNaN(earlyAllowanceMs)||double.IsInfinity(earlyAllowanceMs)||earlyAllowanceMs<0||earlyAllowanceMs>50)return false;
            if(double.IsNaN(releaseReal)||clock==null||plans==null||authoritative==null)return false;
            double corrected=releaseReal-s.LatencyCompMs/1000;
            if(!clock.TryRealToSim(corrected,out long step,out double fraction))return false;
            if(!plans.TryVisibleAt(releaseReal,out var plan,out double target))return false;
            if(!plan.Exists||plan.TStarStep<0)return false;
            double position=step+fraction;
            bool early=position<plan.KIn.Steps;
            if(early&&!s.EarlySoft&&(!(earlyAllowanceMs>0)||!clock.TrySimToReal(plan.KIn.Step,plan.KIn.Fraction,out double kinReal)||
                releaseReal<(kinReal-earlyAllowanceMs/1000)+s.LatencyCompMs/1000))return false;
            if(position>plan.KOut.Steps)return false;
            if(!early&&!ContactPlanner.IsLegalAt(authoritative,new SimTime(step,fraction),plan.Body,plan.Legal))return false;
            bool Within(double ms)=>corrected>=target-ms/1000&&corrected<=target+ms/1000;
            if(s.ValidLimitOn&&!Within(s.ValidMs))return false;
            bool scheduled=!early&&Within(s.AssistMs)&&corrected<=target;
            bool Legal(long at)=>at>=plan.KIn.Steps&&at<=plan.KOut.Steps&&ContactPlanner.IsLegalStep(authoritative,at,plan.Body,plan.Legal);
            long contact;
            if(scheduled)
            {
                contact=plan.TStarStep;
                if(!Legal(contact))return false;
            }
            else
            {
                double at=early?plan.KIn.Steps:position;
                if(early&&!clock.TrySimToReal(plan.KIn.Step,plan.KIn.Fraction,out _))return false;
                long previous=(long)System.Math.Floor(at),next=previous+1;
                contact=at-previous<=.5?previous:next;
                if(!Legal(contact))
                {
                    long other=contact==previous?next:previous;
                    if(!Legal(other)||System.Math.Abs(other-at)>1)return false;
                    contact=other;
                }
            }
            if(!clock.TrySimToReal(contact,0,out _)||!clock.TrySimToReal(contact+1,0,out _))return false;
            contactStep=contact;return true;
        }
        // «¡Suelta!» as the stroke ends, not only as the contract judges: after an applied decision ShotController.Process plays a contact
        // at or before the present step from the host's history, so that state must still be held (BallSimulationHost.TryGetHistoricalState,
        // NotEvaluable/history-expired otherwise), and the contact state must lie in the authoritative trajectory
        // (contact-state-unavailable otherwise). historyHolds is the host's own published read; nothing here changes a window or a step.
        // A release is read as processed at the instant it is drawn, the same convention the contract's edges already follow.
        // RhythmGuideHistoryTests sweeps it against a live host, the contract and those two checks.
        public static bool ReleaseOpen(double releaseReal,PresentedPlans bounce,PresentedPlans volleyPlans,in VolleyOpportunity volley,ClockMap clock,
            Trajectory authoritative,TimingSettings s,double earlyAllowanceMs,long presentStep,System.Func<long,bool> historyHolds,out Opportunity used)
        {
            if(!ReleaseOpen(releaseReal,bounce,volleyPlans,volley,clock,authoritative,s,earlyAllowanceMs,out used,out long contact))return false;
            if(contact<=presentStep&&(historyHolds==null||!historyHolds(contact)))return false;
            if(authoritative.States.Count==0)return false;
            long offset=contact-authoritative.States[0].Step;
            return offset>=0&&offset<authoritative.States.Count;
        }
        // Only a point the human lost by a double bounce on an assisted reception that was judged on timing.
        public static RhythmMiss Diagnose(bool assisted,bool humanLost,bool doubleBounce,ReceptionResult? reception)
        {
            if(!assisted||!humanLost||!doubleBounce||!reception.HasValue)return RhythmMiss.None;
            return reception.Value switch
            {
                ReceptionResult.Air=>RhythmMiss.Early,
                ReceptionResult.Late=>RhythmMiss.Late,
                ReceptionResult.NoSwing=>RhythmMiss.NoCharge,
                _=>RhythmMiss.None
            };
        }
        public static string MissKey(RhythmMiss miss)=>miss switch
        {
            RhythmMiss.Early=>"rhythm.missEarly",
            RhythmMiss.Late=>"rhythm.missLate",
            RhythmMiss.NoCharge=>"rhythm.missCharge",
            _=>null
        };
        // How far the player got: no charge stopped at the first step, an early release during the charge, a late one after the window.
        public static int MissDots(RhythmMiss miss)=>miss switch
        {
            RhythmMiss.NoCharge=>1,
            RhythmMiss.Early=>2,
            RhythmMiss.Late=>3,
            _=>0
        };
        public static int NextWinStreak(int streak,bool assistedMatch,bool won)=>assistedMatch&&won?System.Math.Max(0,streak)+1:0;
        public static bool InviteToGraduate(int streak)=>streak>=WinsToGraduate;
    }
    // Full guide until three good strokes in a row; compact until two misses since it went compact.
    public sealed class RhythmStreak
    {
        private int good,misses;
        public bool Compact {get;private set;}
        public void Record(bool hit)
        {
            if(Compact)
            {
                if(!hit&&++misses>=RhythmGuide.MissesToFull)Reset();
                return;
            }
            good=hit?good+1:0;
            if(good>=RhythmGuide.GoodToCompact){Compact=true;good=misses=0;}
        }
        public void Reset(){Compact=false;good=misses=0;}
    }
}
