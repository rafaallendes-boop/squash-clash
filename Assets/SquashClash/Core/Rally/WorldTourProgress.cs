using System;
using System.Collections.Generic;
using UnityEngine;

namespace SquashClash.Core.Rally
{
    // All counters belong to one finished match, including every game of a series.
    public readonly struct WorldFacts
    {
        public readonly bool Won;
        private readonly int perfects, volleys, boastWinners, pointStreak, conceded, forehandPoints, backhandPoints;

        public WorldFacts(bool won, int perfects = 0, int volleys = 0, int boastWinners = 0, int pointStreak = 0,
            int conceded = 0, int forehandPoints = 0, int backhandPoints = 0)
        {
            Won = won;
            this.perfects = perfects;
            this.volleys = volleys;
            this.boastWinners = boastWinners;
            this.pointStreak = pointStreak;
            this.conceded = conceded;
            this.forehandPoints = forehandPoints;
            this.backhandPoints = backhandPoints;
        }

        public int Value(WorldMetric metric) => metric switch
        {
            WorldMetric.Perfects => perfects,
            WorldMetric.Volleys => volleys,
            WorldMetric.BoastWinners => boastWinners,
            WorldMetric.PointStreak => pointStreak,
            WorldMetric.Conceded => conceded,
            WorldMetric.ForehandPoints => forehandPoints,
            WorldMetric.BackhandPoints => backhandPoints,
            _ => throw new ArgumentOutOfRangeException(nameof(metric))
        };

        internal bool Meets(WorldGoal goal) =>
            goal.Metric == WorldMetric.Conceded ? conceded >= 0 && conceded <= goal.Target : Value(goal.Metric) >= goal.Target;
    }

    public sealed class WorldTourProgress
    {
        private const int Version = 1;

        // An entry exists as soon as the stage opens. Keep the IDs of earned goals even if retired.
        // A replacement goal inherits an earned slot, so changing content can never mint a fourth cup.
        [Serializable]
        private sealed class Entry
        {
            public string id;
            public bool won;
            public string technical = "", mastery = "";
            public int Mask => (won ? 1 : 0) | (technical != "" ? 2 : 0) | (mastery != "" ? 4 : 0);
        }

        [Serializable]
        private sealed class SaveData
        {
            public int version, catalogVersion, legacyWins, cups;
            public List<string> tours;
            public List<Entry> stages;
        }

        private readonly WorldTourCatalog catalog;
        private readonly HashSet<string> tours = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, Entry> stages = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private int catalogVersion, legacyWins;
        private string source;
        public bool Writable { get; private set; }
        public int TotalCups { get; private set; }

        private WorldTourProgress(WorldTourCatalog catalog)
        {
            this.catalog = catalog;
            catalogVersion = catalog.Version;
        }

        // The old campaign could not record bonus objectives. Offset one missing bonus per imported win.
        // Keep the initial amount forever: wins after migration never make a later gate cheaper.
        public int RequiredCups(int tourIndex)
        {
            var tour = catalog.Tours[tourIndex];
            return tourIndex == 0 ? 0 : Math.Max(tour.FirstIndex + 1, tour.RequiredCups - legacyWins);
        }

        public bool TourOpen(int tourIndex) => tourIndex >= 0 && tourIndex < catalog.Tours.Count && tours.Contains(catalog.Tours[tourIndex].Id);
        public bool IsOpen(int index) => index >= 0 && index < catalog.Stages.Count && stages.ContainsKey(catalog.Stages[index].Id);
        public int Cups(int index) => IsOpen(index) ? stages[catalog.Stages[index].Id].Mask : 0;

        // Both this return value and Cups() use the same bits: victory = 1, technical = 2, mastery = 4.
        public int Record(int index, WorldFacts facts)
        {
            if (!Writable || !facts.Won || !IsOpen(index)) return 0;
            var stage = catalog.Stages[index];
            var entry = stages[stage.Id];
            int before = entry.Mask;
            entry.won = true;
            if (entry.technical == "" && facts.Meets(stage.Technical)) entry.technical = stage.Technical.Id;
            if (entry.mastery == "" && facts.Meets(stage.Mastery)) entry.mastery = stage.Mastery.Id;
            int earned = entry.Mask & ~before;
            if (earned != 0)
            {
                TotalCups += Count(earned);
                Unlock();
            }
            return earned;
        }

        private static int Count(int mask) => (mask & 1) + ((mask >> 1) & 1) + ((mask >> 2) & 1);
        private bool Won(int index) => (Cups(index) & 1) != 0;

        // Only add access. Recheck every gate even on an early rematch: a cup earned there
        // can open a much later destination whose champion has already been beaten.
        private void Unlock()
        {
            for (int t = 0; t < catalog.Tours.Count; t++)
            {
                var tour = catalog.Tours[t];
                if (t == 0 || (TotalCups >= RequiredCups(t) && Won(tour.FirstIndex - 1))) tours.Add(tour.Id);
                if (!tours.Contains(tour.Id)) continue;
                for (int i = tour.FirstIndex; i < tour.FirstIndex + tour.Count; i++)
                    if ((i == tour.FirstIndex || Won(i - 1)) && !IsOpen(i))
                        Open(catalog.Stages[i], false);
            }
        }

