using System.IO;
using SquashClash.Core.Players;
using UnityEngine;

namespace SquashClash.Runtime.Players
{
    public static class MatchPlayerMobility
    {
        public const string EnabledKey = "sc.players.mobility.enabled";
        public const string CatalogFile = "Players.v1.json";
        public const string EditorCatalogPath = "SquashClash/Editor/PlayerSelection/" + CatalogFile;

#if UNITY_EDITOR
        public static PlayerCatalog Catalog { get; } =
            PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath, EditorCatalogPath)));
#elif UNITY_ANDROID
        // Inside the APK: File cannot open it.
        public static PlayerCatalog Catalog { get; } = PlayerCatalog.Parse(SquashClash.Runtime.App.AndroidDevice.ReadAsset(CatalogFile));
#else
        public static PlayerCatalog Catalog { get; } =
            PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, CatalogFile)));
#endif

        public static PlayerProfile PublicProfile => Catalog.Resolve(PlayerPrefs.GetString(PlayerSelection.PublicPreferenceKey, ""));

        // The profile the next match will play with: the lab's pick (or none, with the lab off) under the developer tools, else the public one.
        public static PlayerProfile NextMatchProfile(bool devTools)
        {
#if UNITY_EDITOR || SQUASH_DEV
            if (devTools) return ProfileForNewMatch();
#endif
            return PublicProfile;
        }

#if UNITY_EDITOR || SQUASH_DEV
        public static PlayerProfile Selected => Catalog.Resolve(PlayerPrefs.GetString(PlayerSelection.PreferenceKey, ""));

        // Only the lab may opt out. Production uses the public pick.
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(EnabledKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static PlayerProfile ProfileForNewMatch() => Enabled ? Selected : null;
#endif
    }
}
