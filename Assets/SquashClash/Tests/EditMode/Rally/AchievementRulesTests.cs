using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    // Game Center (docs/release/2026-12-22-game-center.md): which achievements a finished match or drill run unlocks and which
    // leaderboard values it reports. Pure rules only; the device's Social API calls live in Runtime (GameCenterService).
    public sealed class AchievementRulesTests
    {
        private static MatchAchievementFacts Match(bool won=true,AiLevel level=AiLevel.Easy,bool bestOfThree=false,int rivalPoints=3,
            int longestRallyWon=0,int bestWinStreak=0,int careerStagesWon=0,bool daily=false,int bestDailyStreak=0)
            =>new MatchAchievementFacts(won,level,bestOfThree,rivalPoints,longestRallyWon,bestWinStreak,careerStagesWon,daily,bestDailyStreak);

        private static string[] Unlocked(AchievementReport report)=>report.Achievements.ToArray();

        [Test]
        public void Ids_AreFourteenAchievementsAndThreeLeaderboards_UniqueAndUnderTheBundle()
        {
            Assert.That(GameCenterIds.Achievements.Count,Is.EqualTo(14));
            Assert.That(GameCenterIds.Leaderboards.Count,Is.EqualTo(3));
            var all=GameCenterIds.Achievements.Concat(GameCenterIds.Leaderboards).ToArray();
            Assert.That(all.Distinct().Count(),Is.EqualTo(all.Length));
            // Game Center accepts letters, digits, periods and underscores, up to 100 characters.
            var valid=new Regex(@"^[A-Za-z0-9._]{1,100}$");
            foreach(var id in all)
            {
                Assert.That(id,Does.StartWith("cl.rafaallendes.squashclash."),id);
                Assert.That(valid.IsMatch(id),Is.True,id);
            }
            Assert.That(GameCenterIds.Achievements.All(id=>id.StartsWith(GameCenterIds.Prefix+"ach.")),Is.True);
            Assert.That(GameCenterIds.Leaderboards.All(id=>id.StartsWith(GameCenterIds.Prefix+"lb.")),Is.True);
        }

        // The ids Rafael creates in App Store Connect, written out, so a renamed id fails here. Game Center keys progress by id.
        [Test]
        public void Ids_AreTheLiteralIds_InTheTablesOrder()
        {
            Assert.That(GameCenterIds.Achievements.ToArray(),Is.EqualTo(new[]
            {
                "cl.rafaallendes.squashclash.ach.chapter_1",
                "cl.rafaallendes.squashclash.ach.chapter_2",
                "cl.rafaallendes.squashclash.ach.chapter_3",
                "cl.rafaallendes.squashclash.ach.career_champion",
                "cl.rafaallendes.squashclash.ach.first_win",
                "cl.rafaallendes.squashclash.ach.win_hard",
                "cl.rafaallendes.squashclash.ach.win_best_of_three",
                "cl.rafaallendes.squashclash.ach.shutout",
                "cl.rafaallendes.squashclash.ach.long_rally_point",
                "cl.rafaallendes.squashclash.ach.win_streak_5",
                "cl.rafaallendes.squashclash.ach.daily_win",
                "cl.rafaallendes.squashclash.ach.daily_streak_3",
                "cl.rafaallendes.squashclash.ach.daily_streak_7",
                "cl.rafaallendes.squashclash.ach.drill_perfect_10",
            }));
            Assert.That(GameCenterIds.Leaderboards.ToArray(),Is.EqualTo(new[]
            {
                "cl.rafaallendes.squashclash.lb.career_stages",
                "cl.rafaallendes.squashclash.lb.best_win_streak",
                "cl.rafaallendes.squashclash.lb.daily_best_streak",
            }));
        }

        [Test]
        public void Points_StayUnderTheAppleLimits()
        {
            Assert.That(GameCenterIds.Points.Count,Is.EqualTo(GameCenterIds.Achievements.Count));
            Assert.That(GameCenterIds.Achievements.All(id=>GameCenterIds.Points.ContainsKey(id)),Is.True);
            Assert.That(GameCenterIds.Points.Values.All(p=>p>0&&p<=100),Is.True,"Apple allows up to 100 points per achievement");
            Assert.That(GameCenterIds.Points.Values.Sum(),Is.EqualTo(625));
            Assert.That(GameCenterIds.Points.Values.Sum(),Is.LessThanOrEqualTo(1000),"and 1000 per game");
        }

        [Test]
        public void Loss_WithNothingStored_ReportsNothing()
        {
            var report=AchievementRules.ForMatch(Match(won:false,level:AiLevel.Hard,rivalPoints:7));
            Assert.That(report.Achievements,Is.Empty);
            Assert.That(report.Scores,Is.Empty);
            Assert.That(report.Empty,Is.True);
        }

        [Test]
        public void Win_AtEasy_UnlocksOnlyTheFirstWin()
        {
            Assert.That(Unlocked(AchievementRules.ForMatch(Match())),Is.EqualTo(new[]{GameCenterIds.FirstWin}));
        }

        [Test]
        public void Win_AtHard_UnlocksHard_ButNotAtMedium()
        {
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(level:AiLevel.Hard))),Is.EqualTo(new[]{GameCenterIds.FirstWin,GameCenterIds.WinHard}));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(level:AiLevel.Medium))),Is.EqualTo(new[]{GameCenterIds.FirstWin}));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,level:AiLevel.Hard))),Is.Empty);
        }

        [Test]
        public void BestOfThree_NeedsTheWin_InThatFormat()
        {
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(bestOfThree:true))),Does.Contain(GameCenterIds.WinBestOfThree));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(bestOfThree:false))),Has.No.Member(GameCenterIds.WinBestOfThree));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,bestOfThree:true))),Has.No.Member(GameCenterIds.WinBestOfThree));
        }

        // The rival's points over the whole match, so a best-of-three shutout means every game at zero.
        [Test]
        public void Shutout_IsAWinWithoutConcedingAPointInTheWholeMatch()
        {
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(rivalPoints:0))),Does.Contain(GameCenterIds.Shutout));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(rivalPoints:1))),Has.No.Member(GameCenterIds.Shutout));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,rivalPoints:0))),Has.No.Member(GameCenterIds.Shutout));
        }

        [Test]
        public void LongRallyPoint_NeedsAPointWonAtTheApplauseLength_EvenInALoss()
        {
            Assert.That(AchievementRules.LongRallyShots,Is.EqualTo(LongRally.ApplauseShots));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,rivalPoints:7,longestRallyWon:12))),Is.EqualTo(new[]{GameCenterIds.LongRallyPoint}));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,rivalPoints:7,longestRallyWon:11))),Is.Empty);
        }

        [Test]
        public void WinStreak_UnlocksAtFive_FromTheStoredBest()
        {
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,rivalPoints:7,bestWinStreak:5))),Does.Contain(GameCenterIds.WinStreak5));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(bestWinStreak:4))),Has.No.Member(GameCenterIds.WinStreak5));
        }

        // Stages open in order, so beating a chapter's boss (stages 4, 8, 12 and 16) is finishing that chapter.
        [TestCase(0,false,false,false,false)]
        [TestCase(3,false,false,false,false)]
        [TestCase(4,true,false,false,false)]
        [TestCase(7,true,false,false,false)]
        [TestCase(8,true,true,false,false)]
        [TestCase(12,true,true,true,false)]
        [TestCase(15,true,true,true,false)]
        [TestCase(16,true,true,true,true)]
        public void Camino_EachChapterAndTheChampion_FromTheStagesWon(int won,bool one,bool two,bool three,bool champion)
        {
            var unlocked=Unlocked(AchievementRules.ForMatch(Match(won:false,rivalPoints:7,careerStagesWon:won)));
            Assert.That(unlocked.Contains(GameCenterIds.Chapter1),Is.EqualTo(one),"chapter I");
            Assert.That(unlocked.Contains(GameCenterIds.Chapter2),Is.EqualTo(two),"chapter II");
            Assert.That(unlocked.Contains(GameCenterIds.Chapter3),Is.EqualTo(three),"chapter III");
            Assert.That(unlocked.Contains(GameCenterIds.CareerChampion),Is.EqualTo(champion),"champion");
        }

        [Test]
        public void Camino_ChaptersFollowTheLadder()
        {
            Assert.That(CareerLadder.Stages.Count,Is.EqualTo(16),"the champion is the last stage");
            Assert.That(CareerLadder.StagesPerChapter*CareerLadder.Chapters,Is.EqualTo(CareerLadder.Stages.Count));
            for(int chapter=1;chapter<=CareerLadder.Chapters;chapter++)
                Assert.That(CareerLadder.Stages[chapter*CareerLadder.StagesPerChapter-1].IsBoss,Is.True,"the chapter ends on its boss");
        }

        [Test]
        public void Daily_AWinUnlocksTheDailyWin_OnlyInTheDailyChallenge()
        {
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(daily:true))),Is.EqualTo(new[]{GameCenterIds.FirstWin,GameCenterIds.DailyWin}));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(daily:false))),Has.No.Member(GameCenterIds.DailyWin));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,daily:true,rivalPoints:7))),Is.Empty);
        }

        [TestCase(2,false,false)]
        [TestCase(3,true,false)]
        [TestCase(6,true,false)]
        [TestCase(7,true,true)]
        [TestCase(30,true,true)]
        public void DailyStreak_UnlocksAtThreeAndSeven_FromTheStoredBest(int best,bool three,bool seven)
        {
            var unlocked=Unlocked(AchievementRules.ForMatch(Match(won:false,rivalPoints:7,bestDailyStreak:best)));
            Assert.That(unlocked.Contains(GameCenterIds.DailyStreak3),Is.EqualTo(three));
            Assert.That(unlocked.Contains(GameCenterIds.DailyStreak7),Is.EqualTo(seven));
        }

        [Test]
        public void Leaderboards_ReportTheStoredBests_WhenAboveZero()
        {
            var report=AchievementRules.ForMatch(Match(won:false,rivalPoints:7,bestWinStreak:3,careerStagesWon:2,bestDailyStreak:4));
            Assert.That(report.Scores.Select(s=>(s.Board,s.Value)).ToArray(),Is.EqualTo(new[]
            {
                (GameCenterIds.CareerStagesBoard,2L),(GameCenterIds.BestWinStreakBoard,3L),(GameCenterIds.DailyStreakBoard,4L)
            }));
            var onlyStreak=AchievementRules.ForMatch(Match(bestWinStreak:1));
            Assert.That(onlyStreak.Scores.Select(s=>s.Board).ToArray(),Is.EqualTo(new[]{GameCenterIds.BestWinStreakBoard}));
            Assert.That(onlyStreak.Empty,Is.False);
        }

        [Test]
        public void EverythingAtOnce_ComesInTheTableOrder()
        {
            var report=AchievementRules.ForMatch(Match(level:AiLevel.Hard,bestOfThree:true,rivalPoints:0,longestRallyWon:20,bestWinStreak:9,
                careerStagesWon:16,daily:true,bestDailyStreak:9));
            var expected=GameCenterIds.Achievements.Where(id=>id!=GameCenterIds.DrillPerfect10).ToArray();
            Assert.That(Unlocked(report),Is.EqualTo(expected));
        }

        [Test]
        public void Drill_TenPerfectsInOneRun_UnlocksTheDrillAchievement_AndReportsNoScore()
        {
            Assert.That(AchievementRules.DrillPerfects,Is.EqualTo(10));
            var ten=AchievementRules.ForDrill(10);
            Assert.That(Unlocked(ten),Is.EqualTo(new[]{GameCenterIds.DrillPerfect10}));
            Assert.That(ten.Scores,Is.Empty);
            Assert.That(AchievementRules.ForDrill(9).Empty,Is.True);
            Assert.That(AchievementRules.ForDrill(0).Empty,Is.True);
        }
    }
}
