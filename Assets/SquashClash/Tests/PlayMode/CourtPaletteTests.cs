using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Runtime.Court;
using UnityEngine;

namespace SquashClash.Runtime.Tests
{
    // The court looks (spec 2026-12-13-canchas): Cobre must stay exactly what it was, the others follow their own palette.
    public sealed class CourtPaletteTests
    {
        // SHA-256 of the full Cobre club mesh (vertices, colours, UV0, UV1, indices) and its glass, measured on bec9cdae before any change.
        private const string CobreClubBaseline = "857757e46511ea5d760897d5fad082870cefc7ae63ef64d75abfc35124450214";
        private const string CobreGlassBaseline = "92cfd81bbc5a426fae069c86682c1c9995bf377f1b8b0b67325b53df060c6055";

        [Test]
        public void CobreMesh_MatchesTheBaseline()
        {
            CobreClub.RecordDigests = true;
            CobreClub.Digests.Clear();
            var root = new GameObject("Cobre venue");
            try
            {
                root.AddComponent<CourtView>().Build(CourtDimensions.Standard());
                Debug.Log("COBRE-DIGEST club=" + CobreClub.Digests["Cobre club"] + " glass=" + CobreClub.Digests["Cobre glass"]);
                Assert.That(CobreClub.Digests["Cobre club"], Is.EqualTo(CobreClubBaseline));
                Assert.That(CobreClub.Digests["Cobre glass"], Is.EqualTo(CobreGlassBaseline));
            }
            finally
            {
                CobreClub.RecordDigests = false;
                Object.DestroyImmediate(root);
            }
        }
    
        [Test]
        public void BarrioAndNoche_DifferFromCobre_AndFollowTheirDensity()
        {
            var d = CourtDimensions.Standard();
            int barrio = new CobreClub(CourtPalette.For(CourtThemeId.Barrio)).CountSpectators(d);
            int cobre = new CobreClub(CourtPalette.For(CourtThemeId.Cobre)).CountSpectators(d);
            int noche = new CobreClub(CourtPalette.For(CourtThemeId.Noche)).CountSpectators(d);
            Assert.That(barrio, Is.LessThan(cobre));
            Assert.That(cobre, Is.LessThan(noche));
            // Noche is a full house: 4 rows on the end gallery (28 seats) and both returns (8 seats), no aisle gaps.
            Assert.That(noche, Is.EqualTo(4 * (28 + 8 + 8)));
            Assert.That(CourtPalette.For(CourtThemeId.Noche).AisleEvery, Is.EqualTo(0));
            Assert.That(CourtPalette.For(CourtThemeId.Barrio).Rows, Is.EqualTo(1));
            Assert.That(CourtPalette.For(CourtThemeId.Barrio).ApplauseGain, Is.LessThan(CourtPalette.For(CourtThemeId.Cobre).ApplauseGain));
            Assert.That(CourtPalette.For(CourtThemeId.Noche).ApplauseGain, Is.GreaterThan(CourtPalette.For(CourtThemeId.Cobre).ApplauseGain));
        }

        [Test]
        public void Palettes_PaintDifferentArchitecture()
        {
            var meshes = new System.Collections.Generic.Dictionary<CourtThemeId, string>();
            CobreClub.RecordDigests = true;
            try
            {
                foreach (CourtThemeId id in System.Enum.GetValues(typeof(CourtThemeId)))
                {
                    CobreClub.Digests.Clear();
                    new CobreClub(CourtPalette.For(id)).Build(CourtDimensions.Standard());
                    meshes[id] = CobreClub.Digests["Cobre club"];
                }
            }
            finally { CobreClub.RecordDigests = false; }
            Assert.That(meshes[CourtThemeId.Barrio], Is.Not.EqualTo(meshes[CourtThemeId.Cobre]));
            Assert.That(meshes[CourtThemeId.Noche], Is.Not.EqualTo(meshes[CourtThemeId.Cobre]));
            Assert.That(meshes[CourtThemeId.Noche], Is.Not.EqualTo(meshes[CourtThemeId.Barrio]));
        }
    }
}
