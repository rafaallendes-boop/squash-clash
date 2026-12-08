using System;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Shot;
using SquashClash.Core.Tests.Config;

namespace SquashClash.Core.Tests.Shot
{
    public sealed class ShotDrillTests
    {
        private static readonly ShotDrillVerdict[] Verdicts =
            (ShotDrillVerdict[])Enum.GetValues(typeof(ShotDrillVerdict));

        [Test]
        public void CatalogUsesOnlyTheApprovedRecipesInOrder()
        {
            Assert.That(ShotDrills.All.Select(drill => drill.Id), Is.EquivalentTo(new[] { "drive", "volley", "serve" }));
            var drills = ShotDrills.All.ToDictionary(drill => drill.Id);
            Assert.That(drills["drive"].Name, Is.EqualTo("Drive"));
            Assert.That(drills["volley"].Name, Is.EqualTo("Volea"));
            Assert.That(drills["drive"].Launches, Is.EqualTo(new[] { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5 }));
            Assert.That(drills["volley"].Launches, Is.EqualTo(new[] { 6, 6, 6, 6, 6, 6, 6, 6 }));

            var defaults = EffectiveConfig.From(ConfigFixtures.Default());
            var ids = new[] { "SL1", "SL2", "SL3", "SL4", "SL5", "SL6", "VL1" };
            foreach (int index in drills.Values.SelectMany(drill => drill.Launches))
            {
                Assert.That(index, Is.InRange(0, PracticeLaunchDefinitions.VolleyIndex));
                Assert.That(PracticeLaunchDefinitions.At(defaults, index).Id, Is.EqualTo(ids[index]));
            }
        }

        // Literal cases from the per-stroke text in ShotNoteView.Show.
        [TestCase(ShotResult.Perfect, FailKind.None, 0d, ShotDrillVerdict.Perfect, "Perfecto")]
        [TestCase(ShotResult.Valid, FailKind.None, -0.1d, ShotDrillVerdict.ValidEarly, "Adelantado")]
        [TestCase(ShotResult.Valid, FailKind.None, 0d, ShotDrillVerdict.ValidLate, "Atrasado")]
        [TestCase(ShotResult.Valid, FailKind.None, 0.1d, ShotDrillVerdict.ValidLate, "Atrasado")]
        [TestCase(ShotResult.Failed, FailKind.Air, 0d, ShotDrillVerdict.Early, "¡Temprano!")]
        [TestCase(ShotResult.Failed, FailKind.Late, 0d, ShotDrillVerdict.Late, "¡Tarde!")]
        [TestCase(ShotResult.Failed, FailKind.None, 0d, ShotDrillVerdict.Late, "¡Tarde!")]
        [TestCase(ShotResult.NoOrder, FailKind.None, 0d, ShotDrillVerdict.NoSwing, "Sin golpe")]
        [TestCase(ShotResult.Unreachable, FailKind.None, 0d, ShotDrillVerdict.Other, "No llega")]
        [TestCase(ShotResult.NotEvaluable, FailKind.None, 0d, ShotDrillVerdict.Other, "No evaluable")]
        [TestCase(ShotResult.SystemFault, FailKind.None, 0d, ShotDrillVerdict.Other, "Fallo del sistema")]
        [TestCase(ShotResult.AttemptConsumed, FailKind.None, 0d, ShotDrillVerdict.Other, "Fallo del sistema")]
        public void ClassificationMatchesTheGameText(ShotResult result, FailKind fail, double deltaMs,
            ShotDrillVerdict verdict, string gameText)
        {
            Assert.That(ShotDrills.Classify(RecordOf(result, fail, deltaMs)), Is.EqualTo(verdict), gameText);
        }

        [Test]
        public void EveryShotResultHasADefinedCategory()
        {
            foreach (ShotResult result in Enum.GetValues(typeof(ShotResult)))
                Assert.That(Verdicts, Does.Contain(ShotDrills.Classify(RecordOf(result))), result.ToString());
        }

