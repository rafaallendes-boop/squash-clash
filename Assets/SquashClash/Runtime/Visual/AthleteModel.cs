using System.Collections.Generic;
using SquashClash.Core.Players;
using UnityEngine;
using Palette = SquashClash.Runtime.Visual.CharacterView.Palette;

namespace SquashClash.Runtime.Visual
{
    // Cobre. The whole costume, hair and face are vertex-coloured surfaces on the existing
    // rigid pieces. Generate only at selection time. The live model and replay share meshes.
    // SP-97 (spec 2026-12-21-stylized-3d-player): the same pieces, sculpted into an athlete. A smaller head, a torso with
    // shoulder caps, a chest ahead of the back and a V to the waist, round limbs with muscle over each joint, and court shoes
    // with a contrast outsole. Limbs stay surfaces of revolution: the IK sets each bone's roll arbitrarily.
    internal sealed class AthleteModel
    {
        internal const string AllRound = PlayerCatalog.ReferenceId, Retriever = PlayerCatalog.RetrieverId,
            Finisher = PlayerCatalog.FinisherId, Tactician = PlayerCatalog.TacticianId;
        private static Color Dye(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        private static readonly Color Cream = Dye(0xfff3d8), Ink = Dye(0x201e2b), Brass = Dye(0xffb657), Goggle = Dye(0x211c26);
        public static string KnownId(string id) => id == Retriever || id == Finisher || id == Tactician ? id : AllRound;

        public static Palette Kit(string id, bool away = false)
        {
            int shirt, shorts, hair, skin;
            switch (id)
            {
                case Retriever: shirt = 0xf59f25; shorts = 0x512239; hair = 0x321d27; skin = 0x9a5238; break;
                case Finisher: shirt = 0xfb462d; shorts = 0x292237; hair = 0x352123; skin = 0xc3734e; break;
                case Tactician: shirt = 0x8b54d9; shorts = 0x35204b; hair = 0x752b2d; skin = 0xffbb8b; break;
                default: shirt = 0x009885; shorts = 0x113440; hair = 0x201c2b; skin = 0xdf8652; break;
            }
            return new Palette
            {
                Shirt = away ? Cream : Dye(shirt), Accent = away ? Dye(shirt) : Cream, Shorts = Dye(shorts),
                Hair = Dye(hair), Skin = Dye(skin), Shoes = away ? Ink : Cream, Socks = away ? Ink : Cream
            };
        }

        private readonly AthleteLook look;
        private readonly Palette kit;
        private readonly List<Vector3> vertices = new List<Vector3>(1400);
        private readonly List<Vector3> normals = new List<Vector3>(1400);
        private readonly List<Color32> colours = new List<Color32>(1400);
        private readonly List<int> triangles = new List<int>(5400);
        private readonly float breadth;

        public AthleteModel(AthleteLook look)
        {
            this.look = look;
            kit = look.Kit;
            breadth = look.Build == AthleteBuild.Strong ? 1.16f : look.Build == AthleteBuild.Slim ? .87f :
                look.Build == AthleteBuild.Lean ? .92f : 1;
        }

        // The runner's and the attacker's shirts have no sleeves.
        private bool Tank => look.Cut == AthleteCut.Runner || look.Cut == AthleteCut.Attack;

        // Closed rings, joined from bottom to top. Restart at a shared edge for a sharp colour change.
        private void Vertex(Vector3 p, Vector3 n, Color c)
        {
            vertices.Add(p);
            normals.Add(n.normalized);
            colours.Add(c);
        }

        private void Join(int count)
        {
            int start = vertices.Count - 2 * count;
            for (int i = 0; i < count; i++)
            {
                int a = start + i, b = start + (i + 1) % count;
                triangles.Add(a); triangles.Add(a + count); triangles.Add(b);
                triangles.Add(b); triangles.Add(a + count); triangles.Add(b + count);
            }
        }

        // `side`, when given, tints the ring toward its flanks (side panels that model the volume in a single material).
        private void Row(int sides, Color c, float y, float rx, float rz, float slope = 0,
            float z = 0, float slant = 0, float chevron = 0, bool start = false, Color? side = null)
        {
            for (int i = 0; i < sides; i++)
            {
                float angle = 2 * Mathf.PI * i / sides, x = Mathf.Cos(angle), depth = Mathf.Sin(angle);
                var paint = side.HasValue ? Color.Lerp(c, side.Value, Mathf.Pow(Mathf.Abs(x), 3)) : c;
                Vertex(new Vector3(rx * x, y + x * slant + Mathf.Abs(x) * chevron, z + rz * depth),
                    new Vector3(x * rz / rx, slope, depth), paint);
            }
            if (!start) Join(sides);
        }

        // A round limb along +Y: radii between (height, radius) keys, painted in bands that start at the given heights.
        // A band edge repeats its ring in the next colour (a hard edge). Normals follow the slope of the profile.
        private void Sculpt((float y, float r)[] keys, (float y, Color c)[] bands, int sides = 10)
        {
            var heights = new List<float>();
            foreach (var key in keys) heights.Add(key.y);
            foreach (var band in bands)
                if (band.y > keys[0].y && band.y < keys[keys.Length - 1].y && !heights.Contains(band.y)) heights.Add(band.y);
            heights.Sort();
            float Radius(float y)
            {
                int j = 0;
                while (j < keys.Length - 2 && keys[j + 1].y < y) j++;
                return Mathf.Lerp(keys[j].r, keys[j + 1].r, Mathf.InverseLerp(keys[j].y, keys[j + 1].y, y));
            }
            Color Paint(float y)
            {
                var colour = bands[0].c;
                foreach (var band in bands) if (band.y <= y) colour = band.c;
                return colour;
            }
            for (int i = 0; i < heights.Count; i++)
            {
                float y = heights[i], r = Radius(y), slope;
                if (i == 0) slope = -1.5f;
                else if (i == heights.Count - 1) slope = 1.5f;
                else slope = -(Radius(heights[i + 1]) - Radius(heights[i - 1])) / (heights[i + 1] - heights[i - 1]);
                if (i == 0) { Row(sides, Paint(y), y, r, r, slope, start: true); continue; }
                Color below = Paint(heights[i - 1]), here = Paint(y);
                Row(sides, below, y, r, r, slope);
                if (here != below) Row(sides, here, y, r, r, slope, start: true);
            }
        }

        // Closes the last ring with a fan to a point on the axis, so the end of a limb has no hole.
        private void Tip(int sides, float y, Color c) => Cap(vertices.Count - sides, sides, new Vector3(0, y, 0), c);

        // Closes the ring that starts at vertex `ring` with a fan to `apex`: facing up (+Y), or down for the bottom of a shell.
        private void Cap(int ring, int sides, Vector3 apex, Color c, bool down = false)
        {
            Vertex(apex, down ? Vector3.down : Vector3.up, c);
            int centre = vertices.Count - 1;
            for (int i = 0; i < sides; i++)
            {
                int a = ring + i, b = ring + (i + 1) % sides;
                if (down) { triangles.Add(b); triangles.Add(centre); triangles.Add(a); }
                else { triangles.Add(a); triangles.Add(centre); triangles.Add(b); }
            }
        }

        private static float Luminance(Color c) => .2126f * c.r + .7152f * c.g + .0722f * c.b;
        private static float Saturation(Color c) { Color.RGBToHSV(c, out _, out float s, out float v); return s * v; }

        private void Oval(Color color, float x, float y, float z, float rx, float ry, float rz,
            float roll = 0, int sides = 8, int rows = 4, float yaw = 0)
        {
            var rotation = Quaternion.Euler(0, yaw, roll);
            for (int r = 0; r <= rows; r++)
            {
                float phi = Mathf.PI * (r / (float)rows - .5f);
                float h = Mathf.Sin(phi), radius = Mathf.Max(.001f, Mathf.Cos(phi));
                for (int s = 0; s < sides; s++)
                {
                    float theta = Mathf.PI * 2 * s / sides;
                    float u = Mathf.Cos(theta) * radius, v = Mathf.Sin(theta) * radius;
                    Vertex(new Vector3(x, y, z) + rotation * new Vector3(u * rx, h * ry, v * rz),
                        rotation * new Vector3(u / rx, h / ry, v / rz), color);
                }
                if (r > 0) Join(sides);
            }
        }

        // SP-97: about 5.5 heads to the body instead of 4; the face, hair and band keep their design.
        private const float HeadScale = .78f;

        private void Write(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            vertices.Clear(); normals.Clear(); colours.Clear(); triangles.Clear();
        }

        public void Head(Mesh mesh)
        {
            Color skin = kit.Skin, hair = kit.Hair;
            Color under = Color.Lerp(skin, Dye(0x761932), .35f);
            Color highlight = Color.Lerp(hair, Dye(0xc5896f), .22f);
            // Rounded temples taper into a forward jaw. All facial features face local -Z.
            float jaw = look.StrongJaw ? .139f : .109f;
            bool beard = look.Beard;
            Row(16, beard ? hair : under, -.172f, .041f, .047f, -2, -.046f, start: true);
            Row(16, beard ? hair : skin, -.145f, jaw, .104f, -.6f, -.032f);
            Row(16, beard ? highlight : skin, -.102f, .152f, .139f, -.5f, -.012f, chevron: beard ? .044f : 0);
            if (beard) Row(16, skin, -.102f, .152f, .139f, -.5f, -.012f, chevron: .044f, start: true);
            Row(16, skin, -.031f, .177f, .159f);
            Row(16, skin, .064f, .18f, .16f);
            Row(16, skin, .117f, .155f, .139f, .5f);
            Row(16, under, .156f, .07f, .062f, 2);

            for (int s = -1; s <= 1; s += 2)
            {
                Oval(skin, s * .174f, -.036f, .006f, .035f, .047f, .026f);
                Oval(under, s * .182f, -.037f, -.009f, .017f, .026f, .009f, sides: 6);
                if (look.Earrings)
                    Oval(Brass, s * .183f, -.079f, -.01f, .011f, .014f, .011f, sides: 6);

                float angle = -s * 19;
                Oval(Cream, s * .067f, -.023f, -.146f, .037f, .029f, .012f, s * 5, sides: 7, yaw: angle);
                Oval(Ink, s * .062f, -.022f, -.157f, .021f, .027f, .009f, sides: 7, yaw: angle);
                Oval(Color.white, s * .062f - .005f, -.014f, -.165f, .0065f, .0065f, .004f, sides: 5, rows: 3);
                Oval(hair, s * .066f, .021f, -.153f, .047f, .011f, .01f, s * (beard ? 18 : 10), sides: 6, yaw: angle);
            }
            Oval(skin, 0, -.055f, -.16f, .021f, .023f, .024f, sides: 6);
            Oval(Dye(0x622733), 0, -.096f, -.153f, .045f, .0085f, .008f, look.TiltedMouth ? 7 : 1);
            Oval(hair, 0, .045f, .062f, .186f, .149f, .142f, sides: 14, rows: 7);
            Oval(hair, 0, .117f, 0, .184f, .095f, .18f, sides: 14, rows: 6);

            switch (look.Hair)
            {
                case AthleteHair.Curls:
                    // Tied curls, two fluttering ribbon ends and a wide brow band.
                    for (int i = 0; i < 9; i++)
                    {
                        float a = 2 * Mathf.PI * i / 9;
                        Oval(i % 3 == 0 ? highlight : hair, .134f * Mathf.Cos(a), .147f,
                            .122f * Mathf.Sin(a), .069f, .066f, .064f, sides: 6);
                    }
                    Oval(hair, 0, .226f, .153f, .139f, .103f, .118f, sides: 12, rows: 6);
                    Color ribbon = look.Bands ?? kit.Shirt;
                    Oval(ribbon, .109f, .013f, .212f, .03f, .10f, .022f, 35);
                    Oval(ribbon, -.025f, .015f, .228f, .026f, .09f, .022f, -18);
                    Band(ribbon, .044f, .104f);
                    break;
                case AthleteHair.Crop:
                    // High cropped ridge, shaved sides and a contrasting temple line.
                    for (int i = -2; i <= 2; i++)
                        Oval(i % 2 == 0 ? look.CropDark : look.CropLight, i * .047f, .19f, .01f,
                            .047f, .081f - Mathf.Abs(i) * .013f, .192f, -12, 10, 5);
                    Band(look.Bands ?? hair, .052f, .102f);
                    break;
                case AthleteHair.Bun:
                    Oval(hair, 0, -.015f, .212f, .076f, .086f, .068f);
                    Oval(highlight, .04f, -.134f, .245f, .083f, .142f, .081f, 14);
                    Band(look.Bands ?? kit.Accent, .049f, .112f);
                    Oval(kit.Shirt, 0, .073f, -.156f, .189f, .017f, .132f, sides: 14);
                    break;
                default:
                    // Swept quiff. The pale headband stays visible from the high match camera.
                    Oval(hair, -.023f, .176f, -.074f, .174f, .086f, .129f, -17, 12, 6);
                    Oval(highlight, -.041f, .193f, -.125f, .145f, .045f, .075f, -19, 10, 5);
                    Oval(hair, .093f, .148f, -.112f, .092f, .057f, .097f, -36);
                    Band(look.Bands ?? kit.Accent, .05f, .093f);
                    break;
            }
            if (look.Lens.HasValue) Eyewear(look.Lens.Value);
            for (int i = 0; i < vertices.Count; i++) vertices[i] *= HeadScale;
            Write(mesh);
        }

        // A flat quad a-b-c-d, its front toward `facing` whatever way round the corners come.
        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing, Color colour)
        {
            int i = vertices.Count;
            Vertex(a, facing, colour); Vertex(b, facing, colour); Vertex(c, facing, colour); Vertex(d, facing, colour);
            bool front = Vector3.Dot(Vector3.Cross(b - a, c - a), facing) >= 0;
            triangles.Add(i); triangles.Add(front ? i + 1 : i + 2); triangles.Add(front ? i + 2 : i + 1);
            triangles.Add(i); triangles.Add(front ? i + 2 : i + 3); triangles.Add(front ? i + 3 : i + 2);
        }

