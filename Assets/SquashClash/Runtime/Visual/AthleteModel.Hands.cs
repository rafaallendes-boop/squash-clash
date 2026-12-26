using System.Collections.Generic;
using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // The hands (spec 2026-12-25-titan-motion). The one that plays belongs to the racket: four fingers and a thumb closed round the handle, so the
    // grip never slips whatever the wrist does, and its forearm ends inside it. The other one is open, at the end of its own forearm: the fingers
    // close a little toward the body and the thumb is on the front (-Z), which VisualKit.Bone turns to the inside of the elbow. All of it is made
    // of closed tubes, in metres.
    internal sealed partial class AthleteModel
    {
        // Emergency switch and before/after comparison, read when a figure is built: off, both arms end in the round fist they had.
        internal static bool Hands { get; set; } = true;

        private static readonly Vector3 ForearmScale = new Vector3(1, .26f, 1);

        private readonly struct Ring
        {
            public readonly Vector3 At;
            public readonly float Wide, Thick;
            public readonly Color Paint;
            public Ring(Color paint, float x, float y, float z, float wide, float thick) { Paint = paint; At = new Vector3(x, y, z); Wide = wide; Thick = thick; }
            public Ring(Color paint, float x, float y, float z, float radius) : this(paint, x, y, z, radius, radius) { }
        }

        // A tube through the rings, in a part drawn at `scale`. `across` is the direction of each ring's Wide half width. Each closed end is a fan to
        // a point a little further on.
        private void Tube(int sides, Vector3 scale, Vector3 across, bool closeFirst, bool closeLast, params Ring[] rings)
        {
            int start = vertices.Count;
            Vector3 along = Vector3.up, first = Vector3.up;
            for (int k = 0; k < rings.Length; k++)
            {
                Ring here = rings[k], before = rings[Mathf.Max(k - 1, 0)], after = rings[Mathf.Min(k + 1, rings.Length - 1)];
                var way = after.At - before.At;
                along = way.normalized;
                if (k == 0) first = along;
                var u = (across - along * Vector3.Dot(across, along)).normalized;
                var v = Vector3.Cross(u, along);
                float slope = (before.Wide + before.Thick - after.Wide - after.Thick) / (2 * way.magnitude);
                for (int i = 0; i < sides; i++)
                {
                    float angle = 2 * Mathf.PI * i / sides, c = Mathf.Cos(angle), s = Mathf.Sin(angle);
                    Knot(here.At + u * (here.Wide * c) + v * (here.Thick * s), (u * (c / here.Wide) + v * (s / here.Thick)).normalized + along * slope, scale, here.Paint);
                }
                if (k > 0) Join(sides);
            }
            int last = vertices.Count - sides;
            if (closeFirst) Close(start, sides, rings[0], -first, scale, true);
            if (closeLast) Close(last, sides, rings[rings.Length - 1], along, scale, false);
        }

        private void Knot(Vector3 at, Vector3 normal, Vector3 scale, Color paint) =>
            Vertex(new Vector3(at.x / scale.x, at.y / scale.y, at.z / scale.z), Vector3.Scale(normal, scale), paint);

        private void Close(int ring, int sides, Ring end, Vector3 outward, Vector3 scale, bool first)
        {
            Knot(end.At + outward * (.45f * Mathf.Min(end.Wide, end.Thick)), outward, scale, end.Paint);
            int tip = vertices.Count - 1;
            for (int i = 0; i < sides; i++)
            {
                int a = ring + i, b = ring + (i + 1) % sides;
                triangles.Add(first ? b : a); triangles.Add(tip); triangles.Add(first ? a : b);
            }
        }

        // Adds the hand to a racket drawn at `scale`: `grip` metres behind the middle of the head, thumb on the face the strings show.
        public void Fist(Mesh racket, Vector3 scale, float grip)
        {
            Color skin = kit.Skin, crease = Color.Lerp(skin, Dye(0x761932), .38f);
            float z = -grip;
            Tube(8, scale, Vector3.right, false, false,
                new Ring(crease, 0, 0, z - .043f, .017f, .014f), new Ring(skin, 0, 0, z - .030f, .038f, .034f),
                new Ring(crease, 0, 0, z - .0205f, .034f, .030f), new Ring(skin, 0, 0, z - .0095f, .042f, .037f),
                new Ring(crease, 0, 0, z + .001f, .036f, .031f), new Ring(skin, 0, 0, z + .012f, .0425f, .038f),
                new Ring(crease, 0, 0, z + .0225f, .036f, .032f), new Ring(skin, 0, 0, z + .033f, .040f, .036f),
                new Ring(crease, 0, 0, z + .045f, .017f, .014f));
            Tube(5, scale, Vector3.right, false, true,
                new Ring(skin, -.026f, .026f, z + .006f, .0135f), new Ring(skin, -.010f, .041f, z + .026f, .0125f), new Ring(skin, .010f, .035f, z + .046f, .0095f));
            var points = new List<Vector3>(); var normal = new List<Vector3>(); var paint = new List<Color>(); var faces = new List<int>();
            racket.GetVertices(points); racket.GetNormals(normal); racket.GetColors(paint); racket.GetTriangles(faces, 0);
            int first = points.Count;
            points.AddRange(vertices); normal.AddRange(normals);
            foreach (var colour in colours) paint.Add(colour);
            foreach (int corner in triangles) faces.Add(first + corner);
            racket.SetVertices(points); racket.SetNormals(normal); racket.SetColors(paint); racket.SetTriangles(faces, 0); racket.RecalculateBounds();
            vertices.Clear(); normals.Clear(); colours.Clear(); triangles.Clear();
        }

        // The forearm with that same hand closed at its end, for a racket that spins in it. `place` takes a point of the racket to the forearm.
        public void ClosedArm(Mesh mesh, Vector3 racketScale, float grip, Matrix4x4 place)
        {
            var hand = new Mesh(); Fist(hand, racketScale, grip);
            GripArm(mesh);
            var points = new List<Vector3>(mesh.vertices); var normal = new List<Vector3>(mesh.normals); var paint = new List<Color>(mesh.colors); var faces = new List<int>(mesh.triangles);
            int first = points.Count; var turn = place.inverse.transpose;
            foreach (var point in hand.vertices) points.Add(place.MultiplyPoint3x4(point));
            foreach (var one in hand.normals) normal.Add(turn.MultiplyVector(one).normalized);
            paint.AddRange(hand.colors); foreach (int corner in hand.triangles) faces.Add(first + corner);
            mesh.SetVertices(points); mesh.SetNormals(normal); mesh.SetColors(paint); mesh.SetTriangles(faces, 0); mesh.RecalculateBounds();
            Object.Destroy(hand);
        }

        // The forearm that ends inside the hand on the handle.
        public void GripArm(Mesh mesh)
        {
            Arm((1.0f, .036f));
            Tip(10, 1.045f, kit.Skin);
            Write(mesh);
        }

        // The forearm with the open hand. `palm` is the side the fingers close to: -1 toward -X, 1 toward +X.
        public void OpenArm(Mesh mesh, float palm)
        {
            Arm((.96f, .034f));
            Tip(10, .98f, kit.Skin);
            Color skin = kit.Skin;
            var across = Vector3.forward;
            Tube(6, ForearmScale, across, true, true,
                new Ring(skin, 0, .246f, 0, .032f, .0245f), new Ring(skin, palm * .003f, .297f, 0, .041f, .017f), new Ring(skin, palm * .006f, .324f, 0, .038f, .012f));
            for (int i = 0; i < 4; i++)
            {
                float side = -.0292f + .0194f * i, length = i == 0 ? .052f : i == 1 ? .058f : i == 2 ? .054f : .043f;
                Tube(4, ForearmScale, across, true, true,
                    new Ring(skin, palm * .005f, .316f, side, .0105f), new Ring(skin, palm * .012f, .316f + .55f * length, side * 1.07f, .0095f, .0102f),
                    new Ring(skin, palm * .028f, .316f + .95f * length, side * 1.10f, .0074f, .008f));
            }
            Tube(4, ForearmScale, across, true, true,
                new Ring(skin, 0, .262f, -.022f, .015f), new Ring(skin, palm * .008f, .290f, -.050f, .0125f), new Ring(skin, palm * .016f, .317f, -.060f, .009f));
            Write(mesh);
        }

        // The forearm as it always was down to the wristband, and then the wrist.
        private void Arm((float y, float r) end) =>
            Sculpt(new[] { (-.11f, .03f), (.05f, .056f), (.2f, .065f), (.42f, .056f), (.62f, .045f), (.86f, .04f), end },
                new[] { (-.11f, kit.Skin), (.66f, look.Bands ?? kit.Shirt), (.82f, kit.Skin) });
    }
}
