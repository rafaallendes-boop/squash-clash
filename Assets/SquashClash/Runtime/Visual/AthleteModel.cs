using System.Collections.Generic;
using SquashClash.Core.Players;
using UnityEngine;
using Palette = SquashClash.Runtime.Visual.CharacterView.Palette;

namespace SquashClash.Runtime.Visual
{
    // Cobre. The whole costume, hair and face are vertex-coloured surfaces on the existing
    // rigid pieces. Generate only at selection time. The live model and replay share meshes.
    internal sealed class AthleteModel
    {
        internal const string AllRound = PlayerCatalog.ReferenceId, Retriever = PlayerCatalog.RetrieverId,
            Finisher = PlayerCatalog.FinisherId, Tactician = PlayerCatalog.TacticianId;
        private static Color Dye(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        private static readonly Color Cream = Dye(0xfff3d8), Ink = Dye(0x201e2b), Brass = Dye(0xffb657);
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

        private readonly string id;
        private readonly Palette kit;
        private readonly List<Vector3> vertices = new List<Vector3>(1400);
        private readonly List<Vector3> normals = new List<Vector3>(1400);
        private readonly List<Color32> colours = new List<Color32>(1400);
        private readonly List<int> triangles = new List<int>(5400);
        private readonly float breadth;

        public AthleteModel(string profile, Palette palette)
        {
            id = profile;
            kit = palette;
            breadth = id == Finisher ? 1.16f : id == Retriever ? .87f : id == Tactician ? .92f : 1;
        }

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

        private void Row(int sides, Color c, float y, float rx, float rz, float slope = 0,
            float z = 0, float slant = 0, float chevron = 0, bool start = false)
        {
            for (int i = 0; i < sides; i++)
            {
                float angle = 2 * Mathf.PI * i / sides, x = Mathf.Cos(angle), depth = Mathf.Sin(angle);
                Vertex(new Vector3(rx * x, y + x * slant + Mathf.Abs(x) * chevron, z + rz * depth),
                    new Vector3(x * rz / rx, slope, depth), c);
            }
            if (!start) Join(sides);
        }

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
            float jaw = id == Finisher ? .139f : .109f;
            bool beard = id == Finisher;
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
                if (id == Retriever || id == Tactician)
                    Oval(Brass, s * .183f, -.079f, -.01f, .011f, .014f, .011f, sides: 6);

                float angle = -s * 19;
                Oval(Cream, s * .067f, -.023f, -.146f, .037f, .029f, .012f, s * 5, yaw: angle);
                Oval(Ink, s * .062f, -.022f, -.157f, .021f, .027f, .009f, yaw: angle);
                Oval(Color.white, s * .062f - .005f, -.014f, -.165f, .0065f, .0065f, .004f, sides: 5, rows: 3);
                Oval(hair, s * .066f, .021f, -.153f, .047f, .011f, .01f, s * (beard ? 18 : 10), yaw: angle);
            }
            Oval(skin, 0, -.055f, -.16f, .021f, .023f, .024f, sides: 6);
            Oval(Dye(0x622733), 0, -.096f, -.153f, .045f, .0085f, .008f, id == Tactician ? 7 : 1);
            Oval(hair, 0, .045f, .062f, .186f, .149f, .142f, sides: 14, rows: 7);
            Oval(hair, 0, .117f, 0, .184f, .095f, .18f, sides: 14, rows: 6);

            switch (id)
            {
                case Retriever:
                    // Tied curls, two fluttering ribbon ends and a wide brow band.
                    for (int i = 0; i < 9; i++)
                    {
                        float a = 2 * Mathf.PI * i / 9;
                        Oval(i % 3 == 0 ? highlight : hair, .134f * Mathf.Cos(a), .147f,
                            .122f * Mathf.Sin(a), .069f, .066f, .064f);
                    }
                    Oval(hair, 0, .226f, .153f, .139f, .103f, .118f, sides: 12, rows: 6);
                    Oval(kit.Shirt, .109f, .013f, .212f, .03f, .10f, .022f, 35);
                    Oval(kit.Shirt, -.025f, .015f, .228f, .026f, .09f, .022f, -18);
                    Band(kit.Shirt, .044f, .104f);
                    break;
                case Finisher:
                    // High cropped ridge, shaved sides and a contrasting temple line.
                    for (int i = -2; i <= 2; i++)
                        Oval(i % 2 == 0 ? Brass : Dye(0xffce83), i * .047f, .19f, .01f,
                            .047f, .081f - Mathf.Abs(i) * .013f, .192f, -12, 10, 5);
                    Band(hair, .052f, .102f);
                    break;
                case Tactician:
                    Oval(hair, 0, -.015f, .212f, .076f, .086f, .068f);
                    Oval(highlight, .04f, -.134f, .245f, .083f, .142f, .081f, 14);
                    Band(kit.Accent, .049f, .112f);
                    Oval(kit.Shirt, 0, .073f, -.156f, .189f, .017f, .132f, sides: 14);
                    break;
                default:
                    // Swept quiff. The pale headband stays visible from the high match camera.
                    Oval(hair, -.023f, .176f, -.074f, .174f, .086f, .129f, -17, 12, 6);
                    Oval(highlight, -.041f, .193f, -.125f, .145f, .045f, .075f, -19, 10, 5);
                    Oval(hair, .093f, .148f, -.112f, .092f, .057f, .097f, -36);
                    Band(kit.Accent, .05f, .093f);
                    break;
            }
            Write(mesh);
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
            float width = .213f * breadth;
            float slant = id == Finisher ? .109f : id == Tactician ? -.082f : 0;
            float v = id == AllRound ? .097f : id == Retriever ? -.087f : 0;
            // A different sash on both sides of each jersey, right down to the distant T.
            Row(16, kit.Shorts, -.069f, .081f, .065f, -1, start: true);
            Row(16, kit.Shorts, .018f, .173f, .126f);
            Row(16, kit.Shorts, .116f, .158f, .116f);
            Row(16, shade, .095f, .175f, .131f, start: true);
            Row(16, baseDye, .184f, .161f, .119f);
            Row(16, baseDye, .309f, width * .89f, .127f, slant: slant, chevron: v);
            Row(16, accent, .309f, width * .89f, .127f, slant: slant, chevron: v, start: true);
            Row(16, accent, .377f, width * .95f, .137f, slant: slant, chevron: v);
            Row(16, baseDye, .377f, width * .95f, .137f, slant: slant, chevron: v, start: true);
            Row(16, baseDye, .478f, width, .14f);
            Row(16, shade, .519f, width, .128f, .26f);
            Row(16, baseDye, .568f, .123f, .083f, .62f);
            Row(16, accent, .562f, .125f, .088f, .6f, start: true);
            Row(16, accent, .58f, .081f, .073f, 1);
            Row(12, kit.Skin * .67f, .553f, .071f, .065f, start: true);
            Row(12, kit.Skin, .668f, .07f, .071f);
            Write(mesh);
        }

