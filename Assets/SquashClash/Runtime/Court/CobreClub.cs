using System.Collections.Generic;
using SquashClash.Core.Court;
using UnityEngine;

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

        private static Color32 Charcoal => CourtThemeSpike.Charcoal;
        private static Color32 Brass => CourtThemeSpike.Brass;
        private static Color32 Lamp => CourtThemeSpike.Lamp;
        private static Color32 Rgb(uint c) => CourtThemeSpike.Grade(new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255));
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

        private Mesh Finish(string name, bool hasCrowd = false)
        {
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
            Panel(new Vector3(-20, -.08f, -10), right * (d.Width + 40), forward * 34, Rgb(0x422c37), Rgb(0x0e1019));
            Panel(edge - forward * .18f - right * .18f, width + right * .36f, forward * .18f, Brass, Lamp);
            Panel(depth - up * .05f, width, forward * .23f, Rgb(0x695153), Charcoal);
            Panel(depth + forward * .24f - up * .05f, width, forward * .045f, Lamp, Brass);
            Panel(depth + forward * .285f - up * .05f, width, forward * .32f, Rgb(0x583337), Charcoal);
            Panel(depth + forward * .65f - up * .05f, width, forward * 3, Rgb(0x241e29), Rgb(0x111620));
            var banner = depth + forward * .36f - up * .04f;
            Face(banner, banner + width, banner + width + forward * .18f, banner + forward * .18f,
                Color.white, Color.white, Braid);
            for (int i = 0; i <= 8; i++)
                Panel(depth + right * (i * d.Width / 8) + forward * .65f - up * .04f,
                    right * .019f, forward * 3, Rgb(0x44313c), Charcoal);

            for (int side = -1; side <= 1; side += 2)
            {
                var foot = side < 0 ? Vector3.zero : width;
                var outside = right * side;
                Panel(edge + foot, outside * .18f, depth, Lamp, Brass);
                Panel(foot + depth, outside * .18f, edge, Rgb(0x251e29), Rgb(0x5b3b3b));
                Panel(foot + depth + outside * .06f + forward * .005f, outside * .035f, edge, Brass, Lamp);
                Panel(foot + outside * .18f, depth, edge, Charcoal, Rgb(0x352635));
                Panel(foot + outside * .22f - up * .05f, outside * .05f, depth + forward * 4, Brass, Rgb(0x573439));
                for (int i = 0; i < 8; i++)
                    Panel(foot + outside * .4f - up * .06f + forward * (i * 1.85f),
                        outside * 6, forward * .045f, Rgb(0x57414a), Charcoal);
            }

            // Gallery behind the head wall and short returns down both flanks.
            var random = new System.Random(6411); // Local sequence, never consumes simulation or Unity randomness.
            Gallery(edge + center - forward * .74f, right, -forward, 28, random);
            if (CourtThemeSpike.Bunting) Bunting(edge + center - forward * .74f, right, -forward, 28);
            Gallery(edge - right * .74f + forward * 2.6f, forward, -right, 8, random);
            Gallery(edge + width + right * .74f + forward * 2.6f, forward, right, 8, random);

            Lights(d, edge, center);

            // Last in the opaque draw, so the panorama shades only the remaining sky.
            var horizon = center + up * 2 - forward * 9;
            Face(horizon - right * 21, horizon + right * 21, horizon + right * 21 + up * 18,
                horizon - right * 21 + up * 18, Color.white, Color.white, Andes);
            return Finish("Cobre club", hasCrowd: true);
        }

        private void Lights(CourtDimensions d, Vector3 edge, Vector3 center)
        {
            var right = Vector3.right; var forward = Vector3.forward; var up = Vector3.up;
            var theme = CourtThemeSpike.Current;
            if (theme == SpikeCourt.Barrio)
            {
                // Two bare fluorescent tubes hung on rods, no towers.
                for (int k = 0; k < 2; k++)
                {
                    var mid = center + edge - forward * 3.8f + up * (2.9f + .55f * k);
                    Panel(mid - right * 2.9f, right * 5.8f, up * .16f, Charcoal, Rgb(0x6b7a70));
                    Panel(mid - right * 2.75f + forward * .02f + up * .045f, right * 5.5f, up * .07f, Lamp, Color.white);
                    for (int s = -1; s <= 1; s += 2)
                        Panel(mid + right * (s * 2.4f) - right * .015f, right * .03f, up * -1.2f, Charcoal, Charcoal);
                }
                return;
            }
            bool night = theme == SpikeCourt.Noche;
            for (int side = -1; side <= 1; side += 2)
            {
                var post = center + edge + right * (side * (night ? 5.6f : 4.6f)) - forward * 3.8f;
                float h = night ? 5.6f : 4f;
                Panel(post - right * .08f, right * .16f, up * h, Charcoal, Rgb(0x553037));
                float bw = night ? 2.4f : 1.6f; int cols = night ? 6 : 4, rowsN = night ? 3 : 2;
                var box = post + up * (h - .5f) - right * (bw * .5f) + forward * .04f;
                float bh = night ? 1.3f : .84f;
                Panel(box, right * bw, up * bh, Charcoal, night ? Rgb(0x2a3550) : Rgb(0x955034));
                float cell = night ? bw / cols : .37f, lampW = night ? cell - .08f : .29f;
                for (int i = 0; i < cols * rowsN; i++)
                {
                    var lamp = box + right * (.09f + cell * (i % cols)) + up * (.09f + .37f * (i / cols));
                    Panel(lamp + forward * .015f, right * lampW, up * .29f, Lamp, night ? Color.white : Rgb(0xfff4ce));
                }
            }
        }

        // Textless pennant strings over the crowd (night only).
        private void Bunting(Vector3 front, Vector3 across, Vector3 away, int seats)
        {
            var up = Vector3.up;
            var span = across * (.65f * seats);
            var start = front - span * .5f + up * 2.55f - away * .3f;
            uint[] flags = { 0xe0463c, 0xf2c230, 0x2fb4a6, 0xf4f4f0, 0x3a6ee0, 0xe8742a, 0xc23a9a };
            // One string only (flags every other span), kept inexpensive.
            int count = 60;
            for (int i = 0; i < count; i++)
            {
                float t0 = (i + .12f) / count, t1 = (i + .88f) / count, tm = (t0 + t1) * .5f;
                float Sag(float t) => -.5f * Mathf.Sin(Mathf.PI * Mathf.Repeat(t * 4f, 1f));
                var p0 = start + span * t0 + up * Sag(t0);
                var p1 = start + span * t1 + up * Sag(t1);
                var pm = start + span * tm + up * (Sag(tm) - .38f);
                uint f = flags[(i * 5 + i / 7) % flags.Length];
                var c = new Color32((byte)(f >> 16), (byte)(f >> 8), (byte)f, 255);
                Face(p0, p1, pm, pm, c, c, White);
            }
        }

        private void Gallery(Vector3 front, Vector3 across, Vector3 away, int seats, System.Random random)
        {
            var up = Vector3.up;
            const float spacing = .65f;
            var gaps = new System.Random(77);
            var span = across * (spacing * seats);
            var rail = front - span * .5f - away * .35f - up * .48f;
            Panel(rail, span, up * .65f, Charcoal, Rgb(0x613e39));
            Panel(rail + up * .17f, span, up * .035f, Brass, Lamp);
            for (int row = 0; row < CourtThemeSpike.Rows; row++)
            {
                var start = front - span * .5f + row * (away * .68f + up * .45f) - up * .32f;
                Panel(start - away * .18f, span, away * .68f, Rgb(0x362833), Charcoal);
                Panel(start + away * .5f, span, up * .45f, Charcoal, Rgb(0x402739));
                for (int i = 0; i < seats; i++)
                {
                    if (CourtThemeSpike.Aisles && i % 9 == 0) continue; // aisle
                    if (CourtThemeSpike.GapChance > 0 && gaps.NextDouble() < CourtThemeSpike.GapChance) continue;
                    float jitter = .11f * (float)random.NextDouble();
                    var position = start + across * ((i + .4f) * spacing + jitter) + up * jitter;
                    Spectator(position, across, -away, random);
                }
            }
        }

        private static uint[] Shirts => CourtThemeSpike.Shirts;
        private static readonly uint[] Skin = { 0x96573e, 0xc5805d, 0x844532, 0xc89678 };
        private static readonly uint[] Hair = { 0x211e26, 0x42282d, 0x342128, 0x774839 };

        // Chiselled busts facing inward. The accessory and the two arms use the
        // original optional faces, keeping the 16-triangle budget per spectator.
        private void Spectator(Vector3 seat, Vector3 axis, Vector3 inward, System.Random random)
        {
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
        public static Mesh Glass(CourtDimensions d)
        {
            var pane = new CobreClub();
            var clear = new Color32(255, 235, 215, 0);
            var glint = new Color32(255, 237, 219, 25);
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
                    new Color32(255, 236, 206, 17), clear);
                pane.Panel(edge + inward * .45f, inward * .04f, reflection, glint, clear);
            }
            if (CourtThemeSpike.Current == SpikeCourt.Noche)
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
