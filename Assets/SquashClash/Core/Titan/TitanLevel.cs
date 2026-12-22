using System.Text;

namespace SquashClash.Core.Titan
{
    public static class TitanName
    {
        public const int MaxLength = 12;

        // Applied while typing: anything the fonts cannot draw is left out, and a trailing space stays so a second word can follow.
        public static string Filter(string typed)
        {
            string kept = Drawable(typed);
            return kept.Length > MaxLength ? kept.Substring(0, MaxLength) : kept;
        }

        // The name that gets stored: never empty. Trimmed before cutting, so leading spaces do not eat letters.
        public static string Clean(string typed, string fallback)
        {
            string name = Filter(Drawable(typed).Trim()).TrimEnd();
            return name.Length == 0 ? fallback : name;
        }

        private static string Drawable(string typed)
        {
            var kept = new StringBuilder();
            foreach (char c in typed ?? "")
            {
                // The iOS keyboard types a curly apostrophe by default.
                char d = c == '\u2019' ? '\'' : c;
                if (!Allowed(d)) continue;
                if (d == ' ' && kept.Length > 0 && kept[kept.Length - 1] == ' ') continue;
                kept.Append(d);
            }
            return kept.ToString();
        }

        // ASCII letters and digits, the accented letters up to U+00FF (where the font atlases end), space, hyphen and apostrophe.
        private static bool Allowed(char c) =>
            c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == ' ' || c == '-' || c == '\'' ||
            c >= '\u00C0' && c <= '\u00FF' && char.IsLetter(c);
    }

    public static class TitanLevel
    {
        public const int Max = 50;

        public static int Of(int xp)
        {
            int level = 1;
            while (level < Max && xp >= Floor(level + 1)) level++;
            return level;
        }

        // XP from `level` to the next one.
        public static int Step(int level) => 100 + 40 * (level - 1);

        // XP inside the current level; at the cap it stops at a full step.
        public static int Into(int xp)
        {
            int level = Of(xp);
            int into = (xp < 0 ? 0 : xp) - Floor(level);
            return level == Max && into > Step(Max) ? Step(Max) : into;
        }

        // Total XP at which `level` starts: the sum of the steps below it.
        private static int Floor(int level) => 100 * (level - 1) + 20 * (level - 1) * (level - 2);
    }
}
