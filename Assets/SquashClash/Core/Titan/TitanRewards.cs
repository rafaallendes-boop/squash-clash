using SquashClash.Core.Rally;

namespace SquashClash.Core.Titan
{
    public readonly struct TitanMatchFacts
    {
        public readonly bool Won;
        public readonly AiLevel Level;
        public readonly int PointsPlayed, PointsWon, LongestRally, Perfects, BoastWinners, Volleys, PointStreak, ForehandPoints, BackhandPoints;

        public TitanMatchFacts(bool won, AiLevel level, int pointsPlayed = 0, int pointsWon = 0, int longestRally = 0, int perfects = 0,
            int boastWinners = 0, int volleys = 0, int pointStreak = 0, int forehandPoints = 0, int backhandPoints = 0)
        {
            Won = won;
            Level = level;
            PointsPlayed = pointsPlayed;
            PointsWon = pointsWon;
            LongestRally = longestRally;
            Perfects = perfects;
            BoastWinners = boastWinners;
            Volleys = volleys;
            PointStreak = pointStreak;
            ForehandPoints = forehandPoints;
            BackhandPoints = backhandPoints;
        }
    }

    public readonly struct TitanReward
    {
        public readonly int Xp, Coins, LevelBefore, LevelAfter;
        public bool LeveledUp => LevelAfter > LevelBefore;

        public TitanReward(int xp, int coins, int levelBefore, int levelAfter)
        {
            Xp = xp;
            Coins = coins;
            LevelBefore = levelBefore;
            LevelAfter = levelAfter;
        }
    }

    public static class TitanRewards
    {
        public static TitanReward ApplyMatch(TitanSave save, TitanMatchFacts facts) => default;
        public static TitanReward ApplyDrill(TitanSave save, string drillId, int played, int perfects) => default;
        public static int WelcomeXp(int stagesWon, int wins) => 0;
    }
}
