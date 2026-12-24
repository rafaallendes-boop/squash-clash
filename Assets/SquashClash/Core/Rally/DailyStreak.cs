using System;
using System.Globalization;
namespace SquashClash.Core.Rally
{
    // Game Center (docs/release/2026-12-22-game-center.md): the run of calendar days with a daily challenge won, kept on the phone only
    // (Runtime's DailyStreakStore). A day counts once however many times it is won; a lost daily changes nothing; a day with no win ends
    // the current run, which the next win finds. Only Best leaves the phone, as the daily streak leaderboard, and only through Game Center.
    public sealed class DailyStreak
    {
        private const string Version="1",DayFormat="yyyyMMdd";
        public int Current {get;private set;}
        public int Best {get;private set;}
        public DateTime? LastWon {get;private set;}
        // A win on the daily challenge of this date. False when it changes nothing: the same day again, or a day before the last one won
        // (a clock moved back never rewrites the run).
        public bool RecordWin(DateTime date)
        {
            var day=date.Date;
            if(LastWon.HasValue&&day<=LastWon.Value)return false;
            Current=LastWon.HasValue&&day==LastWon.Value.AddDays(1)?Current+1:1;
            if(Current>Best)Best=Current;
            LastWon=day;
            return true;
        }
        // «1:yyyyMMdd:current:best»; "" before the first win.
        public string Serialize()=>LastWon.HasValue
            ?Version+":"+LastWon.Value.ToString(DayFormat,CultureInfo.InvariantCulture)+":"+Current.ToString(CultureInfo.InvariantCulture)+":"+Best.ToString(CultureInfo.InvariantCulture)
            :"";
        // Missing or corrupt data is an empty streak, never an exception.
        public static DailyStreak Parse(string text)
        {
            var streak=new DailyStreak();
            if(string.IsNullOrEmpty(text))return streak;
            var parts=text.Split(':');
            if(parts.Length!=4||parts[0]!=Version)return streak;
            if(!DateTime.TryParseExact(parts[1],DayFormat,CultureInfo.InvariantCulture,DateTimeStyles.None,out var day))return streak;
            if(!int.TryParse(parts[2],NumberStyles.None,CultureInfo.InvariantCulture,out int current))return streak;
            if(!int.TryParse(parts[3],NumberStyles.None,CultureInfo.InvariantCulture,out int best))return streak;
            if(current<1||best<current)return streak;
            streak.LastWon=day;streak.Current=current;streak.Best=best;
            return streak;
        }
    }
}