        [TestCase("drive")]
        [TestCase("volley")]
        public void ARunAdvancesEveryCategoryUntilTheLastRecipe(string id)
        {
            var drill = ShotDrills.All.SingleOrDefault(item => item.Id == id);
            Assert.That(drill, Is.Not.Null);
            var run = new ShotDrillRun(drill);
            var tally = Verdicts.ToDictionary(verdict => verdict, _ => 0);
            Assert.That(run.Drill, Is.SameAs(drill));
            int length = drill.Launches.Count;

            for (int played = 0; played <= length; played++)
            {
                Assert.That(run.Played, Is.EqualTo(played));
                Assert.That(run.Remaining, Is.EqualTo(length - played));
                Assert.That(run.Finished, Is.EqualTo(played == length));
                Assert.That(run.NextLaunch, Is.EqualTo(played == length ? -1 : drill.Launches[played]));
                Assert.That(Verdicts.Sum(run.Count), Is.EqualTo(played));
                Assert.That(Verdicts.Select(run.Count), Is.EqualTo(Verdicts.Select(verdict => tally[verdict])));
                if (played == length)
                    break;

                var next = Verdicts[played % Verdicts.Length];
                Assert.That(run.Record(next), Is.True);
                tally[next]++;
            }

            Assert.That(run.Record(ShotDrillVerdict.Perfect), Is.False);
            Assert.That(run.Played, Is.EqualTo(length));
            Assert.That(run.Remaining, Is.Zero);
            Assert.That(run.NextLaunch, Is.EqualTo(-1));
            Assert.That(run.Finished, Is.True);
            Assert.That(Verdicts.Select(run.Count), Is.EqualTo(Verdicts.Select(verdict => tally[verdict])));
        }

        [TestCase(ShotResult.Perfect, 0d, ShotDrillVerdict.Perfect)]
        [TestCase(ShotResult.Valid, -0.1d, ShotDrillVerdict.ValidEarly)]
        [TestCase(ShotResult.Valid, 0.1d, ShotDrillVerdict.ValidLate)]
        public void VolleyCountsGoodShotsAfterTheBounceSeparately(ShotResult result, double deltaMs,
            ShotDrillVerdict volleyVerdict)
        {
            var shot = RecordOf(result, deltaMs: deltaMs);
            var afterBounce = ShotDrills.Classify(shot, afterBounce: true);
            Assert.That(afterBounce, Is.EqualTo(ShotDrillVerdict.AfterBounce));
            var drill = ShotDrills.All.Single(item => item.Id == "volley");
            var run = new ShotDrillRun(drill);

            Assert.That(run.Record(afterBounce), Is.True);
            Assert.That(run.Played, Is.EqualTo(1));
            Assert.That(run.Remaining, Is.EqualTo(drill.Launches.Count - 1));
            Assert.That(run.Count(ShotDrillVerdict.AfterBounce), Is.EqualTo(1));
            Assert.That(run.Count(ShotDrillVerdict.Perfect), Is.Zero);
            Assert.That(run.Count(ShotDrillVerdict.ValidEarly), Is.Zero);
            Assert.That(run.Count(ShotDrillVerdict.ValidLate), Is.Zero);

            var beforeBounce = ShotDrills.Classify(shot, afterBounce: false);
            Assert.That(beforeBounce, Is.EqualTo(volleyVerdict));
            Assert.That(run.Record(beforeBounce), Is.True);
            Assert.That(run.Count(volleyVerdict), Is.EqualTo(1));
            Assert.That(run.Count(ShotDrillVerdict.AfterBounce), Is.EqualTo(1));
        }

        [TestCase(ShotResult.Failed, FailKind.Air, ShotDrillVerdict.Early)]
        [TestCase(ShotResult.Failed, FailKind.Late, ShotDrillVerdict.Late)]
        [TestCase(ShotResult.NoOrder, FailKind.None, ShotDrillVerdict.NoSwing)]
        [TestCase(ShotResult.SystemFault, FailKind.None, ShotDrillVerdict.Other)]
        [TestCase(ShotResult.Unreachable, FailKind.None, ShotDrillVerdict.Other)]
        [TestCase(ShotResult.NotEvaluable, FailKind.None, ShotDrillVerdict.Other)]
        [TestCase(ShotResult.AttemptConsumed, FailKind.None, ShotDrillVerdict.Other)]
        public void FailedNoOrderAndOtherKeepTheirCategoryAfterTheBounce(ShotResult result, FailKind fail,
            ShotDrillVerdict verdict)
        {
            Assert.That(ShotDrills.Classify(RecordOf(result, fail), afterBounce: true), Is.EqualTo(verdict));
        }

        private static ShotRecord RecordOf(ShotResult result, FailKind fail = FailKind.None, double deltaMs = 0) =>
            new ShotRecord { Result = result.ToString(), Fail = fail.ToString(), DeltaMs = deltaMs };
    }
}
