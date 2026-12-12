using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Runtime.Court;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    public sealed class CobreCourtTests
    {
        private GameObject root;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(root);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ClubAndGlass_UseTwoSinglePassMeshesAndOneBakedAtlas()
        {
            root = new GameObject("Cobre venue");
            var view = root.AddComponent<CourtView>();
            view.Build(CourtDimensions.Standard());
            var renderers = root.GetComponentsInChildren<MeshRenderer>();
            Assert.That(renderers.Length, Is.EqualTo(2));
            foreach (var renderer in renderers)
            {
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.subMeshCount, Is.EqualTo(1));
                Assert.That(mesh.GetIndexCount(0), Is.LessThan(30000u));
                Assert.That(renderer.sharedMaterials.Length, Is.EqualTo(1));
                Assert.That(renderer.sharedMaterial.passCount, Is.EqualTo(1));
                Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
                Assert.That(renderer.receiveShadows, Is.False);
            }
            var club = root.transform.Find("Geometry/Cobre club");
            var atlas = club.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BaseMap") as Texture2D;
            Assert.That(atlas, Is.Not.Null);
            Assert.That(atlas.width, Is.EqualTo(1024));
            Assert.That(atlas.height, Is.EqualTo(1024));
            Assert.That(atlas.isReadable, Is.False);
            Assert.That(atlas.mipmapCount, Is.GreaterThan(1));
            Assert.That(root.GetComponentsInChildren<Light>(), Is.Empty);

            var oldMesh = club.GetComponent<MeshFilter>().sharedMesh;
            view.Build(CourtDimensions.WithTinTop(.43f));
            yield return null;
            Assert.That(oldMesh == null, Is.True);
            Assert.That(root.GetComponentsInChildren<MeshRenderer>().Length, Is.EqualTo(2));
        }
    }
}
