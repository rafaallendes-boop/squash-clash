using System;
using NUnit.Framework;

namespace SquashClash.Core.Tests.Rally
{
    // «Puntos por lado», CA-7: the classification of a point's extra candidate is a pure function of the TEST code. It lives once, in the PlayMode
    // test assembly (ZSidePointOracle.cs), and these cases call that very function; the two test assemblies do not reference each other.
    public sealed class SidePointClassifierTests
    {
        private static string Classify(int n, int k, bool cut, int deltaFaults)
        {
            var type = Type.GetType("SquashClash.Runtime.Tests.SidePointClassifier, SquashClash.Runtime.Tests");
            Assert.That(type, Is.Not.Null, "the PlayMode test assembly holds the classifier");
            return (string)type.GetMethod("Classify").Invoke(null, new object[] { n, k, cut, deltaFaults });
        }

        [TestCase(0, 0, false, 0, "none")]
        [TestCase(3, 3, false, 0, "none")]
        [TestCase(3, 3, false, 1, "none")]
        [TestCase(3, 3, true, 0, "none")]
        [TestCase(4, 3, true, 0, "unevaluated")]
        [TestCase(1, 0, true, 0, "unevaluated")]
        [TestCase(4, 3, false, 1, "rejection")]
        [TestCase(1, 0, false, 1, "rejection")]
        [TestCase(4, 3, false, 0, "fail")]
        [TestCase(4, 3, true, 1, "fail")]
        [TestCase(5, 3, false, 1, "fail")]
        [TestCase(5, 3, true, 0, "fail")]
        [TestCase(2, 3, false, 0, "fail")]
        [TestCase(2, 3, true, 0, "fail")]
        public void CA07_Classification(int n, int k, bool cut, int deltaFaults, string expected)
        {
            Assert.That(Classify(n, k, cut, deltaFaults), Is.EqualTo(expected));
        }
    }
}
