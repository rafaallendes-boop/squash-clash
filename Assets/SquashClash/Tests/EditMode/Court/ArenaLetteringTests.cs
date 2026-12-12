using NUnit.Framework;
using SquashClash.Core.Court;

namespace SquashClash.Core.Tests.Court
{
    // Arena pass (12 dec): the boards carry the game's own name, drawn in code with rounded strokes (no imported texture).
    public sealed class ArenaLetteringTests
    {
        private const int W = 512, H = 80;

        [Test]
        public void GameName_IsDrawn_Centred_WithEveryLetter_AndTwoWords()
        {
            var coverage = ArenaLettering.Rasterize(ArenaLettering.GameName, W, H, out var word);
            Assert.That(ArenaLettering.GameName, Is.EqualTo("SQUASH CLASH"));
            Assert.That(coverage.Length, Is.EqualTo(W * H));
            Assert.That(word.Length, Is.EqualTo(W * H));
            float total = 0; int left = W, right = -1, top = -1, bottom = H;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float c = coverage[y * W + x];
                    Assert.That(c >= 0 && c <= 1, Is.True);
                    total += c;
                    if (c > 0.5f) { left = System.Math.Min(left, x); right = System.Math.Max(right, x); bottom = System.Math.Min(bottom, y); top = System.Math.Max(top, y); }
                }
            float ink = total / (W * H);
            Assert.That(ink, Is.InRange(0.08f, 0.45f), "legible ink");
            Assert.That(left, Is.GreaterThan(W / 20), "left margin");
            Assert.That(right, Is.LessThan(W - W / 20), "right margin");
            Assert.That(System.Math.Abs((left + right) / 2f - W / 2f), Is.LessThan(W / 40f), "centred across");
            Assert.That(System.Math.Abs((bottom + top) / 2f - H / 2f), Is.LessThan(H / 10f), "centred up and down");
            Assert.That(top - bottom, Is.GreaterThan(H / 3), "tall enough to read");
            // Each of the eleven letters leaves ink in its own cell, and the two words are told apart.
            var cells = ArenaLettering.Cells(ArenaLettering.GameName, W, H);
            Assert.That(cells.Length, Is.EqualTo(11));
            foreach (var cell in cells)
            {
                float inCell = 0;
                for (int y = 0; y < H; y++) for (int x = (int)cell.x; x < (int)cell.y; x++) inCell += coverage[y * W + x];
                Assert.That(inCell, Is.GreaterThan(20), "ink in the cell " + cell);
            }
            Assert.That(word[(H / 2) * W + (int)((cells[0].x + cells[0].y) / 2)], Is.EqualTo(0), "SQUASH is the first word");
            Assert.That(word[(H / 2) * W + (int)((cells[10].x + cells[10].y) / 2)], Is.EqualTo(1), "CLASH is the second word");
        }

        [Test]
        public void OnlyTheLettersOfTheName_AreDrawn()
        {
            foreach (var c in "SQUAHCL ") Assert.That(ArenaLettering.Supports(c), Is.True, c.ToString());
            Assert.That(ArenaLettering.Supports('Z'), Is.False);
            Assert.Throws<System.ArgumentException>(() => ArenaLettering.Rasterize("ZAP", W, H, out _));
        }
    }
}
