using System;
using SquashClash.Core.Court;
using UnityEngine;

namespace SquashClash.Runtime.Court
{
    // A player as the floor sees one: a soft upright shape in two colours. Strength 0 is a figure that is not drawn.
    public struct FloorFigure
    {
        public Vector3 Feet;
        public Color Shirt, Shorts;
        public float Strength;
    }

    // The varnish of the Show Court (spec 2026-12-21-pase-pro-3d-show-court, section 2.2): what its floor reflects, worked out from the box of the court
    // instead of drawn again. CobreCourt.shader runs a copy of this arithmetic for each pixel; ZFloorReflectionTests compares the two. The ball is never
    // reflected: a second citron point on the floor would lie about its height. Drawing only.
    public static class FloorReflection
    {
        // The reflection adds light up to this luminance (WCAG, linear): the ball keeps a contrast of 4.6 over it.
        public const float MaxLuminance = .12f;
        // Height on the front wall, in metres, above which nothing is reflected: the wordmark must not be read on the floor.
        public const float FrontReach = 2.5f;
        // How much the varnish gives back looking down on it, and along it.
        private const float Steep = .24f, Grazing = .62f;
        // The tin is lit from the front and is the first thing the floor meets: its red is the signature of this court.
        private const float TinGain = 2.7f, Corner = .15f;
        // The whole tin gives the red of its shaded foot, the only rows far enough from the lettering for the compressed atlas of the iPhone, and melts at its upper edge: colour on the boards, never a mirrored name.
        private const float TinRow = .02f, TinEdge = .1f;
        // A player on the boards: full up to Core from the axis, gone at Edge. The upright shape melts between the thighs and the chest: varnish, not a mirror.
        private const float Core = .08f, Edge = .34f, FadeFrom = .05f, FadeTo = 1.15f, WaistFrom = .6f, WaistTo = .95f;
        // The varnish evens out the kits: dark shorts still show next to the feet, and a white shirt is no bright patch away from them.
        private const float BodyGain = .85f, BodyKnee = .15f;
        private const float LampHalfHeight = 1.15f, LampHalfWidth = 4.6f;
        private static readonly Color SideWall = new Color(.075f, .125f, .26f), LampLight = new Color(.40f, .45f, .56f);
        private static readonly int FloorGlow = Shader.PropertyToID("_FloorGlow"), FloorWall = Shader.PropertyToID("_FloorWall"), FloorTin = Shader.PropertyToID("_FloorTin");
        private static readonly int[] FigureAt = { Shader.PropertyToID("_FloorFigure0"), Shader.PropertyToID("_FloorFigure1") };
        private static readonly int[] FigureShirt = { Shader.PropertyToID("_FloorShirt0"), Shader.PropertyToID("_FloorShirt1") };
        private static readonly int[] FigureShorts = { Shader.PropertyToID("_FloorShorts0"), Shader.PropertyToID("_FloorShorts1") };
        // Emergency switch and before/after comparison, never a player's setting.
        public static bool Enabled { get; set; } = true;

        // `paint` is the floor's own colour. `front` gives the colour of the front wall, tin included, at (x, height). `cue` is the light level of ArenaReaction.
        public static Color Light(Color paint, Vector3 floor, Vector3 eye, CourtDimensions court, Func<Vector2, Color> front, float cue,
            FloorFigure first = default, FloorFigure second = default)
        {
            Vector3 look = (floor - eye).normalized;
            // The mirrored ray: same way along the floor, up instead of down. It leaves through the front wall or, before it, through a side one.
            var ray = new Vector3(look.x, Mathf.Max(1e-4f, -look.y), Mathf.Min(-1e-4f, look.z));
            float gloss = Mathf.Lerp(Steep, Grazing, Mathf.Pow(1 - ray.y, 3));
            float toFront = floor.z / -ray.z, across = floor.x + ray.x * toFront, height = ray.y * toFront;
            // The corner between both walls is soft: a hard red-to-navy edge would shimmer on the boards.
            float ahead = Step(-Corner, Corner, across) * Step(-Corner, Corner, court.Width - across), share = 1 - Step(.3f, FrontReach, height);
            float toSide = (ray.x > 0 ? court.Width - floor.x : floor.x) / Mathf.Max(1e-4f, Mathf.Abs(ray.x));
            bool tin = height < court.TinTop;
            Color wall = ahead * share > 0 ? front(new Vector2(Mathf.Clamp(across, 0, court.Width), tin ? court.TinTop * TinRow : height)) * share : Color.black;
            wall *= Step(0, TinEdge, Mathf.Abs(height - court.TinTop)) * (tin ? TinGain : 1);
            Color light = Color.Lerp(SideWall * (1 - Step(.3f, FrontReach, ray.y * toSide)), wall, ahead);
            // The bar of lamps, over the front wall. The painted joints between the boards hold less varnish.
            float toLamps = (floor.z + CobreClub.GantryDepth) / -ray.z;
            float off = Mathf.Abs(ray.y * toLamps - court.WallHeight - CobreClub.GantryRise - .03f) / LampHalfHeight;
            float aside = Mathf.Max(0, Mathf.Abs(floor.x + ray.x * toLamps - court.Width * .5f) - LampHalfWidth);
            float band = Mathf.Clamp01(1 - off * off) * Mathf.Clamp01(1 - aside);
            float boards = Step(.05f, .19f, (paint.r + paint.g + paint.b) / 3);
            light += LampLight * (band * band * Mathf.Lerp(.35f, 1, boards) * (.75f + .6f * cue));
            // Whoever stands on the way of the ray hides the wall and the lamps behind.
            light = Body(light, floor, eye, first);
            light = Body(light, floor, eye, second);
            light *= gloss;
            light.a = 1;
            return light;
        }

