using System;
using System.Collections.Generic;
using UnityEngine;

namespace SquashClash.Core.Court
{
    // Arena pass (12 dec): the game's name on the arena boards, drawn in code with round-ended strokes of even weight (a
    // geometric bold, in the spirit of the HUD's Rubik). The runtime font cannot be read back into a texture outside a UI,
    // so the few letters the name needs are drawn here: centre lines in em units (cap height 1), a stroke of radius Stroke.
    public static class ArenaLettering
    {
        public const string GameName = "SQUASH CLASH";
        private const float Stroke = 0.11f, Tracking = 0.08f, SpaceWidth = 0.34f, CapShare = 0.62f, MaxWidthShare = 0.9f;

        private sealed class Glyph { public float Width; public readonly List<Vector2[]> Lines = new List<Vector2[]>(); }
        private static Dictionary<char, Glyph> glyphs;

        public static bool Supports(char c) => c == ' ' || Glyphs.ContainsKey(c);

        // The pixel span [x0, x1) of each letter's own box (spaces have none), left to right.
        public static Vector2[] Cells(string text, int width, int height)
        {
            var cells = new List<Vector2>();
            Place(text, width, height, out float x0, out _, out float scale);
            float pen = 0;
            foreach (var c in text)
            {
                float w = c == ' ' ? SpaceWidth : Glyphs[c].Width;
                if (c != ' ') cells.Add(new Vector2(x0 + pen * scale, x0 + (pen + w) * scale));
                pen += w + Tracking;
            }
            return cells.ToArray();
        }

        // Coverage 0..1 of every pixel (row 0 at the bottom, like Texture2D), the text centred with margins; word holds, per
        // pixel, which word (0, 1, ...) the nearest stroke belongs to, so the view can colour the words apart.
        public static float[] Rasterize(string text, int width, int height, out byte[] word)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            foreach (var c in text) if (!Supports(c)) throw new ArgumentException("No arena glyph for '" + c + "'.", nameof(text));
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            Place(text, width, height, out float x0, out float y0, out float scale);
            // Every letter's strokes in pixels, with the word it belongs to and its horizontal reach.
            var strokes = new List<(Vector2[] line, int word, float left, float right)>();
            float pen = 0; int words = 0;
            foreach (var c in text)
            {
                if (c == ' ') { pen += SpaceWidth + Tracking; words++; continue; }
                var g = Glyphs[c];
                foreach (var line in g.Lines)
                {
                    var px = new Vector2[line.Length]; float left = float.MaxValue, right = float.MinValue;
                    for (int i = 0; i < line.Length; i++)
                    {
                        px[i] = new Vector2(x0 + (pen + line[i].x) * scale, y0 + line[i].y * scale);
                        left = Mathf.Min(left, px[i].x); right = Mathf.Max(right, px[i].x);
                    }
                    strokes.Add((px, words, left, right));
                }
                pen += g.Width + Tracking;
            }
            float radius = Stroke * scale;
            var coverage = new float[width * height]; word = new byte[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float best = float.MaxValue; int bestWord = 0;
                    foreach (var s in strokes)
                    {
                        if (p.x < s.left - best || p.x > s.right + best) continue;
                        for (int i = 0; i + 1 < s.line.Length; i++)
                        {
                            float dist = Distance(p, s.line[i], s.line[i + 1]);
                            if (dist < best) { best = dist; bestWord = s.word; }
                        }
                    }
                    coverage[y * width + x] = Mathf.Clamp01(radius - best + 0.5f);
                    word[y * width + x] = (byte)Mathf.Min(bestWord, 255);
                }
            return coverage;
        }

        private static void Place(string text, int width, int height, out float x0, out float y0, out float scale)
        {
            float em = 0;
            for (int i = 0; i < text.Length; i++) em += (text[i] == ' ' ? SpaceWidth : Glyphs[text[i]].Width) + (i + 1 < text.Length ? Tracking : 0);
            scale = height * CapShare;
            if (em * scale > width * MaxWidthShare) scale = width * MaxWidthShare / em;
            x0 = (width - em * scale) / 2; y0 = (height - scale) / 2;
        }

        private static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float len = Vector2.Dot(ab, ab);
            float t = len > 0 ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len) : 0;
            var q = a + ab * t; return (p - q).magnitude;
        }

        private static Dictionary<char, Glyph> Glyphs
        {
            get
            {
                if (glyphs != null) return glyphs;
                var g = new Dictionary<char, Glyph>();
                g['S'] = New(0.68f, Arc(0.34f, 0.695f, 0.23f, 0.195f, 15, 270), Arc(0.34f, 0.305f, 0.23f, 0.195f, 90, -165));
                g['Q'] = New(0.84f, Arc(0.42f, 0.5f, 0.31f, 0.39f, 0, 360), Line(0.50f, 0.30f, 0.74f, 0.11f));
                g['U'] = New(0.72f, Line(0.11f, 0.89f, 0.11f, 0.36f), Arc(0.36f, 0.36f, 0.25f, 0.25f, 180, 360), Line(0.61f, 0.36f, 0.61f, 0.89f));
                g['A'] = New(0.76f, new[] { new Vector2(0.11f, 0.11f), new Vector2(0.38f, 0.89f), new Vector2(0.65f, 0.11f) }, Line(0.20f, 0.36f, 0.56f, 0.36f));
                g['H'] = New(0.72f, Line(0.11f, 0.11f, 0.11f, 0.89f), Line(0.61f, 0.11f, 0.61f, 0.89f), Line(0.11f, 0.5f, 0.61f, 0.5f));
                g['C'] = New(0.74f, Arc(0.42f, 0.5f, 0.31f, 0.39f, 45, 315));
                g['L'] = New(0.60f, new[] { new Vector2(0.11f, 0.89f), new Vector2(0.11f, 0.11f), new Vector2(0.52f, 0.11f) });
                return glyphs = g;
            }
        }
        private static Glyph New(float width, params Vector2[][] lines) { var g = new Glyph { Width = width }; g.Lines.AddRange(lines); return g; }
        private static Vector2[] Line(float ax, float ay, float bx, float by) => new[] { new Vector2(ax, ay), new Vector2(bx, by) };
        // An elliptic arc from one angle to another in degrees (counter-clockwise when to > from), as a polyline.
        private static Vector2[] Arc(float cx, float cy, float rx, float ry, float from, float to)
        {
            const int steps = 28;
            var points = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float a = (from + (to - from) * i / steps) * Mathf.Deg2Rad;
                points[i] = new Vector2(cx + rx * Mathf.Cos(a), cy + ry * Mathf.Sin(a));
            }
            return points;
        }
    }
}
