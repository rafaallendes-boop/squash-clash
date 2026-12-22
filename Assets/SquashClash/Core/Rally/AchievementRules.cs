using System.Collections.Generic;
namespace SquashClash.Core.Rally
{
    // Game Center identifiers, in one place (docs/release/2026-12-22-game-center.md). Reverse DNS under the bundle id; Rafael creates each
    // one, with these exact ids, in App Store Connect. Never rename one once it is live: Game Center keys progress by id.
    public static class GameCenterIds
    {
        public const string Prefix="cl.rafaallendes.squashclash.";
        public const string Chapter1=Prefix+"ach.chapter_1",Chapter2=Prefix+"ach.chapter_2",Chapter3=Prefix+"ach.chapter_3",
            CareerChampion=Prefix+"ach.career_champion",FirstWin=Prefix+"ach.first_win",WinHard=Prefix+"ach.win_hard",
            WinBestOfThree=Prefix+"ach.win_best_of_three",Shutout=Prefix+"ach.shutout",LongRallyPoint=Prefix+"ach.long_rally_point",
            WinStreak5=Prefix+"ach.win_streak_5",DailyWin=Prefix+"ach.daily_win",DailyStreak3=Prefix+"ach.daily_streak_3",
            DailyStreak7=Prefix+"ach.daily_streak_7",DrillPerfect10=Prefix+"ach.drill_perfect_10";
        public const string CareerStagesBoard=Prefix+"lb.career_stages",BestWinStreakBoard=Prefix+"lb.best_win_streak",
            DailyStreakBoard=Prefix+"lb.daily_best_streak";
        // The table's order: a report lists what it unlocks in this order.
        public static readonly IReadOnlyList<string> Achievements=new string[0];
        public static readonly IReadOnlyList<string> Leaderboards=new string[0];
        public static readonly IReadOnlyDictionary<string,int> Points=new Dictionary<string,int>();
    }
    public readonly struct LeaderboardScore
    {
        public readonly string Board;public readonly long Value;
        public LeaderboardScore(string board,long value){Board=board;Value=value;}
    }
    public sealed class AchievementReport
    {
        public readonly IReadOnlyList<string> Achievements;public readonly IReadOnlyList<LeaderboardScore> Scores;
        public bool Empty=>Achievements.Count==0&&Scores.Count==0;
        public AchievementReport(IReadOnlyList<string> achievements,IReadOnlyList<LeaderboardScore> scores){Achievements=achievements;Scores=scores;}
    }
    public readonly struct MatchAchievementFacts
    {
        public readonly bool HumanWon,BestOfThree,Daily;public readonly AiLevel Level;
        public readonly int RivalPoints,LongestRallyWon,BestWinStreak,CareerStagesWon,BestDailyStreak;
        public MatchAchievementFacts(bool humanWon,AiLevel level,bool bestOfThree,int rivalPoints,int longestRallyWon,int bestWinStreak,
            int careerStagesWon,bool daily,int bestDailyStreak)
        {
            HumanWon=humanWon;Level=level;BestOfThree=bestOfThree;RivalPoints=rivalPoints;LongestRallyWon=longestRallyWon;
            BestWinStreak=bestWinStreak;CareerStagesWon=careerStagesWon;Daily=daily;BestDailyStreak=bestDailyStreak;
        }
    }
    public static class AchievementRules
    {
        public const int LongRallyShots=0,WinStreak=0,DrillPerfects=0;
        public static AchievementReport ForMatch(MatchAchievementFacts facts)=>new AchievementReport(new string[0],new LeaderboardScore[0]);
        public static AchievementReport ForDrill(int perfects)=>new AchievementReport(new string[0],new LeaderboardScore[0]);
    }
}
