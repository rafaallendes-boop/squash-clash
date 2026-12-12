using System;
using NUnit.Framework;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests
{
    public sealed class ReviewPromptPolicyTests
    {
        private static readonly DateTimeOffset Now = new DateTimeOffset(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

        [TestCase(true, true, 3, true, false, null, true, TestName = "First request on third match and second day")]
        [TestCase(true, true, 2, true, false, null, false, TestName = "Two matches are insufficient")]
        [TestCase(true, true, 10, false, false, null, false, TestName = "One day is insufficient")]
        [TestCase(true, false, 3, true, false, null, false, TestName = "A defeat is not eligible")]
        [TestCase(false, true, 3, true, false, null, false, TestName = "A demo victory is not eligible")]
        [TestCase(true, true, 3, true, true, 365, false, TestName = "The same version is never eligible again")]
        [TestCase(true, true, 3, true, false, 119, false, TestName = "A new version still waits 120 days")]
        [TestCase(true, true, 3, true, false, 120, true, TestName = "A new version is eligible at exactly 120 days")]
        [TestCase(true, true, 3, true, false, -1, false, TestName = "Clock moving backwards does not lift the cooldown")]
        public void Eligibility(bool playerMatch, bool won, int matches, bool multipleDays,
            bool requestedThisVersion, int? daysSinceRequest, bool expected)
        {
            var lastRequest = daysSinceRequest.HasValue ? Now.AddDays(-daysSinceRequest.Value) : (DateTimeOffset?)null;
            Assert.That(ReviewPromptPolicy.CanRequest(playerMatch, won, matches, multipleDays, requestedThisVersion, lastRequest, Now),
                Is.EqualTo(expected));
        }

        [Test]
        public void OneSecondBeforeTheCooldownEndsIsTooEarly()
        {
            Assert.That(ReviewPromptPolicy.CanRequest(true, true, 3, true, false, Now.AddDays(-120).AddSeconds(1), Now), Is.False);
        }
    }
}
