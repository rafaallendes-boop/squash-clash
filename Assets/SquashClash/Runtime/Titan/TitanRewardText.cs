using SquashClash.Core.Localization;
using SquashClash.Core.Titan;

namespace SquashClash.Runtime.Titan
{
    // «Nico: +84 XP, +35 monedas», with the new level when one was reached. Coins are left out when there are none.
    internal static class TitanRewardText
    {
        public static string Line(string name, TitanReward reward)
        {
            string line = reward.Coins > 0
                ? Loc.Format("titan.reward", name, reward.Xp, Loc.Count("titan.coins", reward.Coins))
                : Loc.Format("titan.rewardXp", name, reward.Xp);
            return reward.LeveledUp ? line + ". " + Loc.Format("titan.level", reward.LevelAfter) : line;
        }
    }
}
