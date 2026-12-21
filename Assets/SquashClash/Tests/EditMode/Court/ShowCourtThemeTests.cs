using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Court
{
    // The Show Court (docs/superpowers/specs/2026-12-21-show-court-trails-shadows.md, sections 4 and 6): rules only, no art.
    public sealed class ShowCourtThemeTests
    {
        [Test]
        public void Key_IsShow_AndRoundTrips()
        {
            Assert.That(CourtThemes.Key(CourtThemeId.Show), Is.EqualTo("show"));
            Assert.That(CourtThemes.Parse("show"), Is.EqualTo(CourtThemeId.Show));
            Assert.That(CourtThemes.Selected("show", CareerLadder.Parse("1:0")), Is.EqualTo(CourtThemeId.Show));
        }

        [Test]
        public void ShowCourt_IsOpenFromTheStart_AndAfterTheRoad()
        {
            foreach (var ladder in new[] { CareerLadder.Parse("1:0"), CareerLadder.Parse("1:6"), new CareerLadder() })
                Assert.That(CourtThemes.IsUnlocked(CourtThemeId.Show, ladder), Is.True, ladder.Serialize());
        }

        [Test]
        public void Next_CyclesTheFourCourts_EndingOnShowBeforeCobre()
        {
            var ladder = CareerLadder.Parse("1:0");
            var expected = new[] { CourtThemeId.Barrio, CourtThemeId.Noche, CourtThemeId.Show, CourtThemeId.Cobre };
            var at = CourtThemeId.Cobre;
            for (int i = 0; i < expected.Length; i++)
            {
                at = CourtThemes.Next(at, ladder);
                Assert.That(at, Is.EqualTo(expected[i]), "step " + i);
            }
        }

        [Test]
        public void Name_IsShowCourt_InBothLanguages()
        {
            var before = Loc.Current;
            try
            {
                Assert.That(Loc.Get("court.theme.show", Language.Spanish), Is.EqualTo("Show Court"));
                Assert.That(Loc.Get("court.theme.show", Language.English), Is.EqualTo("Show Court"));
                Loc.Current = Language.Spanish;
                Assert.That(CourtThemes.DisplayName(CourtThemeId.Show), Is.EqualTo("Show Court"));
                Loc.Current = Language.English;
                Assert.That(CourtThemes.DisplayName(CourtThemeId.Show), Is.EqualTo("Show Court"));
            }
            finally { Loc.Current = before; }
        }

        [Test]
        public void TheGrandFinal_IsDrawnOnTheShowCourt_AndEveryOtherStageOnItsStretch()
        {
            var stages = CareerLadder.Stages;
            for (int i = 0; i < stages.Count; i++)
            {
                var stage = stages[i];
                var expected = i == stages.Count - 1 ? CourtThemeId.Show : stage.Court;
                Assert.That(stage.Venue, Is.EqualTo(expected), "stage " + stage.Number);
            }
            Assert.That(stages[14].Venue, Is.EqualTo(CourtThemeId.Noche), "the semifinal stays at night");
        }

        [Test]
        public void TheFinalsVenue_ChangesNothingOfTheRoad()
        {
            // The mechanics read Court, ForStage, Chapter and the boss flags: all of them keep the values they had before the Show Court.
            // RAL-209: chapters III and IV share the night court; the chapter is read from the stage number.
            var expectedCourts = new[] { CourtThemeId.Barrio, CourtThemeId.Barrio, CourtThemeId.Barrio, CourtThemeId.Barrio,
                CourtThemeId.Cobre, CourtThemeId.Cobre, CourtThemeId.Cobre, CourtThemeId.Cobre,
                CourtThemeId.Noche, CourtThemeId.Noche, CourtThemeId.Noche, CourtThemeId.Noche,
                CourtThemeId.Noche, CourtThemeId.Noche, CourtThemeId.Noche, CourtThemeId.Noche };
            var expectedChapters = new[] { 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4 };
            var expectedBoss = new[] { false, false, false, true, false, false, false, true, false, false, false, true, false, false, false, true };
            var expectedMini = new[] { false, false, true, false, false, false, true, false, false, false, true, false, false, false, true, false };
            var stages = CareerLadder.Stages;
            Assert.That(stages.Count, Is.EqualTo(16));
            for (int i = 0; i < stages.Count; i++)
            {
                Assert.That(CourtThemes.ForStage(i), Is.EqualTo(expectedCourts[i]), "ForStage " + i);
                Assert.That(stages[i].Court, Is.EqualTo(expectedCourts[i]), "Court of stage " + (i + 1));
                Assert.That(stages[i].Chapter, Is.EqualTo(expectedChapters[i]), "Chapter of stage " + (i + 1));
                Assert.That(stages[i].IsBoss, Is.EqualTo(expectedBoss[i]), "IsBoss of stage " + (i + 1));
                Assert.That(stages[i].IsMiniBoss, Is.EqualTo(expectedMini[i]), "IsMiniBoss of stage " + (i + 1));
                Assert.That(stages[i].BestOfThree, Is.EqualTo(i == 15), "BestOfThree of stage " + (i + 1));
            }
            Assert.That(CourtThemes.ForStage(16), Is.EqualTo(CourtThemeId.Noche), "past the end stays at night");
        }
    }
}
