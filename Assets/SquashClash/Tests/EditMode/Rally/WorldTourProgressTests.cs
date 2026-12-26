using System;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using UnityEngine;

namespace SquashClash.Core.Tests.Rally
{
    public sealed class WorldTourProgressTests
    {
        private static readonly WorldFacts Win = new WorldFacts(true, conceded: 20);
        private static readonly WorldFacts Sweep = new WorldFacts(true, 30, 30, 30, 30, 0, 30, 30);
        private static readonly WorldFacts Loss = new WorldFacts(false, 30, 30, 30, 30, 0, 30, 30);

        private static WorldTourCatalog Catalog
        {
            get
            {
                var catalog = WorldTourCatalog.Default;
                Assert.That(catalog, Is.Not.Null);
                return catalog;
            }
        }

        [Test]
        public void MatchFactsReadEachCounterIndependently()
        {
            var facts = new WorldFacts(true, 1, 2, 3, 4, 5, 6, 7);
            Assert.That(facts.Won, Is.True);
            Assert.That(facts.Value(WorldMetric.Perfects), Is.EqualTo(1));
            Assert.That(facts.Value(WorldMetric.Volleys), Is.EqualTo(2));
            Assert.That(facts.Value(WorldMetric.BoastWinners), Is.EqualTo(3));
            Assert.That(facts.Value(WorldMetric.PointStreak), Is.EqualTo(4));
            Assert.That(facts.Value(WorldMetric.Conceded), Is.EqualTo(5));
            Assert.That(facts.Value(WorldMetric.ForehandPoints), Is.EqualTo(6));
            Assert.That(facts.Value(WorldMetric.BackhandPoints), Is.EqualTo(7));
        }

        [Test]
        public void OnlyAWonOpenStageAwardsCupsAndReplayCanFillOnlyTheGaps()
        {
            var progress = WorldTourProgress.Parse(Catalog);
            Assert.That(progress.Writable, Is.True);
            Assert.That(progress.IsOpen(0), Is.True);
            Assert.That(progress.IsOpen(1), Is.False);
            Assert.That(progress.TourOpen(1), Is.False);
            string empty = progress.Serialize();
            foreach (int locked in new[] { -1, 1, Catalog.Stages.Count, int.MaxValue })
            {
                Assert.That(progress.Record(locked, Sweep), Is.Zero);
                Assert.That(progress.Cups(locked), Is.Zero);
                Assert.That(progress.IsOpen(locked), Is.False);
            }
            Assert.That(progress.Record(0, Loss), Is.Zero);
            Assert.That(progress.Serialize(), Is.EqualTo(empty));
            Assert.That(progress.Record(0, Win), Is.EqualTo(1));
            Assert.That(progress.IsOpen(1), Is.True);
            Assert.That(progress.Record(0, Win), Is.Zero);
            Assert.That(progress.Record(0, Sweep), Is.EqualTo(6));
            Assert.That(progress.Cups(0), Is.EqualTo(7));
            string full = progress.Serialize();
            var restored = WorldTourProgress.Parse(Catalog, full);
            Assert.That(restored.Record(0, Loss), Is.Zero);
            Assert.That(restored.Record(0, Sweep), Is.Zero);
            Assert.That(restored.TotalCups, Is.EqualTo(3));
            Assert.That(restored.Serialize(), Is.EqualTo(full));
        }

        [Test]
        public void EachThresholdIsInclusiveAndConcededIsTheOnlyCeiling()
        {
            var progress = WorldTourProgress.Parse(Catalog);
            for (int i = 0; i < Catalog.Stages.Count; i++)
            {
                var stage = Catalog.Stages[i];
                foreach (var goal in new[] { stage.Technical, stage.Mastery })
                {
                    int bit = goal.Id == stage.Technical.Id ? 2 : 4;
                    int miss = goal.Target + (goal.Metric == WorldMetric.Conceded ? 1 : -1);
                    WorldFacts With(int n) => new WorldFacts(true, n, n, n, n, n, n, n);
                    var clone = WorldTourProgress.Parse(Catalog, progress.Serialize());
                    Assert.That(clone.Record(i, With(miss)) & bit, Is.Zero, stage.Id);
                    Assert.That(clone.Record(i, With(goal.Target)) & bit, Is.EqualTo(bit), stage.Id);
                }
                Assert.That(progress.Record(i, Sweep), Is.EqualTo(7), stage.Id);
            }
            Assert.That(progress.TotalCups, Is.EqualTo(Catalog.Stages.Count * 3));
        }

