using SquashClash.Core.Rally;
using UnityEngine;
namespace SquashClash.Runtime.Menu
{
    // «Camino a Los Ángeles»: where the device keeps the ladder. Like PersonalRecords, only PlayerPrefs remembers it (sc.career.*); the
    // stored text is CareerLadder's own versioned format, and missing or corrupt data reads as a new ladder.
    public static class CareerProgress
    {
        internal static string Encode(CareerLadder ladder) => ladder.Serialize();
        internal static CareerLadder Decode(string text) => CareerLadder.Parse(text);
        public const string Key="sc.career.camino";
        public static CareerLadder Load()=>CareerLadder.Parse(PlayerPrefs.GetString(Key,""));
        public static void Save(CareerLadder ladder){PlayerPrefs.SetString(Key,ladder.Serialize());PlayerPrefs.Save();}
        public static void Clear(){PlayerPrefs.DeleteKey(Key);PlayerPrefs.Save();}
    }
}
