using System;
using UnityEngine;
#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("SquashClash.Core.Tests")]
#endif

namespace SquashClash.Runtime.App
{
    // Opens the iOS share sheet with the localized challenge text. The clipboard is the fallback.
    // Editor and batch calls are ignored unless a test supplies the Copy replacement.
    public static class ChallengeShare
    {
        public static Action<string> Copy;
        public static bool Active => !Application.isEditor && !Application.isBatchMode;

        // The result tells the card whether to show its clipboard notice.
        public static bool Send(string text) => Send(text, Active, TryShowSheet, Copy, CopyToClipboard);

        internal static bool Send(string text, bool active, Func<string, bool> tryShowSheet,
            Action<string> copyOverride, Action<string> copyToClipboard)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (copyOverride != null)
            {
                copyOverride(text);
                return true;
            }
            if (!active || tryShowSheet(text)) return false;

            copyToClipboard(text);
            return true;
        }

        private static void CopyToClipboard(string text) => GUIUtility.systemCopyBuffer = text;

        private static bool TryShowSheet(string text)
        {
#if UNITY_IOS && !UNITY_EDITOR
            return SquashChallengeShare(text) != 0;
#else
            return false;
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int SquashChallengeShare(
            [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string text);
#endif
    }
}
