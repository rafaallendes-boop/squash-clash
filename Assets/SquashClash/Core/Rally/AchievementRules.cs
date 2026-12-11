using System.Collections.Generic;
namespace SquashClash.Core.Rally
{
    // Game Center identifiers, in one place (docs/release/2026-12-11-game-center.md). Reverse DNS under the bundle id; the PO
    // creates each one, with these exact ids, in App Store Connect. Never rename one once it is live: Game Center keys progress by id.
    public static class GameCenterIds
    {
        public const string Prefix="cl.rafaallendes.squashclash.";
        public const string FirstWin=Prefix+"ach.first_win",WinMedium=Prefix+"ach.win_medium",WinHard=Prefix+"ach.win_hard",
            LongRallyPoint=Prefix+"ach.long_rally_point",Shutout=Prefix+"ach.shutout",WinStreak5=Prefix+"ach.win_streak_5",
            PointStreak5=Prefix+"ach.point_streak_5",DrillPerfect10=Prefix+"ach.drill_perfect_10",LimaStage4=Prefix+"ach.lima_stage_4",
            LimaChampion=Prefix+"ach.lima_champion";
        public const string LimaStagesBoard=Prefix+"lb.lima_stages",BestWinStreakBoard=Prefix+"lb.best_win_streak";
        public static readonly IReadOnlyList<string> Achievements=new string[0];
        public static readonly IReadOnlyList<string> Leaderboards=new string[0];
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
        public readonly bool HumanWon;public readonly AiLevel Level;public readonly int Human,Rival,LongestRallyWon,PointStreak,BestWinStreak,CareerStagesWon;
        public MatchAchievementFacts(bool humanWon,AiLevel level,int human,int rival,int longestRallyWon,int pointStreak,int bestWinStreak,int careerStagesWon)
        {HumanWon=humanWon;Level=level;Human=human;Rival=rival;LongestRallyWon=longestRallyWon;PointStreak=pointStreak;BestWinStreak=bestWinStreak;CareerStagesWon=careerStagesWon;}
    }
    public static class AchievementRules
    {
        public const int LongRallyShots=0,DrillPerfects=0;
        public static AchievementReport ForMatch(MatchAchievementFacts facts)=>new AchievementReport(new string[0],new LeaderboardScore[0]);
        public static AchievementReport ForDrill(int perfects)=>new AchievementReport(new string[0],new LeaderboardScore[0]);
    }
}
