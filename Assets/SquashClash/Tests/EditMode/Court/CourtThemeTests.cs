using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Court
{
    // Court looks tied to the Road to Los Angeles (docs/superpowers/specs/2026-12-13-canchas-design.md): rules only, no art.
    public sealed class CourtThemeTests
    {
        [Test]
        public void ForStage_MapsTheThreeStretches()
        {
            Assert.That(CourtThemes.ForStage(0), Is.EqualTo(CourtThemeId.Barrio));
            Assert.That(CourtThemes.ForStage(3), Is.EqualTo(CourtThemeId.Barrio));
            Assert.That(CourtThemes.ForStage(4), Is.EqualTo(CourtThemeId.Cobre));
            Assert.That(CourtThemes.ForStage(7), Is.EqualTo(CourtThemeId.Cobre));
            Assert.That(CourtThemes.ForStage(8), Is.EqualTo(CourtThemeId.Noche));
            Assert.That(CourtThemes.ForStage(10), Is.EqualTo(CourtThemeId.Noche));
        }

        [TestCase("luna")]
        [TestCase("")]
        [TestCase(null)]
        public void Parse_UnknownOrEmpty_IsCobre(string saved)
        {
            Assert.That(CourtThemes.Parse(saved), Is.EqualTo(CourtThemeId.Cobre));
        }

        [Test]
        public void KeyAndParse_RoundTrip()
        {
            foreach (CourtThemeId id in new[] { CourtThemeId.Barrio, CourtThemeId.Cobre, CourtThemeId.Noche })
                Assert.That(CourtThemes.Parse(CourtThemes.Key(id)), Is.EqualTo(id));
            Assert.That(CourtThemes.Key(CourtThemeId.Barrio), Is.EqualTo("barrio"));
            Assert.That(CourtThemes.Key(CourtThemeId.Cobre), Is.EqualTo("cobre"));
            Assert.That(CourtThemes.Key(CourtThemeId.Noche), Is.EqualTo("noche"));
        }

        [Test]
        public void AllThreeCourts_AreOpenFromTheStart()
        {
            // PO, 13 Dec 2026: «Abierta desde el inicio» (the Los Angeles court), on a fresh install and at any point of the road.
            foreach (var ladder in new[] { CareerLadder.Parse("1:0"), CareerLadder.Parse("1:5"), CareerLadder.Parse("1:6") })
                foreach (CourtThemeId id in new[] { CourtThemeId.Barrio, CourtThemeId.Cobre, CourtThemeId.Noche })
                    Assert.That(CourtThemes.IsUnlocked(id, ladder), Is.True, id + " with " + ladder);
        }

        [Test]
        public void Selected_ReadsWhatWasSaved_AndFallsBackToCobreWhenUnknown()
        {
            Assert.That(CourtThemes.Selected("noche", CareerLadder.Parse("1:0")), Is.EqualTo(CourtThemeId.Noche));
            Assert.That(CourtThemes.Selected("noche", CareerLadder.Parse("1:6")), Is.EqualTo(CourtThemeId.Noche));
            Assert.That(CourtThemes.Selected("barrio", CareerLadder.Parse("1:0")), Is.EqualTo(CourtThemeId.Barrio));
            Assert.That(CourtThemes.Selected("luna", CareerLadder.Parse("1:6")), Is.EqualTo(CourtThemeId.Cobre));
        }

        [Test]
        public void Next_CyclesCobreBarrioNocheCobre_WhateverTheRoad()
        {
            // 21 Dec (SP-93): the Show Court joins the cycle between Noche and Cobre (spec 2026-12-21-show-court-trails-shadows, section 4).
            foreach (var ladder in new[] { CareerLadder.Parse("1:0"), CareerLadder.Parse("1:6") })
            {
                Assert.That(CourtThemes.Next(CourtThemeId.Cobre, ladder), Is.EqualTo(CourtThemeId.Barrio));
                Assert.That(CourtThemes.Next(CourtThemeId.Barrio, ladder), Is.EqualTo(CourtThemeId.Noche));
                Assert.That(CourtThemes.Next(CourtThemeId.Noche, ladder), Is.EqualTo(CourtThemeId.Show));
                Assert.That(CourtThemes.Next(CourtThemeId.Show, ladder), Is.EqualTo(CourtThemeId.Cobre));
            }
        }

        [Test]
        public void Names_AreLocalizedInBothLanguages()
        {
            var before = Loc.Current;
            try
            {
                Loc.Current = Language.Spanish;
                Assert.That(CourtThemes.DisplayName(CourtThemeId.Barrio), Is.EqualTo("Club del barrio"));
                Assert.That(CourtThemes.DisplayName(CourtThemeId.Cobre), Is.EqualTo("Cobre"));
                Assert.That(CourtThemes.DisplayName(CourtThemeId.Noche), Is.EqualTo("Noche en Los Ángeles"));
                Loc.Current = Language.English;
                Assert.That(CourtThemes.DisplayName(CourtThemeId.Barrio), Is.EqualTo("Neighborhood club"));
                Assert.That(CourtThemes.DisplayName(CourtThemeId.Cobre), Is.EqualTo("Copper"));
                Assert.That(CourtThemes.DisplayName(CourtThemeId.Noche), Is.EqualTo("Night in Los Angeles"));
            }
            finally { Loc.Current = before; }
        }
    }
}
