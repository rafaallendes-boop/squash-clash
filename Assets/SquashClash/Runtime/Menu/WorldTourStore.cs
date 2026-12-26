using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Menu
{
    public static class WorldTourStore
    {
        public const string Key = "sc.worldTour.v1";
        public static string[] Keys => new[] { Key };

        private static string Read(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key, "") : null;

        public static WorldTourProgress Load(WorldTourCatalog catalog) =>
            WorldTourProgress.Parse(catalog, Read(Key), Read(CareerProgress.Key));

        public static bool Save(WorldTourProgress progress)
        {
            try { return progress.SaveIfCurrent(Read(Key), Persist); }
            catch (PlayerPrefsException) { return false; }
        }

        // After the World Tour save commits, keep the original win prefix available to older
        // readers, including the welcome reward. A cup or a new stage is not a legacy victory.
        public static void MirrorCareerWins(WorldTourCatalog catalog, WorldTourProgress progress)
        {
            if (!progress.Writable || !WorldTourProgress.TryReadLegacy(Read(CareerProgress.Key), out var ladder)) return;
            var victories = new bool[CareerLadder.Stages.Count];
            for (int i = 0; i < catalog.Stages.Count; i++)
            {
                int number = catalog.Stages[i].LegacyNumber;
                if (number > 0) victories[number - 1] = (progress.Cups(i) & 1) != 0;
            }
            int prefix = 0;
            while (prefix < victories.Length && victories[prefix]) prefix++;
            if (prefix <= ladder.Won) return;
            for (int i = ladder.Won; i < prefix; i++) ladder.Record(i, true);
            try { CareerProgress.Save(ladder); }
            catch (PlayerPrefsException) { Debug.LogWarning("Could not mirror World Tour wins to the legacy career."); }
        }

        private static void Persist(string text)
        {
            PlayerPrefs.SetString(Key, text);
            PlayerPrefs.Save();
        }
    }
}
