using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Runtime.Court;
using UnityEngine;

namespace SquashClash.Core.Tests.Court
{
    // The Show Court's varnish (spec 2026-12-21-pase-pro-3d-show-court, section 5, criteria 9 to 11): the pure part. RED-first: the skeleton reflects nothing.
    public sealed class FloorReflectionTests
    {
        private static readonly CourtDimensions Court = CourtDimensions.Standard();
        // DefaultPreset: camera.height 8, camera.backOffset 5. The low seat is the court-level shot of the replay.
        private static readonly Vector3 Match = new Vector3(3.2f, 8, 14.75f), Low = new Vector3(3.2f, 1.45f, 14.95f);
        private static readonly Color BallFill = new Color32(214, 235, 38, 255);
        private static readonly Color Varnish = new Color(.196f, .184f, .235f);
        private Texture2D atlas;

        [OneTimeSetUp]
        public void Load()
        {
            atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Assert.That(ImageConversion.LoadImage(atlas, File.ReadAllBytes("Assets/SquashClash/Runtime/Resources/Visual/Court-show.png")), Is.True);
        }

        [OneTimeTearDown]
        public void Unload() => UnityEngine.Object.DestroyImmediate(atlas);

        private Color Tile(Rect tile, float u, float v) => atlas.GetPixelBilinear(Mathf.Lerp(tile.xMin, tile.xMax, u), Mathf.Lerp(tile.yMin, tile.yMax, v));
        private Color Paint(Vector3 p) => Tile(CobreClub.Floor, p.x / Court.Width, p.z / Court.Length);
        private Color Front(Vector2 at) => at.y < Court.TinTop ? Tile(CobreClub.Tin, at.x / Court.Width, at.y / Court.TinTop) : Tile(CobreClub.Front, at.x / Court.Width, at.y / Court.WallHeight);
        private static Color White(Vector2 at) => Color.white;
        private static Color Black(Vector2 at) => Color.black;

        private static double Luminance(Color c)
        {
            double Lin(float v) => v <= .04045f ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4);
            return .2126 * Lin(c.r) + .7152 * Lin(c.g) + .0722 * Lin(c.b);
        }

        private static double Contrast(Color a, Color b)
        {
            double la = Luminance(a), lb = Luminance(b);
            return (Math.Max(la, lb) + .05) / (Math.Min(la, lb) + .05);
        }

        private static bool Same(Color a, Color b) => a.r == b.r && a.g == b.g && a.b == b.b;

        private static IEnumerable<Vector3> Grid(float step)
        {
            for (float z = step * .5f; z < Court.Length; z += step)
                for (float x = step * .5f; x < Court.Width; x += step) yield return new Vector3(x, 0, z);
        }

        [Test]
        public void TheReflection_StopsAtItsLuminance_AndAddsNothingToABrighterFloor()
        {
            var lights = new[] { new Color(.05f, .06f, .08f), new Color(.6f, .1f, .1f), Color.white };
            for (float level = 0; level <= 1; level += .05f)
                foreach (var light in lights)
                {
                    var paint = new Color(level, level * .92f, Mathf.Min(1, level * 1.1f));
                    var got = FloorReflection.Capped(paint, light);
                    if (Luminance(paint) >= FloorReflection.MaxLuminance) Assert.That(Same(got, paint), Is.True, "already bright: " + paint);
                    else
                    {
                        Assert.That(Luminance(got), Is.LessThanOrEqualTo(FloorReflection.MaxLuminance + 1e-4), paint + " + " + light);
                        Assert.That(Luminance(got), Is.GreaterThan(Luminance(paint)), paint + " + " + light);
                    }
                }
            var faint = new Color(.02f, .02f, .03f);
            var sum = FloorReflection.Capped(Varnish, faint);
            Assert.That(sum.b, Is.EqualTo(Varnish.b + faint.b).Within(1e-5f), "a reflection under the limit arrives whole");
        }

        [Test]
        public void FromTheMatchCamera_TheRedTin_LiesOnTheFirstMetreOfFloor()
        {
            foreach (float z in new[] { .15f, .4f, .7f })
                foreach (float x in new[] { .8f, 1.9f, 5.1f })
                {
                    var light = FloorReflection.Light(Varnish, new Vector3(x, 0, z), Match, Court, at => at.y < Court.TinTop ? new Color(.85f, .14f, .17f) : new Color(.11f, .18f, .36f), 0);
                    Assert.That(light.r, Is.GreaterThan(.06f), $"x {x} z {z}");
                    Assert.That(light.r, Is.GreaterThan(light.b * 2), $"red, x {x} z {z}");
                }
            var wall = FloorReflection.Light(Varnish, new Vector3(3.2f, 0, 1.6f), Match, Court, at => at.y < Court.TinTop ? new Color(.85f, .14f, .17f) : new Color(.11f, .18f, .36f), 0);
            Assert.That(wall.b, Is.GreaterThan(wall.r), "further back it is the navy of the wall");
            Assert.That(wall.b, Is.GreaterThan(.01f));
        }

