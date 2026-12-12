using System;

namespace SquashClash.Core.Rally
{
    public static class ReviewPromptPolicy
    {
        private const int MinimumCompletedMatches = 3;
        private static readonly TimeSpan MinimumRequestInterval = TimeSpan.FromDays(120);

        public static bool CanRequest(bool playerMatch, bool won, int completedMatches, bool playedOnMultipleDays,
            bool requestedThisVersion, DateTimeOffset? lastRequest, DateTimeOffset now)
        {
            return playerMatch && won && completedMatches >= MinimumCompletedMatches && playedOnMultipleDays &&
                !requestedThisVersion && (!lastRequest.HasValue || now - lastRequest.Value >= MinimumRequestInterval);
        }
    }
}
