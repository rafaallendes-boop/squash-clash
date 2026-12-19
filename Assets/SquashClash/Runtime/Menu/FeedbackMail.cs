using System;
using SquashClash.Core.Localization;
using UnityEngine;

namespace SquashClash.Runtime.Menu
{
    internal static class FeedbackMail
    {
        private const string Address = "rafa.allendes@gmail.com";
        public static string DraftUrl =>
            "mailto:" + Address + "?subject=" + Uri.EscapeDataString(Loc.Get("settings.feedbackSubject"))
            + "&body=" + Uri.EscapeDataString(Loc.Get("settings.feedbackBody"));

        public static void OpenDraft() => Application.OpenURL(DraftUrl);
    }
}
