using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // What the figure reads each frame to pose its mobility (SP-94). Plain values copied from game state; nothing here
    // points back at the simulation, so the curves can never write to it.
    public struct MobilityInput
    {
        public bool OwnReception, Approaching, Recovering, Waiting, Serving;
        // The point (or the match) is over: nothing new starts.
        public bool PointOver;
        // Distance from the drawn player's root to the front wall (world z), metres.
        public float FrontDistance;
    }

    // SP-94 player mobility, the pure curves (spec 2026-12-21-player-mobility-animations, section 3): split step,
    // early racket preparation, lunge on short balls and the smooth recovery to the T. View only: weights in 0..1
    // and the split-step offsets in metres. Every output is continuous in time and frozen while dt is zero (pause).
    public sealed class MobilityPose
    {
        public const float SplitSeconds = CharacterView.SplitStepSeconds, SplitSettleSeconds = .16f;
        public const float PrepRiseSeconds = .22f, PrepFallSeconds = .30f;
        public const float LungeAttackSeconds = .14f, LungeHoldUntil = .38f, LungeEndSeconds = .72f;
        public const float RecoverSeconds = .25f, ReadySeconds = .25f;
        public const float FrontFull = 2.2f, FrontNone = 3.6f;
        // Split step: it unweights during the first 40 % of the hop, then lands low until the settle is over.
        private const float SplitRise = .04f, SplitDrop = .075f, SplitFeetLift = .025f, RiseShare = .4f;
        // The lunge weight never moves faster than this, so a second stroke mid-lunge cannot cut it.
        private const float LungeRate = 12f, LungeFollow = 20f;

        private float splitClock = -1, lungeClock = -1, lungeAmplitude;
        private bool lungeFresh;
        // Whether the pending split step and lunge have been drawn at least once while the point was live. A trigger the
        // figure never drew before the point ended (the rest of the point ran without a frame) is dropped, not replayed.
        private bool splitDrawn, lungeDrawn;

        public float SplitHip { get; private set; }
        public float SplitLift { get; private set; }
        public float SplitOpen { get; private set; }
        public float SplitLand { get; private set; }
        public bool SplitStepping => splitClock >= 0;
        public float EarlyPrep { get; private set; }
        public float Lunge { get; private set; }
        public float Recover { get; private set; }
        public float Ready { get; private set; }

        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        // How far forward the player is: 1 near the front wall, 0 from 3.6 m back (the T is at 5.49 m).
        public static float Frontness(float frontDistance) => Mathf.Clamp01((FrontNone - frontDistance) / (FrontNone - FrontFull));

        public void TriggerSplit() { splitClock = 0; splitDrawn = false; }
        public void TriggerStroke() { lungeClock = 0; lungeFresh = true; lungeDrawn = false; }

        public void Reset()
        {
            splitClock = lungeClock = -1;
            lungeAmplitude = 0;
            lungeFresh = splitDrawn = lungeDrawn = false;
            SplitHip = SplitLift = SplitOpen = SplitLand = EarlyPrep = Lunge = Recover = Ready = 0;
        }

        public void Step(float dt, in MobilityInput input)
        {
            if (input.Serving)
            {
                // Waiting to serve: the figure stands still, as it always has.
                float ready = Ready;
                Reset();
                Ready = ready;
                return;
            }
            if (dt <= 0) return;

            if (input.PointOver)
            {
                // The point is over: nothing new starts. What is already showing finishes its own curve, without a cut.
                if (splitClock >= 0 && !splitDrawn) { splitClock = -1; SplitHip = SplitLift = SplitOpen = SplitLand = 0; }
                if (lungeClock >= 0 && !lungeDrawn) { lungeClock = -1; lungeAmplitude = 0; lungeFresh = false; }
            }
            else
            {
                splitDrawn |= splitClock >= 0;
                lungeDrawn |= lungeClock >= 0;
            }

            if (splitClock >= 0)
            {
                splitClock += dt;
                if (splitClock >= SplitSeconds + SplitSettleSeconds)
                {
                    splitClock = -1;
                    SplitHip = SplitLift = SplitOpen = SplitLand = 0;
                }
                else PoseSplit(splitClock);
            }

            bool prepare = input.OwnReception && input.Approaching;
            EarlyPrep = Mathf.MoveTowards(EarlyPrep, prepare ? 1 : 0, dt / (prepare ? PrepRiseSeconds : PrepFallSeconds));

            float lunge = 0;
            if (lungeClock >= 0)
            {
                float front = Frontness(input.FrontDistance);
                if (lungeFresh) { lungeAmplitude = front; lungeFresh = false; }
                else if (lungeClock < LungeHoldUntil) lungeAmplitude = Mathf.Lerp(lungeAmplitude, front, 1 - Mathf.Exp(-dt * LungeFollow));
                lungeClock += dt;
                float envelope = lungeClock < LungeAttackSeconds ? Smooth(lungeClock / LungeAttackSeconds)
                    : lungeClock < LungeHoldUntil ? 1
                    : 1 - Smooth((lungeClock - LungeHoldUntil) / (LungeEndSeconds - LungeHoldUntil));
                lunge = lungeAmplitude * envelope;
                if (lungeClock >= LungeEndSeconds) { lungeClock = -1; lungeAmplitude = 0; lunge = 0; }
            }
            Lunge = Mathf.MoveTowards(Lunge, lunge, dt * LungeRate);

            Recover = Mathf.MoveTowards(Recover, input.Recovering ? 1 : 0, dt / RecoverSeconds);
            Ready = Mathf.MoveTowards(Ready, input.Waiting ? 1 : 0, dt / ReadySeconds);
        }

        private void PoseSplit(float t)
        {
            float rise = RiseShare * SplitSeconds, end = SplitSeconds + SplitSettleSeconds;
            if (t < rise)
            {
                float up = Mathf.Sin(Mathf.PI * t / rise);
                SplitHip = SplitRise * up;
                SplitLift = SplitFeetLift * up;
                SplitLand = 0;
            }
            else
            {
                SplitLand = Mathf.Sin(Mathf.PI * (t - rise) / (end - rise));
                SplitHip = -SplitDrop * SplitLand;
                SplitLift = 0;
            }
            SplitOpen = t < rise ? Smooth(t / rise) : t <= SplitSeconds ? 1 : 1 - Smooth((t - SplitSeconds) / SplitSettleSeconds);
        }
    }
}
