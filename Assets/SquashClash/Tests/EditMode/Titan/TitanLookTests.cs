using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Titan;

namespace SquashClash.Core.Tests.Titan
{
    public sealed class TitanLookTests
    {
        [TestCase(TitanSlot.Skin, "tan,umber,olive,peach,deep,fair")]
        [TestCase(TitanSlot.Build, "medium,slim,strong")]
        [TestCase(TitanSlot.Hair, "quiff,curls,crop,bun")]
        [TestCase(TitanSlot.HairColor, "black,brown,auburn,copper,blond,silver")]
        [TestCase(TitanSlot.Beard, "no,yes")]
        [TestCase(TitanSlot.Cut, "classic,runner,attack,tactic")]
        [TestCase(TitanSlot.Shirt, "teal,amber,red,violet,blue,pink,green,navy")]
        [TestCase(TitanSlot.Shorts, "ink,wine,night,plum")]
        public void EverySlot_HasItsOptions_AndTheFirstIsTheDefault(TitanSlot slot, string ids)
        {
            var expected = ids.Split(',');
            Assert.That(TitanLookCatalog.Options(slot), Is.EqualTo(expected));
            Assert.That(TitanLook.Default[slot], Is.EqualTo(expected[0]));
        }

        [Test]
        public void UnknownOrMissingIds_BecomeTheDefaultPiece()
        {
            Assert.That(TitanLookCatalog.Resolve(TitanSlot.Hair, "bun"), Is.EqualTo("bun"));
            Assert.That(TitanLookCatalog.Resolve(TitanSlot.Hair, "mohawk"), Is.EqualTo("quiff"));
            Assert.That(TitanLookCatalog.Resolve(TitanSlot.Hair, null), Is.EqualTo("quiff"));
            Assert.That(TitanLook.Default.With(TitanSlot.Shirt, "gold")[TitanSlot.Shirt], Is.EqualTo("teal"));
        }

        [Test]
        public void With_ChangesOnePieceOfACopy()
        {
            var look = TitanLook.Default.With(TitanSlot.Shirt, "pink");
            Assert.That(look[TitanSlot.Shirt], Is.EqualTo("pink"));
            Assert.That(TitanLook.Default[TitanSlot.Shirt], Is.EqualTo("teal"));
            foreach (var slot in System.Enum.GetValues(typeof(TitanSlot)).Cast<TitanSlot>().Where(s => s != TitanSlot.Shirt))
                Assert.That(look[slot], Is.EqualTo(TitanLook.Default[slot]), slot.ToString());
        }

        [Test]
        public void Filter_KeepsOnlyWhatTheFontCanDraw_UpToTwelve()
        {
            Assert.That(TitanName.Filter("Nico😀  !!"), Is.EqualTo("Nico "));
            Assert.That(TitanName.Filter("Ñandú-O'Hara"), Is.EqualTo("Ñandú-O'Hara"));
            Assert.That(TitanName.Filter("Léa 7_ж×÷\n"), Is.EqualTo("Léa 7"));
            Assert.That(TitanName.Filter(new string('a', 500)), Is.EqualTo(new string('a', TitanName.MaxLength)));
            Assert.That(TitanName.Filter(null), Is.EqualTo(""));
            Assert.That(TitanName.MaxLength, Is.EqualTo(12));
        }

        // The shipped SDF fonts have static atlases that stop at U+00FF: anything above would show as a missing glyph.
        [Test]
        public void Filter_DropsLettersAboveLatin1()
        {
            Assert.That(TitanName.Filter("\u0141ukasz \u0160\u0107"), Is.EqualTo("ukasz "));
            Assert.That(TitanName.Filter("A\u0100\u017Fz"), Is.EqualTo("Az"));
            Assert.That(TitanName.Filter("\u00D1and\u00FA Zo\u00EB \u00C0\u00FF"), Is.EqualTo("\u00D1and\u00FA Zo\u00EB \u00C0\u00FF"));
        }

        [Test]
        public void Clean_TrimsAndNeverLeavesTheNameEmpty()
        {
            Assert.That(TitanName.Clean("", "Nico"), Is.EqualTo("Nico"));
            Assert.That(TitanName.Clean("    ", "Nico"), Is.EqualTo("Nico"));
            Assert.That(TitanName.Clean("😀!!", "Nico"), Is.EqualTo("Nico"));
            Assert.That(TitanName.Clean(null, "Nico"), Is.EqualTo("Nico"));
            Assert.That(TitanName.Clean("  Ana  ", "Nico"), Is.EqualTo("Ana"));
            Assert.That(TitanName.Clean("   abcdefghijklmn", "Nico"), Is.EqualTo("abcdefghijkl"));
            Assert.That(TitanName.Clean("abcdefghijk lmn", "Nico"), Is.EqualTo("abcdefghijk"));
        }
    }
}
