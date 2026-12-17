using System;
using UnityEngine;

namespace SquashClash.Runtime.Menu
{
    public static class GuidedRallyProgress
    {
        private const string Key = "sc.firstRun.guidedRally";

        public static int Initialize()
        {
            if (PlayerPrefs.HasKey(Key)) return PlayerPrefs.GetInt(Key);
            Save(0);
            return 0;
        }

        public static void Complete(Action navigate) => Resolve(1, navigate);
        public static void Skip(Action navigate) => Resolve(2, navigate);

        private static void Resolve(int result, Action navigate)
        {
            int progress = Initialize();
            if (progress == 0 || progress == 3) Save(result);
            navigate?.Invoke();
        }

        private static void Save(int progress)
        {
            PlayerPrefs.SetInt(Key, progress);
            PlayerPrefs.Save();
        }
    }
}
