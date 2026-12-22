using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace SquashClash.Core.Tests.Circuit
{
    // Season circuit, criterion 15 (spec docs/superpowers/specs/2026-12-22-circuito-temporada.md): the circuit runs on the phone only,
    // so the App Store answer stays «Data Not Collected». Its sources use no network and no device identifier.
    public sealed class CircuitPrivacyTests
    {
        private static readonly string[] Forbidden =
        {
            "UnityWebRequest", "System.Net", "WWW", "HttpClient", "Socket", "deviceUniqueIdentifier", "SystemInfo", "http://", "https://",
            "Analytics", "advertisingIdentifier"
        };

        [Test]
        public void CircuitSources_UseNoNetworkAndNoDeviceIdentifier()
        {
            var sources = new List<string>(Directory.GetFiles(Path.Combine(Application.dataPath, "SquashClash/Core/Circuit"), "*.cs"));
            sources.Add(Path.Combine(Application.dataPath, "SquashClash/Runtime/Menu/CircuitProgress.cs"));
            sources.Add(Path.Combine(Application.dataPath, "SquashClash/Runtime/Menu/FirstRunFlow.Circuit.cs"));
            Assert.That(sources.Count, Is.GreaterThanOrEqualTo(6));
            var found = new List<string>();
            foreach (string path in sources)
            {
                string text = File.ReadAllText(path);
                foreach (string word in Forbidden)
                    if (text.Contains(word)) found.Add(Path.GetFileName(path) + ": " + word);
            }
            Assert.That(found, Is.Empty);
        }
    }
}
