using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // What the figure reads each frame to pose its mobility (SP-94). Plain values copied from game state; nothing here
    // points back at the simulation, so the curves can never write to it.
    public struct MobilityInput
    {
        public bool OwnReception, Approaching, Recovering, Waiting, Serving;
        // Distance from the drawn player's root to the front wall (world z), metres.
        public float FrontDistance;
    }

    // SP-94 player mobility, the pure curves (spec 2026-12-21-player-mobility-animations, section 3): split step,
    // early racket preparation, lunge on short balls and the smooth recovery to the T. View only: weights in 0..1
    // and the split-step hip offset in metres. RED skeleton: every weight is zero.
    public sealed class MobilityPose
    {
        public const float SplitSeconds = CharacterView.SplitStepSeconds, SplitSettleSeconds = .16f;
        public const float PrepRiseSeconds = .22f, PrepFallSeconds = .30f;
        public const float LungeAttackSeconds = .14f, LungeHoldUntil = .38f, LungeEndSeconds = .72f;
        public const float RecoverSeconds = .25f, ReadySeconds = .25f;
        public const float FrontFull = 2.2f, FrontNone = 3.6f;

        public float SplitHip { get; private set; }
        public float SplitLift { get; private set; }
        public float SplitOpen { get; private set; }
        public float SplitLand { get; private set; }
        public bool SplitStepping => false;
        public float EarlyPrep { get; private set; }
        public float Lunge { get; private set; }
        public float Recover { get; private set; }
        public float Ready { get; private set; }

        public static float Frontness(float frontDistance) => 0;
        public void TriggerSplit() { }
        public void TriggerStroke() { }
        public void Reset() { }
        public void Step(float dt, in MobilityInput input) { }
    }
}
