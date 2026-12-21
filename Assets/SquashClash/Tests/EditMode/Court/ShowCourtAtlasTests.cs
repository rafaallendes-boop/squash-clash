using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Runtime.Court;
using UnityEngine;

namespace SquashClash.Core.Tests.Court
{
    // The Show Court atlas (spec 2026-12-21-show-court-trails-shadows, section 3): navy front wall, dark glossy floor, the «SQUASH TITANS»
    // mark only outside the live area, and a ball at least as readable as on Cobre on every surface.
    public sealed class ShowCourtAtlasTests
    {
        private const string VisualDir = "Assets/SquashClash/Runtime/Resources/Visual/";
        private const float OutLine = 4.57f;

        private static Texture2D Load(string file)
        {
            Assert.That(File.Exists(VisualDir + file), Is.True, file + " exists");
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Assert.That(ImageConversion.LoadImage(texture, File.ReadAllBytes(VisualDir + file)), Is.True);
            return texture;
        }

        private static IEnumerable<Color> Pixels(Texture2D atlas, Rect patch, Func<float, float, bool> inside)
        {
            int x0 = Mathf.RoundToInt(patch.xMin * 1024), x1 = Mathf.RoundToInt(patch.xMax * 1024);
            int y0 = Mathf.RoundToInt(patch.yMin * 1024), y1 = Mathf.RoundToInt(patch.yMax * 1024);
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float u = (x - x0 + .5f) / (x1 - x0), v = (y - y0 + .5f) / (y1 - y0);
                    if (inside(u, v)) yield return atlas.GetPixel(x, y);
                }
        }

        private static Color Mean(IEnumerable<Color> pixels)
        {
            double r = 0, g = 0, b = 0; int n = 0;
            foreach (var c in pixels) { r += c.r; g += c.g; b += c.b; n++; }
            Assert.That(n, Is.GreaterThan(0));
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

        private static bool NearWhite(Color c) => c.r > .86f && c.g > .86f && c.b > .86f;
        private static bool Red(Color c) => c.r > .60f && c.g < .22f && c.b < .25f;

        private static readonly Color BallFill = new Color32(214, 235, 38, 255);
        private static readonly Color BallInk = new Color(.064f, .047f, .086f);
        private static double Readability(Color surface) => Math.Max(Contrast(BallFill, surface), Contrast(BallInk, surface));

        private static bool FrontLive(float u, float v) => v * 6 < OutLine;
        private static bool SideLive(float u, float v) => v * 6 < OutLine - 2.44f * u;
        // The front frieze: above the out line and below the top coping.
        private static bool FrontFrieze(float u, float v) => v * 6 > OutLine + .16f && v < .97f;

        [Test]
        public void Atlas_IsTheShowCourtsOwn1024Texture()
        {
            Assert.That(CourtPalette.AtlasPath(CourtThemeId.Show), Is.EqualTo("Visual/Court-show"));
            var texture = Resources.Load<Texture2D>("Visual/Court-show");
            Assert.That(texture, Is.Not.Null);
            Assert.That(texture.width, Is.EqualTo(1024));
            Assert.That(texture.height, Is.EqualTo(1024));
        }

        [Test]
        public void FrontWall_IsDarkNavy_AndTheSideWallsDarkerStill()
        {
            var atlas = Load("Court-show.png");
            try
            {
                var front = Mean(Pixels(atlas, CobreClub.Front, FrontLive));
                var side = Mean(Pixels(atlas, CobreClub.Side, SideLive));
                TestContext.WriteLine("SHOW front=" + front + " side=" + side);
                Assert.That(front.b, Is.GreaterThan(front.r * 2f), "navy: blue well above red");
                Assert.That(front.b, Is.GreaterThan(front.g * 1.3f), "navy: blue above green");
                Assert.That(Luminance(front), Is.InRange(.012, .06), "dark, but a lit navy rather than black");
                Assert.That(side.b, Is.GreaterThan(side.r * 2f), "the side walls are navy too");
                Assert.That(Luminance(side), Is.LessThan(Luminance(front)), "and darker, so the planes separate");
            }
            finally { UnityEngine.Object.DestroyImmediate(atlas); }
        }

        [Test]
        public void Floor_IsDark_WithLongBrightReflections()
        {
            var atlas = Load("Court-show.png");
            try
            {
                var lum = new List<double>();
                foreach (var c in Pixels(atlas, CobreClub.Floor, (u, v) => true)) lum.Add(Luminance(c));
                lum.Sort();
                double median = lum[lum.Count / 2], p99 = lum[(int)(lum.Count * .99)];
                TestContext.WriteLine("SHOW floor median=" + median.ToString("F4") + " p99=" + p99.ToString("F4"));
                Assert.That(median, Is.LessThan(.035), "a dark floor");
                Assert.That(p99, Is.GreaterThan(median * 3.5), "a glossy floor: the lights reflect in it");
            }
            finally { UnityEngine.Object.DestroyImmediate(atlas); }
        }

        [Test]
        public void Brand_IsWhiteOnTheFrieze_AndOnTheRedTin_AndNeverInTheLiveArea()
        {
            var atlas = Load("Court-show.png");
            try
            {
                int frieze = 0, friezeAll = 0;
                foreach (var c in Pixels(atlas, CobreClub.Front, FrontFrieze)) { friezeAll++; if (NearWhite(c)) frieze++; }
                int live = 0, liveAll = 0;
                foreach (var c in Pixels(atlas, CobreClub.Front, FrontLive)) { liveAll++; if (NearWhite(c)) live++; }
                int tinWhite = 0, tinRed = 0, tinAll = 0;
                foreach (var c in Pixels(atlas, CobreClub.Tin, (u, v) => true)) { tinAll++; if (NearWhite(c)) tinWhite++; if (Red(c)) tinRed++; }
                TestContext.WriteLine($"SHOW brand frieze={frieze}/{friezeAll} live={live}/{liveAll} tinWhite={tinWhite} tinRed={tinRed}/{tinAll}");
                Assert.That(frieze, Is.GreaterThan(friezeAll * .04), "the wordmark is on the front frieze");
                Assert.That(live, Is.LessThan(liveAll / 2000 + 1), "the live area of the front wall carries no mark");
                Assert.That(tinRed, Is.GreaterThan(tinAll / 2), "the tin is red");
                Assert.That(tinWhite, Is.GreaterThan(tinAll * .03), "and carries the wordmark in white");
            }
            finally { UnityEngine.Object.DestroyImmediate(atlas); }
        }

        [Test]
        public void BallReadsAtLeastAsWellAsOnCobre_OnEverySurface()
        {
            var show = Load("Court-show.png");
            var cobre = Load("Cobre.png");
            try
            {
                string[] names = { "front wall", "floor", "side wall" };
                Rect[] patches = { CobreClub.Front, CobreClub.Floor, CobreClub.Side };
                Func<float, float, bool>[] live = { FrontLive, (u, v) => true, SideLive };
                for (int i = 0; i < 3; i++)
                {
                    double s = Readability(Mean(Pixels(show, patches[i], live[i])));
                    double c = Readability(Mean(Pixels(cobre, patches[i], live[i])));
                    TestContext.WriteLine("CONTRAST Show " + names[i] + " " + s.ToString("F2") + " vs Cobre " + c.ToString("F2"));
                    Assert.That(s, Is.GreaterThanOrEqualTo(c), names[i]);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(show); UnityEngine.Object.DestroyImmediate(cobre); }
        }
    }
}
