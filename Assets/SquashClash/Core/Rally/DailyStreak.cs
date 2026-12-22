using System;
namespace SquashClash.Core.Rally
{
    public sealed class DailyStreak
    {
        public int Current {get;private set;}
        public int Best {get;private set;}
        public DateTime? LastWon {get;private set;}
        public bool RecordWin(DateTime day)=>false;
        public string Serialize()=>"x";
        public static DailyStreak Parse(string text)=>new DailyStreak();
    }
}
