using SquashClash.Core.Players;

namespace SquashClash.Core.Titan
{
    public enum TitanSaveState { None, Ready, Broken, Newer }

    public sealed class TitanSave
    {
        public const int Version = 1;
        public static readonly PlayerAttribute[] Attributes = new PlayerAttribute[0];
        public string Name;
        public bool Active;
        public TitanLook Look = TitanLook.Default;
        public int Xp, CoinsEarned, CoinsSpent, Matches, Wins, Drills;
        public int Coins => 0;
        public int Level => 0;
        public int Points(PlayerAttribute a) => 0;
        public void AddPoints(PlayerAttribute a, int points) { }
        public int Rating(PlayerAttribute a) => 0;
        public string Serialize() => "";

        public static TitanSave Parse(string text, out TitanSaveState state)
        {
            state = TitanSaveState.None;
            return null;
        }
    }
}
