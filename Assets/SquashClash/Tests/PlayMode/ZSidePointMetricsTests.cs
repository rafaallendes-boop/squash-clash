using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // «Puntos por lado», CA-11: the match metrics of the branch equal those recorded on the base commit 59301ae7, in the scenario of guard (e) of
    // ZPointSummaryTests. This file and ZSidePointOracle.cs use nothing of the feature, so the same source records the reference on the base:
    // with SC_SIDE_POINTS_RECORD_TO set to a file path the test writes the transcript there instead of comparing.
    public sealed class ZSidePointMetricsTests : ZDeviceFixture
    {
        private const string InstallId = "00000000-0000-4000-8000-000000000233";
        private const string PresetName = "Default";
        private const string PresetFileHash = "a181a729aaad5f8418eb883baaa177e3266d1327bf6e9fe6f3a95f42dd8cb8fa";
        private const string ReferencePath = "docs/validation/evidence/2026-12-15-puntos-por-lado/red/metrics-reference.txt";
        private const double ClockDerivedToleranceMs = 1e-6;
        private static readonly Regex ClockDerived =
            new Regex(@"(\\""(?:DeltaMs|OrderAgeMs|QuantizationErrorMsSigned)\\"":)([-+0-9.eE]+)");
        private bool booted, previousExtendedCardOn, previousLeftHand, filesTouched;
        private string installPath, activePath;
        private byte[] savedInstall, savedActive;
        private SideOracle oracle;

        [Serializable]
        private sealed class Metric
        {
            public string kind, payload, ts, installId, presetName, presetFileHash;
        }

        [Serializable]
        private sealed class MatchMetric
        {
            public string matchId;
        }

        [Serializable]
        private sealed class MenuMetric
        {
            public string screen, action;
        }

        [SetUp]
        public void FixTheStartingState()
        {
            previousExtendedCardOn = RallyHud.ExtendedCardOn;
            previousLeftHand = Handedness.Left;
            RallyHud.ExtendedCardOn = true;
            ZCareerPrefs.SaveAndClear();
            filesTouched = false;
            savedInstall = savedActive = null;
            installPath = Path.Combine(Application.persistentDataPath, "metrics", "install-id.txt");
            activePath = Path.Combine(Application.persistentDataPath, "presets", "last-active.txt");
            Assert.That(Directory.Exists(installPath), Is.False, "install-id.txt is not a folder");
            Assert.That(Directory.Exists(activePath), Is.False, "last-active.txt is not a folder");
            if (File.Exists(installPath)) savedInstall = File.ReadAllBytes(installPath);
            if (File.Exists(activePath)) savedActive = File.ReadAllBytes(activePath);
            filesTouched = true;
            Directory.CreateDirectory(Path.GetDirectoryName(installPath));
            File.WriteAllBytes(installPath, new UTF8Encoding(false).GetBytes(InstallId));
            File.Delete(activePath);
        }

        [OneTimeTearDown]
        public void RestorePrefs() => ZCareerPrefs.Restore();

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            oracle?.Dispose();
            oracle = null;
            RallyHud.ExtendedCardOn = previousExtendedCardOn;
            try
            {
                if (booted) { booted = false; yield return Shutdown(); }
            }
            finally
            {
                Handedness.Left = previousLeftHand;
                ZCareerPrefs.Restore();
                // After the app is gone: both files go back to what they were, byte for byte.
                if (filesTouched)
                {
                    filesTouched = false;
                    RestoreFile(installPath, savedInstall);
                    RestoreFile(activePath, savedActive);
                }
            }
        }

        private static void RestoreFile(string path, byte[] saved)
        {
            if (saved == null)
            {
                File.Delete(path);
                Assert.That(File.Exists(path), Is.False, Path.GetFileName(path) + " did not exist and does not exist now");
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, saved);
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(saved), Path.GetFileName(path) + " is restored byte for byte");
        }

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        [UnityTest]
        public IEnumerator CA11_TheMatchMetricsEqualTheBaseReference()
        {
            booted = true;
            yield return Boot(Phones[2], true);
            oracle = new SideOracle(app);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
            PlayerPrefs.SetInt(FirstRunFlow.RivalMatchesKey, 0);
            Handedness.Left = false;
            rally.SetNewServe(false);
            rally.Autopilot = true;
            rally.AutopilotTimingSigmaMs = 30;
            rally.Seed = 9;
            rally.StyleOverride = RivalStyleId.Fondista;
            Click("menu-settings");Click("settings-difficulty");Click("difficulty-level-medium");Click("difficulty-back");Click("settings-back");
            Click("menu-play");
            yield return Settle();
            Assert.That(rally.Match, Is.Not.Null, "the Demo match starts");
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 1500), Is.True, "the Demo match finishes");
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Settle();

            var transcript = MatchTranscript();
            Assert.That(oracle.Failures, Is.Empty, "independent recount: " + string.Join("\n", oracle.Failures));
            Assert.That(RallyHud.ExtendedCardOn, Is.True);
            Assert.That(oracle.Sided, Is.Positive, "scenario: the player wins at least one point with a side\n" + oracle.Report());
            AssertIdentity(transcript, "this run");
            TestContext.WriteLine(oracle.Report() + "; transcript lines " + transcript.Length);

            string recordTo = Environment.GetEnvironmentVariable("SC_SIDE_POINTS_RECORD_TO");
            if (!string.IsNullOrEmpty(recordTo))
            {
                File.WriteAllText(recordTo, string.Join("\n", transcript) + "\n", new UTF8Encoding(false));
                yield break;
            }

            // The branch run must really show the row, otherwise the comparison proves nothing about it.
            var row = root.Q("match-result-sides");
            Assert.That(Shown(row), Is.True, "match-result-sides is shown before comparing");
            Assert.That(row.Query<TextElement>().ToList().Any(e => Shown(e) && !string.IsNullOrEmpty(e.text)), Is.True, "match-result-sides has text before comparing");

            string file = Path.Combine(Application.dataPath, "..", ReferencePath);
            Assert.That(File.Exists(file), Is.True, "the reference recorded on the base is versioned at " + ReferencePath);
            var reference = File.ReadAllText(file).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            AssertIdentity(reference, "reference");
            Assert.That(transcript.Length, Is.EqualTo(reference.Length), "same number of metric lines");
            for (int i = 0; i < reference.Length; i++)
                Assert.That(SameMetricLine(reference[i], transcript[i]), Is.True, "metric line " + (i + 1) + " equals the base\nbase:   " + reference[i] + "\nbranch: " + transcript[i]);
        }

        private static void AssertIdentity(string[] lines, string what)
        {
            using (var sha = SHA256.Create())
            {
                var text = Resources.Load<TextAsset>("DefaultPreset").text;
                Assert.That(BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant(), Is.EqualTo(PresetFileHash), "hash of DefaultPreset.json");
            }
            for (int i = 0; i < lines.Length; i++)
            {
                var line = JsonUtility.FromJson<Metric>(lines[i]);
                Assert.That(line.installId, Is.EqualTo(InstallId), what + " line " + (i + 1) + " installId");
                Assert.That(line.presetName, Is.EqualTo(PresetName), what + " line " + (i + 1) + " presetName");
                Assert.That(line.presetFileHash, Is.EqualTo(PresetFileHash), what + " line " + (i + 1) + " presetFileHash");
            }
        }

        private static bool SameMetricLine(string baseline, string branch)
        {
            if (ClockDerived.Replace(baseline, "$1<derived>") != ClockDerived.Replace(branch, "$1<derived>")) return false;
            var expected = ClockDerived.Matches(baseline);
            var actual = ClockDerived.Matches(branch);
            return Enumerable.Range(0, expected.Count).All(i => Math.Abs(Number(actual[i]) - Number(expected[i])) <= ClockDerivedToleranceMs);
        }

        private static double Number(Match value) => double.Parse(value.Groups[2].Value, CultureInfo.InvariantCulture);

        // The normalization of ZPointSummaryTests.MatchTranscript, plus the fields that identify the build (label, and the git hash and number inside it).
        private string[] MatchTranscript()
        {
            var lines = File.ReadAllLines(app.Metrics.CurrentFilePath);
            var events = lines.Select(JsonUtility.FromJson<Metric>).ToArray();
            var first = Array.FindIndex(events, e => e.kind == "match-start");
            var last = Array.FindLastIndex(events, e => e.kind == "match-end");
            Assert.That(first, Is.GreaterThanOrEqualTo(0));
            Assert.That(last, Is.GreaterThan(first));
            Assert.That(events.Skip(first).Count(e => e.kind == "point-end"), Is.EqualTo(rally.PointsPlayed));
            Assert.That(events.Skip(last + 1).Any(e =>
            {
                if (e.kind != "menu") return false;
                var menu = JsonUtility.FromJson<MenuMetric>(e.payload);
                return menu.screen == "result" && menu.action == "open";
            }), Is.True, "the transcript includes the result-open event");
            var id = JsonUtility.FromJson<MatchMetric>(events[first].payload).matchId;
            return Enumerable.Range(first, lines.Length - first).Select(i =>
            {
                var line = lines[i].Replace(events[i].ts, "<timestamp>").Replace(id, "<matchId>");
                line = Regex.Replace(line,
                    @"(\\""(?:launchReal|frontReal|bounceReal|kInReal|kOutReal|targetReal|observedRealTime|[A-Za-z]*AtReal|[A-Za-z]*CostMs)\\"":)[-+0-9.eE]+",
                    "$1<wallClock>");
                line = Regex.Replace(line, @"(""build"":"")[^""\\]*("")", "$1<build>$2");
                line = Regex.Replace(line, @"(\\""(?:Build|BuildLabel|build|buildLabel|gitHash|buildNumber)\\"":\\"")[^""\\]*(\\"")", "$1<build>$2");
                return i == last ? Regex.Replace(line, @"(durationSeconds\\"":)[-+0-9.eE]+", "$1<duration>") : line;
            }).ToArray();
        }
    }
}