        // Squash eyewear: two eight-sided frames just ahead of the eyes, a rim of glass inside each that leaves the eye open, a
        // bridge and a strap round the head above the ears.
        private void Eyewear(Color glass)
        {
            const int sides = 8;
            for (int s = -1; s <= 1; s += 2)
            {
                var turn = Quaternion.Euler(0, -s * 19, 0);
                var centre = new Vector3(s * .067f, -.022f, -.176f);
                Vector3 ahead = turn * Vector3.back, depth = -ahead * .012f;
                Vector3 At(int i, float rx, float ry)
                {
                    float a = 2 * Mathf.PI * (i + .5f) / sides;
                    return centre + turn * new Vector3(rx * Mathf.Cos(a), ry * Mathf.Sin(a), 0);
                }
                for (int i = 0; i < sides; i++)
                {
                    Vector3 o0 = At(i, .054f, .042f), o1 = At(i + 1, .054f, .042f);
                    Vector3 f0 = At(i, .045f, .035f), f1 = At(i + 1, .045f, .035f);
                    Quad(o0, o1, f1, f0, ahead, Goggle);
                    Quad(f0, f1, At(i + 1, .035f, .028f), At(i, .035f, .028f), ahead, glass);
                    Quad(o0, o1, o1 + depth, o0 + depth, (o0 + o1) / 2 - centre, Goggle);
                }
            }
            Quad(new Vector3(-.018f, -.014f, -.192f), new Vector3(.018f, -.014f, -.192f), new Vector3(.018f, -.004f, -.192f),
                new Vector3(-.018f, -.004f, -.192f), Vector3.back, Goggle);
            // From the outer edge of one lens, back past the temple and round the nape, to the other.
            var strap = new[]
            {
                new Vector3(.116f, -.006f, -.158f), new Vector3(.17f, .004f, -.095f), new Vector3(.194f, .012f, 0),
                new Vector3(.182f, .014f, .09f), new Vector3(.12f, .016f, .175f), new Vector3(0, .018f, .212f)
            };
            var half = new Vector3(0, .009f, 0);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < strap.Length - 1; i++)
                {
                    var mirror = new Vector3(s, 1, 1);
                    Vector3 a = Vector3.Scale(strap[i], mirror), b = Vector3.Scale(strap[i + 1], mirror);
                    var outward = Vector3.Cross(Vector3.up, b - a);
                    var middle = (a + b) / 2;
                    if (Vector3.Dot(outward, new Vector3(middle.x, 0, middle.z)) < 0) outward = -outward;
                    Quad(a - half, b - half, b + half, a + half, outward.normalized, Goggle);
                }
        }

