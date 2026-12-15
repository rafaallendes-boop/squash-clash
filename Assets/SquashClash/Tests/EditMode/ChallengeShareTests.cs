using NUnit.Framework;
using SquashClash.Runtime.App;

namespace SquashClash.Core.Tests
{
    public sealed class ChallengeShareTests
    {
        private const string Message = "Te reto en Squash Clash: le gané 7–4. Código: 32Y8SZXS";

        [Test]
        public void PresentedSheetReceivesTheTextWithoutCopying()
        {
            string shared = null;
            bool copied = ChallengeShare.Send(Message, true, text =>
            {
                shared = text;
                return true;
            }, null, UnexpectedCopy);

            Assert.That(shared, Is.EqualTo(Message));
            Assert.That(copied, Is.False);
        }

        [Test]
        public void UnavailableSheetFallsBackToCopyingTheSameText()
        {
            string shared = null;
            string clipboard = null;
            bool copied = ChallengeShare.Send(Message, true, text =>
            {
                shared = text;
                return false;
            }, null, text => clipboard = text);

            Assert.That(shared, Is.EqualTo(Message));
            Assert.That(clipboard, Is.EqualTo(Message));
            Assert.That(copied, Is.True);
        }

        [TestCase(null)]
        [TestCase("")]
        public void EmptyTextIsIgnored(string text)
        {
            Assert.That(ChallengeShare.Send(text, true, UnexpectedSheet, UnexpectedCopy, UnexpectedCopy), Is.False);
        }

        [Test]
        public void EditorOrBatchDoesNotPresentOrCopy()
        {
            Assert.That(ChallengeShare.Active, Is.False);
            Assert.That(ChallengeShare.Send(Message, ChallengeShare.Active, UnexpectedSheet, null, UnexpectedCopy), Is.False);
        }

        private static bool UnexpectedSheet(string text) => throw new AssertionException("Unexpected share sheet.");
        private static void UnexpectedCopy(string text) => Assert.Fail("Unexpected clipboard write.");
    }
}
