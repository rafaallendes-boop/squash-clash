using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Core.Tests.Rally
{
    public sealed class WorldTourCatalogTests
    {
        private static string Json
        {
            get
            {
                var asset = Resources.Load<TextAsset>("WorldTour");
                Assert.That(asset, Is.Not.Null);
                return asset.text;
            }
        }

        [Test]
        public void OriginalSixteenMatchesKeepTheirOpponentsVenuesAndBehaviours()
        {
            var season = WorldTourCatalog.Default;
            Assert.That(season, Is.Not.Null);
            Assert.That(season.Version, Is.Positive);
            Assert.That(season.Stages.Count, Is.GreaterThan(16));
            for (int i = 0; i < 16; i++)
            {
                var stage = season.Stages[i];
                Assert.That(stage.LegacyNumber, Is.EqualTo(i + 1));
                Assert.That(stage.Match, Is.SameAs(CareerLadder.Stages[i]));
                Assert.That(stage.Format, Is.EqualTo(i == 15 ? MatchFormat.BestOfThree : MatchFormat.Seven));
                Assert.That(stage.TourIndex, Is.EqualTo(i / 4));
            }
        }

        [Test]
        public void EveryTourEndsWithOneChampionAndLeavesCupsToSpare()
        {
            var season = WorldTourCatalog.Default;
            Assert.That(season, Is.Not.Null);
            int first = 0;
            foreach (var tour in season.Tours)
            {
                Assert.That(tour.FirstIndex, Is.EqualTo(first));
                if (first == 0) Assert.That(tour.RequiredCups, Is.Zero);
                else Assert.That(tour.RequiredCups, Is.InRange(first + 1, 3 * first - 1));
                Assert.That(tour.Name, Is.Not.Empty);
                Assert.That(tour.Tagline, Is.Not.Empty);
                for (int i = 0; i < tour.Count; i++)
                {
                    var stage = season.Stages[first + i];
                    Assert.That(stage.Match.IsBoss, Is.EqualTo(i == tour.Count - 1));
                    Assert.That(stage.Technical.Id, Is.Not.EqualTo(stage.Mastery.Id));
                }
                first += tour.Count;
            }
            Assert.That(first, Is.EqualTo(season.Stages.Count));
        }

        [Test]
        public void EgyptIsDataAndUsesTheSameMatchBrainInBothLanguages()
        {
            var season = WorldTourCatalog.Default;
            Assert.That(season, Is.Not.Null);
            var egypt = season.Tours.Single(t => t.Id == "egypt");
            var final = season.Stages[egypt.FirstIndex + egypt.Count - 1];
            Assert.That(final.LegacyNumber, Is.Zero);
            Assert.That(final.Match.Venue, Is.EqualTo(CourtThemeId.Show));
            Assert.That(final.Match.BestOfThree, Is.True);
            Assert.That(RivalPersona.For(final.Match)?.Id, Is.EqualTo(RivalPersonaId.Reader));
            Assert.That(season.Stages.Any(s => s.Format == MatchFormat.Eleven), Is.True);
            var p = new RallyParams();
            var standard = RivalStyle.Difficulty(p, final.Match.Style, final.Match.Level);
            var boss = final.Match.Difficulty(p);
            Assert.That(boss.AimSigma, Is.LessThan(standard.AimSigma));
            Assert.That(boss.PowerSigma, Is.LessThan(standard.PowerSigma));
            Assert.That(boss.TimingSigmaMs, Is.EqualTo(standard.TimingSigmaMs));
            Assert.That(boss.PerceptionS, Is.EqualTo(standard.PerceptionS));
            Assert.That(p.Hash, Is.EqualTo("188e3c238238"));
            var language = Loc.Current;
            try
            {
                Loc.Current = Language.Spanish;
                Assert.That(egypt.Name, Is.EqualTo("Egipto"));
                string quote = final.Match.Quote;
                string scout = final.Match.Scout;
                Loc.Current = Language.English;
                Assert.That(egypt.Name, Is.EqualTo("Egypt"));
                Assert.That(final.Match.Quote, Is.Not.Empty.And.Not.EqualTo(quote));
                Assert.That(final.Match.Scout, Is.Not.Empty.And.Not.EqualTo(scout));
            }
            finally { Loc.Current = language; }
        }

        [TestCase("\"id\": \"vina\"", "\"id\": \"nunoa\"")]
        [TestCase("\"legacy\": 2,", "\"legacy\": 1,")]
        [TestCase("\"profile\": \"club-deep\"", "\"profile\": \"unknown\"")]
        [TestCase("\"metric\": \"Perfects\"", "\"metric\": \"Unmeasurable\"")]
        [TestCase("\"metric\": \"PointStreak\"", "\"metric\": \"999\"")]
        [TestCase("\"id\": \"run\"", "\"id\": \"win\"")]
        [TestCase("\"format\": \"Seven\"", "\"format\": \"Nine\"")]
        [TestCase("\"venue\": \"Barrio\"", "\"venue\": \"Moon\"")]
        [TestCase("\"requiredCups\": 0,", "\"requiredCups\": 1,")]
        [TestCase("\"accuracyPermille\": 750", "\"accuracyPermille\": 100")]
        public void AuthoringErrorsAreRejectedBeforePlay(string from, string to)
        {
            string source = Json;
            Assert.That(source, Does.Contain(from));
            Assert.Throws<InvalidDataException>(() => WorldTourCatalog.Parse(source.Replace(from, to)));
        }

        [Test]
        public void TheSecondDestinationCannotDemandEveryCup()
        {
            var season = WorldTourCatalog.Default;
            Assert.That(season, Is.Not.Null);
            string gate = "\"requiredCups\": " + season.Tours[1].RequiredCups + ",";
            Assert.Throws<InvalidDataException>(() => WorldTourCatalog.Parse(Json.Replace(gate, "\"requiredCups\": 12,")));
        }
    }
}
