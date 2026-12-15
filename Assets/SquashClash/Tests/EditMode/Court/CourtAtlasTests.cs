using System;
using System.IO;
using System.Security.Cryptography;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Runtime.Court;
using UnityEngine;

namespace SquashClash.Core.Tests.Court
{
    // The three court atlases (spec 2026-12-13-canchas): Cobre is untouched and the ball reads at least as well on every other court.
    public sealed class CourtAtlasTests
    {
        private const string VisualDir = "Assets/SquashClash/Runtime/Resources/Visual/";
        // SHA-256 of Visual/Cobre.png at bec9cdae, before this work.
        private const string CobreSha = "dc407e2df84e2445efefed2855b1a1dc99fea028012cd46f3b8f9d2c9a2352a8";
        private static readonly CourtThemeId[] All = { CourtThemeId.Barrio, CourtThemeId.Cobre, CourtThemeId.Noche };

        private static string FileOf(CourtThemeId id) => VisualDir + (id == CourtThemeId.Cobre ? "Cobre.png" : "Court-" + CourtThemes.Key(id) + ".png");

        private static Texture2D Load(CourtThemeId id)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Assert.That(ImageConversion.LoadImage(texture, File.ReadAllBytes(FileOf(id))), Is.True);
            return texture;
        }

        [Test]
        public void Atlases_ExistAt1024_WithCobreUntouched()
        {
            foreach (var id in All)
            {
                var texture = Resources.Load<Texture2D>(CourtPalette.AtlasPath(id));
                Assert.That(texture, Is.Not.Null, id.ToString());
                Assert.That(texture.width, Is.EqualTo(1024), id.ToString());
                Assert.That(texture.height, Is.EqualTo(1024), id.ToString());
            }
            Assert.That(CourtPalette.AtlasPath(CourtThemeId.Cobre), Is.EqualTo("Visual/Cobre"));
            Assert.That(CourtPalette.AtlasPath(CourtThemeId.Barrio), Is.EqualTo("Visual/Court-barrio"));
            Assert.That(CourtPalette.AtlasPath(CourtThemeId.Noche), Is.EqualTo("Visual/Court-noche"));
            using (var sha = SHA256.Create())
            {
                string hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(FileOf(CourtThemeId.Cobre)))).Replace("-", "").ToLowerInvariant();
                Assert.That(hash, Is.EqualTo(CobreSha));
            }
        }

        // The mean sRGB colour of the playable part of a patch. CourtView paints these three surfaces with a white vertex tint, so the
        // atlas is all there is. Front: below the frieze (v*6 < 4.57). Side: below the sloping cladding. Floor: all of it.
        private static Color Mean(Texture2D atlas, Rect patch, Func<float, float, bool> playable)
        {
            int x0 = Mathf.RoundToInt(patch.xMin * 1024), x1 = Mathf.RoundToInt(patch.xMax * 1024);
            int y0 = Mathf.RoundToInt(patch.yMin * 1024), y1 = Mathf.RoundToInt(patch.yMax * 1024);
            double r = 0, g = 0, b = 0; int n = 0;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float u = (x - x0 + .5f) / (x1 - x0), v = (y - y0 + .5f) / (y1 - y0);
                    if (!playable(u, v)) continue;
                    var c = atlas.GetPixel(x, y);
                    r += c.r; g += c.g; b += c.b; n++;
                }
            return new Color((float)(r / n), (float)(g / n), (float)(b / n));
        }

        private static double Luminance(Color c)
        {
            double Lin(float v) => v <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4);
            return .2126 * Lin(c.r) + .7152 * Lin(c.g) + .0722 * Lin(c.b);
        }

        private static double Contrast(Color a, Color b)
        {
            double la = Luminance(a), lb = Luminance(b);
            return (Math.Max(la, lb) + .05) / (Math.Min(la, lb) + .05);
        }

        private static readonly Color BallFill = new Color32(214, 235, 38, 255);
        // CobreBall.shader: ink = half3(.064, .047, .086).
        private static readonly Color BallInk = new Color(.064f, .047f, .086f);

        // The ball is read by its fill and by its ink rim: the better of the two counts.
        private static double Readability(Color surface) => Math.Max(Contrast(BallFill, surface), Contrast(BallInk, surface));

        private static double[] Surfaces(CourtThemeId id)
        {
            var atlas = Load(id);
            try
            {
                return new[]
                {
                    Readability(Mean(atlas, CobreClub.Front, (u, v) => v * 6 < 4.57f)),
                    Readability(Mean(atlas, CobreClub.Floor, (u, v) => true)),
                    Readability(Mean(atlas, CobreClub.Side, (u, v) => v * 6 < 4.57f - 2.44f * u))
                };
            }
            finally { UnityEngine.Object.DestroyImmediate(atlas); }
        }

        [Test]
        public void BallStaysReadable_OnEverySurface()
        {
            var cobre = Surfaces(CourtThemeId.Cobre);
            string[] names = { "front wall", "floor", "side wall" };
            foreach (var id in new[] { CourtThemeId.Barrio, CourtThemeId.Noche })
            {
                var themed = Surfaces(id);
                for (int i = 0; i < 3; i++)
                {
                    TestContext.WriteLine("CONTRAST " + id + " " + names[i] + " " + themed[i].ToString("F2") + " vs Cobre " + cobre[i].ToString("F2"));
                    Assert.That(themed[i], Is.GreaterThanOrEqualTo(cobre[i]), id + " " + names[i]);
                }
            }
        }
    }
}
