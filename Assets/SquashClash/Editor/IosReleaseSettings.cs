// Out of an editor switched to Android, which may not have the iOS module (UnityEditor.iOS.Xcode).
#if !UNITY_ANDROID
using System;
using System.Globalization;
using System.IO;
using SquashClash.Core.Localization;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace SquashClash.EditorTools
{
    public static class IosReleaseSettings
    {
        private const string IconPath = "Assets/SquashClash/Art/Release/icon-1024.png";
        private const string LaunchPath = "Assets/SquashClash/Art/Release/launch-screen.png";

        [MenuItem(GameBrand.Title + "/Connect iOS Release Art")]
        public static void ConnectReleaseArt()
        {
            var icon = ImportArt(IconPath, 1024);
            var launch = ImportArt(LaunchPath, 4096);
            var target = NamedBuildTarget.iOS;
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(target))
            {
                var slots = PlayerSettings.GetPlatformIcons(target, kind);
                foreach (var slot in slots) slot.SetTexture(icon, 0);
                PlayerSettings.SetPlatformIcons(target, kind, slots);
            }
            PlayerSettings.iOS.SetiPhoneLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            PlayerSettings.iOS.SetLaunchScreenImage(launch, iOSLaunchScreenImageType.iPhonePortraitImage);
            PlayerSettings.iOS.SetLaunchScreenImage(launch, iOSLaunchScreenImageType.iPhoneLandscapeImage);
            PlayerSettings.iOS.SetLaunchScreenImage(launch, iOSLaunchScreenImageType.iPadImage);
            AssetDatabase.SaveAssets();
        }

        private static Texture2D ImportArt(string path, int maximumSize)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing release art: " + path);
            importer.maxTextureSize = maximumSize;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static string GetBuildNumber(string root)
        {
            var count = BuildScript.Git(root, "rev-list --count HEAD");
            if (!int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < 1)
                throw new InvalidOperationException("Git must provide a positive commit count for CFBundleVersion.");
            return number.ToString(CultureInfo.InvariantCulture);
        }

        [PostProcessBuild(1000)]
        private static void AfterBuild(BuildTarget target, string projectPath)
        {
            if (target != BuildTarget.iOS) return;

            UpdatePlist(projectPath);

            // Unity resolves SKStoreReviewController at runtime, so StoreKit must be loaded by the exported app.
            string path = PBXProject.GetPBXProjectPath(projectPath);
            var project = new PBXProject();
            project.ReadFromFile(path);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "StoreKit.framework", false);
            project.WriteToFile(path);
            if (GameCenterExport) AddGameCenterCapability(projectPath);
        }

        // Game Center (docs/release/2026-12-22-game-center.md): the capability, the entitlement and the SQUASH_GAMECENTER define (BuildScript)
        // all follow the distribution archive of scripts/release-ios.sh (SC_RELEASE_ARCHIVE=1), the one export signed by the paid team.
        // build-ios.sh and check-release.sh never set it, so install builds keep signing as before, and the code that calls Game Center
        // exists only in an export that carries the entitlement.
        public static bool GameCenterExport => IsDistributionExport();

        public static void AddGameCenterCapability(string projectPath)
        {
            var pbxPath = PBXProject.GetPBXProjectPath(projectPath);
            var project = new PBXProject();
            project.ReadFromFile(pbxPath);
            // GameKit is linked weakly into UnityFramework, where Unity's Social API lives, so a device without it still opens the app.
            // Unity already links it as required when the build uses Social, and adding it again would keep it that way: it goes out first.
            project.RemoveFrameworkFromProject(project.GetUnityFrameworkTargetGuid(), "GameKit.framework");
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "GameKit.framework", true);
            project.WriteToFile(pbxPath);
            var capabilities = new ProjectCapabilityManager(pbxPath, "SquashTitans.entitlements", null, project.GetUnityMainTargetGuid());
            capabilities.AddGameCenter();
            capabilities.WriteToFile();
            // AddGameCenter() also lists gamekit in UIRequiredDeviceCapabilities, which would make Game Center required to install the
            // app. Here it is optional (the game plays without a sign-in), so the requirement comes out again.
            RemoveGameKitRequirement(projectPath);
        }

        public static void RemoveGameKitRequirement(string projectPath)
        {
            var path = Path.Combine(projectPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(path);
            if (!plist.root.values.TryGetValue("UIRequiredDeviceCapabilities", out var required)) return;
            if (required is PlistElementArray list) list.values.RemoveAll(e => e is PlistElementString text && text.value == "gamekit");
            else if (required is PlistElementDict dict) dict.values.Remove("gamekit");
            else return;
            plist.WriteToFile(path);
        }

        // Set by scripts/release-ios.sh only: the archive that goes to TestFlight and the App Store.
        public const string DistributionEnvironmentVariable = "SC_RELEASE_ARCHIVE";
        public static bool IsDistributionExport() => Environment.GetEnvironmentVariable(DistributionEnvironmentVariable) == "1";

        // Set by the release operator for App Store archives. Install exports ignore this flag.
        private const string AppStoreReleaseEnvironmentVariable = "SC_APP_STORE_RELEASE";

        public static bool IsAppStoreRelease() => Environment.GetEnvironmentVariable(AppStoreReleaseEnvironmentVariable) == "1";

        public static void UpdatePlist(string projectPath) => UpdatePlist(projectPath, IsDistributionExport(), IsAppStoreRelease());

        public static void UpdatePlist(string projectPath, bool distribution) =>
            UpdatePlist(projectPath, distribution, appStoreRelease: false);

        private static void UpdatePlist(string projectPath, bool distribution, bool appStoreRelease)
        {
            var path = Path.Combine(projectPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(path);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            bool shareDocuments = !(distribution && appStoreRelease);
            plist.root.SetBoolean("UIFileSharingEnabled", shareDocuments);
            plist.root.SetBoolean("LSSupportsOpeningDocumentsInPlace", shareDocuments);
            // English (spec 2026-12-11-ingles): Spanish is the base language and the bundle declares Spanish and English.
            plist.root.SetString("CFBundleDevelopmentRegion", "es");
            var languages = plist.root.CreateArray("CFBundleLocalizations");
            languages.AddString("es");
            languages.AddString("en");
            // Xcode compiles this named asset catalog into the final icon resources.
            foreach (var key in new[] { "CFBundleIcons", "CFBundleIcons~ipad" })
            {
                var icons = plist.root.values.TryGetValue(key, out var value) ? value.AsDict() : plist.root.CreateDict(key);
                var primary = icons.values.TryGetValue("CFBundlePrimaryIcon", out var existing)
                    ? existing.AsDict() : icons.CreateDict("CFBundlePrimaryIcon");
                primary.SetString("CFBundleIconName", "AppIcon");
            }
            plist.WriteToFile(path);
        }
    }
}
#endif
