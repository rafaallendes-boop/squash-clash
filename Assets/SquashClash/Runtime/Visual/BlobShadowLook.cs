using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // RED stub (SP-93): the shadow as it is today.
    public static class BlobShadowLook
    {
        public const float Core = .42f;
        public static readonly Vector2 Footprint = new Vector2(.95f, .68f);
        public static float Alpha(float radius) => Core;
        public static Texture2D Texture => VisualKit.SoftDisc;
    }
}
