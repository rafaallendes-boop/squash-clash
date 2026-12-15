using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Players;
using SquashClash.Core.Shot;
using UnityEngine;

namespace SquashClash.Core.Tests.Players
{
    // Player types 2 (spec 2026-12-13, section 12): the forehand / backhand pair of the human acts per stroke side.
    public class PlayerSideTraitsTests
    {
        private PlayerCatalog catalog;
        private PlayerTraits Of(string id) => PlayerTraits.For(catalog.Resolve(id));

        [SetUp]
        public void SetUp() => catalog = PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath,
            "SquashClash/Editor/PlayerSelection/Players.v1.json")));

        [Test]
        public void TheProfileTableIsTheOneOfSection12()
        {
            int[][] expected =
            {
                new[] { 50, 50, 50, 50, 50, 50, 50, 50 }, new[] { 65, 80, 30, 50, 30, 45, 50, 50 },
                new[] { 45, 25, 80, 60, 70, 20, 65, 35 }, new[] { 50, 45, 35, 75, 40, 55, 30, 70 }
            };
            string[] ids = { "all-round", "retriever", "finisher", "tactician" };
            for (int i = 0; i < 4; i++)
            {
                var p = catalog.Resolve(ids[i]);
                for (int a = 0; a < 6; a++) Assert.That(p.Rating(PlayerTraits.Axes[a]), Is.EqualTo(expected[i][a]), ids[i] + " axis " + a);
                Assert.That(p.Rating(PlayerAttribute.Forehand), Is.EqualTo(expected[i][6]), ids[i] + " forehand");
                Assert.That(p.Rating(PlayerAttribute.Backhand), Is.EqualTo(expected[i][7]), ids[i] + " backhand");
            }
        }

        [Test]
        public void ForehandAndBackhandAlwaysAddUpToOneHundred()
        {
            foreach (var p in catalog.Players)
                Assert.That(p.Rating(PlayerAttribute.Forehand) + p.Rating(PlayerAttribute.Backhand), Is.EqualTo(100), p.Id);
        }

        [Test]
        public void ACatalogWhosePairDoesNotAddUpToOneHundredIsRejected()
        {
            string json = File.ReadAllText(Path.Combine(Application.dataPath, "SquashClash/Editor/PlayerSelection/Players.v1.json"));
            // The finisher's forehand 65 with a backhand of 40 breaks the pair.
            string bad = json.Replace("65, 35", "65, 40");
            Assert.That(bad, Is.Not.EqualTo(json), "precondition: the finisher pair is in the file");
            Assert.Throws<InvalidDataException>(() => PlayerCatalog.Parse(bad));
        }

        [Test]
        public void TheRadarHasEightAxes_TheSixRatingsPlusTheStrokePair()
        {
            Assert.That(PlayerTraits.RadarAxes.Length, Is.EqualTo(8));
            Assert.That(PlayerTraits.RadarAxes.Distinct().Count(), Is.EqualTo(8));
            foreach (var axis in PlayerTraits.Axes) Assert.That(PlayerTraits.RadarAxes, Does.Contain(axis));
            Assert.That(PlayerTraits.RadarAxes, Does.Contain(PlayerAttribute.Forehand));
            Assert.That(PlayerTraits.RadarAxes, Does.Contain(PlayerAttribute.Backhand));
        }

        [Test]
        public void ReferenceAndNullHaveNoSideEffectAtAll()
        {
            foreach (var traits in new[] { PlayerTraits.For(catalog.Resolve(PlayerCatalog.ReferenceId)), PlayerTraits.For(null) })
                foreach (var side in new[] { StrokeSide.Drive, StrokeSide.Backhand })
                    foreach (bool left in new[] { false, true })
                    {
                        Assert.That(traits.PowerFractionFor(side, left), Is.EqualTo(0f));
                        Assert.That(traits.ControlFactorFor(side, left), Is.EqualTo(1f));
                    }
            var arm = FatigueArm.None.WithPlayer(PlayerTraits.For(null));
            Assert.That(arm.ForSide(StrokeSide.Backhand).HasPlayer, Is.False);
        }

        [Test]
        public void FinisherHitsHarderOffTheForehandThanOffTheBackhand()
        {
            var t = Of(PlayerCatalog.FinisherId);
            Assert.That(t.PowerFractionFor(StrokeSide.Drive, false), Is.EqualTo(.09f + .25f * .7f * .3f).Within(1e-5f));
            Assert.That(t.PowerFractionFor(StrokeSide.Backhand, false), Is.EqualTo(.09f - .25f * .3f * .3f).Within(1e-5f));
            Assert.That(t.PowerFractionFor(StrokeSide.Drive, false), Is.GreaterThan(t.PowerFractionFor(StrokeSide.Backhand, false)));
            Assert.That(t.ControlFactorFor(StrokeSide.Drive, false), Is.EqualTo(.88f - .7f * .3f).Within(1e-5f));
            Assert.That(t.ControlFactorFor(StrokeSide.Backhand, false), Is.EqualTo(.88f + .3f * .3f).Within(1e-5f));
        }

        [Test]
        public void TacticianHitsBetterOffTheBackhandThanOffTheForehand()
        {
            var t = Of(PlayerCatalog.TacticianId);
            Assert.That(t.PowerFractionFor(StrokeSide.Backhand, false), Is.EqualTo(-.045f + .25f * .3f * .4f).Within(1e-5f));
            Assert.That(t.PowerFractionFor(StrokeSide.Drive, false), Is.EqualTo(-.045f - .25f * .7f * .4f).Within(1e-5f));
            Assert.That(t.PowerFractionFor(StrokeSide.Backhand, false), Is.GreaterThan(t.PowerFractionFor(StrokeSide.Drive, false)));
            Assert.That(t.ControlFactorFor(StrokeSide.Backhand, false), Is.EqualTo(.70f - .3f * .4f).Within(1e-5f));
            Assert.That(t.ControlFactorFor(StrokeSide.Drive, false), Is.EqualTo(.70f + .7f * .4f).Within(1e-5f));
            Assert.That(t.ControlFactorFor(StrokeSide.Backhand, false), Is.LessThan(t.ControlFactorFor(StrokeSide.Drive, false)));
        }

        [Test]
        public void ALeftHandedDrawnPlayerSwapsWhichGeometricSideIsTheBackhand()
        {
            var t = Of(PlayerCatalog.TacticianId);
            // The drawn backhand of a left-hander is the geometric Drive side; the weight follows the geometry, the rating the drawing.
            Assert.That(t.PowerFractionFor(StrokeSide.Drive, true), Is.EqualTo(-.045f + .25f * .7f * .4f).Within(1e-5f));
            Assert.That(t.PowerFractionFor(StrokeSide.Backhand, true), Is.EqualTo(-.045f - .25f * .3f * .4f).Within(1e-5f));
            Assert.That(t.ControlFactorFor(StrokeSide.Drive, true), Is.EqualTo(.70f - .7f * .4f).Within(1e-5f));
        }

        [Test]
        public void TheSideEffectHasNoNetEffectOnTheMeasuredStrokeMix()
        {
            // About 30 % of the strokes land on the geometric Drive side and 70 % on the Backhand side (spec 12.1).
            foreach (string id in new[] { PlayerCatalog.FinisherId, PlayerCatalog.TacticianId })
                foreach (bool left in new[] { false, true })
                {
                    var t = Of(id);
                    float power = .3f * (t.PowerFractionFor(StrokeSide.Drive, left) - t.PowerFraction) + .7f * (t.PowerFractionFor(StrokeSide.Backhand, left) - t.PowerFraction);
                    float control = .3f * (t.ControlFactorFor(StrokeSide.Drive, left) - t.ControlFactor) + .7f * (t.ControlFactorFor(StrokeSide.Backhand, left) - t.ControlFactor);
                    Assert.That(power, Is.EqualTo(0f).Within(1e-6f), id + " left=" + left);
                    Assert.That(control, Is.EqualTo(0f).Within(1e-6f), id + " left=" + left);
                }
        }

        [Test]
        public void TheArmCarriesTheSideOfTheStroke()
        {
            var t = Of(PlayerCatalog.FinisherId);
            var arm = FatigueArm.None.WithPlayer(t);
            Assert.That(arm.ForSide(StrokeSide.Drive).PowerFraction, Is.EqualTo(t.PowerFractionFor(StrokeSide.Drive, false)).Within(1e-6f));
            Assert.That(arm.ForSide(StrokeSide.Backhand).PowerFraction, Is.EqualTo(t.PowerFractionFor(StrokeSide.Backhand, false)).Within(1e-6f));
            var lefty = FatigueArm.None.WithPlayer(t, true);
            Assert.That(lefty.ForSide(StrokeSide.Drive).PowerFraction, Is.EqualTo(t.PowerFractionFor(StrokeSide.Drive, true)).Within(1e-6f));
            // Without a side the arm keeps the side-free values.
            Assert.That(arm.PowerFraction, Is.EqualTo(t.PowerFraction).Within(1e-6f));
        }

        [Test]
        public void StretchAndJamScaleBySideAndTimingOnlyByTheGeneralFactor()
        {
            var t = Of(PlayerCatalog.TacticianId);
            var input = new[] { new CausalVector(.3f, -.1f, "timing"), new CausalVector(.4f, -.2f, "stretch"), new CausalVector(.3f, -.15f, "jam") };
            var back = CausalQuality.ApplyFatigue(input, FatigueArm.None.WithPlayer(t).ForSide(StrokeSide.Backhand));
            var fore = CausalQuality.ApplyFatigue(input, FatigueArm.None.WithPlayer(t).ForSide(StrokeSide.Drive));
            // A1 (spec section 13): timing follows the general Control factor (0,70), the same on both sides; the side does not touch it.
            Assert.That(back[0].DeltaHeight, Is.EqualTo(.3f * .70f).Within(1e-5f));
            Assert.That(fore[0].DeltaHeight, Is.EqualTo(back[0].DeltaHeight));
            Assert.That(back[1].DeltaHeight, Is.EqualTo(.4f * .58f).Within(1e-5f));
            Assert.That(fore[1].DeltaHeight, Is.EqualTo(.4f * .98f).Within(1e-5f));
            Assert.That(back[1].DeltaHeight, Is.LessThan(fore[1].DeltaHeight));
            Assert.That(back[2].DeltaSpeedFraction, Is.EqualTo(-.15f * .58f).Within(1e-5f));
        }

        [Test]
        public void TheStrokeAxisNamesAreLocalised()
        {
            Assert.That(SquashClash.Core.Localization.Loc.Get("trait.forehand", SquashClash.Core.Localization.Language.Spanish), Is.EqualTo("Derecha"));
            Assert.That(SquashClash.Core.Localization.Loc.Get("trait.backhand", SquashClash.Core.Localization.Language.English), Is.EqualTo("Backhand"));
        }
    }
}