        [Test]
        public void CupGateAndChampionAreBothNecessaryAndAReplayCanOpenTheNextTour()
        {
            var tour = Catalog.Tours[1];
            var progress = WorldTourProgress.Parse(Catalog);
            for (int i = 0; i < tour.FirstIndex; i++) progress.Record(i, Win);
            Assert.That(progress.TotalCups, Is.LessThan(tour.RequiredCups));
            Assert.That(progress.TourOpen(1), Is.False);
            Assert.That(progress.Record(tour.FirstIndex, Sweep), Is.Zero);
            for (int i = 0; i < tour.FirstIndex && !progress.TourOpen(1); i++) progress.Record(i, Sweep);
            Assert.That(progress.TourOpen(1), Is.True);
            Assert.That(progress.IsOpen(tour.FirstIndex), Is.True);

            progress = WorldTourProgress.Parse(Catalog);
            for (int i = 0; i < tour.FirstIndex - 1; i++) progress.Record(i, Sweep);
            Assert.That(progress.TotalCups, Is.GreaterThanOrEqualTo(tour.RequiredCups));
            Assert.That(progress.TourOpen(1), Is.False);
            progress.Record(tour.FirstIndex - 1, Win);
            Assert.That(progress.TourOpen(1), Is.True);
        }

        [Test]
        public void EveryValidLegacySaveKeepsItsStagesAndGainsOnlyVictoryCups()
        {
            foreach (int version in new[] { 1, 2, 3, 4 })
            {
                int size = version <= 2 ? 8 : version == 3 ? 11 : 16;
                for (int n = 0; n <= size; n++)
                {
                    string legacy = version + ":" + (version == 1 ? n.ToString() : new string('1', n).PadRight(size, '0'));
                    int wins = CareerLadder.Parse(legacy).Won;
                    var progress = WorldTourProgress.Parse(Catalog, legacy: legacy);
                    Assert.That(progress.Writable, Is.True, legacy);
                    Assert.That(progress.TotalCups, Is.EqualTo(wins), legacy);
                    for (int i = 0; i < 16; i++)
                    {
                        Assert.That(progress.IsOpen(i), Is.EqualTo(i <= wins), legacy);
                        Assert.That(progress.Cups(i), Is.EqualTo(i < wins ? 1 : 0), legacy);
                    }
                    Assert.That(progress.TourOpen(4), Is.EqualTo(wins == 16), legacy);
                    string saved = progress.Serialize();
                    var again = WorldTourProgress.Parse(Catalog, saved, "1:8");
                    Assert.That(again.Serialize(), Is.EqualTo(saved), "never re-import the legacy key");
                }
            }
        }

        [Test]
        public void CatalogUpdateKeepsHistoricalCupsWhenAStageIsAbsentAndTheFollowingStageOpen()
        {
            var progress = WorldTourProgress.Parse(Catalog, legacy: "1:8");
            int first = Catalog.Tours[4].FirstIndex;
            Assert.That(progress.Record(first, Sweep), Is.EqualTo(7));
            string json = Resources.Load<TextAsset>("WorldTour").text;
            string revised = json.Replace("\"" + Catalog.Stages[first].Id + "\"", "\"guest-open\"");
            var updated = WorldTourCatalog.Parse(revised);
            Assert.That(updated.Stages[first].Id, Is.EqualTo("guest-open"));
            var after = WorldTourProgress.Parse(updated, progress.Serialize());
            Assert.That(after.IsOpen(first + 1), Is.True);
            Assert.That(after.Cups(first), Is.Zero, "a new stage in the same slot must not steal the old result");
            Assert.That(after.TotalCups, Is.EqualTo(19));
            Assert.That(after.Record(first, Win), Is.EqualTo(1));
            var original = WorldTourProgress.Parse(Catalog, after.Serialize());
            Assert.That(original.Cups(first), Is.EqualTo(7));
            Assert.That(original.TotalCups, Is.EqualTo(20));
        }

