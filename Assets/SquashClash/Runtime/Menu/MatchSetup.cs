using UnityEngine;
namespace SquashClash.Runtime.Menu
{
    // «Mostrar antes de jugar» (brief 2026-12-13-t): whether Jugar opens «Prepara el partido» first. Yes by default; PlayerPrefs alone
    // remembers it (sc.match.setup, 1 or 0), and Settings and the screen itself write the same key.
    public static class MatchSetup
    {
        public const string Key="sc.match.setup";
        public static bool Show
        {
            get=>PlayerPrefs.GetInt(Key,1)!=0;
            set{PlayerPrefs.SetInt(Key,value?1:0);PlayerPrefs.Save();}
        }
    }
}
