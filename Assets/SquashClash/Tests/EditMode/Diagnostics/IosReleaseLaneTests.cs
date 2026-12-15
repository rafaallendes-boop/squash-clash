using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.EditorTools;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
namespace SquashClash.Core.Tests
{
    public sealed class IosReleaseLaneTests
    {
        private string directory;
        [SetUp] public void Setup(){directory=Path.Combine(Path.GetTempPath(),"squash-release-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);}
        [TearDown] public void Cleanup(){if(Directory.Exists(directory))Directory.Delete(directory,true);}
        [Test] public void ProductName_MatchesGameBrand()
        {
            Assert.That(PlayerSettings.productName, Is.EqualTo(GameBrand.Title));
        }
        [Test] public void IosIcon_IncludingMarketing1024_IsBoundToTheReleaseAsset()
        {
            var target=NamedBuildTarget.iOS;var kinds=PlayerSettings.GetSupportedIconKinds(target);
            var slots=kinds.SelectMany(k=>PlayerSettings.GetPlatformIcons(target,k)).ToArray();
            Assert.That(slots.Any(i=>i.width==1024&&i.height==1024),Is.True,"required marketing icon slot");
            foreach(var icon in slots)Assert.That(AssetDatabase.GetAssetPath(icon.GetTexture(0)),Is.EqualTo("Assets/SquashClash/Art/Release/icon-1024.png"),icon.width+"x"+icon.height);
        }
        [Test] public void LaunchScreen_IsBoundAtFullResolution_ForPhoneAndPad()
        {
            var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            foreach(string key in new[]{"iOSLaunchScreenPortrait","iOSLaunchScreeniPadImage"})
                Assert.That(AssetDatabase.GetAssetPath(settings.FindProperty(key).objectReferenceValue),Is.EqualTo("Assets/SquashClash/Art/Release/launch-screen.png"),key);
            Assert.That(settings.FindProperty("iOSLaunchScreenType").intValue,Is.EqualTo((int)iOSLaunchScreenType.ImageAndBackgroundRelative));
            Assert.That(settings.FindProperty("iOSLaunchScreeniPadType").intValue,Is.EqualTo((int)iOSLaunchScreenType.ImageAndBackgroundRelative));
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SquashClash/Art/Release/launch-screen.png");
            Assert.That(texture.height,Is.EqualTo(2796));
        }
        private void Git(string args)
        {
            var info=new ProcessStartInfo("git",args){WorkingDirectory=directory,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true};
            using(var process=Process.Start(info)){string output=process.StandardOutput.ReadToEnd(),error=process.StandardError.ReadToEnd();process.WaitForExit();Assert.That(process.ExitCode,Is.Zero,output+error);}
        }
        [Test] public void BuildNumber_GrowsWithCommitCount_WithoutEditingProjectSettings()
        {
            string previous=PlayerSettings.iOS.buildNumber;
            Git("init -q");Git("-c user.name=ReleaseFixture -c user.email=fixture@example.invalid commit --allow-empty -qm first");
            Assert.That(IosReleaseSettings.GetBuildNumber(directory),Is.EqualTo("1"));
            Git("-c user.name=ReleaseFixture -c user.email=fixture@example.invalid commit --allow-empty -qm second");
            Assert.That(IosReleaseSettings.GetBuildNumber(directory),Is.EqualTo("2"));Assert.That(PlayerSettings.iOS.buildNumber,Is.EqualTo(previous));
        }
        [TestCase("ITSAppUsesNonExemptEncryption",false,false)][TestCase("UIFileSharingEnabled",true,false)][TestCase("LSSupportsOpeningDocumentsInPlace",true,false)]
        [TestCase("ITSAppUsesNonExemptEncryption",false,true)][TestCase("UIFileSharingEnabled",false,true)][TestCase("LSSupportsOpeningDocumentsInPlace",false,true)]
        public void PlistPostprocess_SetsBooleanFlagsAndPreservesExistingData(string key,bool expected,bool distribution)
        {
            string path=Path.Combine(directory,"Info.plist");
            File.WriteAllText(path,"<?xml version=\"1.0\" encoding=\"UTF-8\"?><plist version=\"1.0\"><dict><key>CFBundleIdentifier</key><string>cl.test.squash</string><key>custom</key><string>keep</string></dict></plist>");
            IosReleaseSettings.UpdatePlist(directory,distribution);var root=XDocument.Load(path).Root.Element("dict");
            var entry=root.Elements("key").FirstOrDefault(e=>e.Value==key);Assert.That(entry,Is.Not.Null,"missing "+key);
            Assert.That(((XElement)entry.NextNode).Name.LocalName,Is.EqualTo(expected?"true":"false"));
            Assert.That(root.Elements("key").Single(e=>e.Value=="CFBundleIdentifier").NextNode.ToString(),Does.Contain("cl.test.squash"));
            Assert.That(root.Elements("key").Single(e=>e.Value=="custom").NextNode.ToString(),Does.Contain("keep"));
        }
        // TestFlight polish (Y1): only scripts/release-ios.sh marks its Unity export as the distribution archive; install builds keep file sharing.
        [Test] public void DistributionExport_IsOnlyMarkedByTheEnvironmentVariable()
        {
            var previous=Environment.GetEnvironmentVariable(IosReleaseSettings.DistributionEnvironmentVariable);
            try
            {
                Environment.SetEnvironmentVariable(IosReleaseSettings.DistributionEnvironmentVariable,null);Assert.That(IosReleaseSettings.IsDistributionExport(),Is.False);
                Environment.SetEnvironmentVariable(IosReleaseSettings.DistributionEnvironmentVariable,"1");Assert.That(IosReleaseSettings.IsDistributionExport(),Is.True);
            }
            finally{Environment.SetEnvironmentVariable(IosReleaseSettings.DistributionEnvironmentVariable,previous);}
        }
        [Test] public void ReleaseScript_MarksItsExport_AndTheInstallScriptsDoNot()
        {
            var root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            Assert.That(File.ReadAllText(Path.Combine(root,"scripts","release-ios.sh")),Does.Contain("export "+IosReleaseSettings.DistributionEnvironmentVariable+"=1"));
            foreach(var name in new[]{"build-ios.sh","install-ios.sh"})Assert.That(File.ReadAllText(Path.Combine(root,"scripts",name)),Does.Not.Contain(IosReleaseSettings.DistributionEnvironmentVariable),name);
        }
        // Game Center (#193, 15 Dec): the capability, the entitlement and the SQUASH_GAMECENTER define follow one condition, the distribution
        // archive of scripts/release-ios.sh (SC_RELEASE_ARCHIVE=1). Nothing else turns it on, not even the old SQUASH_GAMECENTER variable.
        [Test] public void GameCenterExport_FollowsOnlyTheDistributionArchiveVariable()
        {
            var archive=Environment.GetEnvironmentVariable(IosReleaseSettings.DistributionEnvironmentVariable);
            var legacy=Environment.GetEnvironmentVariable("SQUASH_GAMECENTER");
            try
            {
                Environment.SetEnvironmentVariable("SQUASH_GAMECENTER",null);
                Environment.SetEnvironmentVariable(IosReleaseSettings.DistributionEnvironmentVariable,"1");
                Assert.That(IosReleaseSettings.GameCenterExport,Is.True,"the distribution archive carries Game Center");
                Environment.SetEnvironmentVariable(IosReleaseSettings.DistributionEnvironmentVariable,null);
                Assert.That(IosReleaseSettings.GameCenterExport,Is.False,"an install build (build-ios.sh) does not");
                Environment.SetEnvironmentVariable("SQUASH_GAMECENTER","1");
                Assert.That(IosReleaseSettings.GameCenterExport,Is.False,"the old variable no longer switches anything");
            }
            finally
            {
                Environment.SetEnvironmentVariable(IosReleaseSettings.DistributionEnvironmentVariable,archive);
                Environment.SetEnvironmentVariable("SQUASH_GAMECENTER",legacy);
            }
        }
        // The scripts are not touched for Game Center: none of them mentions the define or the old variable.
        [Test] public void Scripts_DoNotMentionTheGameCenterSwitch()
        {
            var root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            foreach(var name in new[]{"release-ios.sh","build-ios.sh","install-ios.sh","check-release.sh"})
                Assert.That(File.ReadAllText(Path.Combine(root,"scripts",name)),Does.Not.Contain("SQUASH_GAMECENTER"),name);
        }
        // Every Social call (UnityEngine.Social, deprecated in 6000.3) lives inside the #if of GameCenterService, the one file that has them,
        // so no other build keeps a reference for the stripper to find. Comments do not count.
        [Test] public void SocialApi_IsOnlyUsedInsideTheGameCenterGuard()
        {
            var root=Path.GetFullPath(Path.Combine(Application.dataPath,"SquashClash"));
            foreach(var file in Directory.GetFiles(root,"*.cs",SearchOption.AllDirectories))
            {
                if(file.Contains(Path.DirectorySeparatorChar+"Tests"+Path.DirectorySeparatorChar))continue;
                bool service=Path.GetFileName(file)=="GameCenterService.cs";
                int depth=0;bool guarded=false;var lines=File.ReadAllLines(file);
                for(int i=0;i<lines.Length;i++)
                {
                    string line=lines[i].Trim();
                    if(line.StartsWith("#if "))
                    {
                        depth++;
                        if(depth==1&&line.Contains("SQUASH_GAMECENTER")&&!line.Contains("!SQUASH_GAMECENTER"))guarded=true;
                    }
                    else if(line.StartsWith("#else")||line.StartsWith("#elif")){if(depth==1)guarded=false;}
                    else if(line.StartsWith("#endif")){if(depth==1)guarded=false;depth--;}
                    if(line.StartsWith("//"))continue;
                    bool uses=System.Text.RegularExpressions.Regex.IsMatch(line,@"\bSocial\.|using\s+UnityEngine\.SocialPlatforms");
                    if(!uses)continue;
                    Assert.That(service&&guarded,Is.True,Path.GetFileName(file)+":"+(i+1)+" uses the Social API outside the SQUASH_GAMECENTER guard");
                }
            }
        }
        // English (spec 2026-12-11-ingles): Spanish is the development region and the bundle declares both languages.
        [Test] public void PlistPostprocess_DeclaresSpanishAndEnglish()
        {
            string path=Path.Combine(directory,"Info.plist");
            File.WriteAllText(path,"<?xml version=\"1.0\" encoding=\"UTF-8\"?><plist version=\"1.0\"><dict><key>CFBundleDevelopmentRegion</key><string>en</string><key>custom</key><string>keep</string></dict></plist>");
            IosReleaseSettings.UpdatePlist(directory);var root=XDocument.Load(path).Root.Element("dict");
            Assert.That(((XElement)root.Elements("key").Single(e=>e.Value=="CFBundleDevelopmentRegion").NextNode).Value,Is.EqualTo("es"));
            var languages=(XElement)root.Elements("key").Single(e=>e.Value=="CFBundleLocalizations").NextNode;
            Assert.That(languages.Name.LocalName,Is.EqualTo("array"));
            Assert.That(languages.Elements("string").Select(e=>e.Value).ToArray(),Is.EqualTo(new[]{"es","en"}));
            Assert.That(root.Elements("key").Single(e=>e.Value=="custom").NextNode.ToString(),Does.Contain("keep"));
        }
        // Review of #193 (item 4): AddGameCenter() lists gamekit as required; Game Center is optional here, so the postprocess takes it out
        // and keeps every other requirement and key.
        [Test] public void GameCenterExport_DoesNotRequireGameKit()
        {
            string path=Path.Combine(directory,"Info.plist");
            File.WriteAllText(path,"<?xml version=\"1.0\" encoding=\"UTF-8\"?><plist version=\"1.0\"><dict><key>UIRequiredDeviceCapabilities</key><array><string>arm64</string><string>gamekit</string></array><key>custom</key><string>keep</string></dict></plist>");
            IosReleaseSettings.RemoveGameKitRequirement(directory);var root=XDocument.Load(path).Root.Element("dict");
            var required=(XElement)root.Elements("key").Single(e=>e.Value=="UIRequiredDeviceCapabilities").NextNode;
            Assert.That(required.Elements("string").Select(e=>e.Value).ToArray(),Is.EqualTo(new[]{"arm64"}));
            Assert.That(root.Elements("key").Single(e=>e.Value=="custom").NextNode.ToString(),Does.Contain("keep"));
        }
    }
}
