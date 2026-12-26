using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Players;
using SquashClash.Core.Titan;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Lens = UnityEngine.Camera;

namespace SquashClash.Runtime.Tests
{
    // The silhouette of the drawn players on the floor (spec 2026-12-25-titan-motion), through the real shader and over the real courts: small plates
    // with the players' material hang over the boards and a camera looks straight down at them. Named Z… to run late.
    public sealed class ZAthleteSilhouetteTests
    {
        private const int Size = 256;
        private const float Eye = 4f, Plate = .16f, Seen = 1.6f;
        private static readonly CourtThemeId[] Courts = { CourtThemeId.Barrio, CourtThemeId.Cobre, CourtThemeId.Noche, CourtThemeId.Show };
        private static readonly Vector2 Spot = new Vector2(2.3f, 4.1f);
        private readonly List<Object> made = new List<Object>();
        private GameObject root;
        private CourtView court;
        private Lens lens;

        [SetUp]
        public void Setup()
        {
            root = new GameObject("Silhouette venue");
            court = root.AddComponent<CourtView>();
            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
            target.Create();
            made.Add(target);
            var eye = new GameObject("Eye");
            eye.transform.SetParent(root.transform, false);
            eye.transform.SetPositionAndRotation(new Vector3(Spot.x, Eye, Spot.y), Quaternion.LookRotation(Vector3.down, Vector3.forward));
            lens = eye.AddComponent<Lens>();
            lens.enabled = false;
            lens.orthographic = true;
            lens.orthographicSize = Seen / 2;
            lens.allowHDR = lens.allowMSAA = false;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Color.magenta;
            lens.targetTexture = target;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            AthleteLight.Silhouettes = true;
            court.Build(CourtDimensions.Standard()); // the shared materials go back to Cobre
            lens.targetTexture = null;
            foreach (var one in made) Object.Destroy(one);
            made.Clear();
            Object.Destroy(root);
            yield return null;
        }

        // A flat plate `height` metres over the floor, `from` metres away from the middle of the picture.
        private GameObject Hang(Vector2 from, float height, params Material[] materials)
        {
            var mesh = VisualKit.BillboardQuad("Plate");
            made.Add(mesh);
            var plate = new GameObject("Plate", typeof(MeshFilter), typeof(MeshRenderer));
            plate.transform.SetParent(root.transform, false);
            plate.transform.SetPositionAndRotation(new Vector3(Spot.x + from.x, height, Spot.y + from.y), Quaternion.LookRotation(Vector3.down, Vector3.forward));
            plate.transform.localScale = Vector3.one * Plate;
            plate.GetComponent<MeshFilter>().sharedMesh = mesh;
            plate.GetComponent<MeshRenderer>().sharedMaterials = materials;
            return plate;
        }

        // What the camera sees `from` metres away from the middle of the picture.
        private Color Look(Vector2 from)
        {
            lens.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = lens.targetTexture;
            var image = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            Vector3 at = lens.WorldToViewportPoint(new Vector3(Spot.x + from.x, 0, Spot.y + from.y));
            var colour = image.GetPixel(Mathf.FloorToInt(at.x * Size), Mathf.FloorToInt(at.y * Size));
            Object.DestroyImmediate(image);
            return colour;
        }

        private static Color Under(Color floor, AthleteLight light) => Color.Lerp(floor, new Color(light.Cast.r, light.Cast.g, light.Cast.b), light.Cast.a);

        [Test]
        public void ABodyOverTheBoards_DarkensThemWhereTheLightSays_OnEveryCourt()
        {
            foreach (var id in Courts)
            {
                court.Build(CourtDimensions.Standard(), id);
                var light = AthleteLight.For(id);
                Assert.That(light.Lean.y, Is.GreaterThan(.2f), id + ": it falls toward the camera, in front of the legs");
                Assert.That(light.Cast.a, Is.InRange(.2f, .6f), id + ": it shows, and the lines and the ball's own shadow still show in it");
                Color bare = Look(light.Lean), other = Look(-light.Lean);
                var plate = Hang(Vector2.zero, 1, VisualKit.Toon, VisualKit.Silhouette);
                Color dark = Look(light.Lean);
                Assert.That(ShaderProbe.Worst(dark, Under(bare, light)), Is.LessThanOrEqualTo(3f / 255), $"{id}: the floor was {bare}, under the body {dark}");
                Assert.That(ShaderProbe.Worst(bare, dark), Is.GreaterThan(12f / 255), id + ": it can be seen");
                Assert.That(ShaderProbe.Worst(other, Look(-light.Lean)), Is.Zero, id + ": and nowhere else");
                Object.DestroyImmediate(plate);
            }
        }