        [Test]
        public void TheFrontWall_IsReflectedOnlyBelowTwoAndAHalfMetres()
        {
            foreach (var eye in new[] { Match, Low, new Vector3(5.8f, 2.9f, 15.35f) })
            {
                float nearest = 0;
                foreach (var p in Grid(.25f))
                {
                    // Where the mirrored ray meets the plane of the front wall.
                    float height = eye.y * p.z / (eye.z - p.z);
                    var white = FloorReflection.Light(Varnish, p, eye, Court, White, 0); var black = FloorReflection.Light(Varnish, p, eye, Court, Black, 0);
                    if (height >= FloorReflection.FrontReach) Assert.That(Same(white, black), Is.True, $"height {height} from {eye}: the wordmark must not be read on the floor");
                    else if (height < 1) nearest = Mathf.Max(nearest, white.r - black.r);
                }
                Assert.That(nearest, Is.GreaterThan(.05f), "and below it is reflected, from " + eye);
            }
        }

        [Test]
        public void ARayThatLeavesThroughASideWall_DoesNotReadTheFrontWall()
        {
            var eye = new Vector3(.6f, 1.6f, 15.35f);
            var beside = new Vector3(5.9f, 0, 4); var ahead = new Vector3(2.2f, 0, 1);
            Assert.That(Same(FloorReflection.Light(Varnish, beside, eye, Court, White, 0), FloorReflection.Light(Varnish, beside, eye, Court, Black, 0)), Is.True);
            Assert.That(Same(FloorReflection.Light(Varnish, ahead, eye, Court, White, 0), FloorReflection.Light(Varnish, ahead, eye, Court, Black, 0)), Is.False);
        }

        [Test]
        public void TheGantry_LandsBehindTheShortLine_AndRisesWithTheArena()
        {
            float Lamp(float z, float cue) => FloorReflection.Light(Varnish, new Vector3(3.2f, 0, z), Match, Court, Black, cue).b;
            float brightest = 0, where = 0;
            for (float z = .1f; z < Court.Length; z += .05f) if (Lamp(z, 0) > brightest) { brightest = Lamp(z, 0); where = z; }
            Assert.That(brightest, Is.GreaterThan(.03f));
            Assert.That(where, Is.InRange(6.3f, 7.1f), "where the mirrored ray meets the bar of lamps");
            Assert.That(Lamp(3.5f, 0), Is.LessThan(brightest * .1f), "a band, not a wash");
            Assert.That(Lamp(where, .8f), Is.GreaterThan(brightest * 1.25f), "the arena's big moments reach the floor");
        }

        [Test]
        public void TheBoards_BreakTheBandOfLight()
        {
            // The dark joints of the painted boards hold less varnish than the boards themselves.
            var p = new Vector3(3.2f, 0, 6.7f);
            float board = FloorReflection.Light(Varnish, p, Match, Court, Black, 0).b, joint = FloorReflection.Light(Varnish * .55f, p, Match, Court, Black, 0).b;
            Assert.That(board, Is.GreaterThan(.03f));
            Assert.That(joint, Is.LessThan(board * .85f));
        }

        [Test]
        public void Varnish_ReflectsMoreAtAGrazingAngle()
        {
            var p = new Vector3(3.2f, 0, .5f);
            float steep = FloorReflection.Light(Varnish, p, Match, Court, White, 0).r, grazing = FloorReflection.Light(Varnish, p, Low, Court, White, 0).r;
            Assert.That(steep, Is.GreaterThan(.03f));
            Assert.That(grazing, Is.GreaterThan(steep * 1.5f));
        }

        [Test]
        public void OnTheRealAtlas_TheBallKeepsItsContrast_OverTheWholeFloor()
        {
            foreach (float cue in new[] { 0f, 1f })
            {
                int changed = 0, bright = 0; double worst = 99;
                foreach (var p in Grid(.08f))
                {
                    Color paint = Paint(p), shown = FloorReflection.Shade(paint, p, Match, Court, Front, cue);
                    if (Contrast(BallFill, paint) < 4.5) { bright++; Assert.That(Same(shown, paint), Is.True, "the atlas was already there: exactly as today, at " + p); continue; }
                    double contrast = Contrast(BallFill, shown);
                    worst = Math.Min(worst, contrast);
                    Assert.That(contrast, Is.GreaterThanOrEqualTo(4.5), "at " + p + " cue " + cue);
                    if (Luminance(shown) > Luminance(paint) + .003) changed++;
                }
                TestContext.WriteLine($"FLOOR cue={cue} changed={changed} bright={bright} worst={worst:F2}");
                Assert.That(changed, Is.GreaterThan(400), "the floor does reflect");
            }
        }

        [Test]
        public void SwitchedOff_TheFloorIsTheAtlas()
        {
            var p = new Vector3(3.2f, 0, .4f);
            Assert.That(Same(FloorReflection.Shade(Varnish, p, Match, Court, White, 0), Varnish), Is.False);
            FloorReflection.Enabled = false;
            try { Assert.That(Same(FloorReflection.Shade(Varnish, p, Match, Court, White, 0), Varnish), Is.True); }
            finally { FloorReflection.Enabled = true; }
        }
    }
}
