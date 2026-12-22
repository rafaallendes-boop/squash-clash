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
        // Emergency switch and before/after comparison, never a player's setting.
        public static bool Enabled { get; set; } = true;

        public static FollowThrough At(float age, float power, CharacterView.StrokeShape shape, bool missed, float speed) => default;
    }
}
