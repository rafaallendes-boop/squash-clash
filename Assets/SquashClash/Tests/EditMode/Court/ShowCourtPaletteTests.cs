using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Runtime.Court;
using UnityEngine;

namespace SquashClash.Core.Tests.Court
{
    // The Show Court's vertex palette (spec 2026-12-21-show-court-trails-shadows, section 3).
    public sealed class ShowCourtPaletteTests
    {
        [Test]
        public void Lines_AreVibrantRed()
        {
            Color line = CourtPalette.For(CourtThemeId.Show).Line;
            Assert.That(line.r, Is.GreaterThan(.85f));
            Assert.That(line.g, Is.LessThan(.25f));
            Assert.That(line.b, Is.LessThan(.25f));
            Assert.That(line.a, Is.EqualTo(1f));
        }

        [Test]
        public void Lights_AreAStadiumGantry_WithHalos_AndNoPennants()
        {
            var show = CourtPalette.For(CourtThemeId.Show);
            Assert.That(show.Lights, Is.EqualTo(LightRig.Gantry));
            Assert.That(show.Halo, Is.True);
            Assert.That(show.Pennants, Is.False, "an exhibition court: clean, no textless pennants");
            Color lamp = show.Lamp;
            Assert.That(lamp.b, Is.GreaterThanOrEqualTo(lamp.r), "cold white lamps");
            Assert.That(Mathf.Min(lamp.r, Mathf.Min(lamp.g, lamp.b)), Is.GreaterThan(.85f));
        }

        [Test]
        public void Crowd_IsAFullHouse_UnderTheApplauseCeiling()
        {
            var show = CourtPalette.For(CourtThemeId.Show);
            Assert.That(show.Rows, Is.EqualTo(4));
            Assert.That(show.AisleEvery, Is.EqualTo(0));
            Assert.That(show.GapChance, Is.EqualTo(0));
            Assert.That(show.ApplauseGain, Is.GreaterThan(CourtPalette.For(CourtThemeId.Cobre).ApplauseGain));
            Assert.That(show.ApplauseGain, Is.LessThanOrEqualTo(CourtPalette.For(CourtThemeId.Noche).ApplauseGain));
        }

        [Test]
        public void Accent_IsRed_AndTheTrimsNavy()
        {
            var show = CourtPalette.For(CourtThemeId.Show);
            Color accent = show.Brass, charcoal = show.Charcoal;
            Assert.That(accent.r, Is.GreaterThan(.7f)); Assert.That(accent.g, Is.LessThan(.3f));
            Assert.That(charcoal.b, Is.GreaterThan(charcoal.r), "navy trims");
            Assert.That(charcoal.b, Is.LessThan(.2f), "dark trims");
        }
    }
}