        // How much of the figure the floor shows at a point (0..1), and in which colour.
        public static float Stain(Vector3 floor, Vector3 eye, FloorFigure figure, out Color colour)
        {
            Vector3 look = (floor - eye).normalized;
            var ray = new Vector3(look.x, Mathf.Max(1e-4f, -look.y), Mathf.Min(-1e-4f, look.z));
            float run = Mathf.Max(1e-5f, new Vector2(ray.x, ray.z).magnitude);
            var way = new Vector2(ray.x, ray.z) / run;
            var to = new Vector2(figure.Feet.x - floor.x, figure.Feet.z - floor.z);
            // How far along the ray it passes the player, how far beside, and how high. Behind the player only the edge of the feet is left.
            float along = Vector2.Dot(to, way), side = to.x * way.y - to.y * way.x;
            float off = new Vector2(side, 2 * Mathf.Min(0, along)).magnitude, height = ray.y / run * Mathf.Max(0, along);
            colour = Color.Lerp(figure.Shorts, figure.Shirt, Step(WaistFrom, WaistTo, height));
            return figure.Strength * (1 - Step(Core, Edge, off)) * (1 - Step(FadeFrom, FadeTo, height));
        }

        private static Color Body(Color light, Vector3 floor, Vector3 eye, FloorFigure figure)
        {
            float share = Stain(floor, eye, figure, out var colour);
            return Color.Lerp(light, colour * (BodyGain / (BodyKnee + Mathf.Max(colour.r, Mathf.Max(colour.g, colour.b)))), share);
        }

        // One player, told to the floor. Colours go as they are: the project works in gamma space.
        public static void Tell(Material material, int index, FloorFigure figure)
        {
            material.SetVector(FigureAt[index], new Vector4(figure.Feet.x, figure.Feet.z, figure.Strength, 0));
            material.SetVector(FigureShirt[index], figure.Shirt);
            material.SetVector(FigureShorts[index], figure.Shorts);
        }

        // `light` over `paint`, scaled back where it would pass the limit. A floor already brighter than that gets nothing.
        public static Color Capped(Color paint, Color light)
        {
            float bare = Luminance(paint);
            if (bare >= MaxLuminance) return paint;
            var sum = new Color(paint.r + light.r, paint.g + light.g, paint.b + light.b, paint.a);
            float full = Luminance(sum);
            if (full <= MaxLuminance) return sum;
            // Luminance is convex in the light added, so the straight line between both ends never passes the limit.
            float part = (MaxLuminance - bare) / (full - bare);
            return new Color(paint.r + light.r * part, paint.g + light.g * part, paint.b + light.b * part, paint.a);
        }

        private static float Luminance(Color c) => .2126f * Linear(c.r) + .7152f * Linear(c.g) + .0722f * Linear(c.b);
        private static float Linear(float v) => v <= .04045f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);

        private static float Step(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3 - 2 * t);
        }

        // Written on the court's material when it is built. Strength 0 on the other courts and when switched off: their floor takes no new branch.
        public static void Apply(Material material, CourtDimensions court, CourtThemeId theme)
        {
            bool on = Enabled && theme == CourtThemeId.Show;
            Rect wall = CobreClub.Front, tin = CobreClub.Tin;
            material.SetVector(FloorGlow, new Vector4(on ? 1 : 0, court.TinTop, 0, 0));
            material.SetVector(FloorWall, new Vector4(wall.x, wall.y, wall.width, wall.height));
            material.SetVector(FloorTin, new Vector4(tin.x, tin.y, tin.width, tin.height));
        }

        public static Color Shade(Color paint, Vector3 floor, Vector3 eye, CourtDimensions court, Func<Vector2, Color> front, float cue,
            FloorFigure first = default, FloorFigure second = default) =>
            Enabled ? Capped(paint, Light(paint, floor, eye, court, front, cue, first, second)) : paint;
    }
}
