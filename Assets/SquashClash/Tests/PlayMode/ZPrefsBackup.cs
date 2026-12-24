using System.Collections.Generic;
using System.Linq;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Titan;
using UnityEngine;
namespace SquashClash.Runtime.Tests
{
    // A copy of every PlayerPrefs key the menus and a match can write (the keys ZCareerPrefs knows, plus the review progress), taken without
    // clearing anything, and put back on Restore (keys that did not exist are deleted). Unlike ZCareerPrefs it holds no static state, so
    // nested users (a fixture inside a fixture) each restore exactly what they saw.
    public sealed class ZPrefsBackup
    {
        public const string ReviewProgressKey="sc.review.progress";
        // DailyStreakStore.Key: the run of days with a daily won (Game Center, docs/release/2026-12-22-game-center.md).
        private static readonly string[] TextKeys={CareerProgress.Key,CourtChoice.Key,ReviewProgressKey,TitanProfile.Key,TitanProfile.BrokenKey,DailyStreakStore.Key,PendingAchievements.Key};
        private readonly Dictionary<string,(bool exists,string text,int whole,float number)> saved=new Dictionary<string,(bool,string,int,float)>();
        public static string[] Keys=>ZCareerPrefs.AllKeys.Concat(new[]{ReviewProgressKey,DailyStreakStore.Key,PendingAchievements.Key,GameCenterConsent.Key}).Distinct().ToArray();
        public static ZPrefsBackup Capture()
        {
            var backup=new ZPrefsBackup();
            foreach(var key in Keys)
            {
                bool isFloat=key==PersonalRecords.FastestWinKey,isText=TextKeys.Contains(key);
                backup.saved[key]=(PlayerPrefs.HasKey(key),isText?PlayerPrefs.GetString(key,""):"",isFloat||isText?0:PlayerPrefs.GetInt(key,0),isFloat?PlayerPrefs.GetFloat(key,0f):0f);
            }
            return backup;
        }
        public void Restore()
        {
            foreach(var pair in saved)
            {
                string key=pair.Key;var value=pair.Value;
                if(!value.exists)PlayerPrefs.DeleteKey(key);
                else if(TextKeys.Contains(key))PlayerPrefs.SetString(key,value.text);
                else if(key==PersonalRecords.FastestWinKey)PlayerPrefs.SetFloat(key,value.number);
                else PlayerPrefs.SetInt(key,value.whole);
            }
            PlayerPrefs.Save();
        }
    }
}
