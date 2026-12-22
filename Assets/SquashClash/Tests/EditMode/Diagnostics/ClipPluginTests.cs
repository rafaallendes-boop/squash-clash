using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace SquashClash.Core.Tests
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 7, D1 to D4): the native plugin of the vertical clip and what may not be in it.
    public sealed class ClipPluginTests
    {
        private const string Plugins = "Assets/Plugins/iOS";
        private const string Writer = Plugins + "/SquashClipWriter.mm";

        [Test]
        public void NativeSources_UseNoForbiddenApi()
        {
            string[] banned = { "PHPhotoLibrary", "RPScreenRecorder", "NSURLSession", "statfs", "NSURLVolumeAvailableCapacity", "NSFileSystemFreeSize",
                "systemUptime", "mach_absolute_time", "NSFileModificationDate", "NSFileCreationDate" };
            var sources = Directory.GetFiles(Plugins, "*.mm").Select(p => p.Replace('\\', '/')).ToArray();
            Assert.That(sources, Has.Member(Writer), "not vacuous: the writer is scanned");
            foreach (var source in sources)
            {
                string text = File.ReadAllText(source);
                foreach (var token in banned) Assert.That(text, Does.Not.Contain(token), source);
            }
        }

        [Test]
        public void TheWriter_IsAnIosOnlyPlugin_WithArcAndItsThreeFrameworks()
        {
            Assert.That(File.Exists(Writer + ".meta"), Is.True, "missing " + Writer + ".meta");
            string meta = File.ReadAllText(Writer + ".meta");
            Assert.That(meta, Does.Match(@"Any:\s*\n\s*second:\s*\n\s*enabled: 0"), "off for any platform");
            Assert.That(meta, Does.Match(@"iPhone: iOS\s*\n\s*second:\s*\n\s*enabled: 1"), "on for iOS");
            Assert.That(Regex.Matches(meta, @"enabled: 1").Count, Is.EqualTo(1), "and nothing else");
            Assert.That(meta, Does.Contain("CompileFlags: -fobjc-arc"));
            foreach (var framework in new[] { "AVFoundation", "CoreMedia", "CoreVideo" })
                Assert.That(meta, Does.Match(@"FrameworkDependencies:[^\n]*\b" + framework + ";"), framework);
            string source = File.ReadAllText(Writer);
            Assert.That(source, Does.Contain("__has_feature(objc_arc)").And.Contain("#error"), "refuses to build without ARC");
            Assert.That(source, Does.Not.Contain("UIKit").And.Not.Contain("UnityInterface"), "no UIKit or Unity header: it builds for macOS too");
        }

        private static Dictionary<string, int> Signatures(IEnumerable<string> files, string pattern)
        {
            var found = new Dictionary<string, int>();
            foreach (var file in files)
                foreach (Match match in Regex.Matches(File.ReadAllText(file), pattern))
                {
                    // Parameter attributes such as [MarshalAs(...)] have their own parentheses and commas.
                    string parameters = match.Groups[2].Value.Trim();
                    found[match.Groups[1].Value] = parameters.Length == 0 || parameters == "void" ? 0 : parameters.Split(',').Length;
                }
            return found;
        }

        [Test]
        public void CSharpImports_AndNativeExports_AgreeInNameAndParameterCount()
        {
            var csharp = Directory.GetFiles("Assets/SquashClash/Runtime", "*.cs", SearchOption.AllDirectories);
            var imports = Signatures(csharp, @"static\s+extern\s+\w+\s+(SquashClip\w+)\s*\(((?:\[[^\]]*\]|[^)])*)\)");
            var exports = Signatures(Directory.GetFiles(Plugins, "*.mm"), @"extern\s+""C""\s+\w+\s+(SquashClip\w+)\s*\(([^)]*)\)\s*\{");
            string[] names = { "SquashClipBegin", "SquashClipFree", "SquashClipAppend", "SquashClipFinish", "SquashClipCancel", "SquashClipState",
                "SquashClipError", "SquashClipPath", "SquashClipPurge", "SquashClipShare", "SquashClipShareState" };
            Assert.That(exports.Keys, Is.EquivalentTo(names), "the native exports");
            Assert.That(imports.Keys, Is.EquivalentTo(names), "the C# imports");
            foreach (var name in names) Assert.That(imports[name], Is.EqualTo(exports[name]), name);
        }

        // ---- D4: the real encoder, built for this Mac ----
        private static (int code, string output) Run(string file, string arguments)
        {
            var start = new ProcessStartInfo(file, arguments) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            using var process = Process.Start(start);
            var error = process.StandardError.ReadToEndAsync();
            string output = process.StandardOutput.ReadToEnd();
            if (!process.WaitForExit(180000)) { process.Kill(); return (-1, output + "\ntimed out"); }
            return (process.ExitCode, output + error.Result);
        }

        // The Xcode project Unity exports puts Classes/Prefix.pch before every source, and that header reaches UnityForwardDecls.h, which declares
        // unscoped global enums such as KeyboardStatus. A name of the writer that repeats one of them is ambiguous there, and only there. The header below is that enum.
        [Test]
        public void TheWriter_CompilesBesideUnitysGlobalNames()
        {
            Assert.That(File.Exists(Writer), Is.True, "missing " + Writer);
            if (Application.platform != RuntimePlatform.OSXEditor) Assert.Ignore("omitted: the writer is only built on macOS");
            if (!File.Exists("/usr/bin/xcrun") || Run("/usr/bin/xcrun", "--sdk macosx --find clang++").code != 0) Assert.Ignore("omitted: no Xcode");
            string prefix = Path.GetFullPath("Temp/clip_writer_unity_prefix.h");
            Directory.CreateDirectory(Path.GetDirectoryName(prefix));
            File.WriteAllText(prefix, "typedef enum KeyboardStatus\n{\n    Visible = 0,\n    Done = 1,\n    Canceled = 2,\n    LostFocus = 3,\n}\nKeyboardStatus;\n");
            var build = Run("/usr/bin/xcrun", "--sdk macosx clang++ -std=c++17 -fobjc-arc -Wall -Werror -fsyntax-only -include \"" + prefix + "\" \"" +
                Path.GetFullPath(Writer) + "\"");
            Assert.That(build.code, Is.Zero, "compile:\n" + build.output);
        }

        [Test]
        public void TheRealEncoder_WritesTheClip_OnThisMac()
        {
            Assert.That(File.Exists(Writer), Is.True, "missing " + Writer);
            const string smoke = "Assets/SquashClash/Tests/EditMode/Native~/clip_writer_smoke.mm";
            Assert.That(File.Exists(smoke), Is.True, "missing " + smoke);
            if (Application.platform != RuntimePlatform.OSXEditor) Assert.Ignore("omitted: the encoder is only built and run on macOS");
            if (!File.Exists("/usr/bin/xcrun") || Run("/usr/bin/xcrun", "--sdk macosx --find clang++").code != 0) Assert.Ignore("omitted: no Xcode");
            string program = Path.GetFullPath("Temp/clip_writer_smoke");
            var build = Run("/usr/bin/xcrun", "--sdk macosx clang++ -std=c++17 -fobjc-arc -Wall -Werror \"" + Path.GetFullPath(Writer) + "\" \"" +
                Path.GetFullPath(smoke) + "\" -framework AVFoundation -framework CoreMedia -framework CoreVideo -framework Foundation -o \"" + program + "\"");
            Assert.That(build.code, Is.Zero, "compile:\n" + build.output);
            var run = Run(program, "");
            UnityEngine.Debug.Log("[clip-writer-smoke]\n" + run.output);
            Assert.That(run.code, Is.Zero, "run:\n" + run.output);
        }
    }
}
