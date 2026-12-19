using SquashClash.Core.Rally;
using UnityEngine;
namespace SquashClash.Runtime.Menu
{
    // Read old installations without writing. The next win stores one star per stage in the same key.
    public static class CareerProgress
    {
        internal static string Encode(CareerLadder ladder) => ladder.Won == 0 ? ladder.Serialize()
            : "2:" + new string('1', ladder.Won).PadRight(CareerLadder.Stages.Count, '0');

        internal static CareerLadder Decode(string text)
        {
            if (text == null || !text.StartsWith("2:", System.StringComparison.Ordinal))
                return CareerLadder.Parse(text);
            var ladder = new CareerLadder();
            if (text.Length != CareerLadder.Stages.Count + 2) return ladder;
            for (int i = 2; i < text.Length; i++)
            {
                if (text[i] == '0') continue;
                if (text[i] != '1' || ladder.Won != i - 2) return new CareerLadder();
                ladder.Record(i - 2, true);
            }
            return ladder;
        }

        public const string Key="sc.career.camino";
        public static CareerLadder Load()=>Decode(PlayerPrefs.GetString(Key,""));
        public static void Save(CareerLadder ladder){PlayerPrefs.SetString(Key,Encode(ladder));PlayerPrefs.Save();}
        public static void Clear(){PlayerPrefs.DeleteKey(Key);PlayerPrefs.Save();}
    }
}
