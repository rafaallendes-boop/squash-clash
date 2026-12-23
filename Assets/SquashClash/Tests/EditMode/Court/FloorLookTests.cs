using System;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Visual;
using UnityEngine;

namespace SquashClash.Core.Tests.Court
{
    // Two things the captures of 22 dic 2026 showed and no test saw (spec 2026-12-21-pase-pro-3d-show-court, section 2.2): the wordmark of the tin came out
    // on the boards as a bar code, and a player's shirt as a patch on its own, away from the feet.
    public sealed class FloorLookTests
    {
        private static readonly CourtDimensions Court = CourtDimensions.Standard();
        private static readonly Color Boards = new Color(.196f, .184f, .235f);
        private static readonly Vector3 Match = new Vector3(3.2f, 8, 14.75f), Low = new Vector3(3.2f, 1.45f, 14.95f);

        private static float Luminance(Color c)
        {
            float Lin(float v) => v <= .04045f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);
            return .2126f * Lin(c.r) + .7152f * Lin(c.g) + .0722f * Lin(c.b);
        }

        [Test]
        public void TheTin_IsReflectedAsPlainRed_WithoutItsLettering()
        {
            var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(ImageConversion.LoadImage(atlas, File.ReadAllBytes("Assets/SquashClash/Runtime/Resources/Visual/Court-show.png")), Is.True);
                Color Tile(Rect tile, float u, float v) => atlas.GetPixelBilinear(Mathf.Lerp(tile.xMin, tile.xMax, u), Mathf.Lerp(tile.yMin, tile.yMax, v));
                Color Front(Vector2 at) => at.y < Court.TinTop ? Tile(CobreClub.Tin, at.x / Court.Width, at.y / Court.TinTop) : Tile(CobreClub.Front, at.x / Court.Width, at.y / Court.WallHeight);
                foreach (var eye in new[] { Match, Low })
                {
                    float least = 1, most = 0;
                    for (float x = .6f; x < Court.Width - .6f; x += .02f)
                    {
                        var light = FloorReflection.Light(Boards, new Vector3(x, 0, .4f), eye, Court, Front, 0);
                        Assert.That(light.r, Is.GreaterThan(light.g * 3), $"red at x {x} from {eye}");
                        least = Mathf.Min(least, light.g); most = Mathf.Max(most, light.g);
                    }
                    Assert.That(most - least, Is.LessThan(4f / 255), "no letters across the court, from " + eye);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(atlas); }
        }

        [Test]
        public void EveryKit_ShinesMostAtTheFeet_AndFadesUpTheBody()
        {
            var feet = new Vector3(3.2f, 0, 5.4f);
            foreach (string id in new[] { AthleteModel.AllRound, AthleteModel.Retriever, AthleteModel.Finisher, AthleteModel.Tactician })
                foreach (bool away in new[] { false, true })
                    foreach (var eye in new[] { Match, Low })
                    {
                        var kit = AthleteModel.Kit(id, away);
                        var figure = new FloorFigure { Feet = feet, Shirt = kit.Shirt, Shorts = kit.Shorts, Strength = 1 };
                        float last = 1;
                        foreach (float height in new[] { .15f, .35f, .5f, .65f, .8f, .95f })
                        {
                            // Where the mirrored ray passes the player at that height.
                            var at = feet + new Vector3(0, 0, height * (eye.z - feet.z) / (eye.y + height));
                            float added = Luminance(FloorReflection.Shade(Boards, at, eye, Court, _ => Color.black, 0, figure)) - Luminance(FloorReflection.Shade(Boards, at, eye, Court, _ => Color.black, 0));
                            if (height < .2f) Assert.That(added, Is.GreaterThan(.012f), $"{id}, away {away}: seen next to the feet, from {eye}");
                            Assert.That(added, Is.LessThanOrEqualTo(last + 1e-5f), $"{id}, away {away}: no patch on its own at {height} m, from {eye}");
                            last = added;
                        }
                    }
        }
    }
}
