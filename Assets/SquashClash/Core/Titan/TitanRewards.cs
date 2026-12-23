using System;
using SquashClash.Core.Players;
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

    // What a finished match or drill is worth (spec 2026-12-22-my-titan, sections 5.3 and 5.4). The caller decides what counts.
    public static class TitanRewards
    {
        private const int MatchXp = 20, XpPerPoint = 2, PointsThatCount = 60, MatchCoins = 10, WinXp = 30, WinCoins = 20;
        private const int DrillXpPerBall = 2, DrillXpPerPerfect = 2, PerfectsPerCoin = 2, LevelCoins = 50;
        private const int WelcomeStageXp = 20, WelcomeWinXp = 10, WelcomeCap = 1000;

        public static TitanReward ApplyMatch(TitanSave save, TitanMatchFacts facts)
        {
            int xp = MatchXp + XpPerPoint * Math.Min(PointsThatCount, Math.Max(0, facts.PointsPlayed));
            int coins = MatchCoins;
            if (facts.Won)
            {
                // Easy, Medium, Hard: +0, +10, +20 XP and +0, +5, +10 coins on top of the win.
                xp += WinXp + 10 * (int)facts.Level;
                coins += WinCoins + 5 * (int)facts.Level;
                save.Wins = Add(save.Wins, 1);
            }
            save.Matches = Add(save.Matches, 1);

            Train(save, PlayerAttribute.Speed, facts.PointsPlayed);
            Train(save, PlayerAttribute.Endurance, facts.LongestRally);
            Train(save, PlayerAttribute.Power, facts.PointsWon + 3L * facts.BoastWinners);
            Train(save, PlayerAttribute.Control, 2L * facts.Perfects);
            Train(save, PlayerAttribute.Volley, 2L * facts.Volleys);
            Train(save, PlayerAttribute.Positioning, 2L * facts.PointStreak);
            Train(save, PlayerAttribute.Forehand, 3L * facts.ForehandPoints);
            Train(save, PlayerAttribute.Backhand, 3L * facts.BackhandPoints);
            return Pay(save, xp, coins);
        }

        // Coins of a circuit round (spec 2026-12-22-circuito-temporada, §7.3), on top of the match's own.
        public static void ApplyCircuitPrize(TitanSave save, int coins) => save.CoinsEarned = Add(save.CoinsEarned, coins);

        public static TitanReward ApplyDrill(TitanSave save, string drillId, int played, int perfects)
        {
            played = Math.Max(0, played);
            perfects = Math.Max(0, Math.Min(perfects, played));
            save.Drills = Add(save.Drills, 1);

            Train(save, PlayerAttribute.Control, perfects);
            switch (drillId)
            {
                case "drive": Train(save, PlayerAttribute.Power, perfects); break;
                case "volley": Train(save, PlayerAttribute.Volley, 2L * perfects); break;
                case "serve": Train(save, PlayerAttribute.Positioning, 2L * perfects); break;
            }
            int xp = TitanSave.Saturate((long)DrillXpPerBall * played + (long)DrillXpPerPerfect * perfects);
            return Pay(save, xp, perfects / PerfectsPerCoin);
        }

        // Once, when the Titan is created: what was already played, without coins.
        public static int WelcomeXp(int stagesWon, int wins) =>
            (int)Math.Min(WelcomeCap, (long)WelcomeStageXp * Math.Max(0, stagesWon) + (long)WelcomeWinXp * Math.Max(0, wins));

        private static int Add(int total, long added) => TitanSave.Saturate(total + added);

        private static void Train(TitanSave save, PlayerAttribute axis, long points) =>
            save.AddPoints(axis, TitanSave.Saturate(points));

        private static TitanReward Pay(TitanSave save, int xp, int coins)
        {
            int before = save.Level;
            save.Xp = Add(save.Xp, xp);
            int after = save.Level;
            coins += LevelCoins * (after - before);
            save.CoinsEarned = Add(save.CoinsEarned, coins);
            return new TitanReward(xp, coins, before, after);
        }
    }
}
