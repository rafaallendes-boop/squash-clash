using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // RED stub (SP-93): the trail as it is today.
    public static class RacketTrailLook
    {
        public const float SlowSpeed = 0f, FastSpeed = 0f, MaxAlpha = .7f, MaxWidth = .21f;
        public static float Alpha(float headSpeed) => MaxAlpha;
        public static float Width(float power) => .15f + .05f * power;
        public static Color Tint(Color side) => side;
    }
}
