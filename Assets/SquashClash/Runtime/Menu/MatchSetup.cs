using SquashClash.Core.Rally;
using UnityEngine;
namespace SquashClash.Runtime.Menu
{
    // «Mostrar antes de jugar» (brief 2026-12-13-t): whether Jugar opens «Prepara el partido» first. Yes by default; PlayerPrefs alone
    // remembers it (sc.match.setup, 1 or 0), and Settings and the screen itself write the same key.
    public static class MatchSetup
    {
        public const string Key="sc.match.setup";
        internal const string FormatKey="sc.match.format";
        public static bool Show
        {
            get=>PlayerPrefs.GetInt(Key,1)!=0;
            set{PlayerPrefs.SetInt(Key,value?1:0);PlayerPrefs.Save();}
        }

        internal static MatchFormat Format
        {
            get=>PlayerPrefs.GetInt(FormatKey) switch
            {
                (int)MatchFormat.Eleven => MatchFormat.Eleven,
                (int)MatchFormat.BestOfThree => MatchFormat.BestOfThree,
                _ => MatchFormat.Seven
            };
            set{PlayerPrefs.SetInt(FormatKey,(int)value);PlayerPrefs.Save();}
        }
    }
}
