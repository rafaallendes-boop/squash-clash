using System.Runtime.InteropServices;
using SquashClash.Core.Shot;
using UnityEngine;
namespace SquashClash.Runtime.Feedback
{
    public interface IHapticsBackend {void Prepare();void Impact(HapticStyle style);}
    // Static facade (plan r2 3.2; Impact takes HapticStyle because the PO approved two styles). Native only on iPhone and Android player builds.
    public static class Haptics
    {
        private sealed class NullBackend:IHapticsBackend {public void Prepare(){}public void Impact(HapticStyle style){}}
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void SquashHapticsPrepare();
        [DllImport("__Internal")] private static extern void SquashHapticsImpact(int style);
        private sealed class NativeBackend:IHapticsBackend {public void Prepare()=>SquashHapticsPrepare();public void Impact(HapticStyle style)=>SquashHapticsImpact((int)style);}
        private static IHapticsBackend DefaultBackend()=>new NativeBackend();
#elif UNITY_ANDROID && !UNITY_EDITOR
        private sealed class AndroidBackend:IHapticsBackend {public void Prepare(){}public void Impact(HapticStyle style)=>SquashClash.Runtime.App.AndroidDevice.Impact((int)style);}
        private static IHapticsBackend DefaultBackend()=>new AndroidBackend();
#else
        private static IHapticsBackend DefaultBackend()=>new NullBackend();
#endif
        private static IHapticsBackend backend=DefaultBackend();
        // Per-launch switch feedback.haptics, set by ShotController when a launch snapshot is taken.
        public static bool Enabled {get;set;}=true;
        // Test seam: install a recording double; ResetBackend restores the default.
        public static IHapticsBackend Backend {get=>backend;set=>backend=value??DefaultBackend();}
        public static void ResetBackend(){backend=DefaultBackend();Enabled=true;}
        public static void Prepare(){if(Enabled)backend.Prepare();}
        public static void Impact(HapticStyle style){if(Enabled&&PlayerOn)backend.Impact(style);}
        // «Ajustes» (docs/reviews/2026-12-11-ajustes.md): the player's own «Vibración» switch, remembered between launches. It sits on top of
        // feedback.haptics and never writes it: a vibration happens only when both are on. The Editor and batch runs ignore the stored
        // value. A value set during the session applies anywhere.
        public const string PlayerKey="sc.haptics";
        private static bool? playerOn;
        public static bool PlayerOn
        {
            get=>playerOn??ReadPlayerPreference(Application.isEditor,Application.isBatchMode);
            set{playerOn=value;PlayerPrefs.SetInt(PlayerKey,value?1:0);PlayerPrefs.Save();}
        }
        private static bool SavedPlayerOn => PlayerPrefs.GetInt(PlayerKey, 1) == 1;
        private static bool ReadPlayerPreference(bool isEditor, bool isBatchMode)
            => isEditor || isBatchMode || SavedPlayerOn;
        internal static void LoadPlayerPreference(bool editorOrBatch)
        {
            if (!editorOrBatch) playerOn ??= SavedPlayerOn;
        }
    }
}
