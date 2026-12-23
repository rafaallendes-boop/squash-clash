using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SquashClash.Core.Localization;
using UnityEditor;
using UnityEngine;

namespace SquashClash.Core.Tests
{
    public sealed class AppStoreReadinessTests
    {
        [Test]
        public void FontLicenses_AreRegisteredAndDisclosedInCredits()
        {
            string buildScript = ReadEditorSource("BuildScript.cs");
            string fonts = Path.Combine(Application.dataPath, "SquashClash/Runtime/Visual/Fonts");
            var licenses = new[]
            {
                (Source: "OFL.txt", Destination: "Rubik-OFL.txt", Copyright: "Copyright (c) 2015 by Hubert & Fischer."),
                (Source: "Barlow-OFL.txt", Destination: "Barlow-OFL.txt", Copyright: "Copyright 2017 The Barlow Project Authors")
            };
            foreach (var license in licenses)
            {
                string path = Path.Combine(fonts, license.Source);
                Assert.That(File.Exists(path), Is.True, path);
                Assert.That(File.ReadAllText(path), Does.StartWith(license.Copyright)
                    .And.Contain("SIL OPEN FONT LICENSE Version 1.1"), path);

                string registration = $"context.AddAdditionalPathToStreamingAssets(Path.Combine(fonts, \"{license.Source}\"), \"Licenses/{license.Destination}\");";
                Assert.That(buildScript, Does.Match(@"(?m)^[ \t]*" + Regex.Escape(registration)),
                    $"BuildScript must package {license.Source} as Licenses/{license.Destination}");
            }

            const string notice = "credits.licenseIncluded";
            Assert.That(Loc.Has(notice, Language.Spanish), Is.True, "missing Spanish credits notice");
            Assert.That(Loc.Has(notice, Language.English), Is.True, "missing English credits notice");
        }

        [Test]
        public void PlayerSettings_UseVersion101()
        {
            Assert.That(PlayerSettings.bundleVersion, Is.EqualTo("1.0.1"));
        }

        [Test]
        public void ProjectSetup_KeepsVersion101()
        {
            string setup = ReadEditorSource("ProjectSetup.cs");
            var assignment = Regex.Match(setup, @"(?m)^[ \t]*PlayerSettings\.bundleVersion\s*=\s*""(?<version>[^""]+)""\s*;");
            Assert.That(assignment.Success, Is.True, "ProjectSetup must set PlayerSettings.bundleVersion");
            Assert.That(assignment.Groups["version"].Value, Is.EqualTo("1.0.1"));
        }

        private static string ReadEditorSource(string fileName)
        {
            return File.ReadAllText(Path.Combine(Application.dataPath, "SquashClash/Editor", fileName));
        }
    }
}
