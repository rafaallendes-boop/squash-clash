using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    // Review of #193 (docs/release/2026-12-11-game-center.md): what stays on the device around Game Center. The define that turns the
    // code on is added only with the capability, and achievements earned while not signed in wait in a pending set.
    public sealed class GameCenterLocalTests
    {
        // Item 3: the define is added only when the export also gets the capability (IosReleaseSettings.GameCenterExport, the distribution
        // archive); the condition itself is covered in IosReleaseLaneTests.
        [Test]
        public void ScriptingDefines_AddGameCenterOnlyWithTheExport_InDevAndProd()
        {
            Assert.That(GameCenterBuild.ScriptingDefines(dev:false,gameCenter:false),Is.EqualTo(new string[0]));
            Assert.That(GameCenterBuild.ScriptingDefines(dev:false,gameCenter:true),Is.EqualTo(new[]{"SQUASH_GAMECENTER"}));
            Assert.That(GameCenterBuild.ScriptingDefines(dev:true,gameCenter:false),Is.EqualTo(new[]{"SQUASH_DEV"}));
            Assert.That(GameCenterBuild.ScriptingDefines(dev:true,gameCenter:true),Is.EqualTo(new[]{"SQUASH_DEV","SQUASH_GAMECENTER"}));
        }

        // Item 5: an achievement earned while not signed in, or whose report failed, waits on the device until Game Center takes it.
        [Test]
        public void Pending_KeepsKnownIds_OnceEach_InTheTablesOrder()
        {
            var pending=new PendingAchievements();
            Assert.That(pending.Add(GameCenterIds.Shutout),Is.True);
            Assert.That(pending.Add(GameCenterIds.FirstWin),Is.True);
            Assert.That(pending.Add(GameCenterIds.Shutout),Is.False,"already pending");
            Assert.That(pending.Add("cl.rafaallendes.squashclash.ach.unknown"),Is.False,"not in the table");
            Assert.That(pending.Add(GameCenterIds.CareerStagesBoard),Is.False,"a leaderboard is not an achievement");
            Assert.That(pending.Add(""),Is.False);
            Assert.That(pending.Add(null),Is.False);
            Assert.That(pending.Ids,Is.EqualTo(new[]{GameCenterIds.FirstWin,GameCenterIds.Shutout}));
        }

        [Test]
        public void Pending_AddAll_ThenRemoveWhatGameCenterTook()
        {
            var pending=new PendingAchievements();
            pending.AddAll(new[]{GameCenterIds.WinHard,GameCenterIds.FirstWin,GameCenterIds.WinHard});
            Assert.That(pending.Ids,Is.EqualTo(new[]{GameCenterIds.FirstWin,GameCenterIds.WinHard}));
            Assert.That(pending.Remove(GameCenterIds.FirstWin),Is.True);
            Assert.That(pending.Remove(GameCenterIds.FirstWin),Is.False);
            Assert.That(pending.Ids,Is.EqualTo(new[]{GameCenterIds.WinHard}));
        }

        [Test]
        public void Pending_RoundTripsThroughTheDevice()
        {
            var pending=new PendingAchievements();
            pending.AddAll(new[]{GameCenterIds.CareerChampion,GameCenterIds.FirstWin});
            string text=pending.Serialize();
            Assert.That(text,Is.EqualTo("cl.rafaallendes.squashclash.ach.first_win,cl.rafaallendes.squashclash.ach.career_champion"));
            Assert.That(PendingAchievements.Parse(text).Ids,Is.EqualTo(pending.Ids));
            Assert.That(new PendingAchievements().Serialize(),Is.EqualTo(""));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(",,")]
        [TestCase("basura")]
        [TestCase("cl.rafaallendes.squashclash.lb.career_stages")]
        public void Pending_MissingOrCorruptData_IsEmpty(string text)
        {
            Assert.That(PendingAchievements.Parse(text).Ids,Is.Empty);
        }

        [Test]
        public void Pending_Parse_KeepsTheKnownIds_AndDropsTheRest()
        {
            var pending=PendingAchievements.Parse("basura,cl.rafaallendes.squashclash.ach.win_hard,,cl.rafaallendes.squashclash.ach.win_hard,cl.rafaallendes.squashclash.ach.first_win");
            Assert.That(pending.Ids,Is.EqualTo(new[]{GameCenterIds.FirstWin,GameCenterIds.WinHard}));
        }
    }
}