        private void Band(Color colour, float low, float high)
        {
            Row(16, colour, low, .193f, .204f, z: .016f, start: true);
            Row(16, colour, high, .194f, .206f, z: .016f);
            Row(16, colour, high + .006f, .179f, .191f, 1, z: .016f);
        }

        public void Jersey(Mesh mesh)
        {
            Color baseDye = kit.Shirt, accent = kit.Accent;
            Color shade = Color.Lerp(baseDye, kit.Shorts, .19f);
            Color Flank(Color colour) => Color.Lerp(colour, kit.Shorts, .24f);
            // Chest and waist follow the build; features face local -Z, so the chest rings move forward.
            float chest = .222f * (.6f + .4f * breadth), waist = .8f + .2f * breadth;
            float slant = look.Cut == AthleteCut.Attack ? .109f : look.Cut == AthleteCut.Tactic ? -.082f : 0;
            float v = look.Cut == AthleteCut.Classic ? .097f : look.Cut == AthleteCut.Runner ? -.087f : 0;
            Row(16, kit.Shorts, -.069f, .081f, .065f, -1.5f, start: true);
            Row(16, kit.Shorts, .018f, .176f, .128f, -.3f, side: Flank(kit.Shorts));
            Row(16, kit.Shorts, .116f, .162f, .118f, .4f, side: Flank(kit.Shorts));
            Row(16, shade, .095f, .176f, .131f, -.5f, start: true, side: Flank(shade));
            Row(16, baseDye, .17f, .158f * waist, .116f, 0, -.004f, side: Flank(baseDye));
            // A different sash on both sides of each jersey, right down to the distant T. The rings next to it follow part of its
            // diagonal (0.6 below, 0.65 and 0.3 above) so that no ring ever crosses its neighbour: a ring pushed under the one
            // below turned that band inside out, a fold across the flank (Codex r1 on PR #266).
            Row(16, baseDye, .25f, .176f * waist, .121f, -.25f, -.008f, .6f * slant, .6f * v, side: Flank(baseDye));
            Row(16, baseDye, .309f, .19f * waist, .125f, -.2f, -.012f, slant, v, side: Flank(baseDye));
            Row(16, accent, .309f, .19f * waist, .125f, -.2f, -.012f, slant, v, true, Flank(accent));
            Row(16, accent, .377f, .207f * waist, .129f, -.2f, -.016f, slant, v, side: Flank(accent));
            Row(16, baseDye, .377f, .207f * waist, .129f, -.2f, -.016f, slant, v, true, Flank(baseDye));
            Row(16, baseDye, .43f, chest, .131f, -.15f, -.018f, .65f * slant, .65f * v, side: Flank(baseDye));
            Row(16, baseDye, .475f, chest * 1.02f, .127f, .1f, -.016f, .3f * slant, .3f * v, side: Flank(baseDye));
            Row(16, shade, .515f, chest * .97f, .114f, .5f, -.01f, side: Flank(shade));
            Row(16, shade, .548f, .128f, .086f, 1.2f, -.002f);
            // Collar, then a longer neck that runs up into the smaller head (nape behind the jaw).
            Row(16, accent, .542f, .131f, .09f, .6f, -.002f, start: true);
            Row(16, accent, .572f, .084f, .074f, 1, 0);
            Row(12, kit.Skin * .67f, .548f, .068f, .064f, 0, .004f, start: true);
            Row(12, kit.Skin, .70f, .064f, .066f, 0, .004f);
            // Shoulder caps over the arm joint (±0.205 m, 0.50 m): sleeve or bare shoulder.
            float cap = .9f + .1f * breadth;
            for (int s = -1; s <= 1; s += 2)
                Oval(Tank ? kit.Skin : baseDye, s * .2f, .488f, -.008f, .066f * cap, .074f, .072f, sides: 8, rows: 4);
            Write(mesh);
        }

