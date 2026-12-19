using SquashClash.Core.Rally;
using UnityEngine;
namespace SquashClash.Runtime.Menu
{
    // Read old installations without writing. The next win stores one star per stage in the same key.
    public static class CareerProgress
    {
        internal static string Encode(CareerLadder ladder) => ladder.Serialize();
        internal static CareerLadder Decode(string text) => CareerLadder.Parse(text);

        public const string Key="sc.career.camino";
        public static CareerLadder Load()=>Decode(PlayerPrefs.GetString(Key,""));
        public static void Save(CareerLadder ladder){PlayerPrefs.SetString(Key,Encode(ladder));PlayerPrefs.Save();}
        public static void Clear(){PlayerPrefs.DeleteKey(Key);PlayerPrefs.Save();}
    }
}
