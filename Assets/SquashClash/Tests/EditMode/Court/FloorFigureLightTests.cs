using System;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Runtime.Court;
using UnityEngine;

namespace SquashClash.Core.Tests.Court
{
    // The players' stains obey the same limit of light as the rest of the varnish (spec 2026-12-21-pase-pro-3d-show-court, criteria 9 and 10),
    // even for the lightest kit under the brightest arena.
    public sealed class FloorFigureLightTests
    {
        private static readonly CourtDimensions Court = CourtDimensions.Standard();
        private static readonly Color BallFill = new Color32(214, 235, 38, 255);

        private static double Luminance(Color c)
        {
            double Lin(float v) => v <= .04045f ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4);
            return .2126 * Lin(c.r) + .7152 * Lin(c.g) + .0722 * Lin(c.b);
        }

        [Test]
        public void OnTheRealAtlas_ThePlayersStains_KeepTheBallsContrast()
        {
            var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(ImageConversion.LoadImage(atlas, File.ReadAllBytes("Assets/SquashClash/Runtime/Resources/Visual/Court-show.png")), Is.True);
                Color Tile(Rect tile, float u, float v) => atlas.GetPixelBilinear(Mathf.Lerp(tile.xMin, tile.xMax, u), Mathf.Lerp(tile.yMin, tile.yMax, v));
                Color Front(Vector2 at) => at.y < Court.TinTop ? Tile(CobreClub.Tin, at.x / Court.Width, at.y / Court.TinTop) : Tile(CobreClub.Front, at.x / Court.Width, at.y / Court.WallHeight);
                foreach (var eye in new[] { new Vector3(3.2f, 8, 14.75f), new Vector3(3.2f, 1.45f, 14.95f) })
                {
                    int seen = 0;
                    foreach (var feet in new[] { new Vector3(1.6f, 0, 2.2f), new Vector3(3.2f, 0, 5.5f), new Vector3(4.8f, 0, 6.6f) })
                    {
                        var white = new FloorFigure { Feet = feet, Shirt = Color.white, Shorts = Color.white, Strength = 1 };
                        for (float z = -.6f; z < 2.4f; z += .06f)
                            for (float x = -.6f; x < .6f; x += .06f)
                            {
                                var p = feet + new Vector3(x, 0, z);
                                Color paint = Tile(CobreClub.Floor, p.x / Court.Width, p.z / Court.Length);
                                Color alone = FloorReflection.Shade(paint, p, eye, Court, Front, 1), with = FloorReflection.Shade(paint, p, eye, Court, Front, 1, white);
                                if (Luminance(paint) >= FloorReflection.MaxLuminance) { Assert.That(with, Is.EqualTo(paint), "already bright, at " + p); continue; }
                                Assert.That(Luminance(with), Is.LessThanOrEqualTo(FloorReflection.MaxLuminance + 1e-4), "at " + p);
                                Assert.That((Luminance(BallFill) + .05) / (Luminance(with) + .05), Is.GreaterThanOrEqualTo(4.5), "at " + p);
                                if (Vector4.Distance(with, alone) > .02f) seen++;
                            }
                    }
                    Assert.That(seen, Is.GreaterThan(60), "the players are on the floor, from " + eye);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(atlas); }
        }
    }
}
