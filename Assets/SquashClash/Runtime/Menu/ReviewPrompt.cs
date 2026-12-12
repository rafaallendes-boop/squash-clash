using System;
using System.Collections.Generic;
using System.Globalization;
using SquashClash.Core.Diagnostics;
using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Menu
{
    internal sealed class ReviewPrompt
    {
        private const string ProgressKey = "sc.review.progress";
        private const float VisibleSecondsBeforeRequest = 2f;

        [Serializable]
        private sealed class Progress
        {
            public int completedMatches;
            public string firstMatchDay;
            public bool playedOnMultipleDays;
            public List<string> requestedVersions;
            public string lastRequestAt;
        }

        private readonly IStoreReviewRequester requester;
        private readonly bool development;
        private readonly string version;
        private readonly Func<DateTimeOffset> now;
        private readonly UserMetrics userEvents;
        private readonly Progress progress;
        private MatchScore lastResult, pendingMatch;
        private float visibleSeconds;

        public ReviewPrompt(IStoreReviewRequester requester, bool development, string version, Func<DateTimeOffset> now,
            UserMetrics userEvents)
        {
            this.requester = requester;
            this.development = development;
            this.version = version;
            this.now = now;
            this.userEvents = userEvents;
            try { progress = JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(ProgressKey)) ?? new Progress(); }
            catch (ArgumentException) { progress = new Progress(); }
            progress.requestedVersions ??= new List<string>();
        }

        public static ReviewPrompt Create(UserMetrics userEvents)
        {
#if SQUASH_DEV
            return new ReviewPrompt(null, true, Application.version, () => DateTimeOffset.Now, userEvents);
#elif UNITY_IOS && !UNITY_EDITOR
            return new ReviewPrompt(new IosStoreReviewRequester(), false, Application.version, () => DateTimeOffset.Now, userEvents);
#else
            return null;
#endif
        }

        public bool Pending => pendingMatch != null;

        public void ObserveResult(MatchScore match, bool playerMatch)
        {
            if (!match.Finished || ReferenceEquals(lastResult, match)) return;

            lastResult = match;
            Cancel();
            var completedAt = now();
            if (playerMatch)
            {
                progress.completedMatches++;
                var day = completedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                if (string.IsNullOrEmpty(progress.firstMatchDay)) progress.firstMatchDay = day;
                else if (progress.firstMatchDay != day) progress.playedOnMultipleDays = true;
                SaveProgress();
            }

            bool eligible = CanRequest(playerMatch, match.Winner == PlayerId.Human, completedAt);
            if (development) Debug.Log($"[ReviewPrompt] DEV: eligible={eligible}");
            else if (eligible) pendingMatch = match;
        }

        public void Cancel()
        {
            pendingMatch = null;
            visibleSeconds = 0f;
        }

        public void TickVisibleResult(MatchScore match, float dt)
        {
            if (!ReferenceEquals(pendingMatch, match))
            {
                Cancel();
                return;
            }

            visibleSeconds += dt;
            if (visibleSeconds < VisibleSecondsBeforeRequest) return;

            Cancel();
            var requestedAt = now();
            if (!CanRequest(true, true, requestedAt) || !requester.Request()) return;

            progress.requestedVersions.Add(version);
            progress.lastRequestAt = requestedAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
            SaveProgress();
            userEvents?.StoreReviewRequested();
        }

        private bool CanRequest(bool playerMatch, bool won, DateTimeOffset at)
        {
            DateTimeOffset? lastRequest = DateTimeOffset.TryParseExact(progress.lastRequestAt, "O", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed) ? parsed : (DateTimeOffset?)null;
            return ReviewPromptPolicy.CanRequest(playerMatch, won, progress.completedMatches, progress.playedOnMultipleDays,
                progress.requestedVersions.Contains(version), lastRequest, at);
        }

        private void SaveProgress()
        {
            PlayerPrefs.SetString(ProgressKey, JsonUtility.ToJson(progress));
            PlayerPrefs.Save();
        }

#if UNITY_IOS && !UNITY_EDITOR && !SQUASH_DEV
        private sealed class IosStoreReviewRequester : IStoreReviewRequester
        {
            public bool Request() => UnityEngine.iOS.Device.RequestStoreReview();
        }
#endif
    }
}