        public void Thigh(Mesh mesh)
        {
            float hem = look.Cut == AthleteCut.Runner ? .31f : look.Cut == AthleteCut.Tactic ? .38f : .52f;
            // The shorts: a wide leg with a hem band and a lip that turns in.
            Sculpt(new[] { (-.16f, .055f), (.02f, .108f), (hem - .06f, .11f), (hem, .108f), (hem + .012f, .08f) },
                new[] { (-.16f, kit.Shorts), (hem - .05f, kit.Accent), (hem, kit.Shorts) });
            // The leg: the quadriceps under the hem, a narrower line above the knee, then one smooth bulb round the joint
            // (no separate kneecap ridge: two coarse surfaces crossing at a bent knee read as a jagged seam).
            Sculpt(new[] { (hem - .03f, .088f), ((hem + .8f) / 2, .084f + .008f * (1 - hem)), (.82f, .068f), (.95f, .064f), (1.02f, .06f), (1.08f, .05f), (1.13f, .012f) },
                new[] { (hem - .03f, kit.Skin) });
            Write(mesh);
        }

        public void Shin(Mesh mesh)
        {
            float cuff = look.Cut == AthleteCut.Runner ? .21f : .57f;
            // Calf high on the bone, a fine ankle, the sock with a stripe at its cuff.
            Sculpt(new[] { (-.09f, .038f), (0, .054f), (.10f, .066f), (.28f, .072f), (.48f, .06f), (.78f, .044f), (.89f, .041f), (1.03f, .05f) },
                new[] { (-.09f, kit.Skin), (cuff, kit.Shorts), (cuff + .05f, kit.Socks) });
            Write(mesh);
        }

