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
        // Would a release at nowReal fall inside the contact window? The same inclusive edges as ContactContract.Decide, read without
        // calling it: not before K-in minus the early allowance, not after K-out, and inside ±V when the valid limit is on. Latency is
        // compensated once, and the early edge is written in the event clock exactly as the contract writes it.
        public static bool ReleaseOpen(double nowReal,double kInReal,double kOutReal,double targetReal,double earlyMs,TimingSettings timing)
        {
            double corrected=nowReal-timing.LatencyCompMs/1000;
            if(nowReal<(kInReal-earlyMs/1000)+timing.LatencyCompMs/1000)return false;
            if(corrected>kOutReal)return false;
            return !timing.ValidLimitOn||corrected>=targetReal-timing.ValidMs/1000&&corrected<=targetReal+timing.ValidMs/1000;
        }
        // RED stub (to be replaced): today's view behaviour, the volley plan whenever one is offered and the time edges alone.
        public static bool ReleaseOpen(double releaseReal,PresentedPlans bounce,PresentedPlans volleyPlans,in VolleyOpportunity volley,ClockMap clock,
            Trajectory authoritative,TimingSettings timing,double earlyAllowanceMs,out Opportunity used)
        {
            used=volleyPlans!=null&&volley.Exists?Opportunity.Volley:Opportunity.Bounce;
            var plans=used==Opportunity.Volley?volleyPlans:bounce;
            return plans!=null&&plans.TryVisibleAt(releaseReal,out var plan,out double target)&&plan.Exists&&plan.TStarStep>=0&&
                clock.TrySimToReal(plan.KIn.Step,plan.KIn.Fraction,out double kin)&&clock.TrySimToReal(plan.KOut.Step,plan.KOut.Fraction,out double kout)&&
                ReleaseOpen(releaseReal,kin,kout,target,earlyAllowanceMs,timing);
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
