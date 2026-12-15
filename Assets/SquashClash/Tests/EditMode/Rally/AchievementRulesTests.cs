using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    // Game Center (docs/release/2026-12-11-game-center.md): which achievements a finished match or drill unlocks and which
    // leaderboard values it reports. Pure rules only; the device's Social API calls live in Runtime.
    public sealed class AchievementRulesTests
    {
        private static MatchAchievementFacts Match(bool won=true,AiLevel level=AiLevel.Easy,int human=7,int rival=3,int longestRallyWon=0,
            int pointStreak=0,int bestWinStreak=0,int careerStagesWon=0)
            =>new MatchAchievementFacts(won,level,human,rival,longestRallyWon,pointStreak,bestWinStreak,careerStagesWon);

        private static string[] Unlocked(AchievementReport report)=>report.Achievements.ToArray();

        [Test]
        public void Ids_AreTenAchievementsAndTwoLeaderboards_UniqueAndUnderTheBundle()
        {
            Assert.That(GameCenterIds.Achievements.Count,Is.EqualTo(10));
            Assert.That(GameCenterIds.Leaderboards.Count,Is.EqualTo(2));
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

        [Test]
        public void Loss_WithNothingStored_ReportsNothing()
        {
            var report=AchievementRules.ForMatch(Match(won:false,level:AiLevel.Hard,human:3,rival:7));
            Assert.That(report.Achievements,Is.Empty);
            Assert.That(report.Scores,Is.Empty);
            Assert.That(report.Empty,Is.True);
        }

        [Test]
        public void Win_AtEasy_UnlocksOnlyTheFirstWin()
        {
            Assert.That(Unlocked(AchievementRules.ForMatch(Match())),Is.EqualTo(new[]{GameCenterIds.FirstWin}));
        }

        [TestCase(AiLevel.Medium)]
        [TestCase(AiLevel.Hard)]
        public void Win_AtMediumOrHard_UnlocksThatLevel_AndNotTheOther(AiLevel level)
        {
            var unlocked=Unlocked(AchievementRules.ForMatch(Match(level:level)));
            string mine=level==AiLevel.Medium?GameCenterIds.WinMedium:GameCenterIds.WinHard,other=level==AiLevel.Medium?GameCenterIds.WinHard:GameCenterIds.WinMedium;
            Assert.That(unlocked,Does.Contain(GameCenterIds.FirstWin));
            Assert.That(unlocked,Does.Contain(mine));
            Assert.That(unlocked,Has.No.Member(other));
        }

        [Test]
        public void Loss_AtHard_UnlocksNoWinAchievement()
        {
            var unlocked=Unlocked(AchievementRules.ForMatch(Match(won:false,level:AiLevel.Hard,human:5,rival:7)));
            Assert.That(unlocked,Has.No.Member(GameCenterIds.FirstWin));
            Assert.That(unlocked,Has.No.Member(GameCenterIds.WinHard));
        }

        [Test]
        public void LongRallyPoint_NeedsAPointWonAtTheApplauseLength_EvenInALoss()
        {
            Assert.That(AchievementRules.LongRallyShots,Is.EqualTo(LongRally.ApplauseShots));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,human:4,rival:7,longestRallyWon:12))),Is.EqualTo(new[]{GameCenterIds.LongRallyPoint}));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,human:4,rival:7,longestRallyWon:11))),Is.Empty);
        }

        [Test]
        public void Shutout_IsAWinWithoutConcedingAPoint()
        {
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(human:7,rival:0))),Does.Contain(GameCenterIds.Shutout));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(human:7,rival:1))),Has.No.Member(GameCenterIds.Shutout));
            // A rival that never scored but did not lose (an unfinished or lost count) is no shutout.
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,human:0,rival:7))),Has.No.Member(GameCenterIds.Shutout));
        }

        [Test]
        public void WinStreak_UnlocksAtFive_FromTheStoredBest()
        {
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,human:2,rival:7,bestWinStreak:5))),Does.Contain(GameCenterIds.WinStreak5));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(bestWinStreak:4))),Has.No.Member(GameCenterIds.WinStreak5));
        }

        [Test]
        public void PointStreak_UnlocksAtFivePointsInARow()
        {
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,human:5,rival:7,pointStreak:5))),Is.EqualTo(new[]{GameCenterIds.PointStreak5}));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,human:4,rival:7,pointStreak:4))),Is.Empty);
        }

        [TestCase(3,false,false)]
        [TestCase(4,true,false)]
        [TestCase(7,true,false)]
        [TestCase(8,true,true)]
        public void CaminoALosAngeles_StageFourAndTheChampion_FromTheStagesWon(int won,bool stageFour,bool champion)
        {
            var unlocked=Unlocked(AchievementRules.ForMatch(Match(won:false,human:1,rival:7,careerStagesWon:won)));
            Assert.That(unlocked.Contains(GameCenterIds.CareerStage4),Is.EqualTo(stageFour));
            Assert.That(unlocked.Contains(GameCenterIds.CareerChampion),Is.EqualTo(champion));
            Assert.That(CareerLadder.Stages.Count,Is.EqualTo(8),"the champion is the last stage");
        }

        [Test]
        public void Leaderboards_ReportTheStagesWonAndTheBestWinStreak_WhenAboveZero()
        {
            var report=AchievementRules.ForMatch(Match(won:false,human:1,rival:7,bestWinStreak:3,careerStagesWon:2));
            Assert.That(report.Scores.Select(s=>(s.Board,s.Value)).ToArray(),
                Is.EqualTo(new[]{(GameCenterIds.CareerStagesBoard,2L),(GameCenterIds.BestWinStreakBoard,3L)}));
            var onlyStreak=AchievementRules.ForMatch(Match(bestWinStreak:1));
            Assert.That(onlyStreak.Scores.Select(s=>s.Board).ToArray(),Is.EqualTo(new[]{GameCenterIds.BestWinStreakBoard}));
            Assert.That(onlyStreak.Empty,Is.False);
        }

        [Test]
        public void EverythingAtOnce_ComesInTheTableOrder()
        {
            var report=AchievementRules.ForMatch(Match(level:AiLevel.Hard,human:7,rival:0,longestRallyWon:20,pointStreak:7,bestWinStreak:9,careerStagesWon:8));
            var expected=GameCenterIds.Achievements.Where(id=>id!=GameCenterIds.WinMedium&&id!=GameCenterIds.DrillPerfect10).ToArray();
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
    

        // Review of #193 (item 7): the shutout needs the win; a rival still at zero is not enough.
        [Test]
        public void Shutout_NeedsTheWin_EvenWithTheRivalAtZero()
        {
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,human:3,rival:0))),Has.No.Member(GameCenterIds.Shutout));
            Assert.That(Unlocked(AchievementRules.ForMatch(Match(won:false,level:AiLevel.Hard,human:0,rival:0))),Is.Empty);
        }

        // Review of #193 (item 7): the ids the PO creates in App Store Connect, written out, so a renamed id fails here.
        [Test]
        public void Ids_AreTheLiteralIds_InTheTablesOrder()
        {
            Assert.That(GameCenterIds.Achievements.ToArray(),Is.EqualTo(new[]
            {
                "cl.rafaallendes.squashclash.ach.first_win",
                "cl.rafaallendes.squashclash.ach.win_medium",
                "cl.rafaallendes.squashclash.ach.win_hard",
                "cl.rafaallendes.squashclash.ach.long_rally_point",
                "cl.rafaallendes.squashclash.ach.shutout",
                "cl.rafaallendes.squashclash.ach.win_streak_5",
                "cl.rafaallendes.squashclash.ach.point_streak_5",
                "cl.rafaallendes.squashclash.ach.drill_perfect_10",
                "cl.rafaallendes.squashclash.ach.career_stage_4",
                "cl.rafaallendes.squashclash.ach.career_champion",
            }));
            Assert.That(GameCenterIds.Leaderboards.ToArray(),Is.EqualTo(new[]
            {
                "cl.rafaallendes.squashclash.lb.career_stages",
                "cl.rafaallendes.squashclash.lb.best_win_streak",
            }));
        }
    }
}
