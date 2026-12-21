using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Runtime.Court;
using UnityEngine;

namespace SquashClash.Runtime.Tests
{
    // The Show Court's geometry (spec 2026-12-21-show-court-trails-shadows, section 3): its own architecture and light gantry on the shared
    // CobreClub, a full house, and its own atlas on the court material. Cobre's own digests stay in CourtPaletteTests.
    public sealed class ShowCourtMeshTests
    {
        private static Dictionary<CourtThemeId, (string club, string glass)> Digests()
        {
            var result = new Dictionary<CourtThemeId, (string, string)>();
            CobreClub.RecordDigests = true;
            try
            {
                foreach (var id in new[] { CourtThemeId.Barrio, CourtThemeId.Cobre, CourtThemeId.Noche, CourtThemeId.Show })
                {
                    CobreClub.Digests.Clear();
                    var palette = CourtPalette.For(id);
                    new CobreClub(palette).Build(CourtDimensions.Standard());
                    CobreClub.Glass(CourtDimensions.Standard(), palette);
                    result[id] = (CobreClub.Digests["Cobre club"], CobreClub.Digests["Cobre glass"]);
                }
            }
            finally { CobreClub.RecordDigests = false; }
            return result;
        }

        [Test]
        public void ShowCourt_PaintsItsOwnArchitecture_AndItsOwnHalos()
        {
            var all = Digests();
            foreach (var other in new[] { CourtThemeId.Barrio, CourtThemeId.Cobre, CourtThemeId.Noche })
            {
                Assert.That(all[CourtThemeId.Show].club, Is.Not.EqualTo(all[other].club), "club vs " + other);
                Assert.That(all[CourtThemeId.Show].glass, Is.Not.EqualTo(all[other].glass), "glass vs " + other);
            }
        }

        [Test]
        public void ShowCourt_HasAFullHouse_AndALightGantryOverTheFrontWall()
        {
            var d = CourtDimensions.Standard();
            var show = new CobreClub(CourtPalette.For(CourtThemeId.Show));
            Assert.That(show.CountSpectators(d), Is.EqualTo(4 * (28 + 8 + 8)), "4 full rows, no aisles");
            var gantry = new CobreClub(CourtPalette.For(CourtThemeId.Show)).GantryLamps(d);
            Assert.That(gantry.Count, Is.GreaterThanOrEqualTo(12), "a row of LED fixtures, not two towers");
            foreach (var lamp in gantry)
            {
                Assert.That(lamp.y, Is.GreaterThan(d.WallHeight + 3f), "above the gallery");
                Assert.That(lamp.z, Is.LessThan(0), "behind the front wall");
                Assert.That(lamp.x, Is.InRange(-2f, d.Width + 2f), "spread across the court's width");
            }
            Assert.That(new CobreClub(CourtPalette.For(CourtThemeId.Noche)).GantryLamps(d), Is.Empty, "Noche keeps its towers");
            Assert.That(new CobreClub(CourtPalette.For(CourtThemeId.Cobre)).GantryLamps(d), Is.Empty, "Cobre keeps its towers");
        }

        [Test]
        public void CourtView_BuildsTheShowCourt_WithItsAtlas()
        {
            var root = new GameObject("Show venue");
            try
            {
                var view = root.AddComponent<CourtView>();
                view.Build(CourtDimensions.Standard(), CourtThemeId.Show);
                Assert.That(view.Theme, Is.EqualTo(CourtThemeId.Show));
                Material court = null;
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_ArenaCue")) court = r.sharedMaterial;
                Assert.That(court, Is.Not.Null);
                Assert.That(court.GetTexture("_BaseMap").name, Is.EqualTo("Court-show"));
                Assert.That(court.GetVector("_ArenaSize").w, Is.EqualTo((float)LightRig.Gantry), "the shader knows the rig");
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
