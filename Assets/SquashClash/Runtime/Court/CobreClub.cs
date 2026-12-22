using System.Collections.Generic;
using SquashClash.Core.Court;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("SquashClash.Runtime.Tests")]

namespace SquashClash.Runtime.Court
{
    // Built only when the court is built. The texture tiles share one atlas with
    // a white swatch for the vertex-painted architecture, spectators and chalk.
    internal sealed class CobreClub
    {
        public static readonly Rect Floor = Tile(0, 0, 512, 1024);
        public static readonly Rect Front = Tile(512, 0, 512, 416);
        public static readonly Rect Side = Tile(512, 416, 512, 256);
        public static readonly Rect Tin = Tile(512, 896, 512, 48);
        public static readonly Rect White = new Rect(960f / 1024, 984f / 1024, 0, 0);
        private static readonly Rect Andes = Tile(512, 672, 512, 224);
        private static readonly Rect Braid = Tile(512, 944, 384, 80);
        private static Rect Tile(int x, int y, int w, int h) =>
            new Rect((x + 8f) / 1024, (y + 8f) / 1024, (w - 16f) / 1024, (h - 16f) / 1024);

        private Color32 Charcoal => palette.Charcoal;
        private Color32 Brass => palette.Brass;
        private Color32 Lamp => palette.Lamp;
        private static Color32 Rgb(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        private readonly CourtPalette palette;
        private int spectators;
        public CobreClub() : this(CourtPalette.For(CourtThemeId.Cobre)) { }
        public CobreClub(CourtPalette palette) { this.palette = palette; }
        // Tests only: how many spectators a full build seats.
        internal int CountSpectators(CourtDimensions d) { spectators = 0; Build(d); return spectators; }
        // The Show Court's overhead gantry (spec 2026-12-21-show-court-trails-shadows): two rows of LED fixtures on a truss above the gallery
        // of the head wall. Centres in court space; empty on every other court. Tests and Lights() read the same layout.
        internal const float GantryRise = 4.4f, GantryDepth = 3.8f, GantryOverhang = 2.6f;
        private const int GantryColumns = 8;
        private static readonly Vector2 FixtureSize = new Vector2(.62f, .36f);
        internal List<Vector3> GantryLamps(CourtDimensions d)
        {
            var lamps = new List<Vector3>();
            if (palette.Lights != LightRig.Gantry) return lamps;
            float half = d.Width * .5f + GantryOverhang - 1.2f;
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < GantryColumns; i++)
                    lamps.Add(new Vector3(d.Width * .5f - half + i * (2 * half / (GantryColumns - 1)),
                        d.WallHeight + GantryRise + (row == 0 ? -.26f : .32f), -GantryDepth + .02f));
            return lamps;
        }
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color32> colors = new List<Color32>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<Vector4> crowd = new List<Vector4>();
        private readonly List<int> indices = new List<int>();

        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 bottom, Color32 top, Rect patch)
        {
            int n = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            colors.Add(bottom); colors.Add(bottom); colors.Add(top); colors.Add(top);
            uv.Add(patch.min); uv.Add(new Vector2(patch.xMax, patch.yMin));
            uv.Add(patch.max); uv.Add(new Vector2(patch.xMin, patch.yMax));
            crowd.Add(Vector4.zero); crowd.Add(Vector4.zero); crowd.Add(Vector4.zero); crowd.Add(Vector4.zero);
            indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
            indices.Add(n); indices.Add(n + 2); indices.Add(n + 3);
        }

        private void Panel(Vector3 origin, Vector3 span, Vector3 rise, Color32 bottom, Color32 top) =>
            Face(origin, origin + span, origin + span + rise, origin + rise, bottom, top, White);

        // Tests only: when on, Finish keeps a SHA-256 of what it is about to upload (the mesh is not readable afterwards).
        internal static bool RecordDigests;
        internal static readonly Dictionary<string, string> Digests = new Dictionary<string, string>();

