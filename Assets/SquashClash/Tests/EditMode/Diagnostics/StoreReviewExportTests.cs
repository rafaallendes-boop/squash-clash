// Out of an editor switched to Android, which may not have the iOS module (UnityEditor.iOS.Xcode).
#if !UNITY_ANDROID
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using SquashClash.EditorTools;
using UnityEditor;
using UnityEditor.iOS.Xcode;

namespace SquashClash.Core.Tests
{
    public sealed class StoreReviewExportTests
    {
        private const string ProjectWithoutStoreKit = @"// !$*UTF8*$!
{
  archiveVersion = 1;
  classes = {};
  objectVersion = 56;
  objects = {
    000000000000000000000001 = {
      isa = PBXProject;
      buildConfigurationList = 000000000000000000000005;
      compatibilityVersion = ""Xcode 14.0"";
      mainGroup = 000000000000000000000002;
      projectDirPath = """";
      projectRoot = """";
      targets = (000000000000000000000003);
    };
    000000000000000000000002 = {isa = PBXGroup; children = (); sourceTree = ""<group>"";};
    000000000000000000000003 = {
      isa = PBXNativeTarget;
      name = UnityFramework;
      buildConfigurationList = 000000000000000000000005;
      buildPhases = (000000000000000000000004);
      buildRules = ();
      dependencies = ();
      productType = ""com.apple.product-type.framework"";
    };
    000000000000000000000004 = {
      isa = PBXFrameworksBuildPhase;
      buildActionMask = 2147483647;
      files = ();
      runOnlyForDeploymentPostprocessing = 0;
    };
    000000000000000000000005 = {
      isa = XCConfigurationList;
      buildConfigurations = (000000000000000000000006);
      defaultConfigurationIsVisible = 0;
      defaultConfigurationName = Release;
    };
    000000000000000000000006 = {isa = XCBuildConfiguration; buildSettings = {}; name = Release;};
  };
  rootObject = 000000000000000000000001;
}
";

        [Test]
        public void IosPostprocessLinksStoreKitToUnityFramework()
        {
            var export = Path.GetFullPath(Path.Combine("Temp", "store-review-export-" + Guid.NewGuid().ToString("N")));
            string projectPath = PBXProject.GetPBXProjectPath(export);
            Directory.CreateDirectory(Path.GetDirectoryName(projectPath));
            try
            {
                File.WriteAllText(projectPath, ProjectWithoutStoreKit);
                File.WriteAllText(Path.Combine(export, "Info.plist"), "<plist version=\"1.0\"><dict/></plist>");
                var postprocess = typeof(IosReleaseSettings).GetMethod("AfterBuild", BindingFlags.Static | BindingFlags.NonPublic);
                postprocess.Invoke(null, new object[] { BuildTarget.iOS, export });

                var project = new PBXProject();
                project.ReadFromFile(projectPath);
                Assert.That(project.ContainsFramework(project.GetUnityFrameworkTargetGuid(), "StoreKit.framework"),
                    Is.True, "the exported UnityFramework must link StoreKit for the native review request");
            }
            finally { Directory.Delete(export, true); }
        }
    }
}
#endif
