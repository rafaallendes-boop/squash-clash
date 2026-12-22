namespace SquashClash.Core.Titan
{
    public static class TitanName
    {
        public const int MaxLength = 12;
        public static string Filter(string typed) => "";
        public static string Clean(string typed, string fallback) => "";
    }

    public static class TitanLevel
    {
        public const int Max = 50;
        public static int Of(int xp) => 0;
        public static int Step(int level) => 0;
        public static int Into(int xp) => 0;
    }
}
