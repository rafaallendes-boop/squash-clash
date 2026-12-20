using SquashClash.Core.Localization;
using UnityEngine;

namespace SquashClash.Runtime.Menu
{
    internal static class StoreLinks
    {
        private const string Site = "https://rafaallendes-boop.github.io/squash-clash/";
        private const string SpanishPrivacy = Site + "#privacidad";
        private const string SpanishSupport = Site + "#soporte";
        private const string English = Site + "#english";

        internal static string PrivacyUrl => Loc.Current == Language.English ? English : SpanishPrivacy;
        internal static string SupportUrl => Loc.Current == Language.English ? English : SpanishSupport;

#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
        internal static System.Action<string> BrowserOpenOverride { get; set; }
#endif

        internal static bool TryOpen(string url)
        {
            if (url != SpanishPrivacy && url != SpanishSupport && url != English && url != FeedbackMail.DraftUrl)
                return false;

#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
            var open = BrowserOpenOverride;
            if (open != null)
            {
                open(url);
                return true;
            }
#endif
            Application.OpenURL(url);
            return true;
        }

        internal static void OpenFeedbackDraft() => TryOpen(FeedbackMail.DraftUrl);
    }
}
