using SquashClash.Core.Titan;
using SquashClash.Runtime.Menu;
using UnityEngine;

namespace SquashClash.Runtime.Titan
{
    // The stored Titan (spec 2026-12-22-my-titan, section 5.1) and what the game dresses with it.
    public static class TitanProfile
    {
        public const string Key = "sc.titan.v1", BrokenKey = "sc.titan.broken";

        public static TitanSaveState State => TitanSaveState.None;
        public static TitanSave Load() => null;
        public static TitanSave InUse => null;
        public static bool CanWrite => true;
        public static bool Save(TitanSave save) => false;
        public static TitanSave Create(string name, TitanLook look) => null;
        public static void SetActive(bool active) { }
        public static Color Shirt(string profileId) => PlayerPicker.Shirt(profileId);
    }
}