        private string Digest(bool hasCrowd)
        {
            using (var stream = new System.IO.MemoryStream())
            using (var writer = new System.IO.BinaryWriter(stream))
            {
                foreach (var v in vertices) { writer.Write(v.x); writer.Write(v.y); writer.Write(v.z); }
                foreach (var c in colors) { writer.Write(c.r); writer.Write(c.g); writer.Write(c.b); writer.Write(c.a); }
                foreach (var t in uv) { writer.Write(t.x); writer.Write(t.y); }
                if (hasCrowd) foreach (var c in crowd) { writer.Write(c.x); writer.Write(c.y); writer.Write(c.z); writer.Write(c.w); }
                foreach (var i in indices) writer.Write(i);
                writer.Flush();
                using (var sha = System.Security.Cryptography.SHA256.Create())
                    return System.BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }

        private Mesh Finish(string name, bool hasCrowd = false)
        {
            if (RecordDigests) Digests[name] = Digest(hasCrowd);
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            if (hasCrowd) mesh.SetUVs(1, crowd);
            mesh.SetTriangles(indices, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        public Mesh Build(CourtDimensions d)
        {
            var right = Vector3.right;
            var forward = Vector3.forward;
            var up = Vector3.up;
            var edge = up * d.WallHeight;
            var width = right * d.Width;
            var depth = forward * d.Length;
            var center = width * .5f;

            // A waxed graphite deck. Sunk strips below the glazing and warm end grain
            // on the surround separate the playable wood from the viewing aisle.
            Panel(new Vector3(-20, -.08f, -10), right * (d.Width + 40), forward * 34, palette.DeckFar, palette.DeckNear);
            Panel(edge - forward * .18f - right * .18f, width + right * .36f, forward * .18f, Brass, Lamp);
            Panel(depth - up * .05f, width, forward * .23f, palette.SurroundA, Charcoal);
            Panel(depth + forward * .24f - up * .05f, width, forward * .045f, Lamp, Brass);
            Panel(depth + forward * .285f - up * .05f, width, forward * .32f, palette.SurroundB, Charcoal);
            Panel(depth + forward * .65f - up * .05f, width, forward * 3, palette.AisleTop, palette.AisleBottom);
            var banner = depth + forward * .36f - up * .04f;
            Face(banner, banner + width, banner + width + forward * .18f, banner + forward * .18f,
                Color.white, Color.white, Braid);
            for (int i = 0; i <= 8; i++)
                Panel(depth + right * (i * d.Width / 8) + forward * .65f - up * .04f,
                    right * .019f, forward * 3, palette.AisleLine, Charcoal);

            for (int side = -1; side <= 1; side += 2)
            {
                var foot = side < 0 ? Vector3.zero : width;
                var outside = right * side;
                Panel(edge + foot, outside * .18f, depth, Lamp, Brass);
                Panel(foot + depth, outside * .18f, edge, palette.FlankBottom, palette.FlankTop);
                Panel(foot + depth + outside * .06f + forward * .005f, outside * .035f, edge, Brass, Lamp);
                Panel(foot + outside * .18f, depth, edge, Charcoal, palette.FlankWall);
                Panel(foot + outside * .22f - up * .05f, outside * .05f, depth + forward * 4, Brass, palette.FlankSkirt);
                for (int i = 0; i < 8; i++)
                    Panel(foot + outside * .4f - up * .06f + forward * (i * 1.85f),
                        outside * 6, forward * .045f, palette.FlankStripe, Charcoal);
            }

            // Gallery behind the head wall and short returns down both flanks.
            var random = new System.Random(6411); // Local sequence, never consumes simulation or Unity randomness.
            Gallery(edge + center - forward * .74f, right, -forward, 28, random);
            if (palette.Pennants) Pennants(edge + center - forward * .74f, right, -forward, 28);
            Gallery(edge - right * .74f + forward * 2.6f, forward, -right, 8, random);
            Gallery(edge + width + right * .74f + forward * 2.6f, forward, right, 8, random);

            Lights(d, edge, center);

            // Last in the opaque draw, so the panorama shades only the remaining sky.
            var horizon = center + up * 2 - forward * 9;
            Face(horizon - right * 21, horizon + right * 21, horizon + right * 21 + up * 18,
                horizon - right * 21 + up * 18, Color.white, Color.white, Andes);
            return Finish("Cobre club", hasCrowd: true);
        }

        // The panorama's size as Build places it (kept beside it: Build's output is pinned bit by bit), and what Backdrop adds around it.
        private const float HorizonHalf = 21, HorizonBase = 2, HorizonHeight = 18, HorizonZ = 9;
        private const float Wing = 6, SkyShare = .3f, SkyBand = HorizonHeight * SkyShare, ZenithShade = .55f;
        private const int SkyBands = 4;

        // What the clip's low 9:16 camera sees above, beside and below the panorama (ClipBackdrop): more sky, wings and a terrace wall down to
        // the deck. All of it stays behind z -8, where the shader lights the venue's sky.
        public Mesh Backdrop(CourtDimensions d)
        {
            var right = Vector3.right; var forward = Vector3.forward; var up = Vector3.up;
            var center = right * (d.Width * .5f);
            var horizon = center - forward * HorizonZ;
            float top = HorizonBase + HorizonHeight, skyHeight = SkyBand * SkyBands;
            float wingU = Andes.width * (Wing / (2 * HorizonHalf));

            // One strip of the panorama's width plus its wings, between heights y0 and y1, showing v0 to v1 of the tile.
            void Strip(float y0, float y1, float v0, float v1, Color32 bottom, Color32 tint, bool middle)
            {
                void Piece(float x0, float x1, float u0, float u1) =>
                    Face(horizon + right * x0 + up * y0, horizon + right * x1 + up * y0, horizon + right * x1 + up * y1,
                        horizon + right * x0 + up * y1, bottom, tint, new Rect(u0, v0, u1 - u0, v1 - v0));
                if (middle) Piece(-HorizonHalf, HorizonHalf, Andes.xMin, Andes.xMax);
                // The wings mirror the tile from its edge, so the seam is continuous.
                Piece(-HorizonHalf - Wing, -HorizonHalf, Andes.xMin + wingU, Andes.xMin);
                Piece(HorizonHalf, HorizonHalf + Wing, Andes.xMax, Andes.xMax - wingU);
            }

            Strip(HorizonBase, top, Andes.yMin, Andes.yMax, Color.white, Color.white, false);
            // The top of the tile, flipped on every other band, darkening to a deeper zenith.
            float low = Andes.yMax - Andes.height * SkyShare;
            Color32 Shade(int band) => Color.Lerp(Color.white, new Color(ZenithShade, ZenithShade, ZenithShade, 1), band * SkyBand / skyHeight);
            for (int i = 0; i < SkyBands; i++)
                Strip(top + i * SkyBand, top + (i + 1) * SkyBand, i % 2 == 0 ? Andes.yMax : low, i % 2 == 0 ? low : Andes.yMax,
                    Shade(i), Shade(i + 1), true);

            // The terrace wall between the deck and the panorama's base, in the gallery rail's language.
            const float foot = -.08f, head = HorizonBase + .02f, post = .08f, spacing = 1.5f;
            float half = HorizonHalf + Wing;
            var wall = horizon + forward * .02f - right * half + up * foot;
            var span = right * (2 * half);
            Panel(wall, span, up * (head - foot), Charcoal, palette.RailTop);
            for (int i = 0; i * spacing <= 2 * half; i++)
                Panel(wall + right * (i * spacing - post * .5f) + forward * .005f, right * post, up * (head - foot), Charcoal, palette.PostTop);
            Panel(wall + up * (head - foot - .09f) + forward * .01f, span, up * .09f, Brass, Lamp);
            Panel(wall + forward * .01f, span, up * .05f, palette.FlankSkirt, palette.FlankSkirt);
            return Finish("Clip backdrop", hasCrowd: true);
        }

        private void Lights(CourtDimensions d, Vector3 edge, Vector3 center)
        {
            var right = Vector3.right; var forward = Vector3.forward; var up = Vector3.up;
            if (palette.Lights == LightRig.Gantry)
            {
                GantryRig(d, edge, center);
                return;
            }
            if (palette.Lights == LightRig.Tubes)
            {
                // Bare fluorescent tubes on rods. The frame is a visible steel truss with two columns, so nothing floats in the sky.
                TubeRig(center, edge);
                return;
            }
            bool tall = palette.Lights == LightRig.TallTowers;
            for (int side = -1; side <= 1; side += 2)
            {
                var post = center + edge + right * (side * (tall ? 5.6f : 4.6f)) - forward * 3.8f;
                float h = tall ? 5.6f : 4f;
                Panel(post - right * .08f, right * .16f, up * h, Charcoal, palette.PostTop);
                float bw = tall ? 2.4f : 1.6f; int cols = tall ? 6 : 4, rows = tall ? 3 : 2;
                var box = post + up * (h - .5f) - right * (bw * .5f) + forward * .04f;
                float bh = tall ? 1.3f : .84f;
                Panel(box, right * bw, up * bh, Charcoal, palette.BoxTop);
                float cell = tall ? bw / cols : .37f, lampW = tall ? cell - .08f : .29f;
                for (int i = 0; i < cols * rows; i++)
                {
                    var lamp = box + right * (.09f + cell * (i % cols)) + up * (.09f + .37f * (i / cols));
                    Panel(lamp + forward * .015f, right * lampW, up * .29f, Lamp, palette.LampTop);
                }
            }
        }

        // A black truss across the head wall, carried by a column at each end, with two rows of LED fixtures facing the court.
        private void GantryRig(CourtDimensions d, Vector3 edge, Vector3 center)
        {
            var right = Vector3.right; var forward = Vector3.forward; var up = Vector3.up;
            var mid = center + edge - forward * GantryDepth;
            float half = d.Width * .5f + GantryOverhang;
            for (int side = -1; side <= 1; side += 2)
                Panel(mid + right * (side * (half - .12f)) - right * .09f, right * .18f, up * (GantryRise + .86f), Charcoal, palette.PostTop);
            Panel(mid + up * (GantryRise - .58f) - right * half, right * half * 2, up * .12f, Charcoal, palette.TubeHousing);
            Panel(mid + up * (GantryRise + .62f) - right * half, right * half * 2, up * .12f, Charcoal, palette.TubeHousing);
            for (int i = 0; i < 18; i++)
            {
                var foot = mid + up * (GantryRise - .46f) - right * half + right * (i * half * 2 / 18f);
                Panel(foot + forward * .01f, right * .04f, up * 1.08f + right * (half * 2 / 18f), Charcoal, Charcoal);
            }
            foreach (var lamp in GantryLamps(d))
            {
                var origin = lamp - right * (FixtureSize.x * .5f) - up * (FixtureSize.y * .5f);
                Panel(origin - right * .05f - up * .05f + forward * .005f, right * (FixtureSize.x + .1f), up * (FixtureSize.y + .1f), Charcoal, palette.BoxTop);
                Panel(origin + forward * .015f, right * FixtureSize.x, up * FixtureSize.y, Lamp, palette.LampTop);
            }
        }

        // Two bare fluorescent tubes hung from a steel beam on two columns, so the lights have a visible frame and do not float in the sky.
        private void TubeRig(Vector3 center, Vector3 edge)
        {
            var right = Vector3.right; var forward = Vector3.forward; var up = Vector3.up;
            var mid = center + edge - forward * 3.8f;
            const float beamY = 4f;
            for (int side = -1; side <= 1; side += 2)
                Panel(mid + right * (side * 3.3f) - right * .07f, right * .14f, up * (beamY + .16f), Charcoal, palette.TubeHousing);
            Panel(mid + up * beamY - right * 3.4f, right * 6.8f, up * .16f, Charcoal, palette.TubeHousing);
            for (int k = 0; k < 2; k++)
            {
                float y = 2.9f + .55f * k;
                var m = mid + up * y;
                Panel(m - right * 2.9f, right * 5.8f, up * .16f, Charcoal, palette.TubeHousing);
                Panel(m - right * 2.75f + forward * .02f + up * .045f, right * 5.5f, up * .07f, Lamp, Color.white);
                for (int side = -1; side <= 1; side += 2)
                    Panel(m + up * .16f + right * (side * 2.4f) - right * .015f, right * .03f, up * (beamY - y - .16f), Charcoal, Charcoal);
            }
        }

        // Textless pennant strings over the crowd (night only).
        private void Pennants(Vector3 front, Vector3 across, Vector3 away, int seats)
        {
            var up = Vector3.up;
            var span = across * (.65f * seats);
            var start = front - span * .5f + up * 2.55f - away * .3f;
            uint[] flags = { 0xe0463c, 0xf2c230, 0x2fb4a6, 0xf4f4f0, 0x3a6ee0, 0xe8742a, 0xc23a9a };
            int count = 60;
            for (int i = 0; i < count; i++)
            {
                float t0 = (i + .12f) / count, t1 = (i + .88f) / count, tm = (t0 + t1) * .5f;
                float Sag(float t) => -.5f * Mathf.Sin(Mathf.PI * Mathf.Repeat(t * 4f, 1f));
                var p0 = start + span * t0 + up * Sag(t0);
                var p1 = start + span * t1 + up * Sag(t1);
                var pm = start + span * tm + up * (Sag(tm) - .38f);
                var c = Rgb(flags[(i * 5 + i / 7) % flags.Length]);
                Face(p0, p1, pm, pm, c, c, White);
            }
        }

        private void Gallery(Vector3 front, Vector3 across, Vector3 away, int seats, System.Random random)
        {
            var up = Vector3.up;
            const float spacing = .65f;
            var span = across * (spacing * seats);
            var rail = front - span * .5f - away * .35f - up * .48f;
            Panel(rail, span, up * .65f, Charcoal, palette.RailTop);
            Panel(rail + up * .17f, span, up * .035f, Brass, Lamp);
            var gaps = new System.Random(77); // Its own sequence: Cobre has no gaps and never touches it.
            for (int row = 0; row < palette.Rows; row++)
            {
                var start = front - span * .5f + row * (away * .68f + up * .45f) - up * .32f;
                Panel(start - away * .18f, span, away * .68f, palette.Tread, Charcoal);
                Panel(start + away * .5f, span, up * .45f, Charcoal, palette.Riser);
                for (int i = 0; i < seats; i++)
                {
                    if (palette.AisleEvery > 0 && i % palette.AisleEvery == 0) continue; // aisle
                    if (palette.GapChance > 0 && gaps.NextDouble() < palette.GapChance) continue; // empty seat
                    float jitter = .11f * (float)random.NextDouble();
                    var position = start + across * ((i + .4f) * spacing + jitter) + up * jitter;
                    Spectator(position, across, -away, random);
                }
            }
        }

        private uint[] Shirts => palette.Shirts;
        private uint[] Skin => palette.Skin;
        private uint[] Hair => palette.Hair;

        // Chiselled busts facing inward. The accessory and the two arms use the
        // original optional faces, keeping the 16-triangle budget per spectator.
        private void Spectator(Vector3 seat, Vector3 axis, Vector3 inward, System.Random random)
        {
            spectators++;
            int firstVertex = vertices.Count;
            Color32 shirt = Rgb(Shirts[random.Next(Shirts.Length)]);
            Color32 skin = Rgb(Skin[random.Next(Skin.Length)]);
            Color32 hair = Rgb(Hair[random.Next(Hair.Length)]);
            float size = (float)random.NextDouble(), posture = (float)random.NextDouble();
            float scale = .89f + .18f * size, w = .18f + .055f * posture;
            float lean = (size - .5f) * .15f;
            float phase = .001f + .998f * Mathf.Repeat(size * 1.73f + posture * 2.11f, 1f);
            Vector3 P(float x, float y) => seat + (axis * (x + y * lean) + Vector3.up * y) * scale;
            Face(P(-.17f, .08f), P(.17f, .08f), P(w, .52f), P(-w, .52f), Charcoal, shirt, White);
            Face(P(-w, .52f), P(w, .52f), P(.10f, .59f), P(-.10f, .59f), shirt, shirt, White);
            Face(P(-.07f, .59f), P(.07f, .59f), P(.137f, .71f), P(-.137f, .71f), hair, skin, White);
            Face(P(-.137f, .71f), P(.137f, .71f), P(.125f, .82f), P(-.125f, .82f), skin, skin, White);
            Face(P(-.125f, .82f), P(.125f, .82f), P(.09f, .91f), P(-.09f, .91f), hair, hair, White);
            if (random.Next(4) == 0)
            {
                Vector3 trim = inward * .006f;
                if (posture < .34f)
                    Face(P(-.139f, .79f) + trim, P(.17f, .79f) + trim, P(.11f, .88f) + trim, P(-.124f, .88f) + trim, shirt, shirt, White);
                else if (posture < .67f)
                    Face(P(-.109f, .747f) + trim, P(.109f, .747f) + trim, P(.11f, .78f) + trim, P(-.11f, .78f) + trim, Charcoal, hair, White);
                else
                    Face(P(-.085f, .55f) + trim, P(.11f, .55f) + trim, P(.07f, .63f) + trim, P(-.08f, .63f) + trim, Brass, shirt, White);
            }

            int firstArm = vertices.Count;
            int firstSide = 1;
            if (random.Next(3) == 0)
            {
                firstSide = random.Next(2) == 0 ? 1 : -1;
                Vector3 trim = inward * .01f;
                for (int i = 0; i < 2; i++)
                {
                    int side = i == 0 ? firstSide : -firstSide;
                    float handY = .32f + (i == 0 ? .09f * posture : .06f * size);
                    Face(P(side * .14f, .46f) + trim, P(side * .23f, .39f) + trim,
                        P(side * .24f, handY) + trim, P(side * .17f, handY - .04f) + trim,
                        shirt, skin, White);
                }
            }

            // Signed phase also selects the horizontal axis. The other three
            // channels are body height, signed hand weight and arm lift.
            float signedPhase = axis.x > .5f ? phase : -phase;
            for (int i = firstVertex; i < vertices.Count; i++)
            {
                float body = Mathf.Clamp01((vertices[i].y - seat.y) / (.62f * scale));
                int armVertex = i - firstArm;
                bool hand = armVertex >= 0 && armVertex % 4 >= 2;
                float side = armVertex < 4 ? firstSide : -firstSide;
                crowd[i] = new Vector4(signedPhase, body, hand ? side : 0, hand ? 1 : 0);
            }
        }

        // Transparent only along the edges, below the back line and in two pairs
        // of diagonal reflections. The open centre never washes out the timing aids.
        public static Mesh Glass(CourtDimensions d, CourtPalette palette)
        {
            var pane = new CobreClub(palette);
            var clear = palette.GlassClear;
            var glint = palette.GlassGlint;
            var z = Vector3.forward * d.Length;
            pane.Panel(z, Vector3.right * d.Width, Vector3.up * .62f, glint, clear);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 edge = sign < 0 ? z + Vector3.right * d.Width : z;
                Vector3 inward = Vector3.right * sign;
                pane.Panel(edge, Vector3.up * d.WallHeight, inward * .24f, glint, clear);
                pane.Panel(edge + inward * .57f, Vector3.right * .013f, Vector3.up * d.BackOutLower, glint, clear);
                var reflection = Vector3.up * 2.8f + inward * .7f;
                pane.Panel(edge + inward * .16f, inward * .20f, reflection,
                    palette.GlassReflection, clear);
                pane.Panel(edge + inward * .45f, inward * .04f, reflection, glint, clear);
            }
            if (palette.Halo && palette.Lights == LightRig.Gantry)
            {
                // A glow along the whole gantry and a small one on every fixture (same transparent draw as the glass).
                var glow = new Color32(210, 230, 255, 0);
                void Halo(Vector3 mid, float hw, float hh, byte alpha)
                {
                    var peak = new Color32(glow.r, glow.g, glow.b, alpha);
                    pane.Panel(mid - Vector3.right * hw - Vector3.up * hh, Vector3.right * hw * 2, Vector3.up * hh, glow, peak);
                    pane.Panel(mid - Vector3.right * hw, Vector3.right * hw * 2, Vector3.up * hh, peak, glow);
                }
                var band = new Vector3(d.Width * .5f, d.WallHeight + GantryRise + .03f, -GantryDepth + .1f);
                Halo(band, d.Width * .5f + GantryOverhang + 1.4f, 1.7f, 16);
                foreach (var lamp in pane.GantryLamps(d)) Halo(lamp + Vector3.forward * .08f, .72f, .46f, 34);
            }
            else if (palette.Halo)
            {
                // Soft halos around the cold floodlights (same transparent draw as the glass).
                var ctr = Vector3.right * (d.Width * .5f) + Vector3.up * d.WallHeight - Vector3.forward * 3.8f;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var mid = ctr + Vector3.right * (sign * 5.6f) + Vector3.up * 5.65f + Vector3.forward * .1f;
                    foreach (var (hw, hh, a) in new[] { (3.4f, 2.6f, 18), (1.9f, 1.5f, 44) })
                    {
                        var clr = new Color32(210, 230, 255, 0);
                        var peak = new Color32(210, 230, 255, (byte)a);
                        pane.Panel(mid - Vector3.right * hw - Vector3.up * hh, Vector3.right * hw * 2, Vector3.up * hh, clr, peak);
                        pane.Panel(mid - Vector3.right * hw, Vector3.right * hw * 2, Vector3.up * hh, peak, clr);
                    }
                }
            }
            return pane.Finish("Cobre glass");
        }
    }
}
