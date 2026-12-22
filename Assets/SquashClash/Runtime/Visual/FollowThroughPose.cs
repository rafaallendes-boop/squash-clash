using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // What the body adds to a stroke once the racket has left the ball. Degrees and metres; all zero means the pose of always.
    public struct FollowThrough
    {
        // Extra turn of the trunk the way the stroke already turns it, and how much the chest opens upward (a lob).
        public float Twist, Rise;
        // The hip toward the front wall, and down while the body settles.
        public float Forward, Dip;
        // How much the back heel comes off the floor (0..1).
        public float Heel;
    }

    // The end of the stroke (spec 2026-12-21-pase-pro-3d-show-court, section 2.4, D2), the pure curves, for both players. A function of the age of the
    // contact: it keeps no state, so a paused stroke stays still and nothing here can reach the simulation. View only.
    public static class FollowThroughPose
    {
        public const float StartSeconds = .12f, PeakSeconds = .34f, EndSeconds = .54f;
        public const float MaxTwist = 12f, MaxForward = .04f, MaxDip = .02f;
        private const float MaxRise = 9f;
        // The first steps back to the T still show the finish; near top speed (4.8 m/s) nothing of it is left to hold the player back.
        private const float WalkSpeed = 1.4f, RunSpeed = 4.4f;
        // Emergency switch and before/after comparison, never a player's setting.
        public static bool Enabled { get; set; } = true;

        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        // A soft stroke keeps a third of it. A drop is all hand, a volley short and firm, and a lob sends the body up more than around.
        private static float Amount(float power, CharacterView.StrokeShape shape)
        {
            float amount = Mathf.Lerp(.35f, 1, Mathf.Clamp01(power));
            return shape == CharacterView.StrokeShape.Drop ? amount * .25f : shape == CharacterView.StrokeShape.Volley ? amount * .4f : amount;
        }

        public static FollowThrough At(float age, float power, CharacterView.StrokeShape shape, bool missed, float speed)
        {
            if (missed || age <= StartSeconds || age >= EndSeconds) return default;
            float amount = Amount(power, shape) * (1 - Smooth((speed - WalkSpeed) / (RunSpeed - WalkSpeed)));
            bool lob = shape == CharacterView.StrokeShape.Lob;
            // Out with the racket, then back; the hip only drops on the way back, once the weight has arrived.
            float body = amount * (age <= PeakSeconds ? Smooth((age - StartSeconds) / (PeakSeconds - StartSeconds)) : 1 - Smooth((age - PeakSeconds) / (EndSeconds - PeakSeconds)));
            float settle = Mathf.Sin(Mathf.PI * Mathf.Clamp01((age - PeakSeconds) / (EndSeconds - PeakSeconds)));
            return new FollowThrough
            {
                Twist = MaxTwist * body * (lob ? .6f : 1), Rise = lob ? MaxRise * body : 0,
                Forward = MaxForward * body, Dip = MaxDip * amount * settle * settle, Heel = body
            };
        }
    }
}
