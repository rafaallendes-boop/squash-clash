using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    /// <summary>
    /// The soft shadow under each player (spec 2026-12-21-show-court-trails-shadows, section 5): a readable core that fades with a gaussian
    /// curve to nothing at the rim, on a footprint a little wider than the stance. Pure art: one quad, no shadow pass.
    /// </summary>
    public static class BlobShadowLook
    {
        /// <summary>The core's opacity, carried by the material colour (the texture holds the shape, 1 at the centre).</summary>
        public const float Core = .62f;
        /// <summary>Width (across) and depth (along the court) of the quad, in metres.</summary>
        public static readonly Vector2 Footprint = new Vector2(1.10f, .80f);
        private const float Falloff = 3f;
        private static Texture2D texture;

        /// <summary>The shape, 1 at the centre and 0 at the rim; <paramref name="radius"/> is a fraction of the half size.</summary>
        public static float Shape(float radius)
        {
            float r = Mathf.Clamp01(radius), floor = Mathf.Exp(-Falloff);
            return Mathf.Clamp01((Mathf.Exp(-Falloff * r * r) - floor) / (1 - floor));
        }

        public static float Alpha(float radius) => Core * Shape(radius);

        public static Texture2D Texture
        {
            get
            {
                if (texture != null) return texture;
                const int size = 64;
                texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                    { name = "Blob shadow", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + .5f) / size * 2 - 1, dy = (y + .5f) / size * 2 - 1;
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * Shape(Mathf.Sqrt(dx * dx + dy * dy))));
                    }
                texture.SetPixels32(pixels);
                texture.Apply(false, false);
                return texture;
            }
        }
    }
}
