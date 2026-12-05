using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Shot;

namespace SquashClash.Core.Tests.Shot
{
    // «Entrena tu golpe» PR 3, criterion (a): the rows of the end card as a pure function of the run.
    public sealed class ShotDrillSummaryTests
    {
        private static readonly ShotDrill Drive = ShotDrills.All.Single(drill => drill.Id == "drive");
        private static readonly ShotDrill Volley = ShotDrills.All.Single(drill => drill.Id == "volley");

        private static ShotDrillRun Run(ShotDrill drill, params (ShotDrillVerdict verdict, int times)[] plan)
        {
            var run = new ShotDrillRun(drill);
            foreach (var (verdict, times) in plan)
                for (int i = 0; i < times; i++)
                    Assert.That(run.Record(verdict), Is.True);
            return run;
        }

        [Test]
        public void Drive_ShowsTheFiveMainRows_InOrder_WithTheApprovedLabels()
        {
            var run = Run(Drive, (ShotDrillVerdict.Perfect, 3), (ShotDrillVerdict.ValidEarly, 2), (ShotDrillVerdict.ValidLate, 1),
                (ShotDrillVerdict.Early, 2), (ShotDrillVerdict.Late, 1), (ShotDrillVerdict.NoSwing, 3));
            var rows = ShotDrillSummary.Rows(run);
            Assert.That(rows.Select(row => row.Id), Is.EqualTo(new[] { "perfect", "valid", "early", "late", "noswing" }));
            Assert.That(rows.Select(row => row.Label), Is.EqualTo(new[] { "Perfecto", "Válido", "¡Temprano!", "¡Tarde!", "Sin golpe" }));
            Assert.That(rows.Select(row => row.Count), Is.EqualTo(new[] { 3, 3, 2, 1, 3 }));
        }

        [Test]
        public void Valid_IsTheSumOfEarlyAndLate_AndTheSplitSaysBoth()
        {
            var run = Run(Drive, (ShotDrillVerdict.ValidEarly, 4), (ShotDrillVerdict.ValidLate, 2));
            Assert.That(ShotDrillSummary.Rows(run).Where(row => row.Id == "valid").Select(row => row.Count), Is.EqualTo(new[] { 6 }));
            Assert.That(ShotDrillSummary.ValidSplit(run), Is.EqualTo("Adelantado 4 · Atrasado 2"));
            Assert.That(ShotDrillSummary.ValidSplit(new ShotDrillRun(Drive)), Is.EqualTo("Adelantado 0 · Atrasado 0"));
        }

        [Test]
        public void MainRows_AreShownEvenAtZero()
        {
            var rows = ShotDrillSummary.Rows(new ShotDrillRun(Drive));
            Assert.That(rows.Select(row => row.Id), Is.EqualTo(new[] { "perfect", "valid", "early", "late", "noswing" }));
            Assert.That(rows.All(row => row.Count == 0), Is.True);
        }

        [Test]
        public void AfterBounce_AppearsOnlyInTheVolleyDrill()
        {
            var volley = Run(Volley, (ShotDrillVerdict.Perfect, 2), (ShotDrillVerdict.AfterBounce, 3), (ShotDrillVerdict.NoSwing, 1));
            var rows = ShotDrillSummary.Rows(volley);
            Assert.That(rows.Select(row => row.Id), Is.EqualTo(new[] { "perfect", "valid", "early", "late", "noswing", "afterbounce" }));
            var bounce = rows.Where(row => row.Id == "afterbounce").ToArray();
            Assert.That(bounce.Select(row => (row.Label, row.Count)), Is.EqualTo(new[] { ("Después del bote", 3) }));
            Assert.That(ShotDrillSummary.Rows(new ShotDrillRun(Volley)).Any(row => row.Id == "afterbounce"), Is.True);
            Assert.That(ShotDrillSummary.Rows(new ShotDrillRun(Drive)).Any(row => row.Id == "afterbounce"), Is.False);
        }

        [Test]
        public void Other_AppearsOnlyWhenGreaterThanZero_AndGoesLast()
        {
            Assert.That(ShotDrillSummary.Rows(Run(Drive, (ShotDrillVerdict.Perfect, 2))).Any(row => row.Id == "other"), Is.False);
            var rows = ShotDrillSummary.Rows(Run(Volley, (ShotDrillVerdict.Other, 2), (ShotDrillVerdict.Perfect, 1)));
            Assert.That(rows.Select(row => row.Id), Is.EqualTo(new[] { "perfect", "valid", "early", "late", "noswing", "afterbounce", "other" }));
            Assert.That(rows.Where(row => row.Id == "other").Select(row => (row.Label, row.Count)), Is.EqualTo(new[] { ("Otros", 2) }));
        }

        [TestCase("drive")]
        [TestCase("volley")]
        public void VisibleRows_SumToPlayed(string id)
        {
            var drill = ShotDrills.All.Single(item => item.Id == id);
            var run = new ShotDrillRun(drill);
            // AfterBounce cannot happen outside the volley drill (ShotDrillMode only sets it for the volley recipe).
            var verdicts = System.Enum.GetValues(typeof(ShotDrillVerdict)).Cast<ShotDrillVerdict>()
                .Where(verdict => id == "volley" || verdict != ShotDrillVerdict.AfterBounce).ToArray();
            for (int i = 0; i < drill.Launches.Count; i++)
            {
                run.Record(verdicts[i % verdicts.Length]);
                Assert.That(ShotDrillSummary.Rows(run).Sum(row => row.Count), Is.EqualTo(run.Played));
            }
            Assert.That(run.Finished, Is.True);
        }
    }
}