        // Bones are unit length along Y. The IK scales only that axis. Keep the ends
        // rounded through the joint so a deep lunge never opens a hole at the knee.
        private void Limb(Color c, float y, float radius, bool start = false, float slope = 0)
            => Row(10, c, y, radius, radius, slope, start: start);

        public void Thigh(Mesh mesh)
        {
            float hem = id == Retriever ? .31f : id == Tactician ? .38f : .52f;
            Limb(kit.Shorts, -.16f, .053f, true, -1);
            Limb(kit.Shorts, .02f, .104f);
            Limb(kit.Shorts, hem - .06f, .105f);
            Limb(kit.Accent, hem - .06f, .105f, true);
            Limb(kit.Accent, hem, .104f);
            Limb(kit.Shorts, hem + .01f, .078f, slope: 1);
            Limb(kit.Skin * .74f, hem - .03f, .085f, true);
            Limb(kit.Skin, .8f, .071f);
            Limb(kit.Skin, 1, .063f);
            Limb(kit.Skin, 1.13f, .02f, slope: 1);
            Write(mesh);
        }

        public void Shin(Mesh mesh)
        {
            float cuff = id == Retriever ? .21f : .57f;
            Limb(kit.Skin, -.09f, .043f, true, -1);
            Limb(kit.Skin, .056f, .068f);
            Limb(kit.Skin, cuff, .063f);
            Limb(kit.Shorts, cuff, .065f, true);
            Limb(kit.Shorts, cuff + .055f, .065f);
            Limb(kit.Socks, cuff + .055f, .065f, true);
            Limb(kit.Socks, .91f, .045f);
            Limb(kit.Socks, 1.03f, .051f);
            Write(mesh);
        }

        public void Shoe(Mesh mesh)
        {
            Row(12, kit.Shorts, -.049f, .065f, .138f, -1, start: true);
            Row(12, kit.Shorts, -.033f, .076f, .151f);
            Row(12, kit.Shoes, -.033f, .076f, .151f, start: true);
            Row(12, kit.Shoes, -.004f, .076f, .151f);
            Row(12, kit.Shoes, .022f, .069f, .125f, .5f, .013f);
            Row(12, kit.Shoes, .063f, .062f, .082f, .5f, .047f);
            Row(12, kit.Shorts, .065f, .044f, .054f, 2, .047f);
            for (int s = -1; s <= 1; s += 2)
                Oval(kit.Shirt, s * .067f, .009f, .01f, .012f, .018f, .06f, -s * 24);
            Oval(kit.Shorts, 0, .038f, -.054f, .041f, .009f, .017f);
            Write(mesh);
        }

        public void Sleeve(Mesh mesh)
        {
            bool tank = id == Retriever || id == Finisher;
            Color shoulder = tank ? kit.Skin : kit.Shirt;
            float bicep = .068f * breadth;
            Limb(shoulder, -.24f, .015f, true, -2);
            Limb(shoulder, -.13f, .065f, slope: -.6f);
            Limb(shoulder, .08f, bicep + .02f);
            Limb(shoulder, .47f, bicep + .009f);
            if (!tank)
            {
                Limb(kit.Accent, .47f, bicep + .009f, true);
                Limb(kit.Accent, .55f, bicep + .009f);
                Limb(kit.Shorts, .55f, bicep, slope: 1);
                Limb(kit.Skin * .72f, .53f, bicep, true);
            }
            Limb(kit.Skin, .78f, .056f);
            Limb(kit.Skin, .98f, .051f);
            Limb(kit.Skin, 1.13f, .023f, slope: 1);
            Write(mesh);
        }

        public void Forearm(Mesh mesh)
        {
            Limb(kit.Skin, -.11f, .03f, true, -1);
            Limb(kit.Skin, .16f, .062f);
            Limb(kit.Skin, .55f, .048f);
            Limb(kit.Shorts, .55f, .053f, true);
            Limb(kit.Shorts, .64f, .053f);
            Limb(kit.Shirt, .64f, .053f, true);
            Limb(kit.Shirt, .79f, .054f);
            Limb(kit.Skin, .79f, .042f, true);
            Limb(kit.Skin, .91f, .053f);
            Limb(kit.Skin, 1.04f, .061f);
            Limb(kit.Skin, 1.18f, .046f, slope: .7f);
            Limb(kit.Skin, 1.22f, .018f, slope: 2);
            Write(mesh);
        }
    }
}
