using SquashClash.Core.Rally;

namespace SquashClash.Core.Players
{
    // The six visible ratings turned into the multipliers the match applies to the human (spec 2026-12-13, section 4).
    // Neutral (the reference player, null, or default) acts as identity: every consumer must branch on IsNeutral and keep
    // its original values, never multiply by 1, so the reference match stays bit for bit the old one.
    public readonly struct PlayerTraits
    {
        public const float SpeedCoefficient = .30f, EnduranceCoefficient = 1.0f, EnduranceRecoveryCoefficient = .50f, PowerCoefficient = .15f,
            ControlCoefficient = .60f, VolleyCoefficient = .80f, PositioningCoefficient = .40f;
        // Forehand / backhand (spec 2026-12-13, section 12). The pair adds up to 100, so a stroke side is above or below the other one.
        // The weights follow the geometry, not the drawing: about 70 % of the human's strokes land on the Backhand side (measured), so that
        // side weighs less and the pair has no net effect on the measured stroke mix.
        public const float SidePowerCoefficient = .25f, SideControlCoefficient = 1.0f, DriveSideWeight = .7f, BackhandSideWeight = .3f, ControlFloor = .2f;

        // Display order of the radar.
        public static readonly PlayerAttribute[] Axes =
        {
            PlayerAttribute.Speed, PlayerAttribute.Endurance, PlayerAttribute.Power,
            PlayerAttribute.Control, PlayerAttribute.Volley, PlayerAttribute.Positioning
        };

        // The eight axes of the analysis radar (spec 2026-12-13, section 13): the six ratings plus the stroke pair, grouped around the dial
        // (movement at the top, strokes left and right, hitting at the bottom). The pair adds up to 100, so the radar shows only the split.
        public static readonly PlayerAttribute[] RadarAxes =
        {
            PlayerAttribute.Speed, PlayerAttribute.Endurance, PlayerAttribute.Forehand, PlayerAttribute.Power,
            PlayerAttribute.Control, PlayerAttribute.Volley, PlayerAttribute.Backhand, PlayerAttribute.Positioning
        };

        private readonly bool active;
        private readonly float speed, enduranceCost, power, control, volley, recovery, recoveryBetween, forehand, backhand;

        public static PlayerTraits Neutral => default;
        public bool IsNeutral => !active;
        public float SpeedFactor => active ? speed : 1f;
        public float EnduranceCostFactor => active ? enduranceCost : 1f;
        public float PowerFraction => active ? power : 0f;
        public float ControlFactor => active ? control : 1f;
        public float VolleySprintFactor => active ? volley : 1f;
        public float RecoveryFactor => active ? recovery : 1f;
        public float RecoveryBetweenFactor => active ? recoveryBetween : 1f;

        private PlayerTraits(PlayerProfile p)
        {
            active = true;
            speed = 1f + SpeedCoefficient * Offset(p, PlayerAttribute.Speed);
            enduranceCost = (float)System.Math.Exp(-EnduranceCoefficient * Offset(p, PlayerAttribute.Endurance));
            recoveryBetween = 1f + EnduranceRecoveryCoefficient * Offset(p, PlayerAttribute.Endurance);
            power = PowerCoefficient * Offset(p, PlayerAttribute.Power);
            control = 1f - ControlCoefficient * Offset(p, PlayerAttribute.Control);
            volley = 1f + VolleyCoefficient * Offset(p, PlayerAttribute.Volley);
            recovery = 1f + PositioningCoefficient * Offset(p, PlayerAttribute.Positioning);
            forehand = Offset(p, PlayerAttribute.Forehand);
            backhand = Offset(p, PlayerAttribute.Backhand);
        }

        // The side of the stroke acts through the drawn hand: for a right-hander the geometric Backhand side is the drawn backhand, for a
        // left-hander (cosmetic only) it is the Drive side. The weight belongs to the geometric side.
        private float SideOffset(SquashClash.Core.Shot.StrokeSide side, bool leftHanded, out float weight)
        {
            weight = side == SquashClash.Core.Shot.StrokeSide.Backhand ? BackhandSideWeight : DriveSideWeight;
            bool drawnBackhand = leftHanded ? side == SquashClash.Core.Shot.StrokeSide.Drive : side == SquashClash.Core.Shot.StrokeSide.Backhand;
            return drawnBackhand ? backhand : forehand;
        }

        // Power fraction for one stroke: the general one plus the side's. With no side offset the general value comes back untouched.
        public float PowerFractionFor(SquashClash.Core.Shot.StrokeSide side, bool leftHanded)
        {
            if (!active) return 0f;
            float o = SideOffset(side, leftHanded, out float weight);
            return o == 0f ? power : power + SidePowerCoefficient * weight * o;
        }

        // Scale of stretch and jam for one stroke; never below ControlFloor. Timing is not touched (option B was rejected).
        public float ControlFactorFor(SquashClash.Core.Shot.StrokeSide side, bool leftHanded)
        {
            if (!active) return 1f;
            float o = SideOffset(side, leftHanded, out float weight);
            return o == 0f ? control : System.Math.Max(ControlFloor, control - SideControlCoefficient * weight * o);
        }

        private static float Offset(PlayerProfile p, PlayerAttribute axis) => (p.Rating(axis) - PlayerCatalog.Neutral) / 50f;

        public static PlayerTraits For(PlayerProfile profile)
        {
            if (profile == null) return default;
            bool flat = true;
            foreach (var axis in Axes) flat &= profile.Rating(axis) == PlayerCatalog.Neutral;
            flat &= profile.Rating(PlayerAttribute.Forehand) == PlayerCatalog.Neutral && profile.Rating(PlayerAttribute.Backhand) == PlayerCatalog.Neutral;
            return flat ? default : new PlayerTraits(profile);
        }

        // Speed moves both acceleration and top speed; the original instance comes back when neutral.
        public MoveSettings Movement(MoveSettings baseline) => !active ? baseline : new MoveSettings(
            baseline.Accel * speed, baseline.MaxSpeed * speed, baseline.Brake, baseline.ArriveEpsilon, baseline.StepHz);

        // The extra of the late volley sprint: 1 + (s - 1) * factor, never below walking speed.
        public float Sprint(float sprint) => !active ? sprint : System.Math.Max(1f, 1f + (sprint - 1f) * volley);
    }
}