        [TestCase("5:1111111111111111")]
        [TestCase("4:1010000000000000")]
        [TestCase("3:short")]
        [TestCase("1:9")]
        public void UnknownLegacyDataIsNeverTreatedAsANewGame(string legacy)
        {
            var progress = WorldTourProgress.Parse(Catalog, legacy: legacy);
            Assert.That(progress.Writable, Is.False);
            Assert.That(progress.Record(0, Win), Is.Zero);
        }

        [Test]
        public void UnknownAndMalformedDataStayUntouchedAndBlockWritesFromEarlierSnapshots()
        {
            WithIsolatedPrefs(() =>
            {
                PlayerPrefs.SetString(CareerProgress.Key, "1:3");
                var stale = WorldTourStore.Load(Catalog);
                Assert.That(stale.Writable, Is.True);
                stale.Record(0, Sweep);
                foreach (string broken in new[] { "", "{", "{}", "{\"version\":99}", "{\"version\":1}", stale.Serialize().TrimEnd('}') })
                {
                    PlayerPrefs.SetString(WorldTourStore.Key, broken);
                    var progress = WorldTourStore.Load(Catalog);
                    Assert.That(progress.Writable, Is.False, broken);
                    Assert.That(progress.Record(0, Sweep), Is.Zero);
                    Assert.That(WorldTourStore.Save(progress), Is.False);
                    Assert.That(WorldTourStore.Save(stale), Is.False);
                    Assert.That(PlayerPrefs.GetString(WorldTourStore.Key), Is.EqualTo(broken));
                }
                Assert.That(PlayerPrefs.GetString(CareerProgress.Key), Is.EqualTo("1:3"));
            });
        }

        [Test]
        public void LegacyImportIsReadOnlyUntilSavedAndStaleReadersCannotEraseCups()
        {
            WithIsolatedPrefs(() =>
            {
                PlayerPrefs.SetString(CareerProgress.Key, "3:11111111100");
                var migrated = WorldTourStore.Load(Catalog);
                Assert.That(migrated.TotalCups, Is.EqualTo(14));
                Assert.That(PlayerPrefs.HasKey(WorldTourStore.Key), Is.False);
                Assert.That(WorldTourStore.Save(migrated), Is.True);
                Assert.That(PlayerPrefs.GetString(CareerProgress.Key), Is.EqualTo("3:11111111100"));
                var other = WorldTourStore.Load(Catalog);
                Assert.That(migrated.Record(0, Sweep), Is.EqualTo(6));
                Assert.That(WorldTourStore.Save(migrated), Is.True);
                Assert.That(WorldTourStore.Save(migrated), Is.True);
                Assert.That(WorldTourStore.Save(other), Is.False);
                Assert.That(WorldTourStore.Load(Catalog).TotalCups, Is.EqualTo(16));
            });
        }

        private static void WithIsolatedPrefs(Action test)
        {
            string Read(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            void Restore(string key, string value)
            {
                if (value == null) PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetString(key, value);
            }
            string tour = Read(WorldTourStore.Key), legacy = Read(CareerProgress.Key);
            try
            {
                PlayerPrefs.DeleteKey(WorldTourStore.Key);
                PlayerPrefs.DeleteKey(CareerProgress.Key);
                test();
            }
            finally
            {
                Restore(WorldTourStore.Key, tour);
                Restore(CareerProgress.Key, legacy);
                PlayerPrefs.Save();
            }
        }
    }
}