        public void Shoe(Mesh mesh)
        {
            // Court shoe: a non-marking outsole that contrasts with the upper (dark under a pale shoe, gum under a dark one), a
            // midsole stripe in the profile's colour, a toe bumper ahead of the upper, a heel tab and a lace panel.
            // A closed shell (SP-97 fix 2): the sole is capped underneath, the upper starts on the stripe's own top ring (no crack
            // between them) and the collar is closed by a shallow sock-coloured dish, so a lunge never shows the inside of the shoe.
            bool pale = Luminance(kit.Shoes) > .5f;
            Color sole = pale ? Dye(0x2a2433) : Dye(0xede6d8);
            Color stripe = Saturation(kit.Shirt) >= Saturation(kit.Accent) ? kit.Shirt : kit.Accent;
            int bottom = vertices.Count;
            Row(12, sole, -.049f, .064f, .138f, -1.5f, -.008f, start: true);
            Row(12, sole, -.038f, .077f, .157f, -.3f, -.01f);
            Row(12, sole, -.027f, .078f, .158f, 0, -.01f);
            Cap(bottom, 12, new Vector3(0, -.049f, -.008f), sole, down: true);
            Row(12, stripe, -.027f, .078f, .158f, 0, -.01f, start: true);
            Row(12, stripe, -.017f, .077f, .154f, .1f, -.008f);
            Row(12, kit.Shoes, -.017f, .077f, .154f, .1f, -.008f, start: true);
            Row(12, kit.Shoes, .004f, .074f, .145f, .3f, -.002f);
            Row(12, kit.Shoes, .027f, .066f, .117f, .6f, .016f);
            Row(12, kit.Shoes, .051f, .058f, .084f, .7f, .04f);
            Row(12, kit.Shoes, .063f, .05f, .06f, 1, .047f);
            Row(12, kit.Shorts, .066f, .04f, .046f, 2, .048f);
            // The dish starts on its own copy of the collar ring (a hard edge): fanned from the dark collar, it shaded into a smudge.
            Row(12, kit.Socks, .066f, .04f, .046f, 2, .048f, start: true);
            Cap(vertices.Count - 12, 12, new Vector3(0, .061f, .048f), kit.Socks);
            for (int s = -1; s <= 1; s += 2)
                Oval(stripe, s * .069f, .012f, .012f, .01f, .016f, .055f, -s * 24, sides: 6, rows: 3);
            Oval(pale ? kit.Shorts : Cream, 0, .04f, -.05f, .03f, .008f, .05f, sides: 6, rows: 3);
            Oval(stripe, 0, .03f, .112f, .036f, .028f, .012f, sides: 6, rows: 3);
            Write(mesh);
        }

