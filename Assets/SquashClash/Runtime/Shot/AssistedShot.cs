using UnityEngine;

namespace SquashClash.Runtime.Shot
{
    internal static class AssistedShot
    {
        private const string Key = "sc.shot.assisted";
        public const double EarlyMs = 50;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Key, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
