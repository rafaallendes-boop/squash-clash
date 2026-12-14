using SquashClash.Core.Rally;

namespace SquashClash.Core.Players
{
    public readonly struct PlayerTraits
    {
        public static readonly PlayerAttribute[] Axes =
        {
            PlayerAttribute.Speed, PlayerAttribute.Endurance, PlayerAttribute.Power,
            PlayerAttribute.Control, PlayerAttribute.Volley, PlayerAttribute.Positioning
        };
        public static PlayerTraits Neutral => default;
        public bool IsNeutral => true;
        public float SpeedFactor => 0f;
        public float EnduranceCostFactor => 0f;
        public float PowerFraction => 1f;
        public float ControlFactor => 0f;
        public float VolleySprintFactor => 0f;
        public float RecoveryFactor => 0f;
        public static PlayerTraits For(PlayerProfile profile) => default;
        public MoveSettings Movement(MoveSettings baseline) => baseline;
        public float Sprint(float sprint) => sprint;
    }
}
