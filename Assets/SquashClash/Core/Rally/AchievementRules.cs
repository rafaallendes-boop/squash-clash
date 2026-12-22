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
        public static readonly IReadOnlyList<string> Achievements=new[]
        {
            Chapter1,Chapter2,Chapter3,CareerChampion,FirstWin,WinHard,WinBestOfThree,Shutout,LongRallyPoint,WinStreak5,
            DailyWin,DailyStreak3,DailyStreak7,DrillPerfect10
        };
        public static readonly IReadOnlyList<string> Leaderboards=new[]{CareerStagesBoard,BestWinStreakBoard,DailyStreakBoard};
        // The points Rafael enters for each achievement in App Store Connect (up to 100 each, 1000 per game; 625 here). The game never
        // sends them: Game Center reads them from App Store Connect. They live here so the doc and the tests agree on one table.
        public static readonly IReadOnlyDictionary<string,int> Points=new Dictionary<string,int>
        {
            {Chapter1,40},{Chapter2,60},{Chapter3,80},{CareerChampion,100},{FirstWin,10},{WinHard,50},{WinBestOfThree,30},{Shutout,50},
            {LongRallyPoint,20},{WinStreak5,40},{DailyWin,20},{DailyStreak3,25},{DailyStreak7,70},{DrillPerfect10,30}
        };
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
    // What a finished, counted menu match leaves behind: the match itself and the stored bests after it (PersonalRecords, CareerLadder,
    // DailyStreak), all already written by the result card.
    public readonly struct MatchAchievementFacts
    {
        public readonly bool HumanWon,BestOfThree,Daily;public readonly AiLevel Level;
        // RivalPoints: every point the rival won in the match, all games of a best of three. LongestRallyWon: strokes of the longest point
        // the player won (PointRules.Shots, the serve not counted). Stored after this match: the best run of wins, «Camino a Los Ángeles»
        // stages won (CareerLadder.Won) and the best run of days with a daily challenge won.
        public readonly int RivalPoints,LongestRallyWon,BestWinStreak,CareerStagesWon,BestDailyStreak;
        public MatchAchievementFacts(bool humanWon,AiLevel level,bool bestOfThree,int rivalPoints,int longestRallyWon,int bestWinStreak,
            int careerStagesWon,bool daily,int bestDailyStreak)
        {
            HumanWon=humanWon;Level=level;BestOfThree=bestOfThree;RivalPoints=rivalPoints;LongestRallyWon=longestRallyWon;
            BestWinStreak=bestWinStreak;CareerStagesWon=careerStagesWon;Daily=daily;BestDailyStreak=bestDailyStreak;
        }
    }
    // Which achievements a finished match or drill run unlocks and which leaderboard values it reports (DELEGADA a Claude, 22 dic).
    // Pure rules: Runtime's GameCenterService sends the report. Rules on stored bests (chapters, streaks) report again after every match,
    // so a match played while Game Center was not signed in is caught up by the next one; Game Center ignores a repeat.
    public static class AchievementRules
    {
        public const int LongRallyShots=LongRally.ApplauseShots,WinStreak=5,DrillPerfects=10,DailyStreakShort=3,DailyStreakLong=7;
        // Stages open in order, so beating a chapter's boss (the chapter's last stage) is the same as finishing the chapter.
        private static readonly string[] ChapterIds={GameCenterIds.Chapter1,GameCenterIds.Chapter2,GameCenterIds.Chapter3,GameCenterIds.CareerChampion};
        public static AchievementReport ForMatch(MatchAchievementFacts facts)
        {
            var unlocked=new HashSet<string>();
            if(facts.HumanWon)
            {
                unlocked.Add(GameCenterIds.FirstWin);
                if(facts.Level==AiLevel.Hard)unlocked.Add(GameCenterIds.WinHard);
                if(facts.BestOfThree)unlocked.Add(GameCenterIds.WinBestOfThree);
                if(facts.RivalPoints==0)unlocked.Add(GameCenterIds.Shutout);
                if(facts.Daily)unlocked.Add(GameCenterIds.DailyWin);
            }
            if(facts.LongestRallyWon>=LongRallyShots)unlocked.Add(GameCenterIds.LongRallyPoint);
            if(facts.BestWinStreak>=WinStreak)unlocked.Add(GameCenterIds.WinStreak5);
            for(int chapter=1;chapter<=CareerLadder.Chapters;chapter++)
                if(facts.CareerStagesWon>=chapter*CareerLadder.StagesPerChapter)unlocked.Add(ChapterIds[chapter-1]);
            if(facts.BestDailyStreak>=DailyStreakShort)unlocked.Add(GameCenterIds.DailyStreak3);
            if(facts.BestDailyStreak>=DailyStreakLong)unlocked.Add(GameCenterIds.DailyStreak7);
            var scores=new List<LeaderboardScore>();
            if(facts.CareerStagesWon>0)scores.Add(new LeaderboardScore(GameCenterIds.CareerStagesBoard,facts.CareerStagesWon));
            if(facts.BestWinStreak>0)scores.Add(new LeaderboardScore(GameCenterIds.BestWinStreakBoard,facts.BestWinStreak));
            if(facts.BestDailyStreak>0)scores.Add(new LeaderboardScore(GameCenterIds.DailyStreakBoard,facts.BestDailyStreak));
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
