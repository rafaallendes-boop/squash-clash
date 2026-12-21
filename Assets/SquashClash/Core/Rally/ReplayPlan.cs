namespace SquashClash.Core.Rally
{
    // RAL-210 stub (RED): compiles, gives the wrong answers.
    public enum ReplayAngle { BackGlass, GlassCorner, CourtLevel }

    public readonly struct ReplayShot
    {
        public readonly float From,To;public readonly ReplayAngle Angle;
        public ReplayShot(float from,float to,ReplayAngle angle){From=from;To=to;Angle=angle;}
    }

    public sealed class ReplayPlan
    {
        public const float MinDwell=1.6f,FinaleLead=.5f,FinaleMin=1f;
        public static ReplayPlan For(ReplayBuffer clip)=>new ReplayPlan();
        public int Count=>1;
        public ReplayShot Shot(int i)=>new ReplayShot(0f,0f,ReplayAngle.BackGlass);
        public int IndexAt(float t)=>0;
    }
}
