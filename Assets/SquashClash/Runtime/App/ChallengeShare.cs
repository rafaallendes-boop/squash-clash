using System;
using SquashClash.Core.Localization;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("SquashClash.Core.Tests")]
#endif

namespace SquashClash.Runtime.App
{
    // Opens the system share sheet (iPhone and Android) with the localized challenge text. The clipboard is the fallback.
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

        internal static bool ShowResult(string outcome, string score, string context, string detail, bool won)
        {
#if UNITY_IOS && !UNITY_EDITOR
            return SquashShareResult(GameBrand.Title, outcome, score, context, detail, won ? 1 : 0) != 0;
#elif UNITY_ANDROID && !UNITY_EDITOR
            return AndroidDevice.ShareResult(GameBrand.Title, outcome, score, context, detail, won);
#else
            return false;
#endif
        }

        private static bool TryShowSheet(string text)
        {
#if UNITY_IOS && !UNITY_EDITOR
            return SquashChallengeShare(text) != 0;
#elif UNITY_ANDROID && !UNITY_EDITOR
            return AndroidDevice.ShareText(text);
#else
            return false;
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int SquashChallengeShare(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string text);

        [DllImport("__Internal")]
        private static extern int SquashShareResult(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string brand,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string outcome,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string score,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string context,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string detail,
            int won);
#endif
    }
}
