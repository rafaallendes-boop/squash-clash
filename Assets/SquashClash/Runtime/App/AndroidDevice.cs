#if UNITY_ANDROID || UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.Android;

namespace SquashClash.Runtime.App
{
    // The Android side of what the iPhone does with the plugins of Assets/Plugins/iOS (docs/reviews/2026-12-24-base-android.md): vibration, the share
    // sheet, the heat of the phone and the files inside the APK. Every call goes to one Java class, SquashDevice, in
    // Assets/Plugins/Android/SquashDevice.androidlib. It compiles in the editor so that a mistake shows there, is used only by an Android player and
    // stays out of the iPhone's build. Main thread only, like the calls it stands for.
    internal static class AndroidDevice
    {
        // The state is a call to a system service and ThermalMonitor asks every frame: once per second is enough.
        private const double ThermalSeconds = 1d;
        private static AndroidJavaClass bridge;
        private static double thermalReadAt = double.NegativeInfinity;
        private static string thermal = "unknown";

        private static AndroidJavaClass Bridge => bridge ??= new AndroidJavaClass("cl.rafaallendes.squashclash.device.SquashDevice");
        private static AndroidJavaObject Activity => AndroidApplication.currentActivity;

        // style: 0 = Firm, 1 = Discreet (HapticStyle).
        public static void Impact(int style) => Bridge.CallStatic("impact", Activity, style);

        public static bool ShareText(string text) => Bridge.CallStatic<bool>("shareText", Activity, text);

        public static bool ShareResult(string brand, string outcome, string score, string context, string detail, bool won) =>
            Bridge.CallStatic<bool>("shareResult", Activity, brand, outcome, score, context, detail ?? "", won);

        public static string ReadAsset(string name) => Bridge.CallStatic<string>("readAsset", Activity, name);

        public static string ThermalState()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (now - thermalReadAt < ThermalSeconds) return thermal;
            thermalReadAt = now;
            return thermal = ThermalName(Bridge.CallStatic<int>("thermalStatus", Activity));
        }

        // PowerManager.THERMAL_STATUS_* in the iPhone's four words, the ones the metrics already use. -1: Android 9 or older does not say.
        internal static string ThermalName(int status) => status switch
        {
            0 => "nominal",
            1 => "fair",
            2 => "fair",
            3 => "serious",
            >= 4 => "critical",
            _ => "unknown"
        };
    }
}
#endif
