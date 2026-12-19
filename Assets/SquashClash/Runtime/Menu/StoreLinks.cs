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
            if (url != SpanishPrivacy && url != SpanishSupport && url != English)
                return false;

            Open(url);
            return true;
        }

        internal static void OpenFeedbackDraft() => Open(FeedbackMail.DraftUrl);

        private static void Open(string url)
        {
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
            var open = BrowserOpenOverride;
            if (open != null)
            {
                open(url);
                return;
            }
#endif
            Application.OpenURL(url);
        }
    }
}
