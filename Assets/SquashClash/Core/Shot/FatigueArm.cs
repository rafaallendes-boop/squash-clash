using SquashClash.Core.Players;
namespace SquashClash.Core.Shot
{
    // The striker's arm at one contact (spec 4): speed lost as a fraction and position-vector gain, both already scaled by f_s.
    // Player types (spec 2026-12-13): the human may also carry a power fraction and a scale for the position vectors; the default
    // arm and the reference player carry neither, so every existing path stays bit for bit.
    public readonly struct FatigueArm
    {
        public readonly float SpeedLoss,PositionGain;public readonly double Factor;
        private readonly bool player;private readonly float powerFraction,controlFactor;
        public FatigueArm(float speedLoss,float positionGain,double factor=0){SpeedLoss=speedLoss;PositionGain=positionGain;Factor=factor;player=false;powerFraction=0;controlFactor=1;}
        private FatigueArm(in FatigueArm other,float power,float control)
        {SpeedLoss=other.SpeedLoss;PositionGain=other.PositionGain;Factor=other.Factor;player=true;powerFraction=power;controlFactor=control;}
        public static readonly FatigueArm None=default;
        public float PowerFraction=>player?powerFraction:0f;
        public float ControlFactor=>player?controlFactor:1f;
        public bool HasPlayer=>player;
        public bool Active=>SpeedLoss>0||PositionGain>0||player;
        public FatigueArm WithPlayer(in PlayerTraits traits,bool leftHanded=false)
            =>traits.IsNeutral?this:new FatigueArm(this,traits.PowerFraction,traits.ControlFactor);
        // RED stub: the side of the stroke is not read yet.
        public FatigueArm ForSide(StrokeSide side)=>this;
    }
}
