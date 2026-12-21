using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace SquashClash.Core.Tests
{
    // SP-97 fix 2 (Codex r2 on PR #266, blocker 1). The capture assembly (SquashClash.Capture) is a test assembly that any platform may
    // build, but its seams into the runtime exist only in the editor: the runtime's internals are opened to it only under UNITY_EDITOR (so
    // the attribute never reaches a Player's metadata), and every capture source that touches an editor-only member compiles only there
    // (so a Player built with its tests still compiles).
    public sealed class CaptureSeamsStayInTheEditorTests
    {
        private static readonly string[] EditorOnlyMembers =
            { "MetricsDirectoryOverride", "OpenAtBootOverride", "SafeAreaLayout.Simulation" };

        private static string Runtime => Path.Combine(Application.dataPath, "SquashClash/Runtime");
        private static string Capture => Path.Combine(Application.dataPath, "SquashClash/Tests/Capture");

        // The lines of a source that contain `needle` and are not compiled under UNITY_EDITOR alone: outside every #if UNITY_EDITOR, or
        // in its #else branch. A plain stack of the conditions that hold at each line; enough for the flat guards these sources use.
        private static List<string> Unguarded(string path, string needle)
        {
            var found = new List<string>();
            var stack = new List<bool>(); // true: this level holds only in the editor
            var lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("#if ")) { stack.Add(line == "#if UNITY_EDITOR"); continue; }
                if (line.StartsWith("#elif") || line.StartsWith("#else")) { if (stack.Count > 0) stack[stack.Count - 1] = false; continue; }
                if (line.StartsWith("#endif")) { if (stack.Count > 0) stack.RemoveAt(stack.Count - 1); continue; }
                if (lines[i].Contains(needle) && !stack.Contains(true))
                    found.Add(Path.GetFileName(path) + ":" + (i + 1) + ": " + line);
            }
            return found;
        }

        [Test]
        public void RuntimeInternals_OpenToTheCaptureAssembly_OnlyInTheEditor()
        {
            var opened = new List<string>();
            var unguarded = new List<string>();
            foreach (var path in Directory.GetFiles(Runtime, "*.cs", SearchOption.AllDirectories))
            {
                if (!File.ReadAllText(path).Contains("InternalsVisibleTo(\"SquashClash.Capture\")")) continue;
                opened.Add(Path.GetFileName(path));
                unguarded.AddRange(Unguarded(path, "InternalsVisibleTo(\"SquashClash.Capture\")"));
            }
            Assert.That(opened, Is.Not.Empty, "the capture harness still reaches the runtime's editor-only seams");
            Assert.That(unguarded, Is.Empty, "InternalsVisibleTo(\"SquashClash.Capture\") outside UNITY_EDITOR: " + string.Join("; ", unguarded));
        }

        [Test]
        public void CaptureSources_UseEditorOnlyMembers_OnlyInTheEditor()
        {
            var users = new List<string>();
            var unguarded = new List<string>();
            foreach (var path in Directory.GetFiles(Capture, "*.cs", SearchOption.AllDirectories))
                foreach (var member in EditorOnlyMembers)
                {
                    if (!File.ReadAllText(path).Contains(member)) continue;
                    users.Add(Path.GetFileName(path) + " " + member);
                    unguarded.AddRange(Unguarded(path, member));
                }
            Assert.That(users, Is.Not.Empty, "a capture still uses the editor-only seams");
            Assert.That(unguarded, Is.Empty, "editor-only members used outside UNITY_EDITOR: " + string.Join("; ", unguarded));
        }
    }
}
