using UnityEngine;

namespace SquashClash.Runtime.Shot
{
    internal static class AssistedShot
    {
        private const string Key = "sc.shot.assisted";
        // Assisted matches won in a row (spec 2026-12-20-assisted-rhythm-guide.md §7). Switching the assist off clears it.
        private const string WinsKey = "sc.shot.assisted.wins";
        public const double EarlyMs = 50;

        // On when no choice is stored (SP-98, Rafael, 21 dic 2026 09:02: «Activar modo asistido por defecto»). An explicit choice, made in
        // Ajustes, in the pause card or with «Jugar sin ayuda», is stored and kept.
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Key, 1) == 1;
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
