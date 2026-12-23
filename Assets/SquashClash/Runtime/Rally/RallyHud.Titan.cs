using SquashClash.Core.Rally;
using SquashClash.Core.Titan;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Titan;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Rally
{
    // My Titan (spec 2026-12-22-my-titan, section 5.3): what the match paid the Titan, one quiet line of the result card. Called where the
    // records are applied, so a match is paid exactly when it counts there and once: the replay and the clip only hide the card.
    public sealed partial class RallyHud
    {
        private Label resultTitan;

        private void ShowTitanReward(MatchSummary summary, bool counted)
        {
            string line = counted && !app.DevTools ? PayTitan(summary) : "";
            // Like the stage line, in the card only while it says something.
            resultTitan?.RemoveFromHierarchy();
            if (line.Length == 0) return;
            if (resultTitan == null) { resultTitan = Text("", "sc-result-last"); resultTitan.name = "match-result-titan"; }
            resultTitan.text = line;
            // Under the last of the card's other lines.
            int after = resultCard.IndexOf(resultRecord);
            if (resultCareer != null) after = Mathf.Max(after, resultCard.IndexOf(resultCareer));
            if (resultPersona != null) after = Mathf.Max(after, resultCard.IndexOf(resultPersona));
            resultCard.Insert(after + 1, resultTitan);
        }

        // "" when nothing was paid: no Titan in use, or a save that cannot be written.
        private string PayTitan(MatchSummary summary)
        {
            if (TitanProfile.InUse == null) return "";
            var save = TitanProfile.Load();
            // The whole match: the scoreboard shows only the last game of a best-of-three, and the summary with it.
            var match = rally.Match;
            int won = 0;
            foreach (var game in match.CompletedGames) won += game.Human;
            var reward = TitanRewards.ApplyMatch(save, new TitanMatchFacts(summary.HumanWon, summary.Level,
                pointsPlayed: match.PointsPlayed, pointsWon: won, longestRally: summary.LongestRally, perfects: summary.Perfects,
                boastWinners: summary.BoastWinners, volleys: summary.Volleys, pointStreak: summary.PointStreak,
                forehandPoints: rally.SidePoints.Forehand, backhandPoints: rally.SidePoints.Backhand));
            int prize = app.FirstRun?.TakeCircuitCoins() ?? 0;
            TitanRewards.ApplyCircuitPrize(save, prize);
            return TitanProfile.Save(save) ? TitanRewardText.Line(save.Name, reward, prize) : "";
        }
    }
}
