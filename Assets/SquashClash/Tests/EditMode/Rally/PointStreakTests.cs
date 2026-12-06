using NUnit.Framework;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    public sealed class PointStreakTests
    {
        [TestCase("", 0, 0)]
        [TestCase("RRR", 0, 0)]
        [TestCase("HHHRHH", 3, 2)]
        [TestCase("HHRHH", 2, 2)]
        [TestCase("HHRHHH", 3, 3)]
        [TestCase("HH·H", 3, 3)]
        [TestCase("HHHHRRRRRRR", 4, 0)]
        [TestCase("HHH|H", 1, 1)]
        [TestCase("HHH|", 0, 0)]
        public void CountsConsecutiveHumanPointsWithinOneMatch(string sequence, int best, int current)
        {
            var streak = new PointStreak();
            foreach (char point in sequence)
            {
                switch (point)
                {
                    case 'H': streak.OnPoint(PlayerId.Human); break;
                    case 'R': streak.OnPoint(PlayerId.Rival); break;
                    case '·': streak.OnPoint(null); break;
                    case '|': streak.Reset(); break;
                }
            }

            Assert.That((streak.Best, streak.Current), Is.EqualTo((best, current)));
        }
    }
}
