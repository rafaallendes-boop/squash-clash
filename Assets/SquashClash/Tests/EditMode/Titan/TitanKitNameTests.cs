using NUnit.Framework;
using SquashClash.Core.Localization;

namespace SquashClash.Core.Tests.Titan
{
    // The kit cuts name a garment: a name that reads like a style of play would promise an effect the Titan does not have.
    public sealed class TitanKitNameTests
    {
        [TestCase("classic", "Clásico", "Classic")]
        [TestCase("runner", "Ligero", "Light")]
        [TestCase("attack", "Franja", "Sash")]
        [TestCase("tactic", "Diagonal", "Diagonal")]
        public void TheCuts_AreNamedAfterTheGarment(string id, string spanish, string english)
        {
            Assert.That(Loc.Get("titan.cut." + id, Language.Spanish), Is.EqualTo(spanish));
            Assert.That(Loc.Get("titan.cut." + id, Language.English), Is.EqualTo(english));
        }
    }
}