        private void Open(WorldStage stage, bool won)
        {
            stages.Add(stage.Id, new Entry { id = stage.Id, won = won });
            tours.Add(catalog.Tours[stage.TourIndex].Id);
            if (won) TotalCups++;
        }

        // The old parser returns zero for both an empty ladder and unsupported or damaged data.
        public static bool TryReadLegacy(string text, out CareerLadder ladder)
        {
            ladder = CareerLadder.Parse(text);
            return text == null || ladder.Won > 0 || text == "1:0" || text == "2:00000000" ||
                text == "3:00000000000" || text == "4:0000000000000000";
        }

        // Legacy saves carry victories only. Honor the open opponent as well as every prior
        // stage, even below a cup gate. A former champion enters the destination after LA.
        private bool Import(string legacy)
        {
            if (!TryReadLegacy(legacy, out var ladder)) return false;
            legacyWins = ladder.Won;
            if (legacyWins == 0) return true;
            foreach (var stage in catalog.Stages)
            {
                if (stage.LegacyNumber <= 0 || stage.LegacyNumber > legacyWins + 1) continue;
                Open(stage, stage.LegacyNumber <= legacyWins);
                if (legacyWins == CareerLadder.Stages.Count && stage.LegacyNumber == legacyWins && stage.TourIndex + 1 < catalog.Tours.Count)
                    tours.Add(catalog.Tours[stage.TourIndex + 1].Id);
            }
            return true;
        }

        // A null key is absent. An existing but unreadable key is never replaced, even by a legacy import.
        public static WorldTourProgress Parse(WorldTourCatalog catalog, string text = null, string legacy = null)
        {
            var progress = new WorldTourProgress(catalog) { source = text };
            bool valid = text == null ? progress.Import(legacy) : progress.Read(text);
            if (!valid) return new WorldTourProgress(catalog);
            progress.Writable = true;
            progress.Unlock();
            return progress;
        }

        private static bool ValidAward(string id) => id == "" || (id != "win" && WorldTourCatalog.ValidId(id));

        private bool Read(string text)
        {
            if (string.IsNullOrEmpty(text) || text[text.Length - 1] != '}') return false;
            SaveData data;
            try { data = JsonUtility.FromJson<SaveData>(text); }
            catch (ArgumentException) { return false; }
            if (data == null || data.version != Version || data.catalogVersion < 1 || data.tours == null ||
                data.stages == null || data.tours.Count == 0 || data.stages.Count == 0) return false;
            catalogVersion = Math.Max(data.catalogVersion, catalog.Version);
            foreach (var id in data.tours)
                if (!WorldTourCatalog.ValidId(id) || !tours.Add(id)) return false;
            foreach (var entry in data.stages)
            {
                if (entry == null || !WorldTourCatalog.ValidId(entry.id) || stages.ContainsKey(entry.id) ||
                    !ValidAward(entry.technical) || !ValidAward(entry.mastery) ||
                    (entry.technical != "" && entry.technical == entry.mastery) || (!entry.won && entry.Mask != 0)) return false;
                stages.Add(entry.id, entry);
                TotalCups += Count(entry.Mask);
            }
            if (TotalCups != data.cups || data.legacyWins < 0 || data.legacyWins > CareerLadder.Stages.Count || data.legacyWins > TotalCups)
                return false;
            legacyWins = data.legacyWins;
            foreach (var stage in catalog.Stages)
            {
                if (!stages.TryGetValue(stage.Id, out var entry)) continue;
                // An open stage stays playable even after moving to another destination.
                tours.Add(catalog.Tours[stage.TourIndex].Id);
                if (entry.technical == stage.Mastery.Id || entry.mastery == stage.Technical.Id)
                    (entry.technical, entry.mastery) = (entry.mastery, entry.technical);
            }
            return true;
        }

        public string Serialize()
        {
            if (!Writable) throw new InvalidOperationException("Unreadable World Tour save.");
            var data = new SaveData
            {
                version = Version, catalogVersion = catalogVersion, legacyWins = legacyWins, cups = TotalCups,
                tours = new List<string>(tours), stages = new List<Entry>(stages.Values)
            };
            data.tours.Sort(StringComparer.Ordinal);
            data.stages.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return JsonUtility.ToJson(data);
        }

        // Reject stale snapshots. Reopening an unchanged list does not flush PlayerPrefs.
        public bool SaveIfCurrent(string current, Action<string> persist)
        {
            if (!Writable || current != source) return false;
            if (current == null && TotalCups == 0) return true;
            string updated = Serialize();
            if (updated == current) return true;
            persist(updated);
            source = updated;
            return true;
        }
    }
}
