using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using SquashClash.EditorTools;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace SquashClash.Core.Tests
{
    public class PlayerSelectionCatalogTests
    {
        private const string CatalogPath = "Assets/SquashClash/Editor/PlayerSelection/Players.v1.json";

        [Test]
        public void EditableRosterIsAvailableOutsideTheProductionResources()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(CatalogPath);
            Assert.That(asset, Is.Not.Null, "The isolated player selector needs its editable V1 roster.");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void IosBuildRegistersTheCatalogOnlyForDev(bool dev)
        {
            var options = new BuildPlayerOptions
            {
                target = BuildTarget.iOS,
                extraScriptingDefines = dev ? new[] { "SQUASH_DEV" } : Array.Empty<string>()
            };
            // The Editor creates this context during player builds and exposes its asset list internally.
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(BuildPlayerContext);
            var active = type.GetProperty("ActiveInstance", BindingFlags.Static | BindingFlags.NonPublic);
            var previous = active.GetValue(null);
            try
            {
                var context = (BuildPlayerContext)type.GetConstructor(instance, null,
                    new[] { typeof(BuildPlayerOptions) }, null).Invoke(new object[] { options });
                foreach (var processor in TypeCache.GetTypesDerivedFrom<BuildPlayerProcessor>()
                    .Where(candidate => candidate.Assembly == typeof(BuildScript).Assembly && !candidate.IsAbstract))
                    ((BuildPlayerProcessor)Activator.CreateInstance(processor, nonPublic: true)).PrepareForBuild(context);

                var assets = (IEnumerable)type.GetProperty("StreamingAssets", instance).GetValue(context);
                var catalog = assets.Cast<ITuple>()
                    .Where(entry => entry[0].ToString() == "Players.v1.json")
                    .Select(entry => entry[1].ToString());
                Assert.That(catalog, Is.EqualTo(dev ? new[] { Path.GetFullPath(CatalogPath) } : Array.Empty<string>()),
                    "The player build must stage the editable roster at the streaming-assets root only in DEV.");
            }
            finally
            {
                active.SetValue(null, previous);
            }
        }
    }
}
