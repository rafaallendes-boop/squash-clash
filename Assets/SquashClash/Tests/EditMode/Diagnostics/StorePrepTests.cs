using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Runtime.Menu;
using UnityEditor;
namespace SquashClash.Core.Tests
{
    // Store preparation (2026-11-21): app-level privacy manifest and no Unity data submission.
    public sealed class StorePrepTests
    {
        private const string ManifestPath="Assets/Plugins/iOS/PrivacyInfo.xcprivacy";
        private const string StoreLinksPath = "Assets/SquashClash/Runtime/Menu/StoreLinks.cs";
        private const string OpenUrlToken = "Application.OpenURL";
        private const string StoreSite = "https://rafaallendes-boop.github.io/squash-clash/";
        private static XElement Manifest()
        {
            Assert.That(File.Exists(ManifestPath),Is.True,"missing "+ManifestPath);
            return XDocument.Load(ManifestPath).Root.Element("dict");
        }
        private static XElement ValueOf(XElement dict,string key)=>(XElement)dict.Elements("key").Single(e=>e.Value==key).NextNode;
        // Game Center, only with the player's yes (spec 2026-12-24-aviso-game-center.md): the leaderboards show us the player's name and score.
        [Test] public void PrivacyManifest_DeclaresNoTracking_AndOnlyWhatGameCenterShowsUs()
        {
            var dict=Manifest();
            Assert.That(ValueOf(dict,"NSPrivacyTracking").Name.LocalName,Is.EqualTo("false"));
            Assert.That(ValueOf(dict,"NSPrivacyTrackingDomains").Elements().Count(),Is.Zero);
            var collected=ValueOf(dict,"NSPrivacyCollectedDataTypes").Elements().ToArray();
            Assert.That(collected.Select(d=>ValueOf(d,"NSPrivacyCollectedDataType").Value),
                Is.EqualTo(new[]{"NSPrivacyCollectedDataTypeUserID","NSPrivacyCollectedDataTypeGameplayContent"}));
            foreach(var data in collected)
            {
                Assert.That(ValueOf(data,"NSPrivacyCollectedDataTypeLinked").Name.LocalName,Is.EqualTo("true"));
                Assert.That(ValueOf(data,"NSPrivacyCollectedDataTypeTracking").Name.LocalName,Is.EqualTo("false"));
                Assert.That(ValueOf(data,"NSPrivacyCollectedDataTypePurposes").Elements("string").Select(p=>p.Value),
                    Is.EqualTo(new[]{"NSPrivacyCollectedDataTypePurposeAppFunctionality"}));
            }
        }
        [Test] public void PrivacyManifest_DeclaresExactlyTheRequiredReasonApisTheAppUses()
        {
            var types=ValueOf(Manifest(),"NSPrivacyAccessedAPITypes").Elements("dict")
                .ToDictionary(d=>ValueOf(d,"NSPrivacyAccessedAPIType").Value,
                    d=>string.Join(",",ValueOf(d,"NSPrivacyAccessedAPITypeReasons").Elements("string").Select(s=>s.Value)));
            // PlayerPrefs (UserDefaults). Unity's own manifest already declares file timestamps (C617.1) and its C# scan of our code finds none;
            // repeating that category with different reasons would duplicate the entry in the merged manifest.
            Assert.That(types.Keys,Is.EqualTo(new[]{"NSPrivacyAccessedAPICategoryUserDefaults"}));
            Assert.That(types["NSPrivacyAccessedAPICategoryUserDefaults"],Is.EqualTo("CA92.1"));
        }
        [Test] public void PrivacyManifest_IsAnIosOnlyPlugin()
        {
            var importer=AssetImporter.GetAtPath(ManifestPath) as PluginImporter;
            Assert.That(importer,Is.Not.Null,"plugin importer");
            Assert.That(importer.GetCompatibleWithPlatform(BuildTarget.iOS),Is.True);
            Assert.That(importer.GetCompatibleWithAnyPlatform(),Is.False);
            Assert.That(importer.GetCompatibleWithEditor(),Is.False);
        }

        [Test]
        public void IosShareSheet_ExcludesSavingToCameraRoll()
        {
            const string pluginPath = "Assets/Plugins/iOS/SquashChallengeShare.mm";
            string source = File.ReadAllText(pluginPath);
            Assert.That(source, Does.Match(@"\bsheet\s*\.\s*excludedActivityTypes\s*=\s*@\[\s*UIActivityTypeSaveToCameraRoll\s*\]\s*;"),
                "The native share sheet must exclude UIActivityTypeSaveToCameraRoll in excludedActivityTypes.");
        }

        private static IEnumerable<string> ShippedSourceFiles()
        {
            return Directory.EnumerateFiles("Assets/SquashClash", "*.cs", SearchOption.AllDirectories)
                .Select(path => path.Replace('\\', '/'))
                .Where(path => !path.Contains("/Tests/") && !path.Contains("/Editor/"));
        }

