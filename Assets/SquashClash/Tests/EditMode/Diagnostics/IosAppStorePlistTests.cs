// Out of an editor switched to Android, which may not have the iOS module (UnityEditor.iOS.Xcode).
#if !UNITY_ANDROID
using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using SquashClash.EditorTools;

namespace SquashClash.Core.Tests
{
    public sealed class IosAppStorePlistTests
    {
        private const string BuildProfile = "BUILD_PROFILE";
        private const string ArchiveFlag = "SC_RELEASE_ARCHIVE";
        private const string AppStoreFlag = "SC_APP_STORE_RELEASE";

        [TestCase("dev", null, null, "true")]
        [TestCase("prod", null, null, "true")]
        [TestCase("dev", null, "1", "true")]
        [TestCase("prod", null, "1", "true")]
        [TestCase("prod", "1", null, "true")]
        [TestCase("prod", "1", "true", "true")]
        [TestCase("prod", "1", "1", "false")]
        public void UpdatePlist_AppliesFileSharingPolicyAndPreservesOtherEntries(
            string profile, string archive, string appStore, string expectedSharing)
        {
            var directory = Path.Combine(Path.GetTempPath(), "squash-app-store-plist-" + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(directory, "Info.plist");
            var previousProfile = Environment.GetEnvironmentVariable(BuildProfile);
            var previousArchive = Environment.GetEnvironmentVariable(ArchiveFlag);
            var previousAppStore = Environment.GetEnvironmentVariable(AppStoreFlag);
            Directory.CreateDirectory(directory);
            try
            {
                File.WriteAllText(path, @"<?xml version=""1.0"" encoding=""UTF-8""?>
<plist version=""1.0""><dict>
    <key>CFBundleIdentifier</key><string>cl.test.squash</string>
    <key>CustomSettings</key><dict><key>Values</key><array><integer>7</integer><string>keep</string></array></dict>
    <key>CFBundleIcons</key><dict>
        <key>CFBundlePrimaryIcon</key><dict><key>CFBundleIconFiles</key><array><string>PhoneIcon</string></array></dict>
    </dict>
    <key>CFBundleIcons~ipad</key><dict>
        <key>CFBundlePrimaryIcon</key><dict><key>CFBundleIconFiles</key><array><string>PadIcon</string></array></dict>
    </dict>
    <key>UIFileSharingEnabled</key><true/>
    <key>LSSupportsOpeningDocumentsInPlace</key><false/>
</dict></plist>");
                var original = XDocument.Load(path).Root.Element("dict");
                Environment.SetEnvironmentVariable(BuildProfile, profile);
                Environment.SetEnvironmentVariable(ArchiveFlag, archive);
                Environment.SetEnvironmentVariable(AppStoreFlag, appStore);

                Assert.That(IosReleaseSettings.IsAppStoreRelease(), Is.EqualTo(appStore == "1"));
                IosReleaseSettings.UpdatePlist(directory);

                var plist = XDocument.Load(path).Root.Element("dict");
                var phoneIcon = ValueOf(ValueOf(plist, "CFBundleIcons"), "CFBundlePrimaryIcon");
                var padIcon = ValueOf(ValueOf(plist, "CFBundleIcons~ipad"), "CFBundlePrimaryIcon");
                Assert.That(ValueOf(plist, "ITSAppUsesNonExemptEncryption")?.Name.LocalName,
                    Is.EqualTo("false"), "ITSAppUsesNonExemptEncryption");
                Assert.That(ValueOf(plist, "CFBundleDevelopmentRegion")?.Value, Is.EqualTo("es"));
                Assert.That(ValueOf(plist, "CFBundleLocalizations")?.Elements("string").Select(e => e.Value),
                    Is.EqualTo(new[] { "es", "en" }));
                Assert.That(XNode.DeepEquals(ValueOf(plist, "CFBundleIdentifier"),
                    ValueOf(original, "CFBundleIdentifier")), Is.True, "bundle identifier is preserved");
                Assert.That(XNode.DeepEquals(ValueOf(plist, "CustomSettings"),
                    ValueOf(original, "CustomSettings")), Is.True, "arbitrary typed values are preserved");
                Assert.That(ValueOf(phoneIcon, "CFBundleIconName")?.Value, Is.EqualTo("AppIcon"));
                Assert.That(ValueOf(padIcon, "CFBundleIconName")?.Value, Is.EqualTo("AppIcon"));
                Assert.That(ValueOf(phoneIcon, "CFBundleIconFiles")?.Elements("string").Select(e => e.Value),
                    Is.EqualTo(new[] { "PhoneIcon" }));
                Assert.That(ValueOf(padIcon, "CFBundleIconFiles")?.Elements("string").Select(e => e.Value),
                    Is.EqualTo(new[] { "PadIcon" }));
                var fileSharingKeys = new[] { "UIFileSharingEnabled", "LSSupportsOpeningDocumentsInPlace" };
                Assert.That(fileSharingKeys.Select(key => ValueOf(plist, key)?.Name.LocalName),
                    Is.EqualTo(new[] { expectedSharing, expectedSharing }), string.Join(", ", fileSharingKeys));
            }
            finally
            {
                Environment.SetEnvironmentVariable(BuildProfile, previousProfile);
                Environment.SetEnvironmentVariable(ArchiveFlag, previousArchive);
                Environment.SetEnvironmentVariable(AppStoreFlag, previousAppStore);
                Directory.Delete(directory, true);
            }
        }

        private static XElement ValueOf(XElement dict, string key) =>
            dict?.Elements("key").SingleOrDefault(element => element.Value == key)?.ElementsAfterSelf().FirstOrDefault();
    }
}
#endif
