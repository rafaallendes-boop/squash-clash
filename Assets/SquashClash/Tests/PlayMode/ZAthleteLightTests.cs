using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Players;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using Lens = UnityEngine.Camera;

namespace SquashClash.Runtime.Tests
{
    // One colour of one surface through the real shaders: a quad whose normals say what the test wants, seen face on by its own camera.
    internal sealed class ShaderProbe : System.IDisposable
    {
        private const int Layer = 31, Size = 32;
        private readonly GameObject root = new GameObject("Shader probe");
        private readonly Lens lens;
        private readonly RenderTexture target;
        private readonly Mesh mesh;
        public static readonly Vector3 Place = new Vector3(300, 2, 300);

        public ShaderProbe()
        {
            target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
            target.Create();
            mesh = VisualKit.BillboardQuad("Probe");
            var quad = new GameObject("Probe quad", typeof(MeshFilter), typeof(MeshRenderer)) { layer = Layer };
            quad.transform.SetParent(root.transform, false);
            quad.transform.position = Place;
            quad.GetComponent<MeshFilter>().sharedMesh = mesh;
            Renderer = quad.GetComponent<MeshRenderer>();
            var eye = new GameObject("Probe camera");
            eye.transform.SetParent(root.transform, false);
            lens = eye.AddComponent<Lens>();
            lens.enabled = false;
            lens.cullingMask = 1 << Layer;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Color.magenta;
            lens.allowHDR = lens.allowMSAA = false;
            lens.fieldOfView = 10;
            lens.targetTexture = target;
        }

        public MeshRenderer Renderer { get; }

        // `view` goes from the surface to the camera; `height` moves the surface over the floor of the world.
        public Color Read(Material material, Color paint, Vector3 normal, Vector3 view, float height = 2f)
        {
            Renderer.sharedMaterial = material;
            mesh.colors = Enumerable.Repeat(paint, 4).ToArray();
            var at = new Vector3(Place.x, height, Place.z);
            var turn = Quaternion.LookRotation(-view.normalized, Mathf.Abs(view.normalized.y) > .99f ? Vector3.forward : Vector3.up);
            Renderer.transform.SetPositionAndRotation(at, turn);
            mesh.normals = Enumerable.Repeat(Quaternion.Inverse(turn) * normal.normalized, 4).ToArray();
            lens.transform.SetPositionAndRotation(at + view.normalized * 4, turn);
            lens.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            var colour = image.GetPixel(Size / 2, Size / 2);
            Object.DestroyImmediate(image);
            return colour;
        }

        public void Dispose()
        {
            lens.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(root);
        }

