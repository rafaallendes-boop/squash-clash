using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SquashClash.Core.Titan;
using UnityEngine;

namespace SquashClash.Core.Tests.Titan
{
    // Spec 2026-12-22-my-titan, criterion 9: the Titan is a layer of looks and progress. No match code may know about it.
    public sealed class TitanIsolationTests
    {
        private static string Root => Path.Combine(Application.dataPath, "SquashClash");

        private static string[] Sources(string folder)
        {
            var files = Directory.GetFiles(Path.Combine(Root, folder), "*.cs", SearchOption.AllDirectories);
            Assert.That(files, Is.Not.Empty, folder);
            return files;
        }

        [Test]
        public void NoSimulationFile_NamesTheTitan()
        {
            var files = new List<string>(Sources("Core").Select(f => f.Replace('\\', '/'))
                .Where(f => !f.Contains("/Core/Titan/") && !f.Contains("/Core/Localization/")));
            files.Add(Path.Combine(Root, "Runtime/Rally/RallyDirector.cs"));
            foreach (string folder in new[] { "Runtime/Shot", "Runtime/Physics", "Runtime/Ball" }) files.AddRange(Sources(folder));

            var named = files.Where(f => Regex.IsMatch(File.ReadAllText(f), @"\bTitan[A-Z]\w*")).ToArray();

            Assert.That(named, Is.Empty);
        }

        [Test]
        public void TheTitanRules_UseNoNetworkAndNoDeviceIdentifier()
        {
            foreach (string file in Sources("Core/Titan"))
                Assert.That(File.ReadAllText(file),
                    Does.Not.Contain("UnityEngine.Networking").And.Not.Contain("System.Net").And.Not.Contain("deviceUniqueIdentifier"), file);
        }

        [Test]
        public void TheLookCatalog_HasNothingThatCouldCarryAGameEffect()
        {
            var numbers = new[]
            {
                typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint),
                typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal)
            };
            const BindingFlags all = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            var type = typeof(TitanLookCatalog);
            var types = type.GetFields(all).Select(f => f.FieldType)
                .Concat(type.GetProperties(all).Select(p => p.PropertyType))
                .Concat(type.GetMethods(all).Select(m => m.ReturnType));

            Assert.That(types.Where(t => Array.IndexOf(numbers, t) >= 0), Is.Empty);
        }
    }
}
