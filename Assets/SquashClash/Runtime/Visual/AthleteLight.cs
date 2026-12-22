using SquashClash.Core.Court;
using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // The light of the drawn players, one rig per court (spec 2026-12-21-pase-pro-3d-show-court, section 2.1). Data and its arithmetic only: CourtView
    // writes it on the shared athletes' material when it builds a court. Cobre keeps the light it always had. Drawing only: nothing reads it back.
    public sealed class AthleteLight
    {
        // Emergency switch and before/after comparison, never a player's setting: off, every court lights the players as Cobre does.
        public static bool Enabled { get; set; } = true;

        // Toward the main light. Shade is the tint of the surfaces it does not reach.
        public Vector3 Key;
        public Color Shade;
        // The half tone between light and shade: its tint, and where on N·L it opens into full light.
        public Color Half = Color.white;
        public Vector2 HalfEdge = new Vector2(.1f, .3f);
        // The back light (alpha is its strength), where it comes from, and how much that direction counts (0: the whole outline, as it always was).
        public Color Rim;
        public Vector3 RimFrom = Vector3.up;
        public float RimFocus;
        // Light the floor sends back to the surfaces that look down (alpha is its strength).
        public Color Bounce = Color.clear;
        // Darkening at the feet: strength, and the height in metres where it is gone.
        public Vector2 Ground = new Vector2(0, .3f);
        // The highlight of the glossy parts. A vertex shines by 1 - alpha, so meshes with opaque colours have none.
        public Color Gloss = Color.clear;

        public static AthleteLight For(CourtThemeId court) => new AthleteLight
        {
            Key = new Vector3(-.45f, .85f, .30f), Shade = new Color(.68f, .62f, .71f), Rim = new Color(1f, .88f, .72f, .34f)
        };

        public static void Apply(Material material, CourtThemeId court) { }

        // The colour the shader gives a point of a player: `view` goes toward the camera, `height` is metres above the floor, `alpha` the vertex alpha.
        public Color Lit(Color paint, Vector3 normal, Vector3 view, float height = 1f, float alpha = 1f)
        {
            Vector3 n = normal.normalized;
            float lit = Step(-.06f, .10f, Vector3.Dot(n, Key.normalized));
            Color c = paint * Color.Lerp(Shade, Color.white, lit);
            float rim = 1 - Mathf.Clamp01(Vector3.Dot(n, view.normalized));
            c = Color.Lerp(c, Rim, rim * rim * rim * Rim.a);
            c.a = 1;
            return c;
        }

        private static float Step(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3 - 2 * t);
        }
    }
}
