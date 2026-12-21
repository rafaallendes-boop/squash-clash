using UnityEngine;

namespace SquashClash.Runtime.Shot
{
    internal static class AssistedShot
    {
        private const string Key = "sc.shot.assisted";
        // Assisted matches won in a row (spec 2026-12-20-assisted-rhythm-guide.md §7). Switching the assist off clears it.
        private const string WinsKey = "sc.shot.assisted.wins";
        public const double EarlyMs = 50;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Key, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                if (!value) PlayerPrefs.DeleteKey(WinsKey);
                PlayerPrefs.Save();
            }
        }

        public static int WinStreak
        {
            get => PlayerPrefs.GetInt(WinsKey, 0);
            set
            {
                if (value > 0) PlayerPrefs.SetInt(WinsKey, value);
                else PlayerPrefs.DeleteKey(WinsKey);
                PlayerPrefs.Save();
            }
        }
    }
}