        public void Sleeve(Mesh mesh)
        {
            Color shoulder = Tank ? kit.Skin : kit.Shirt;
            float bicep = .068f * breadth;
            // Deltoid, biceps, a narrower line above the elbow. A sleeve ends in a band in the accent colour.
            var keys = new[] { (-.24f, .015f), (-.13f, .06f), (.06f, bicep + .016f), (.3f, bicep + .012f), (.55f, bicep + .002f), (.72f, .058f), (.97f, .05f), (1.13f, .022f) };
            if (Tank) Sculpt(keys, new[] { (-.24f, kit.Skin) });
            else Sculpt(keys, new[] { (-.24f, shoulder), (.47f, kit.Accent), (.55f, kit.Skin) });
            Write(mesh);
        }

        public void Forearm(Mesh mesh)
        {
            // The forearm swells below the elbow and narrows to the wrist; a wristband; a fist round the grip, closed at its end
            // by a point on the axis (an open ring, even a narrow one, showed a hole through the hand in close-ups).
            Sculpt(new[] { (-.11f, .03f), (.05f, .056f), (.2f, .065f), (.42f, .056f), (.62f, .045f), (.86f, .04f), (.94f, .052f), (1.04f, .058f), (1.14f, .05f), (1.2f, .03f), (1.235f, .004f) },
                new[] { (-.11f, kit.Skin), (.66f, look.Bands ?? kit.Shirt), (.82f, kit.Skin) });
            Tip(10, 1.24f, kit.Skin);
            Write(mesh);
        }
    }
}