        [Test]
        public void PartsThatCoverTheSameFloor_DarkenItOnce()
        {
            court.Build(CourtDimensions.Standard(), CourtThemeId.Show);
            var light = AthleteLight.For(CourtThemeId.Show);
            Color bare = Look(light.Lean);
            Hang(Vector2.zero, 1, VisualKit.Toon, VisualKit.Silhouette);
            Hang(light.Lean * .5f, .5f, VisualKit.Toon, VisualKit.Silhouette); // on the same ray of light, half way down
            Color dark = Look(light.Lean);
            Assert.That(ShaderProbe.Worst(bare, dark), Is.GreaterThan(12f / 255), "it can be seen");
            Assert.That(ShaderProbe.Worst(dark, Under(bare, light)), Is.LessThanOrEqualTo(3f / 255), "an arm over the trunk is not darker than the trunk");
        }

        [Test]
        public void TheBallAndThePortraits_CastNone()
        {
            court.Build(CourtDimensions.Standard(), CourtThemeId.Show);
            Vector2 lean = AthleteLight.For(CourtThemeId.Show).Lean;
            Color bare = Look(lean);
            var ball = new Material(VisualKit.ToonShader);
            made.Add(ball);
            foreach (var material in new[] { ball, VisualKit.ToonStudio })
            {
                var plate = Hang(Vector2.zero, 1, material);
                Assert.That(ShaderProbe.Worst(bare, Look(lean)), Is.Zero, material.name);
                Object.DestroyImmediate(plate);
            }
        }

        // One material for all of them, after every body: the renderer draws the two players' silhouettes in one go, instead of changing state twice
        // for each part of a body.
        [Test]
        public void TheSilhouettes_AreDrawnTogether_AfterTheBodies()
        {
            court.Build(CourtDimensions.Standard(), CourtThemeId.Show);
            Material cast = null;
            for (int f = 0; f < 2; f++)
            {
                var figure = new GameObject("Figure").AddComponent<CharacterView>();
                figure.transform.SetParent(root.transform, false);
                figure.Initialize(f == 0, f == 0 ? CharacterView.HumanPalette : CharacterView.RivalPalette);
                // The player wears My Titan: new clothes, the same floor.
                if (f == 0) figure.SetTitan(TitanLook.Default);
                var parts = figure.GetComponentsInChildren<MeshRenderer>().Where(part => part.sharedMaterial == VisualKit.Toon).ToArray();
                Assert.That(parts.Length, Is.EqualTo(13));
                foreach (var part in parts)
                {
                    var materials = part.sharedMaterials;
                    Assert.That(materials.Length, Is.EqualTo(2), part.name + ": its silhouette is a material of its own");
                    if (cast == null) cast = materials[1];
                    Assert.That(materials[1], Is.SameAs(cast), part.name + ": the same one for both players");
                    Assert.That(materials[0].passCount + materials[1].passCount, Is.EqualTo(2), part.name);
                }
            }
            Assert.That(cast.renderQueue, Is.GreaterThan(VisualKit.Toon.renderQueue), "after the bodies");
            Assert.That(cast.renderQueue, Is.LessThanOrEqualTo((int)RenderQueue.GeometryLast), "and before the lines, the trails and the ball's own shadow");
        }

        [Test]
        public void OnlyThePlayersOnACourt_CastOne()
        {
            var portrait = new GameObject("Portrait").AddComponent<CharacterView>();
            portrait.transform.SetParent(root.transform, false);
            portrait.InitializePortrait(PlayerCatalog.ReferenceId);
            foreach (var part in portrait.GetComponentsInChildren<MeshRenderer>()) Assert.That(part.sharedMaterials.Length, Is.EqualTo(1), part.name + ": a portrait has no floor");
            var ball = new GameObject("Ball");
            ball.transform.SetParent(root.transform, false);
            ball.AddComponent<BallView>().Initialize(null, .02f);
            Assert.That(ball.GetComponent<MeshRenderer>().sharedMaterials.Length, Is.EqualTo(1), "the ball has its own shadow");
            Assert.That(ball.GetComponent<MeshRenderer>().sharedMaterial.passCount, Is.EqualTo(1));
        }

        [Test]
        public void SwitchedOff_TheFloorIsAsItWas()
        {
            AthleteLight.Silhouettes = false;
            court.Build(CourtDimensions.Standard(), CourtThemeId.Show);
            Vector2 lean = AthleteLight.For(CourtThemeId.Show).Lean;
            Color bare = Look(lean);
            Hang(Vector2.zero, 1, VisualKit.Toon, VisualKit.Silhouette);
            Assert.That(ShaderProbe.Worst(bare, Look(lean)), Is.Zero);
        }
    }
}
