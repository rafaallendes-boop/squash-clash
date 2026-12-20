using SquashClash.Core.Rally;
namespace SquashClash.Core.Shot
{
    // RED stub: compiles, no behaviour yet.
    public enum RhythmStep { Aim, WaitBounce, Charge, Release }
    public enum RhythmMiss { None, Early, Late, NoCharge }
    public static class RhythmGuide
    {
        public const int GoodToCompact=3,MissesToFull=2,WinsToGraduate=2;
        public static RhythmStep StepFor(bool waitBounce,bool holding,bool releaseOpen)=>RhythmStep.Aim;
        public static int Dots(RhythmStep step)=>0;
        public static string TextKey(RhythmStep step)=>null;
        public static bool ReleaseOpen(double nowReal,double kInReal,double kOutReal,double targetReal,double earlyMs,TimingSettings timing)=>false;
        public static RhythmMiss Diagnose(bool assisted,bool humanLost,bool doubleBounce,ReceptionResult? reception)=>RhythmMiss.None;
        public static string MissKey(RhythmMiss miss)=>"";
        public static int MissDots(RhythmMiss miss)=>-1;
        public static int NextWinStreak(int streak,bool assistedMatch,bool won)=>-1;
        public static bool InviteToGraduate(int streak)=>false;
    }
    public sealed class RhythmStreak
    {
        public bool Compact {get;private set;}
        public void Record(bool good){}
        public void Reset(){}
    }
}
