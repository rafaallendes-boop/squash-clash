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

        public static void MirrorCareerWins(WorldTourCatalog catalog, WorldTourProgress progress) { }

        private static void Persist(string text)
        {
            PlayerPrefs.SetString(Key, text);
            PlayerPrefs.Save();
        }
    }
}
