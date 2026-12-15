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

        // Display order of the radar.
        public static readonly PlayerAttribute[] Axes =
        {
            PlayerAttribute.Speed, PlayerAttribute.Endurance, PlayerAttribute.Power,
            PlayerAttribute.Control, PlayerAttribute.Volley, PlayerAttribute.Positioning
        };

        private readonly bool active;
        private readonly float speed, enduranceCost, power, control, volley, recovery, recoveryBetween;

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
        }

        // Player types 2 (spec 2026-12-13, section 12): stubs for the RED commit, replaced in the GREEN one.
        public float PowerFractionFor(SquashClash.Core.Shot.StrokeSide side, bool leftHanded) => PowerFraction;
        public float ControlFactorFor(SquashClash.Core.Shot.StrokeSide side, bool leftHanded) => ControlFactor;

        private static float Offset(PlayerProfile p, PlayerAttribute axis) => (p.Rating(axis) - PlayerCatalog.Neutral) / 50f;

        public static PlayerTraits For(PlayerProfile profile)
        {
            if (profile == null) return default;
            bool flat = true;
            foreach (var axis in Axes) flat &= profile.Rating(axis) == PlayerCatalog.Neutral;
            return flat ? default : new PlayerTraits(profile);
        }

        // Speed moves both acceleration and top speed; the original instance comes back when neutral.
        public MoveSettings Movement(MoveSettings baseline) => !active ? baseline : new MoveSettings(
            baseline.Accel * speed, baseline.MaxSpeed * speed, baseline.Brake, baseline.ArriveEpsilon, baseline.StepHz);

        // The extra of the late volley sprint: 1 + (s - 1) * factor, never below walking speed.
        public float Sprint(float sprint) => !active ? sprint : System.Math.Max(1f, 1f + (sprint - 1f) * volley);
    }
}