        [Test]
        public void ShippedCode_HasNoNetworkOrAnalyticsApis()
        {
            string[] banned = { "UnityWebRequest", "HttpClient", "WebClient", "System.Net.",
                "UnityEngine.Analytics", "Unity.Services", "CrashReport" };
            foreach (var file in ShippedSourceFiles())
            {
                string source = File.ReadAllText(file);
                foreach (var token in banned)
                    Assert.That(source, Does.Not.Contain(token), file);
                if (file != StoreLinksPath)
                    Assert.That(source, Does.Not.Contain(OpenUrlToken), file);
            }
        }

        [Test]
        public void ShippedCode_UsesApplicationOpenUrlOnlyInStoreLinks()
        {
            var callers = ShippedSourceFiles().Where(file => File.ReadAllText(file).Contains(OpenUrlToken));
            Assert.That(callers, Is.EqualTo(new[] { StoreLinksPath }));
            Assert.That(Regex.Matches(File.ReadAllText(StoreLinksPath), Regex.Escape(OpenUrlToken)).Count, Is.EqualTo(1));
        }

        [TestCase(Language.Spanish)]
        [TestCase(Language.English)]
        public void StoreLinks_AcceptsOnlyTheCurrentLocalizedSupportDraft(Language language)
        {
            var previousLanguage = Loc.Current;
            var previousOpen = StoreLinks.BrowserOpenOverride;
            var opened = new List<string>();
            try
            {
                StoreLinks.BrowserOpenOverride = opened.Add;
                Loc.Current = language == Language.Spanish ? Language.English : Language.Spanish;
                string otherDraft = FeedbackMail.DraftUrl;
                Loc.Current = language;
                string draft = FeedbackMail.DraftUrl;
                Assert.That(StoreLinks.TryOpen(otherDraft), Is.False);
                Assert.That(StoreLinks.TryOpen(draft + "&bcc=extra@example.invalid"), Is.False);
                Assert.That(StoreLinks.TryOpen(draft + " "), Is.False);
                Assert.That(StoreLinks.TryOpen(draft), Is.True, "the exact support draft goes through the same allowlist");
                StoreLinks.OpenFeedbackDraft();
                Assert.That(opened, Is.EqualTo(new[] { draft, draft }));
            }
            finally
            {
                StoreLinks.BrowserOpenOverride = previousOpen;
                Loc.Current = previousLanguage;
            }
        }

        [TestCase(StoreSite + "#privacidad")]
        [TestCase(StoreSite + "#soporte")]
        [TestCase(StoreSite + "#english")]
        public void StoreLinks_OpensExactOwnedUrlOnce(string url)
        {
            var opened = new List<string>();
            var previous = StoreLinks.BrowserOpenOverride;
            StoreLinks.BrowserOpenOverride = opened.Add;
            try
            {
                bool accepted = StoreLinks.TryOpen(url);
                Assert.That(opened, Is.EqualTo(new[] { url }));
                Assert.That(accepted, Is.True);
            }
            finally { StoreLinks.BrowserOpenOverride = previous; }
        }

        [TestCase((string)null)]
        [TestCase("")]
        [TestCase("https://example.invalid/#privacidad")]
        [TestCase("http://rafaallendes-boop.github.io/squash-clash/#privacidad")]
        [TestCase("https://rafaallendes-boop.github.io/other/#privacidad")]
        [TestCase(StoreSite)]
        [TestCase(StoreSite + "#other")]
        [TestCase(StoreSite + "#Privacidad")]
        [TestCase(StoreSite + "?src=app#english")]
        [TestCase(StoreSite + "#soporte ")]
        [TestCase("mailto:other@example.invalid?subject=Support")]
        [TestCase("mailto:rafa.allendes@gmail.com")]
        [TestCase("mailto:rafa.allendes@gmail.com?subject=Other&body=Other")]
        public void StoreLinks_RejectsAnyOtherUrlWithoutOpeningIt(string url)
        {
            var opened = new List<string>();
            var previous = StoreLinks.BrowserOpenOverride;
            StoreLinks.BrowserOpenOverride = opened.Add;
            try
            {
                bool accepted = StoreLinks.TryOpen(url);
                Assert.That(opened, Is.Empty);
                Assert.That(accepted, Is.False);
            }
            finally { StoreLinks.BrowserOpenOverride = previous; }
        }
        [Test] public void UnityDataSubmission_IsDisabled()
        {
            var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            Assert.That(settings.FindProperty("submitAnalytics").boolValue,Is.False,"submitAnalytics");
            Assert.That(settings.FindProperty("enableCrashReportAPI").boolValue,Is.False,"enableCrashReportAPI");
        }
    }
}
