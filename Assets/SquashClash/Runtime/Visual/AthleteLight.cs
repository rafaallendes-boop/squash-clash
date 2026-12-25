using SquashClash.Core.Court;
using UnityEngine;
using UnityEngine.Rendering;

namespace SquashClash.Runtime.Visual
{
    // The light of the drawn players, one rig per court (spec 2026-12-21-pase-pro-3d-show-court, section 2.1). Data and its arithmetic only: CourtView
    // writes it on the shared athletes' material when it builds a court. Cobre keeps the light it always had. Drawing only: nothing reads it back.
    public sealed class AthleteLight
    {
        // Emergency switch and before/after comparison, never a player's setting: off, every court lights the players as Cobre does.
        public static bool Enabled { get; set; } = true;
        // The same for the silhouettes on the floor: off, there is only the soft shadow at the feet.
        public static bool Silhouettes { get; set; } = true;

        // The LightMode of the pass that draws them.
        public const string SilhouettePass = "UniversalForwardOnly";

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
        // The silhouette on the floor (alpha is its strength), and where it falls: metres across the court and toward the camera per metre of height.
        // The lamps hang ahead of the players, so it falls in front of the legs, where the camera sees every step and every lunge.
        public Color Cast = Color.clear;
        public Vector2 Lean;

        private static readonly int ShadeColor = Shader.PropertyToID("_ShadeColor"), HalfColor = Shader.PropertyToID("_HalfColor"),
            HalfRange = Shader.PropertyToID("_HalfRange"), RimColor = Shader.PropertyToID("_RimColor"), RimDir = Shader.PropertyToID("_RimDir"),
            LightDir = Shader.PropertyToID("_LightDir"), BounceColor = Shader.PropertyToID("_BounceColor"),
            GroundShade = Shader.PropertyToID("_GroundShade"), GlossColor = Shader.PropertyToID("_GlossColor"),
            CastColor = Shader.PropertyToID("_CastColor"), CastLean = Shader.PropertyToID("_CastLean");

        private static Color Tint(uint rgb, float strength = 1) =>
            new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, strength);

        // On the Show Court the gantry hangs over the front wall, ahead of the players, and what the camera sees is their backs. The main light stands
        // for the second bank of a broadcast, above and a little from the camera; the gantry itself is the back light that cuts out head and shoulders.
        public static AthleteLight For(CourtThemeId court)
        {
            switch (court)
            {
                case CourtThemeId.Barrio: // fluorescent tubes straight above a pale wooden floor
                    return new AthleteLight
                    {
                        Key = new Vector3(-.10f, .93f, .36f), Shade = Tint(0xb3a79f), Half = new Color(.93f, .91f, .88f), HalfEdge = new Vector2(.08f, .30f),
                        Rim = Tint(0xfff2dc, .24f), RimFrom = new Vector3(0, .80f, -.60f), RimFocus = 1,
                        Bounce = Tint(0xc98f55, .22f), Ground = new Vector2(.22f, .28f), Gloss = Tint(0xfff2dc, .55f),
                        Cast = Tint(0x3a2413, .34f), Lean = new Vector2(.10f, .34f)
                    };
                case CourtThemeId.Noche: // two cold towers: a high side light, the other one behind
                    return new AthleteLight
                    {
                        Key = new Vector3(.52f, .74f, .42f), Shade = Tint(0x8c8fb0), Half = new Color(.88f, .90f, .96f), HalfEdge = new Vector2(.08f, .34f),
                        Rim = Tint(0xdce8ff, .36f), RimFrom = new Vector3(-.45f, .70f, -.55f), RimFocus = 1,
                        Bounce = Tint(0x4a5a80, .16f), Ground = new Vector2(.26f, .28f), Gloss = Tint(0xdce8ff, .65f),
                        Cast = Tint(0x04060f, .46f), Lean = new Vector2(-.34f, .50f)
                    };
                case CourtThemeId.Show:
                    return new AthleteLight
                    {
                        Key = new Vector3(-.25f, .92f, .30f), Shade = Tint(0x7f86ae), Half = new Color(.85f, .87f, .95f), HalfEdge = new Vector2(.06f, .28f),
                        Rim = Tint(0xeef4ff, .46f), RimFrom = new Vector3(0, .75f, -.66f), RimFocus = 1,
                        Bounce = Tint(0x1c2e5b, .42f), Ground = new Vector2(.34f, .30f), Gloss = Tint(0xeef4ff, .85f),
                        Cast = Tint(0x03040d, .46f), Lean = new Vector2(.18f, .46f)
                    };
                default: // Cobre, as it always was
                    return new AthleteLight
                    {
                        Key = new Vector3(-.45f, .85f, .30f), Shade = new Color(.68f, .62f, .71f), Rim = new Color(1f, .88f, .72f, .34f),
                        Cast = Tint(0x1c0f0c, .40f), Lean = new Vector2(.26f, .42f)
                    };
            }
        }

        // `onCourt`: there is a floor under them to take the silhouette. The portraits have none.
        public static void Apply(Material material, CourtThemeId court, bool onCourt = false)
        {
            var light = For(Enabled ? court : CourtThemeId.Cobre);
            material.SetVector(LightDir, light.Key);
            material.SetColor(ShadeColor, light.Shade);
            material.SetColor(HalfColor, light.Half);
            material.SetVector(HalfRange, light.HalfEdge);
            material.SetColor(RimColor, light.Rim);
            material.SetVector(RimDir, new Vector4(light.RimFrom.x, light.RimFrom.y, light.RimFrom.z, light.RimFocus));
            material.SetColor(BounceColor, light.Bounce);
            material.SetVector(GroundShade, light.Ground);
            material.SetColor(GlossColor, light.Gloss);
            material.SetColor(CastColor, onCourt && Silhouettes ? For(court).Cast : Color.clear);
            material.SetShaderPassEnabled(SilhouettePass, onCourt && Silhouettes); // nobody pays for a pass that draws nothing
            material.SetVector(CastLean, For(court).Lean);
            if (onCourt) material.renderQueue = (int)RenderQueue.Geometry + 100; // after the floor, which the silhouette darkens
        }

        // The colour the shader gives a point of a player: `view` goes toward the camera, `height` is metres above the floor, `alpha` the vertex alpha.
        public Color Lit(Color paint, Vector3 normal, Vector3 view, float height = 1f, float alpha = 1f)
        {
            Vector3 n = normal.normalized, toKey = Key.normalized, toEye = view.normalized;
            float facing = Vector3.Dot(n, toKey);
            Color open = Color.Lerp(Half, Color.white, Step(HalfEdge.x, HalfEdge.y, facing));
            Color tone = Color.Lerp(Shade, open, Step(-.06f, .10f, facing)) + Bounce * (Bounce.a * Mathf.Clamp01(-n.y));
            Color c = paint * tone * (1 - Ground.x * (1 - Step(0, Ground.y, height)));
            float rim = 1 - Mathf.Clamp01(Vector3.Dot(n, toEye));
            float back = Mathf.Lerp(1, Step(0, .6f, Vector3.Dot(n, RimFrom.normalized)), RimFocus);
            c = Color.Lerp(c, Rim, rim * rim * rim * Rim.a * back);
            c += Gloss * (Gloss.a * (1 - alpha) * Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n, (toKey + toEye).normalized)), 28));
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
