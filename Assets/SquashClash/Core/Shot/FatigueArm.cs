using SquashClash.Core.Players;
namespace SquashClash.Core.Shot
{
    // The striker's arm at one contact (spec 4): speed lost as a fraction and position-vector gain, both already scaled by f_s.
    // Player types (spec 2026-12-13): the human may also carry a power fraction and a scale for the position vectors; the default
    // arm and the reference player carry neither, so every existing path stays bit for bit.
    public readonly struct FatigueArm
    {
        public readonly float SpeedLoss,PositionGain;public readonly double Factor;
        private readonly bool player,leftHanded;private readonly float powerFraction,controlFactor,generalControl;private readonly PlayerTraits traits;
        public FatigueArm(float speedLoss,float positionGain,double factor=0){SpeedLoss=speedLoss;PositionGain=positionGain;Factor=factor;player=false;leftHanded=false;traits=default;powerFraction=0;controlFactor=1;generalControl=1;}
        private FatigueArm(in FatigueArm other,float power,float control,in PlayerTraits playerTraits,bool left)
        {SpeedLoss=other.SpeedLoss;PositionGain=other.PositionGain;Factor=other.Factor;player=true;powerFraction=power;controlFactor=control;generalControl=playerTraits.ControlFactor;traits=playerTraits;leftHanded=left;}
        public static readonly FatigueArm None=default;
        public float PowerFraction=>player?powerFraction:0f;
        public float ControlFactor=>player?controlFactor:1f;
        // The side-free Control factor: it scales the «timing» vector (spec 2026-12-13, section 13); stretch and jam use the side one above.
        public float GeneralControlFactor=>player?generalControl:1f;
        public bool HasPlayer=>player;
        public bool Active=>SpeedLoss>0||PositionGain>0||player;
        // leftHanded is the drawn hand (cosmetic): it decides which geometric side counts as the drawn backhand.
        public FatigueArm WithPlayer(in PlayerTraits playerTraits,bool leftHanded=false)
            =>playerTraits.IsNeutral?this:new FatigueArm(this,playerTraits.PowerFraction,playerTraits.ControlFactor,playerTraits,leftHanded);
        // The arm for one stroke: power and control follow the side of the contact. Without a player type it is the very same arm.
        public FatigueArm ForSide(StrokeSide side)
            =>!player?this:new FatigueArm(this,traits.PowerFractionFor(side,leftHanded),traits.ControlFactorFor(side,leftHanded),traits,leftHanded);
    }
}
