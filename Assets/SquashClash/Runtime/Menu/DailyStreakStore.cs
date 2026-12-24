using System;
using SquashClash.Core.Rally;
using UnityEngine;
namespace SquashClash.Runtime.Menu
{
    // Game Center (docs/release/2026-12-22-game-center.md): the run of days with a daily challenge won (Core's DailyStreak), on the phone
    // only. Written by the result card of every counted daily, signed in to Game Center or not, so the best run is ready when it signs in.
    public static class DailyStreakStore
    {
        public const string Key="sc.daily.streak";
        public static DailyStreak Load()=>DailyStreak.Parse(PlayerPrefs.GetString(Key,""));
        public static DailyStreak RecordWin(DateTime date)
        {
            var streak=Load();
            if(streak.RecordWin(date)){PlayerPrefs.SetString(Key,streak.Serialize());PlayerPrefs.Save();}
            return streak;
        }
        public static void Clear(){PlayerPrefs.DeleteKey(Key);PlayerPrefs.Save();}
    }
}
