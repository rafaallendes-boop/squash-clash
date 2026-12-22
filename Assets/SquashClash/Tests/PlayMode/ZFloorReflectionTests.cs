using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Runtime.Court;
using UnityEngine;
using UnityEngine.TestTools;
using Lens = UnityEngine.Camera;

namespace SquashClash.Runtime.Tests
{
    // The varnish of the Show Court on the real mesh and shader (spec 2026-12-21-pase-pro-3d-show-court, section 5, criteria 9, 14 and 15). A camera at the
    // seat looks at one point of the court through a very narrow lens; the same point is read with the reflection off and on.
    public sealed partial class ZFloorReflectionTests
    {
        private const int Layer = 31, Size = 16;
        private static readonly CourtDimensions Dimensions = CourtDimensions.Standard();
        private static readonly Vector3 Match = new Vector3(3.2f, 8, 14.75f), Low = new Vector3(3.2f, 1.45f, 14.95f), Corner = new Vector3(5.8f, 2.9f, 15.35f);
        private static readonly Color Boards = new Color32(50, 47, 60, 255), Navy = new Color32(28, 46, 91, 255), Red = new Color32(216, 35, 44, 255);
        private GameObject root;
        private CourtView court;
        private Lens lens;
        private RenderTexture target;
        private Texture2D plain;

        [SetUp]
        public void Setup()
        {
            FloorReflection.Enabled = true;
            root = new GameObject("Varnish venue");
            court = root.AddComponent<CourtView>();
            target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
            target.Create();
            var eye = new GameObject("Varnish camera");
            eye.transform.SetParent(root.transform, false);
            lens = eye.AddComponent<Lens>();
            lens.enabled = false;
            lens.cullingMask = 1 << Layer;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Color.magenta;
            lens.allowHDR = lens.allowMSAA = false;
            lens.fieldOfView = .4f;
            lens.nearClipPlane = .3f;
            lens.farClipPlane = 60;
            lens.targetTexture = target;
            // The layout of the atlas with one flat colour on each patch, so a reading does not depend on filtering.
            plain = new Texture2D(128, 128, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[128 * 128];
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                    pixels[y * 128 + x] = x < 64 ? Boards : y >= 112 && y < 118 ? Red : y < 84 ? Navy : Color.white;
            plain.SetPixels(pixels);
            plain.Apply(false);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            FloorReflection.Enabled = true;
            lens.targetTexture = null;
            target.Release();
            Object.Destroy(target);
            Object.Destroy(plain);
            Object.Destroy(root);
            yield return null;
        }

        private Material Build(CourtThemeId theme, bool reflects, bool flat)
        {
            FloorReflection.Enabled = reflects;
            court.Build(Dimensions, theme);
            Material floor = null;
            foreach (var part in root.GetComponentsInChildren<MeshRenderer>())
            {
                bool drawn = part.sharedMaterial.HasProperty("_ArenaCue");
                part.gameObject.layer = Layer;
                part.enabled = drawn; // the rear glass is a transparent draw between the seat and the floor
                if (drawn) floor = part.sharedMaterial;
            }
            Assert.That(floor, Is.Not.Null);
            if (flat) floor.SetTexture("_BaseMap", plain);
            return floor;
        }

        private Color Look(Vector3 eye, Vector3 at)
        {
            lens.transform.position = eye;
            lens.transform.LookAt(at);
            lens.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            var colour = image.GetPixel(Size / 2, Size / 2);
            Object.Destroy(image);
            return colour;
        }

        private static float Worst(Color a, Color b) => Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b));
        private static Color FlatFront(Vector2 at) => at.y < Dimensions.TinTop ? Red : Navy;

