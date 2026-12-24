using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SquashClash.Runtime.App;

namespace SquashClash.Core.Tests
{
    // The Android base (docs/reviews/2026-12-24-base-android.md). These read the sources and the settings, because the editor compiles neither
    // the iPhone's nor Android's branch: what they guard is what would break the Android build or the first screen of the game on a phone.
    public sealed class AndroidBaseTests
    {
        private const string Root = "Assets/SquashClash/";
        private static string Settings => File.ReadAllText("ProjectSettings/ProjectSettings.asset");

        private static string Value(string block, string platform)
        {
            var match = Regex.Match(Settings, @"^  " + block + @":\s*\n((?:    .*\n)+)", RegexOptions.Multiline);
            Assert.That(match.Success, Is.True, "missing per-platform setting " + block);
            var value = Regex.Match(match.Groups[1].Value, @"^    " + platform + @": (.*)$", RegexOptions.Multiline);
            return value.Success ? value.Groups[1].Value.Trim() : null;
        }

        private static string Single(string key) => Regex.Match(Settings, @"^  " + key + @": (.*)$", RegexOptions.Multiline).Groups[1].Value.Trim();

        // Each line of code with the #if conditions open around it (an #else or #elif closes the branch before it).
        private static IEnumerable<(int number, string text, string[] guards)> Lines(string file)
        {
            var open = new Stack<string>();
            var lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("#if ")) open.Push(line.Substring(4).Trim());
                else if (line.StartsWith("#elif ")) { open.Pop(); open.Push(line.Substring(6).Trim()); }
                else if (line.StartsWith("#else")) open.Push("else of " + open.Pop());
                else if (line.StartsWith("#endif")) open.Pop();
                else if (!line.StartsWith("//")) yield return (i + 1, line, open.ToArray());
            }
        }

        private static IEnumerable<string> Shipped() => new[] { "Runtime", "Core", "DevPanel" }
            .SelectMany(folder => Directory.EnumerateFiles(Root + folder, "*.cs", SearchOption.AllDirectories));

        [Test]
        public void Settings_IdentifyAndCompileTheAndroidApp()
        {
            Assert.That(Value("applicationIdentifier", "Android"), Is.EqualTo("cl.rafaallendes.squashclash"));
            Assert.That(Value("scriptingBackend", "Android"), Is.EqualTo("1"), "IL2CPP: Google Play asks for 64 bits");
            Assert.That(Single("AndroidTargetArchitectures"), Is.EqualTo("2"), "ARM64 only");
            Assert.That(Single("AndroidTargetSdkVersion"), Is.EqualTo("36"), "fixed, not the newest one a machine has installed");
        }

        [Test]
        public void Settings_KeepTheIPhoneAsItWas()
        {
            Assert.That(Value("applicationIdentifier", "iPhone"), Is.EqualTo("cl.rafaallendes.squashclash"));
            Assert.That(Value("scriptingBackend", "iPhone"), Is.EqualTo("1"));
        }

        // «__Internal» is linked statically: on Android an import of the iPhone's plugins leaves an undefined symbol and the build stops.
        [Test]
        public void IPhonePlugins_AreNeverImportedInAnAndroidBuild()
        {
            int imports = 0;
            foreach (var file in Shipped())
                foreach (var line in Lines(file).Where(l => l.text.Contains("DllImport(\"__Internal\")")))
                {
                    imports++;
                    Assert.That(line.guards.Any(g => g.StartsWith("UNITY_IOS")), Is.True, file + ":" + line.number);
                }
            Assert.That(imports, Is.GreaterThan(10), "not vacuous");
        }

        // On Android StreamingAssets lives inside the APK and File cannot open it: the player catalog would throw on the first menu.
        [Test]
        public void StreamingAssets_AreNotReadWithFileOnAndroid()
        {
            int reads = 0;
            foreach (var file in Shipped())
                foreach (var line in Lines(file).Where(l => l.text.Contains("streamingAssetsPath")))
                {
                    reads++;
                    Assert.That(line.guards, Has.Some.EqualTo("else of UNITY_ANDROID"), file + ":" + line.number);
                }
            Assert.That(reads, Is.GreaterThan(0), "not vacuous");
        }

        // The iOS module of the editor is not installed where Android is built (GameCI's Android image).
        [Test]
        public void XcodeApi_IsLeftOutOfAnAndroidEditor()
        {
            int uses = 0;
            foreach (var folder in new[] { "Editor", "Tests" })
                foreach (var file in Directory.EnumerateFiles(Root + folder, "*.cs", SearchOption.AllDirectories))
                    foreach (var line in Lines(file).Where(l => l.text == "using UnityEditor.iOS.Xcode;"))
                    {
                        uses++;
                        Assert.That(line.guards, Has.Some.EqualTo("!UNITY_ANDROID"), file + ":" + line.number);
                    }
            Assert.That(uses, Is.GreaterThan(2), "not vacuous");
        }

        [TestCase(-1, "unknown")]
        [TestCase(0, "nominal")]
        [TestCase(1, "fair")]
        [TestCase(2, "fair")]
        [TestCase(3, "serious")]
        [TestCase(4, "critical")]
        [TestCase(6, "critical")]
        public void ThermalStatus_ReadsInTheIPhonesWords(int status, string expected)
        {
            Assert.That(AndroidDevice.ThermalName(status), Is.EqualTo(expected));
        }

        // The player's texts name the iPhone and Safari in one place only (DeviceWords), which has Android's words too.
        [Test]
        public void Texts_NameTheDeviceInOnePlace()
        {
            // Without the key, which the player never reads (store.openingInSafari).
            var texts = File.ReadAllLines(Root + "Core/Localization/LocStrings.cs").Select(l => Regex.Replace(l, @"T\(""[^""]*""", "T(")).ToArray();
            Assert.That(texts.Where(l => l.Contains("iPhone") || l.Contains("Safari")), Is.Empty);
            Assert.That(texts.Count(l => l.Contains("DeviceWords.")), Is.EqualTo(4), "not vacuous");
        }
    }
}
