using System.Collections.Generic;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Rally;
using UnityEngine;
namespace SquashClash.Runtime.Menu
{
    // What a finished menu match adds to the player's bests. View and persistence only: it reads the finished match,
    // never feeds anything back into the game, and only PlayerPrefs (sc.records.*) remembers it.
    public readonly struct MatchSummary
    {
        public readonly bool HumanWon;public readonly AiLevel Level;public readonly int Human,Rival,LongestRally;public readonly float Seconds;
        // Strokes of the match (spec 2026-11-25): shown on the card only; PersonalRecords.Apply never reads them.
        public readonly int Perfects,BoastWinners,Volleys;
        public readonly int PointStreak;
        public MatchSummary(bool humanWon,AiLevel level,int human,int rival,int longestRally,float seconds,int perfects=0,int boastWinners=0,int volleys=0,int pointStreak=0)
        {HumanWon=humanWon;Level=level;Human=human;Rival=rival;LongestRally=longestRally;Seconds=seconds;Perfects=perfects;BoastWinners=boastWinners;Volleys=volleys;PointStreak=pointStreak;}
        public string StrokeOfTheMatchLine=>StrokeOfTheMatch.Line(Perfects,BoastWinners,Volleys);
    }
    public static class PersonalRecords
    {
        public const string LongestRallyKey="sc.records.longestRally",BestStreakKey="sc.records.bestStreak",StreakKey="sc.records.streak",
            BestMarginKey="sc.records.bestMargin",FastestWinKey="sc.records.fastestWin",WinsKeyPrefix="sc.records.wins.";
        public const string BestPointStreakKey="sc.records.bestPointStreak";
        private const int MinPointStreakToCelebrate=2;
        public static readonly string[] LevelKeys={"easy","medium","hard"};
        // DEV switch (default on). Off: nothing is written and the card shows no line. Not remembered.
        public static bool Enabled=true;
        public static string[] AllKeys()
        {
            var keys=new List<string>{LongestRallyKey,BestStreakKey,StreakKey,BestMarginKey,FastestWinKey};
            foreach(var level in LevelKeys)keys.Add(WinsKeyPrefix+level);
            keys.Add(BestPointStreakKey);
            foreach(var drill in ShotDrills.All)keys.Add(DrillKey(drill.Id));
            foreach(var drill in Academy.Drills)keys.Add(AcademyKey(drill.Id));
            return keys.ToArray();
        }
        public static int LongestRally=>PlayerPrefs.GetInt(LongestRallyKey,0);
        public static int BestStreak=>PlayerPrefs.GetInt(BestStreakKey,0);
        public static int BestPointStreak=>PlayerPrefs.GetInt(BestPointStreakKey,0);
        public static int Streak=>PlayerPrefs.GetInt(StreakKey,0);
        public static int BestMargin=>PlayerPrefs.GetInt(BestMarginKey,0);
        // Seconds of the fastest win; 0 while there is none.
        public static float FastestWin=>PlayerPrefs.GetFloat(FastestWinKey,0f);
        public static int Wins(AiLevel level)=>PlayerPrefs.GetInt(WinsKeyPrefix+LevelKeys[(int)level],0);
        public static void Clear(){foreach(var key in AllKeys())PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();}
        public static string StreakText(int wins)=>Loc.Count("unit.wins",wins);
        public static string PointsText(int points)=>Loc.Count("unit.points",points);
        private static string PointStreakText(int streak)=>Loc.Format("records.inARow",streak);
        // Writes the finished match and returns one line per record it broke ("Rally más largo: 23 golpes").
        public static List<string> Apply(MatchSummary match)=>Apply(match,true);

        internal static List<string> Apply(MatchSummary match,bool standardGame)
        {
            var broken=new List<string>();
            if(!Enabled)return broken;
            if(match.LongestRally>LongestRally)
            {
                PlayerPrefs.SetInt(LongestRallyKey,match.LongestRally);broken.Add(Loc.Format("records.line.longestRally",RallyHud.StrokesText(match.LongestRally)));
            }
            if(match.HumanWon)
            {
                int streak=Streak+1,bestStreak=BestStreak;
                PlayerPrefs.SetInt(StreakKey,streak);
                if(streak>bestStreak)
                {
                    PlayerPrefs.SetInt(BestStreakKey,streak);
                    // A first win is a streak of one: not worth a celebration.
                    if(streak>=2)broken.Add(Loc.Format("records.line.bestStreak",StreakText(streak)));
                }
                var winsKey=WinsKeyPrefix+LevelKeys[(int)match.Level];PlayerPrefs.SetInt(winsKey,PlayerPrefs.GetInt(winsKey,0)+1);
                if(standardGame)
                {
                    int margin=match.Human-match.Rival;
                    if(margin>BestMargin){PlayerPrefs.SetInt(BestMarginKey,margin);broken.Add(Loc.Format("records.line.margin",PointsText(margin)));}
                    float fastest=FastestWin;
                    if(match.Seconds>0&&(fastest<=0||match.Seconds<fastest)){PlayerPrefs.SetFloat(FastestWinKey,match.Seconds);broken.Add(Loc.Format("records.line.fastestWin",RallyHud.DurationText(match.Seconds)));}
                }
            }
            else PlayerPrefs.SetInt(StreakKey,0);
            if(match.PointStreak>BestPointStreak)
            {
                PlayerPrefs.SetInt(BestPointStreakKey,match.PointStreak);
                if(match.PointStreak>=MinPointStreakToCelebrate)
                    broken.Add(Loc.Format("records.line.pointStreak",PointStreakText(match.PointStreak)));
            }
            PlayerPrefs.Save();
            return broken;
        }
        // «Entrena tu golpe» (PR 4): the most Perfects in one finished run, per drill. A stored key (even 0) means the drill was finished once.
        public static string DrillKey(string drillId)=>"sc.records.drill."+drillId+".perfect";
        public static int? DrillBest(string drillId)=>PlayerPrefs.HasKey(DrillKey(drillId))?PlayerPrefs.GetInt(DrillKey(drillId),0):(int?)null;
        // Writes a finished run. Broken: more Perfects than the stored best, or the first run with at least one. Off: writes nothing.
        public static (bool broken,int best) ApplyDrill(string drillId,int perfect)
        {
            var best=DrillBest(drillId);
            if(!Enabled)return (false,best??0);
            bool broken=best.HasValue?perfect>best.Value:perfect>0;
            if(broken||!best.HasValue){PlayerPrefs.SetInt(DrillKey(drillId),perfect);PlayerPrefs.Save();best=perfect;}
            return (broken,best.Value);
        }
        // «Academia de golpes»: the most stars in one finished run, per stroke.
        public static string AcademyKey(string drillId)=>"sc.records."+drillId+".stars";
        public static int AcademyStars(string drillId)=>PlayerPrefs.GetInt(AcademyKey(drillId),0);
        public static (bool broken,int best) ApplyAcademy(string drillId,int stars)
        {
            int best=AcademyStars(drillId);
            if(!Enabled||stars<=best)return (false,best);
            PlayerPrefs.SetInt(AcademyKey(drillId),stars);PlayerPrefs.Save();return (true,stars);
        }
        public static string PerfectsText(int perfects)=>Loc.Count("unit.perfects",perfects);
        public static string CardLine(List<string> broken)=>broken==null||broken.Count==0?"":Loc.Format("records.new",string.Join(" · ",broken));
    }
}