        [Test]
        public void TheShader_ReflectsWhatTheArithmeticSays()
        {
            int reflecting = 0;
            foreach (float cue in new[] { 0f, .8f })
                foreach (var eye in new[] { Match, Low, Corner })
                    foreach (float x in new[] { .6f, 2.3f, 4.4f, 5.7f })
                        foreach (float z in new[] { .2f, .6f, 1.4f, 2.8f, 4.6f, 6.5f, 6.8f, 8.7f })
                        {
                            var at = new Vector3(x, 0, z);
                            Build(CourtThemeId.Show, false, true).SetVector("_ArenaCue", new Vector4(cue, 0, 0, 0));
                            Color bare = Look(eye, at);
                            Build(CourtThemeId.Show, true, true).SetVector("_ArenaCue", new Vector4(cue, 0, 0, 0));
                            Color seen = Look(eye, at), said = FloorReflection.Shade(bare, at, eye, Dimensions, FlatFront, cue);
                            Assert.That(Worst(seen, said), Is.LessThanOrEqualTo(4f / 255), $"{at} from {eye}, cue {cue}: drawn {seen}, said {said}, bare {bare}");
                            if (Worst(seen, bare) > 6f / 255) reflecting++;
                        }
            Assert.That(reflecting, Is.GreaterThan(20), "the varnish is seen");
        }

        [Test]
        public void TheOtherCourts_AreDrawnExactlyAsToday()
        {
            var spots = new[] { new Vector3(3, 0, .4f), new Vector3(2, 0, 1.5f), new Vector3(4.3f, 0, 6.7f) };
            foreach (var theme in new[] { CourtThemeId.Barrio, CourtThemeId.Cobre, CourtThemeId.Noche, CourtThemeId.Show })
            {
                Build(theme, false, false);
                var before = spots.Select(p => Look(Match, p)).ToArray();
                Build(theme, true, false);
                float change = 0;
                for (int i = 0; i < spots.Length; i++) change = Mathf.Max(change, Worst(before[i], Look(Match, spots[i])));
                if (theme == CourtThemeId.Show) Assert.That(change, Is.GreaterThan(6f / 255), "the Show Court's floor reflects");
                else Assert.That(change, Is.Zero, theme.ToString());
            }
        }

        [Test]
        public void WallsTinLinesAndAisle_ReceiveNoReflection()
        {
            var line = CourtLines.Build(Dimensions).First(b => b.Id == LineId.ShortLine);
            var middle = (line.A + line.B) * .5f + line.Growth * (line.Width * .5f);
            var spots = new[]
            {
                new Vector3(3.2f, 2.2f, 0), new Vector3(3.2f, .2f, 0), new Vector3(0, 1, 4), new Vector3(Dimensions.Width, 1, 4),
                new Vector3(1.9f, .001f, middle.y), new Vector3(3.2f, -.02f, Dimensions.Length + .7f)
            };
            var floor = new Vector3(1.9f, 0, .5f);
            Build(CourtThemeId.Show, false, false);
            var before = spots.Select(p => Look(Match, p)).ToArray();
            Color bare = Look(Match, floor);
            Build(CourtThemeId.Show, true, false);
            Assert.That(Worst(bare, Look(Match, floor)), Is.GreaterThan(6f / 255), "the floor next to them does");
            for (int i = 0; i < spots.Length; i++) Assert.That(Worst(before[i], Look(Match, spots[i])), Is.Zero, "at " + spots[i]);
        }

        // A guard, not a RED: the budget of section 4.3 holds before and after.
        [Test]
        public void TheVarnish_CostsNoDrawTextureOrPass()
        {
            int targets = Resources.FindObjectsOfTypeAll<RenderTexture>().Length;
            court.Build(Dimensions, CourtThemeId.Show);
            var renderers = root.GetComponentsInChildren<MeshRenderer>();
            Assert.That(renderers.Length, Is.EqualTo(2));
            foreach (var part in renderers)
            {
                Assert.That(part.sharedMaterials.Length, Is.EqualTo(1));
                Assert.That(part.sharedMaterial.passCount, Is.EqualTo(1));
            }
            var floor = renderers.Select(r => r.sharedMaterial).Single(m => m.HasProperty("_ArenaCue"));
            Assert.That(floor.GetTexturePropertyNames(), Is.EqualTo(new[] { "_BaseMap" }), "it samples the court's own atlas");
            Assert.That(root.GetComponentsInChildren<Light>(), Is.Empty);
            Assert.That(root.GetComponentsInChildren<ReflectionProbe>(), Is.Empty);
            Assert.That(Resources.FindObjectsOfTypeAll<RenderTexture>().Length, Is.EqualTo(targets));
        }
    }
}
