using NUnit.Framework;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    public sealed class PointSummaryTests
    {
        [TestCase("winner", "long", "Tus puntos: 1 largo")]
        [TestCase("winner", "short", "Tus puntos: 1 corto")]
        [TestCase("unreachable", "long", "Tus puntos: 1 largo")]
        [TestCase("unreachable", "short", "Tus puntos: 1 corto")]
        public void WinningStrokesUseTheBounceAndOmitEmptyCategories(string cause, string bounce, string expected)
        {
            var summary = new PointSummary();
            summary.OnPoint(PlayerId.Human, cause, bounce);
            Assert.That(summary.Line, Is.EqualTo(expected));
        }

        [TestCase(PointEndCause.Tin, true, "none")]
        [TestCase(PointEndCause.ServiceFault, false, "long")]
        [TestCase(PointEndCause.Out, false, "short")]
        [TestCase(PointEndCause.NotUp, false, "none")]
        public void RivalFaultsCountAsErrorsRegardlessOfBounce(PointEndCause cause, bool tin, string bounce)
        {
            var summary = new PointSummary();
            summary.OnPoint(PlayerId.Human, PointEndFields.Cause(cause, tin, null), bounce);
            Assert.That(summary.Line, Is.EqualTo("Tus puntos: 1 error del rival"));
        }

        [Test]
        public void UsesTheApprovedOrderAndPluralForms()
        {
            var summary = new PointSummary();
            for (int i = 0; i < 3; i++)
            {
                summary.OnPoint(PlayerId.Human, "error", "none");
                summary.OnPoint(PlayerId.Human, "winner", "long");
            }
            summary.OnPoint(PlayerId.Human, "unreachable", "short");
            Assert.That(summary.Line, Is.EqualTo("Tus puntos: 3 largos · 1 corto · 3 errores del rival"));

            summary.OnPoint(PlayerId.Human, "winner", "short");
            Assert.That(summary.Line, Is.EqualTo("Tus puntos: 3 largos · 2 cortos · 3 errores del rival"));
        }

        [Test]
        public void StartsEmptyAndIgnoresRivalWinsAndReplayedPoints()
        {
            var summary = new PointSummary();
            Assert.That(summary.Line, Is.Empty);

            summary.OnPoint(null, "none", "none");
            summary.OnPoint(PlayerId.Rival, "winner", "long");
            summary.OnPoint(PlayerId.Rival, "unreachable", "short");
            summary.OnPoint(PlayerId.Rival, "tin", "none");
            summary.OnPoint(PlayerId.Rival, "error", "none");
            Assert.That(summary.Line, Is.Empty);
        }

        [Test]
        public void ResetClearsAllCategories()
        {
            var summary = new PointSummary();
            summary.OnPoint(PlayerId.Human, "winner", "long");
            summary.OnPoint(PlayerId.Human, "unreachable", "short");
            summary.OnPoint(PlayerId.Human, "tin", "none");
            Assert.That(summary.Line, Is.EqualTo("Tus puntos: 1 largo · 1 corto · 1 error del rival"));

            summary.Reset();
            Assert.That(summary.Line, Is.Empty);
            summary.OnPoint(PlayerId.Human, "winner", "short");
            Assert.That(summary.Line, Is.EqualTo("Tus puntos: 1 corto"));
        }
    }
}
