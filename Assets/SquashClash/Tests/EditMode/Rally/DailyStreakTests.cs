using System;
using NUnit.Framework;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    // Game Center (docs/release/2026-12-22-game-center.md): the run of calendar days with a daily challenge won, kept on the phone.
    // A day counts once however many times it is won; a lost daily changes nothing; a day with no win ends the current run.
    public sealed class DailyStreakTests
    {
        private static readonly DateTime Monday=new DateTime(2026,12,21);

        [Test]
        public void New_IsEmpty()
        {
            var streak=new DailyStreak();
            Assert.That(streak.Current,Is.EqualTo(0));
            Assert.That(streak.Best,Is.EqualTo(0));
            Assert.That(streak.LastWon,Is.Null);
        }

        [Test]
        public void ConsecutiveDays_GrowTheRun_AndTheBest()
        {
            var streak=new DailyStreak();
            Assert.That(streak.RecordWin(Monday),Is.True);
            Assert.That(streak.RecordWin(Monday.AddDays(1)),Is.True);
            Assert.That(streak.RecordWin(Monday.AddDays(2).AddHours(23)),Is.True,"the time of day does not matter");
            Assert.That(streak.Current,Is.EqualTo(3));
            Assert.That(streak.Best,Is.EqualTo(3));
            Assert.That(streak.LastWon,Is.EqualTo(Monday.AddDays(2)));
        }

        [Test]
        public void TheSameDay_CountsOnce()
        {
            var streak=new DailyStreak();
            streak.RecordWin(Monday.AddHours(8));
            Assert.That(streak.RecordWin(Monday.AddHours(21)),Is.False);
            Assert.That(streak.Current,Is.EqualTo(1));
        }

        [Test]
        public void AMissedDay_StartsAgainAtOne_AndKeepsTheBest()
        {
            var streak=new DailyStreak();
            streak.RecordWin(Monday);streak.RecordWin(Monday.AddDays(1));streak.RecordWin(Monday.AddDays(2));
            Assert.That(streak.RecordWin(Monday.AddDays(4)),Is.True);
            Assert.That(streak.Current,Is.EqualTo(1));
            Assert.That(streak.Best,Is.EqualTo(3));
        }

        // A clock moved back (or a daily from an earlier date) never shortens or rewrites the run.
        [Test]
        public void AnEarlierDay_ChangesNothing()
        {
            var streak=new DailyStreak();
            streak.RecordWin(Monday);streak.RecordWin(Monday.AddDays(1));
            Assert.That(streak.RecordWin(Monday.AddDays(-3)),Is.False);
            Assert.That(streak.Current,Is.EqualTo(2));
            Assert.That(streak.LastWon,Is.EqualTo(Monday.AddDays(1)));
        }

        [Test]
        public void RoundTripsThroughTheDevice()
        {
            var streak=new DailyStreak();
            streak.RecordWin(Monday);streak.RecordWin(Monday.AddDays(1));streak.RecordWin(Monday.AddDays(5));
            string text=streak.Serialize();
            Assert.That(text,Is.EqualTo("1:20261226:1:2"));
            var back=DailyStreak.Parse(text);
            Assert.That(back.Current,Is.EqualTo(1));
            Assert.That(back.Best,Is.EqualTo(2));
            Assert.That(back.LastWon,Is.EqualTo(Monday.AddDays(5)));
            Assert.That(new DailyStreak().Serialize(),Is.EqualTo(""));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("basura")]
        [TestCase("2:20261221:1:1")]
        [TestCase("1:20261399:1:1")]
        [TestCase("1:20261221:x:1")]
        [TestCase("1:20261221:3:2")]
        [TestCase("1:20261221:-1:2")]
        [TestCase("1:20261221:0:2")]
        public void MissingOrCorruptData_IsEmpty(string text)
        {
            var streak=DailyStreak.Parse(text);
            Assert.That(streak.Current,Is.EqualTo(0));
            Assert.That(streak.Best,Is.EqualTo(0));
            Assert.That(streak.LastWon,Is.Null);
        }
    }
}
