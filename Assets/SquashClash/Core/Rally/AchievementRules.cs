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
            PointStreak5=Prefix+"ach.point_streak_5",DrillPerfect10=Prefix+"ach.drill_perfect_10",CareerStage4=Prefix+"ach.career_stage_4",
            CareerChampion=Prefix+"ach.career_champion";
        public const string CareerStagesBoard=Prefix+"lb.career_stages",BestWinStreakBoard=Prefix+"lb.best_win_streak";
        // The table's order: a report lists what it unlocks in this order.
        public static readonly IReadOnlyList<string> Achievements=new[]
            {FirstWin,WinMedium,WinHard,LongRallyPoint,Shutout,WinStreak5,PointStreak5,DrillPerfect10,CareerStage4,CareerChampion};
        public static readonly IReadOnlyList<string> Leaderboards=new[]{CareerStagesBoard,BestWinStreakBoard};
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
    // What a finished, counted menu match leaves behind: the match itself and the stored bests after it (PersonalRecords, CareerLadder).
    public readonly struct MatchAchievementFacts
    {
        public readonly bool HumanWon;public readonly AiLevel Level;public readonly int Human,Rival;
        // Strokes of the longest point the player won in this match (PointRules.Shots, the serve not counted), and its best run of points.
        public readonly int LongestRallyWon,PointStreak;
        // Stored after this match: the best run of wins ever, and «Camino a Los Ángeles» stages won.
        public readonly int BestWinStreak,CareerStagesWon;
        public MatchAchievementFacts(bool humanWon,AiLevel level,int human,int rival,int longestRallyWon,int pointStreak,int bestWinStreak,int careerStagesWon)
        {HumanWon=humanWon;Level=level;Human=human;Rival=rival;LongestRallyWon=longestRallyWon;PointStreak=pointStreak;BestWinStreak=bestWinStreak;CareerStagesWon=careerStagesWon;}
    }
    // Which achievements a finished match or drill run unlocks and which leaderboard values it reports (DELEGADA a Claude, 11 dic).
    // Pure rules: Runtime's GameCenterService sends the report. Rules on stored bests (streak, stages) report again after every match,
    // so a match played while Game Center was not signed in is caught up by the next one; Game Center ignores a repeat.
    public static class AchievementRules
    {
        public const int LongRallyShots=LongRally.ApplauseShots,WinStreak=5,PointStreakLength=5,DrillPerfects=10,CareerStage=4;
        public static AchievementReport ForMatch(MatchAchievementFacts facts)
        {
            var unlocked=new HashSet<string>();
            if(facts.HumanWon)
            {
                unlocked.Add(GameCenterIds.FirstWin);
                if(facts.Level==AiLevel.Medium)unlocked.Add(GameCenterIds.WinMedium);
                if(facts.Level==AiLevel.Hard)unlocked.Add(GameCenterIds.WinHard);
                if(facts.Rival==0)unlocked.Add(GameCenterIds.Shutout);
            }
            if(facts.LongestRallyWon>=LongRallyShots)unlocked.Add(GameCenterIds.LongRallyPoint);
            if(facts.BestWinStreak>=WinStreak)unlocked.Add(GameCenterIds.WinStreak5);
            if(facts.PointStreak>=PointStreakLength)unlocked.Add(GameCenterIds.PointStreak5);
            if(facts.CareerStagesWon>=CareerStage)unlocked.Add(GameCenterIds.CareerStage4);
            if(facts.CareerStagesWon>=CareerLadder.Stages.Count)unlocked.Add(GameCenterIds.CareerChampion);
            var scores=new List<LeaderboardScore>();
            if(facts.CareerStagesWon>0)scores.Add(new LeaderboardScore(GameCenterIds.CareerStagesBoard,facts.CareerStagesWon));
            if(facts.BestWinStreak>0)scores.Add(new LeaderboardScore(GameCenterIds.BestWinStreakBoard,facts.BestWinStreak));
            return new AchievementReport(InTableOrder(unlocked),scores);
        }
        // «Entrena tu golpe»: Perfects of one finished run. Only «Drive» has ten balls or more today.
        public static AchievementReport ForDrill(int perfects)
            =>new AchievementReport(perfects>=DrillPerfects?new[]{GameCenterIds.DrillPerfect10}:new string[0],new LeaderboardScore[0]);
        private static string[] InTableOrder(HashSet<string> unlocked)
        {
            var list=new List<string>();
            foreach(var id in GameCenterIds.Achievements)if(unlocked.Contains(id))list.Add(id);
            return list.ToArray();
        }
    }
}
