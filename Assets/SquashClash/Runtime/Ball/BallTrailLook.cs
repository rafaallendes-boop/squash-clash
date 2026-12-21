using UnityEngine;

namespace SquashClash.Runtime.Ball
{
    /// <summary>
    /// How the ball's trail is drawn (spec 2026-12-21-show-court-trails-shadows, section 5): white, a clear tail and a nearly opaque head,
    /// over a wider, soft ink edge that cuts it out on light walls. Pure art: which points, for how long and whether it shows at all stay with
    /// LegibilityAids and the aids.* keys.
    /// </summary>
    public static class BallTrailLook
    {
        // Whole 8-bit values: a LineRenderer may keep its colours at 8 bits, and these must read back exactly.
        public static readonly Color Head = new Color32(255, 255, 255, 235), Tail = new Color32(255, 255, 255, 0);
        public static readonly Color Edge = new Color32(15, 13, 23, 82);
        /// <summary>Width at the head, in visual ball diameters (it was 1.4).</summary>
        public const float WidthInDiameters = 1.6f;
        /// <summary>The ink edge's width over the white trail's.</summary>
        public const float EdgeWidthFactor = 1.6f;
        public static readonly Color EdgeTail = new Color32(15, 13, 23, 0);
    }
}
