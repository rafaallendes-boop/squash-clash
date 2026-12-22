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
        // Emergency switch and before/after comparison, never a player's setting.
        public static bool Enabled { get; set; } = true;

        // `paint` is the floor's own colour. `front` gives the colour of the front wall, tin included, at (x, height). `cue` is the light level of ArenaReaction.
        public static Color Light(Color paint, Vector3 floor, Vector3 eye, CourtDimensions court, Func<Vector2, Color> front, float cue) => Color.black;

        // How much of the figure the floor shows at a point (0..1), and in which colour.
        public static float Stain(Vector3 floor, Vector3 eye, FloorFigure figure, out Color colour)
        {
            colour = Color.black;
            return 0;
        }

        // `light` over `paint`, scaled back where it would pass the limit. A floor already brighter than that gets nothing.
        public static Color Capped(Color paint, Color light) => paint;

        public static Color Shade(Color paint, Vector3 floor, Vector3 eye, CourtDimensions court, Func<Vector2, Color> front, float cue) =>
            Enabled ? Capped(paint, Light(paint, floor, eye, court, front, cue)) : paint;
    }
}
