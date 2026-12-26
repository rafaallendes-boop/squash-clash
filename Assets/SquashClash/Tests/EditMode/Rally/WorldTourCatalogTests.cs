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
                var old = CareerLadder.Stages[i];
                Assert.That(stage.Match.City, Is.EqualTo(old.City));
                Assert.That(stage.Match.Event, Is.EqualTo(old.Event));
                Assert.That(stage.Match.Rival, Is.EqualTo(old.Rival));
                Assert.That(stage.Match.Venue, Is.EqualTo(old.Venue));
                Assert.That(stage.Match.Style, Is.EqualTo(old.Style));
                Assert.That(RivalPersona.For(stage.Match)?.Id, Is.EqualTo(RivalPersona.For(old)?.Id));
                Assert.That(stage.Match.Format, Is.EqualTo(stage.Format));
                if (i != 9 && i != 12 && i != 14) Assert.That(stage.Match, Is.SameAs(old));
                Assert.That(stage.TourIndex, Is.EqualTo(i / 4));
            }
        }

        [TestCase(10, MatchFormat.Eleven)]
        [TestCase(13, MatchFormat.Eleven)]
        [TestCase(15, MatchFormat.Seven)]
        public void RecoveryMatchesPreserveTheOpponentButReduceTheDifficulty(int number, MatchFormat format)
        {
            var stage = WorldTourCatalog.Default.Stages[number - 1];
            Assert.That(stage.Match.Level, Is.EqualTo(AiLevel.Medium));
            Assert.That(stage.Match.Format, Is.EqualTo(format));
            Assert.That(stage.Match.Quote, Is.EqualTo(CareerLadder.Stages[number - 1].Quote));
            Assert.That(stage.Match.CrowdScale, Is.EqualTo(CareerLadder.Stages[number - 1].CrowdScale));
        }

        [Test]
        public void GatesUseTheSimulatedCumulativeTargets()
        {
            var season = WorldTourCatalog.Default;
            Assert.That(season.Tours.Take(5).Select(t => t.RequiredCups), Is.EqualTo(new[] { 0, 8, 17, 26, 35 }));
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

        private static readonly WorldFacts Sweep = new WorldFacts(true, 15, 15, 15, 15, 0, 15, 15);

        [Test]
        public void AddingEgyptToAFourTourSeasonOnlyRequiresContent()
        {
            var data = JsonUtility.FromJson<WorldTourCatalog.FileData>(Json);
            var all = data.tours;
            data.tours = all.Take(4).ToArray();
            var before = WorldTourCatalog.Parse(JsonUtility.ToJson(data));
            var champion = WorldTourProgress.Parse(before);
            for (int i = 0; i < before.Stages.Count; i++) Assert.That(champion.Record(i, Sweep), Is.EqualTo(7));
            Assert.That(champion.TotalCups, Is.EqualTo(48));

            data.tours = all;
            data.version++;
            var expanded = WorldTourCatalog.Parse(JsonUtility.ToJson(data));
            var next = WorldTourProgress.Parse(expanded, champion.Serialize());
            Assert.That(next.TotalCups, Is.EqualTo(48));
            Assert.That(next.TourOpen(4), Is.True);
            Assert.That(expanded.Tours[4].Id, Is.EqualTo("egypt"));
            Assert.That(next.Record(16, Sweep), Is.EqualTo(7));
            Assert.That(next.TotalCups, Is.EqualTo(51));
            Assert.That(next.Record(15, Sweep), Is.Zero);
        }

        [Test]
        public void InsertingAStageInChileDoesNotStealWinsOrCloseAnOpenOpponent()
        {
            var before = WorldTourCatalog.Default;
            var player = WorldTourProgress.Parse(before);
            player.Record(0, Sweep);
            player.Record(1, Sweep);
            Assert.That(player.IsOpen(2), Is.True);

            var data = JsonUtility.FromJson<WorldTourCatalog.FileData>(Json);
            var added = JsonUtility.FromJson<WorldTourCatalog.Stage>(JsonUtility.ToJson(data.tours[4].stages[0]));
            added.id = "guest-friendly";
            added.profile = "club-attack";
            var chile = data.tours[0].stages.ToList();
            chile.Insert(1, added);
            data.tours[0].stages = chile.ToArray();
            data.version++;
            var expanded = WorldTourCatalog.Parse(JsonUtility.ToJson(data));
            var updated = WorldTourProgress.Parse(expanded, player.Serialize());
            Assert.That(expanded.Tours[1].FirstIndex, Is.EqualTo(5));
            for (int i = 0; i < expanded.Stages.Count; i++)
                Assert.That(expanded.Stages[i].Match.Number, Is.EqualTo(i + 1));
            Assert.That(updated.TotalCups, Is.EqualTo(6));
            Assert.That(updated.Cups(1), Is.Zero);
            Assert.That(updated.Cups(2), Is.EqualTo(7));
            Assert.That(updated.IsOpen(3), Is.True);
            Assert.That(updated.Record(1, Sweep), Is.EqualTo(7));
            Assert.That(updated.TotalCups, Is.EqualTo(9));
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
        public void AnUnknownLandscapeIsRejectedEvenWhenAllOpponentsAreValid()
        {
            const string motif = "\"landscape\": \"Pyramids\",";
            string source = Json;
            Assert.That(source, Does.Contain(motif));
            Assert.Throws<InvalidDataException>(() =>
                WorldTourCatalog.Parse(source.Replace(motif, "\"landscape\": \"Unknown\",")));
            Assert.That(WorldTourCatalog.Parse(source.Replace(motif, "")).Tours[4].Landscape, Is.EqualTo(WorldLandscape.Skyline));
            Assert.That(WorldTourCatalog.Default.Tours[4].Landscape, Is.EqualTo(WorldLandscape.Pyramids));
        }

        [TestCase(4)]
        [TestCase(12)]
        public void GatesRequireMoreThanWinsAndLessThanPerfection(int required)
        {
            var season = WorldTourCatalog.Default;
            Assert.That(season, Is.Not.Null);
            string gate = "\"requiredCups\": " + season.Tours[1].RequiredCups + ",";
            Assert.Throws<InvalidDataException>(() => WorldTourCatalog.Parse(Json.Replace(gate, "\"requiredCups\": " + required + ",")));
        }
    }
}
