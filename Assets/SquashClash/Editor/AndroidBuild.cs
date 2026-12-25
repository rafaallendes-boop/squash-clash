using System;
using System.Globalization;
using System.IO;
using SquashClash.Core.Rally;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SquashClash.EditorTools
{
    // The Android player (docs/reviews/2026-12-24-base-android.md): an APK to install on a phone, or the .aab Google Play takes with
    // ANDROID_APP_BUNDLE=1. It is signed with Unity's debug key: the store's key does not exist yet and never goes in the repository.
    // Run with -buildTarget Android.
    public static class AndroidBuild
    {
        private const string Art = "Assets/SquashClash/Art/Release/";

        public static void BuildProd() => Build("prod");
        public static void BuildDev() => Build("dev");
        // Prod with the emulator's own processor added (android-build.yml): there it only translates ARM code, and the game can die of that.
        public static void BuildEmulator()
        {
            Build("prod", AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64);
            // TEMPORARY: the same player with Vulkan as its only graphics API.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan });
            Build("prod", AndroidArchitecture.X86_64, "Android-vulkan");
        }

        private static void Build(string profile, AndroidArchitecture architectures = AndroidArchitecture.ARM64, string folderName = null)
        {
            var previousArchitectures = PlayerSettings.Android.targetArchitectures;
            int previousCode = PlayerSettings.Android.bundleVersionCode;
            try
            {
                var target = NamedBuildTarget.Android;
                var root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                var folder = Path.Combine(root, "Builds", folderName ?? "Android-" + profile);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                bool bundle = Environment.GetEnvironmentVariable("ANDROID_APP_BUNDLE") == "1";
                var output = Path.Combine(folder, bundle ? "SquashTitans.aab" : "SquashTitans.apk");

                var info = BuildScript.WriteBuildInfo(root, profile, disableLocalMetrics: false);
                if (profile == "prod" && Array.IndexOf(PlayerSettings.GetScriptingDefineSymbols(target).Split(';'), "SQUASH_DEV") >= 0)
                    throw new InvalidOperationException("Production build rejected: persistent SQUASH_DEV define.");
                PlayerSettings.SetIl2CppCompilerConfiguration(target, Il2CppCompilerConfiguration.Release);
                // The same number as the iPhone's CFBundleVersion.
                PlayerSettings.Android.bundleVersionCode = int.Parse(BuildScript.Git(root, "rev-list --count HEAD"), CultureInfo.InvariantCulture);
                PlayerSettings.Android.targetArchitectures = architectures;
                EditorUserBuildSettings.buildAppBundle = bundle;
                SetIcons(target);

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ProjectSetup.MainScene },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = BuildOptions.None,
                    // No SQUASH_GAMECENTER: Google's own service is later work.
                    extraScriptingDefines = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Append(GameCenterBuild.ScriptingDefines(profile != "prod", false), "SQUASH_ANDROID_PROBE"))
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException($"Android build failed: {report.summary.result}, errors={report.summary.totalErrors}");
                Debug.Log($"[SquashClash] Android build succeeded: {info.Label} code={PlayerSettings.Android.bundleVersionCode} {output}");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
            finally
            {
                PlayerSettings.Android.bundleVersionCode = previousCode;
                PlayerSettings.Android.targetArchitectures = previousArchitectures;
            }
        }

        // Adaptive icons have a background and a foreground (scripts/art/make_android_icon.py); the older kinds take the app's icon as it is.
        private static void SetIcons(NamedBuildTarget target)
        {
            var icon = LoadArt("icon-1024.png");
            var layers = new[] { LoadArt("icon-android-background.png"), LoadArt("icon-android-foreground.png") };
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(target))
            {
                var slots = PlayerSettings.GetPlatformIcons(target, kind);
                foreach (var slot in slots)
                    if (slot.maxLayerCount > 1) slot.SetTextures(layers);
                    else slot.SetTexture(icon);
                PlayerSettings.SetPlatformIcons(target, kind, slots);
            }
        }

        private static Texture2D LoadArt(string name)
        {
            var art = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name);
            if (art == null) throw new InvalidOperationException("Missing release art: " + Art + name);
            return art;
        }
    }
}
