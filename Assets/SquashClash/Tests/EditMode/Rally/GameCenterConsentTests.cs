using NUnit.Framework;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    // Game Center only with the player's yes (docs/superpowers/specs/2026-12-24-aviso-game-center.md).
    public sealed class GameCenterConsentTests
    {
        [TestCase(0,GameCenterAnswer.Unasked)]
        [TestCase(1,GameCenterAnswer.Allowed)]
        [TestCase(2,GameCenterAnswer.Declined)]
        [TestCase(3,GameCenterAnswer.Unasked)]
        [TestCase(-1,GameCenterAnswer.Unasked)]
        public void FromStored_OnlyKnowsTheTwoAnswers(int stored,GameCenterAnswer expected)
        {
            Assert.That(GameCenterConsent.FromStored(stored),Is.EqualTo(expected));
        }

        [Test]
        public void ShouldAsk_OnlyWhenNothingStandsInTheWay(
            [Values(false,true)] bool available,
            [Values(GameCenterAnswer.Unasked,GameCenterAnswer.Allowed,GameCenterAnswer.Declined)] GameCenterAnswer answer,
            [Values(false,true)] bool finished,
            [Values(false,true)] bool guidedPending)
        {
            bool expected=available&&answer==GameCenterAnswer.Unasked&&finished&&!guidedPending;
            Assert.That(GameCenterConsent.ShouldAsk(available,answer,finished,guidedPending),Is.EqualTo(expected));
        }
    }
}
