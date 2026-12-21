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
                bool was = Enabled;
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                if (!value) PlayerPrefs.DeleteKey(WinsKey);
                PlayerPrefs.Save();
                if (was != value) Changed?.Invoke(value);
            }
        }

        // Raised at the moment the stored choice changes, wherever it is made (Ajustes, the pause card, «Jugar sin ayuda»), so the rhythm
        // guide's coach sees every change, also off and on again inside one pause (Codex r1 of SP-98, B2).
        public static event System.Action<bool> Changed;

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