        public static float Worst(Color a, Color b) => Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b));
    }

    // The players' light on the real materials (spec 2026-12-21-pase-pro-3d-show-court, section 5, criteria 4, 5, 6 and 8).
    public sealed class ZAthleteLightTests
    {
        private static readonly CourtThemeId[] Courts = { CourtThemeId.Barrio, CourtThemeId.Cobre, CourtThemeId.Noche, CourtThemeId.Show };
        private static readonly Vector3 MatchView = new Vector3(0, 6.8f, 9.25f);
        private GameObject root;
        private CourtView court;

        [SetUp]
        public void Setup()
        {
            root = new GameObject("Light venue");
            court = root.AddComponent<CourtView>();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            AthleteLight.Enabled = true;
            if (court != null) court.Build(CourtDimensions.Standard()); // the shared material goes back to Cobre
            Object.Destroy(root);
            yield return null;
        }

        private static int ToonMaterials() => Resources.FindObjectsOfTypeAll<Material>().Count(m => m.shader == VisualKit.ToonShader);

        [Test]
        public void BuildingTheShowCourt_LightsThePlayersCold()
        {
            court.Build(CourtDimensions.Standard(), CourtThemeId.Show);
            Color rim = VisualKit.Toon.GetColor("_RimColor");
            Assert.That(rim.b, Is.GreaterThan(rim.r), "the back light of the Show Court is bluer than red");
            court.Build(CourtDimensions.Standard(), CourtThemeId.Cobre);
            rim = VisualKit.Toon.GetColor("_RimColor");
            Assert.That(new Vector4(rim.r, rim.g, rim.b, rim.a), Is.EqualTo(new Vector4(1f, .88f, .72f, .34f)), "and Cobre gets its own back");
        }

        [Test]
        public void SwitchedOff_EveryCourtKeepsTodaysLight()
        {
            AthleteLight.Enabled = false;
            court.Build(CourtDimensions.Standard(), CourtThemeId.Show);
            Color rim = VisualKit.Toon.GetColor("_RimColor");
            Assert.That(new Vector4(rim.r, rim.g, rim.b, rim.a), Is.EqualTo(new Vector4(1f, .88f, .72f, .34f)));
        }

        [Test]
        public void ChangingCourts_MakesNoNewMaterial()
        {
            court.Build(CourtDimensions.Standard(), CourtThemeId.Cobre);
            var studio = VisualKit.ToonStudio;
            var shared = VisualKit.Toon;
            int before = ToonMaterials();
            foreach (var id in Courts) court.Build(CourtDimensions.Standard(), id);
            Assert.That(ToonMaterials(), Is.EqualTo(before));
            Assert.That(VisualKit.Toon, Is.SameAs(shared));
            Assert.That(VisualKit.ToonStudio, Is.SameAs(studio));
        }

        [Test]
        public void ThePortrait_HasItsOwnMaterial_WithTodaysLight_WhateverTheCourt()
        {
            var figure = new GameObject("Portrait");
            figure.transform.SetParent(root.transform, false);
            figure.AddComponent<CharacterView>().InitializePortrait(PlayerCatalog.ReferenceId);
            court.Build(CourtDimensions.Standard(), CourtThemeId.Show);
            var skins = figure.GetComponentsInChildren<MeshRenderer>().Where(r => r.name != "Contact shadow").ToList();
            Assert.That(skins.Count, Is.GreaterThan(10));
            foreach (var part in skins)
            {
                Assert.That(part.sharedMaterial, Is.Not.SameAs(VisualKit.Toon), part.name + " is not lit by the last court played");
                Color rim = part.sharedMaterial.GetColor("_RimColor");
                Assert.That(new Vector4(rim.r, rim.g, rim.b, rim.a), Is.EqualTo(new Vector4(1f, .88f, .72f, .34f)), part.name);
            }
        }

        [Test]
        public void TheShader_DrawsWhatTheProfileSays_OnEveryCourt()
        {
            using (var probe = new ShaderProbe())
            {
                Color paint = new Color(.2f, .55f, .5f, 1f), marked = new Color(.9f, .6f, .25f, .45f);
                foreach (var id in Courts)
                {
                    court.Build(CourtDimensions.Standard(), id);
                    var light = AthleteLight.For(id);
                    foreach (var normal in new[] { Vector3.forward, Vector3.up, Vector3.down, new Vector3(1, .3f, .6f), new Vector3(-1, -.2f, .5f), new Vector3(0, .9f, -.3f) })
                        foreach (float height in new[] { .03f, 1.2f })
                            foreach (var c in new[] { paint, marked })
                            {
                                Color seen = probe.Read(VisualKit.Toon, c, normal, MatchView, height), said = light.Lit(new Color(c.r, c.g, c.b), normal, MatchView, height, c.a);
                                Assert.That(ShaderProbe.Worst(seen, said), Is.LessThanOrEqualTo(4f / 255), $"{id} normal {normal} height {height} alpha {c.a}: drawn {seen}, said {said}");
                            }
                }
            }
        }

        [Test]
        public void TheBallsSkin_IsUntouchedByTheNewTerms()
        {
            using (var probe = new ShaderProbe())
            {
                // The values BallView gives its own material, and nothing else: what the shader adds must stay out by default.
                var ball = new Material(VisualKit.ToonShader);
                ball.SetColor("_BaseColor", new Color32(230, 255, 55, 255));
                ball.SetColor("_ShadeColor", Color.white);
                ball.SetColor("_RimColor", new Color(0, 0, 0, 0));
                court.Build(CourtDimensions.Standard(), CourtThemeId.Show);
                foreach (var normal in new[] { Vector3.forward, Vector3.up, Vector3.down, Vector3.left, new Vector3(.4f, -.8f, .3f) })
                    foreach (float height in new[] { .02f, 1f })
                        Assert.That(ShaderProbe.Worst(probe.Read(ball, Color.white, normal, MatchView, height), new Color32(230, 255, 55, 255)), Is.LessThanOrEqualTo(1.01f / 255), $"{normal} at {height}");
                Object.DestroyImmediate(ball);
            }
        }
    }
}
