using System.Collections.Generic;
using System.Globalization;
using SquashClash.Core.Court;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Audio;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.Rendering;

namespace SquashClash.Runtime.Court
{
    // Arena pass (12 dec, docs/reviews/2026-12-12-grada.md): the hall around the court. Tiered stands behind the front wall and
    // beyond both side walls, a crowd of simple low-poly figures and boards with the game's name, so the court reads as a lit box
    // in an arena. VIEW ONLY: where everything goes is ArenaLayout's (pure, in Core); this builds one mesh per stand (three draw
    // calls, one unlit material, one small generated atlas) and feeds the crowd shader two numbers a frame. No colliders, tags,
    // lights or imported assets; it reads the camera's placed pose once per build and never writes it.
    // The crowd waits with the paused simulation clock and the point-end freeze, stands up when the long-rally applause asks to
    // play, and sits down when the best-point replay starts (the replay keeps the court and its hall on screen, so the stands
    // stay; only the live actors are hidden there). Switch: On (false hides the stands and builds nothing).
    public sealed class ArenaView : MonoBehaviour
    {
        public static bool On = true;
        public const int Seed = 20261212;
        // The atlas: the board on rows 0..79, a white block (for the vertex-coloured parts) on rows 88..127.
        private const int AtlasWidth = 512, AtlasHeight = 128, BoardRows = 80;
        private static readonly Vector2 WhiteTexel = new Vector2(0.5f, 108f / AtlasHeight);
        private static readonly int TimeId = Shader.PropertyToID("_CrowdTime"), CheerId = Shader.PropertyToID("_Cheer");
        private static Texture2D atlas;

        public ArenaLayout Layout { get; private set; }
        public int Spectators => Layout != null ? Layout.Seats.Count : 0;
        public int Triangles { get; private set; }
        public int Vertices { get; private set; }
        // True when the crowd shader runs; false means the static Toon fallback (no sway, no cheer).
        public bool Animated { get; private set; }
        public float CrowdTime => clock.Time;
        public float Cheer => clock.Cheer;
        public RallyApplause Applause => applause;

        private readonly CrowdClock clock = new CrowdClock();
        private readonly List<Object> owned = new List<Object>();
        private readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
        private Material material;
        private RallyApplause applause; private ReplayPlayer replay;
        private CourtDimensions lastCourt; private UnityEngine.Camera lastCamera; private float lastSlack; private string builtKey;
        private bool hidden;

        // From AppBootstrap after every launch, once the camera is placed. lateralSlack: how far the camera may slide sideways
        // (the follow camera's maximum offset, or 0), so the seats it can uncover are kept too. Rebuilds only when the court,
        // the camera's pose, its field of view or its aspect changed.
        public void Build(CourtDimensions d, UnityEngine.Camera camera, float lateralSlack)
        {
            if (d == null || camera == null) return;
            lastCourt = d; lastCamera = camera; lastSlack = lateralSlack;
            if (!On) { Clear(); return; }
            var t = camera.transform;
            Vector3 position = transform.InverseTransformPoint(t.position), forward = transform.InverseTransformDirection(t.forward),
                up = transform.InverseTransformDirection(t.up), right = transform.InverseTransformDirection(t.right);
            float aspect = Mathf.Max(ArenaLayout.WidestPhoneAspect, camera.aspect), fov = camera.fieldOfView;
            var key = string.Join("|", d.GetHashCode().ToString(CultureInfo.InvariantCulture), Round(position), Round(forward), Round(up),
                fov.ToString("0.###", CultureInfo.InvariantCulture), aspect.ToString("0.###", CultureInfo.InvariantCulture), lateralSlack.ToString("0.###", CultureInfo.InvariantCulture));
            if (key == builtKey && renderers.Count > 0) return;
            Clear();
            var views = new List<ArenaCamera> { new ArenaCamera(position, forward, up, fov, aspect) };
            if (lateralSlack > 0)
            {
                views.Add(new ArenaCamera(position + right * lateralSlack, forward, up, fov, aspect));
                views.Add(new ArenaCamera(position - right * lateralSlack, forward, up, fov, aspect));
            }
            Layout = ArenaLayout.Build(d, views, Seed);
            material = Keep(NewMaterial());
            foreach (StandSide side in System.Enum.GetValues(typeof(StandSide))) BuildStand(side);
            builtKey = key;
            Apply();
        }
        private static string Round(Vector3 v) => v.x.ToString("0.###", CultureInfo.InvariantCulture) + "," + v.y.ToString("0.###", CultureInfo.InvariantCulture) + "," + v.z.ToString("0.###", CultureInfo.InvariantCulture);

        private Material NewMaterial()
        {
            var crowd = Resources.Load<Shader>("Visual/Crowd");
            Animated = crowd != null && crowd.isSupported;
            var m = new Material(Animated ? crowd : VisualKit.ToonShader) { name = "Arena" };
            m.SetTexture("_BaseMap", Atlas);
            m.SetColor("_BaseColor", Color.white);
            if (!Animated) m.SetColor("_RimColor", new Color(1, 1, 1, 0));
            return m;
        }

        private void BuildStand(StandSide side)
        {
            if (!Layout.SectionBounds(side, out var min, out var max)) return;
            var sink = new MeshSink();
            foreach (var box in Layout.Steps) if (box.Side == side) Step(sink, box);
            foreach (var board in Layout.Boards) if (board.Side == side) Board(sink, board);
            foreach (var seat in Layout.Seats) if (seat.Side == side) Figure(sink, seat);
            // The cheer and the sway move vertices in the shader: the bounds hold them (ArenaLayout.SectionBounds).
            var bounds = new Bounds(); bounds.SetMinMax(min, max);
            var mesh = Keep(sink.ToMesh("Arena " + side, bounds));
            var stand = new GameObject("Stand " + side, typeof(MeshFilter), typeof(MeshRenderer));
            stand.transform.SetParent(transform, false);
            stand.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = stand.GetComponent<MeshRenderer>();
            r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            renderers.Add(r);
            Triangles += sink.Triangles; Vertices += sink.Count;
        }

        private void LateUpdate()
        {
            if (On == hidden) { if (On && renderers.Count == 0 && lastCourt != null) Build(lastCourt, lastCamera, lastSlack); Apply(); }
            if (!On || material == null) return;
            var app = AppBootstrap.Instance;
            if (app != null && applause == null) applause = app.GetComponent<RallyApplause>();
            if (app != null && replay == null) replay = app.GetComponent<ReplayPlayer>();
            bool paused = app == null || app.Clock == null || app.Clock.Paused || PointEndFreeze.Active;
            clock.Advance(Mathf.Min(Time.unscaledDeltaTime, 0.05f), paused, applause != null ? applause.Requests : 0, replay != null && replay.Playing);
            material.SetFloat(TimeId, clock.Time); material.SetFloat(CheerId, clock.Cheer);
        }
        private void Apply()
        {
            hidden = !On;
            foreach (var r in renderers) if (r != null) r.forceRenderingOff = hidden;
        }

        private void Clear()
        {
            foreach (var r in renderers) if (r != null) { r.gameObject.SetActive(false); Destroy(r.gameObject); }
            renderers.Clear();
            foreach (var o in owned) if (o != null) Destroy(o);
            owned.Clear(); material = null; Layout = null; builtKey = null; Triangles = 0; Vertices = 0;
            hidden = !On;
        }
        private void OnDestroy() => Clear();
        private T Keep<T>(T o) where T : Object { owned.Add(o); return o; }

        // Steps: the top, the face toward the court and the face toward the camera's side (+z). Parapets are a shade darker.
        private static readonly Color StepTop = new Color(0.11f, 0.15f, 0.24f), StepFace = new Color(0.07f, 0.09f, 0.14f), Parapet = new Color(0.05f, 0.08f, 0.13f);
        private static void Step(MeshSink sink, ArenaBox box)
        {
            Vector3 a = box.Min, b = box.Max;
            var face = box.Kind == ArenaBox.Parapet ? Parapet : StepFace;
            sink.Quad(new Vector3(a.x, b.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(b.x, b.y, b.z), new Vector3(a.x, b.y, b.z), Vector3.up, box.Kind == ArenaBox.Parapet ? Parapet : StepTop);
            if (box.Facing.z > 0.5f) sink.Quad(new Vector3(a.x, a.y, b.z), new Vector3(b.x, a.y, b.z), new Vector3(b.x, b.y, b.z), new Vector3(a.x, b.y, b.z), Vector3.forward, face);
            else
            {
                float x = box.Facing.x > 0 ? b.x : a.x;
                sink.Quad(new Vector3(x, a.y, a.z), new Vector3(x, a.y, b.z), new Vector3(x, b.y, b.z), new Vector3(x, b.y, a.z), box.Facing, face);
                sink.Quad(new Vector3(a.x, a.y, b.z), new Vector3(b.x, a.y, b.z), new Vector3(b.x, b.y, b.z), new Vector3(a.x, b.y, b.z), Vector3.forward, face);
            }
        }

        private static void Board(MeshSink sink, ArenaBoard board)
        {
            var c = board.Corners; var normal = Vector3.Cross(board.Right, board.Up);
            float v0 = 0.5f / AtlasHeight, v1 = (BoardRows - 0.5f) / AtlasHeight;
            sink.Quad(c[0], c[1], c[2], c[3], normal, Color.white, true, new Vector2(0, v0), new Vector2(1, v0), new Vector2(1, v1), new Vector2(0, v1));
        }

        // A seated spectator from a few boxes: lap, torso, two arms (the hands rise in the cheer), head and hair, and a cap peak
        // on one body shape. Local frame: Along (r), up (y), Facing (f); the back faces are never seen and are left out.
        private static readonly float[] TorsoHalf = { 0.16f, 0.19f, 0.21f };
        private static readonly Color Pants = new Color(0.16f, 0.17f, 0.22f);
        private static void Figure(MeshSink sink, ArenaSeat seat)
        {
            var look = seat.Look; float light = seat.Light;
            Color Lit(Vector3 c) => new Color(c.x * light, c.y * light, c.z * light, 0);
            Color shirt = Lit(CrowdPalette.Shirts[look.Shirt]), skin = Lit(CrowdPalette.Skins[look.Skin]), hair = Lit(CrowdPalette.Hairs[look.Hair]);
            Color pants = new Color(Pants.r * light, Pants.g * light, Pants.b * light, 0);
            float hw = TorsoHalf[look.Body];
            var f = new FigureFrame(seat);
            f.Box(sink, new Vector3(0, 0.30f, 0.10f), new Vector3(hw, 0.07f, 0.15f), pants, false, Faces.Front | Faces.Top);
            f.Box(sink, new Vector3(0, 0.60f, 0), new Vector3(hw, 0.20f, 0.11f), shirt, false, Faces.Front | Faces.Top | Faces.Sides);
            foreach (var s in new[] { -1f, 1f })
                f.Box(sink, new Vector3(s * (hw + 0.045f), 0.59f, 0.03f), new Vector3(0.04f, 0.19f, 0.05f), shirt, true, Faces.Front | Faces.Sides);
            f.Box(sink, new Vector3(0, 0.93f, 0), new Vector3(0.095f, 0.11f, 0.095f), skin, false, Faces.Front | Faces.Sides);
            f.Box(sink, new Vector3(0, 1.045f, -0.01f), new Vector3(0.1f, 0.03f, 0.1f), look.Body == 2 ? shirt : hair, false, Faces.Front | Faces.Top | Faces.Sides);
            if (look.Body == 2) f.Peak(sink, shirt);
        }

        [System.Flags] private enum Faces { Front = 1, Top = 2, Sides = 4 }
        private readonly struct FigureFrame
        {
            private readonly Vector3 origin, r, f; private readonly float phase; private readonly Vector2 along;
            public FigureFrame(ArenaSeat seat) { origin = seat.Position; r = seat.Along; f = seat.Facing; phase = seat.Look.Phase; along = new Vector2(r.x, r.z); }
            private Vector3 P(Vector3 local) => origin + r * local.x + Vector3.up * local.y + f * local.z;
            // Sway grows from the hips to the head; the hands (the bottom of an arm) carry the arm flag; every part cheers.
            private Vector4 Motion(Vector3 local, bool arm) => new Vector4(phase, Mathf.Clamp01((local.y - 0.35f) / 0.75f), arm && local.y < 0.5f ? 1 : 0, 1);
            public void Box(MeshSink sink, Vector3 c, Vector3 h, Color color, bool arm, Faces faces)
            {
                Vector3 Corner(float x, float y, float z) => c + new Vector3(x * h.x, y * h.y, z * h.z);
                if ((faces & Faces.Front) != 0) Face(sink, Corner(-1, -1, 1), Corner(1, -1, 1), Corner(1, 1, 1), Corner(-1, 1, 1), f, color, arm);
                if ((faces & Faces.Top) != 0) Face(sink, Corner(-1, 1, 1), Corner(1, 1, 1), Corner(1, 1, -1), Corner(-1, 1, -1), Vector3.up, color, arm);
                if ((faces & Faces.Sides) != 0)
                {
                    Face(sink, Corner(1, -1, 1), Corner(1, -1, -1), Corner(1, 1, -1), Corner(1, 1, 1), r, color, arm);
                    Face(sink, Corner(-1, -1, -1), Corner(-1, -1, 1), Corner(-1, 1, 1), Corner(-1, 1, -1), -r, color, arm);
                }
            }
            public void Peak(MeshSink sink, Color color) =>
                Face(sink, new Vector3(-0.09f, 1.02f, 0.09f), new Vector3(0.09f, 1.02f, 0.09f), new Vector3(0.09f, 1.03f, 0.2f), new Vector3(-0.09f, 1.03f, 0.2f), Vector3.up, color, false);
            private void Face(MeshSink sink, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color color, bool arm) =>
                sink.Quad(P(a), P(b), P(c), P(d), normal, color, false, WhiteTexel, WhiteTexel, WhiteTexel, WhiteTexel,
                    Motion(a, arm), Motion(b, arm), Motion(c, arm), Motion(d, arm), along);
        }

        // Collects one stand's vertices; Quad keeps the winding CourtView uses (front face toward the given normal).
        private sealed class MeshSink
        {
            private readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            private readonly List<Color32> c = new List<Color32>();
            private readonly List<Vector2> uv = new List<Vector2>(), axis = new List<Vector2>();
            private readonly List<Vector4> motion = new List<Vector4>();
            private readonly List<int> t = new List<int>();
            public int Count => v.Count;
            public int Triangles => t.Count / 3;
            // A still part (steps, boards): no sway, no cheer.
            public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 normal, Color color, bool selfLit = false) =>
                Quad(a, b, cc, d, normal, color, selfLit, WhiteTexel, WhiteTexel, WhiteTexel, WhiteTexel);
            public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 normal, Color color, bool selfLit, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud) =>
                Quad(a, b, cc, d, normal, color, selfLit, ua, ub, uc, ud, Vector4.zero, Vector4.zero, Vector4.zero, Vector4.zero, Vector2.zero);
            public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 normal, Color color, bool selfLit, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud,
                Vector4 ma, Vector4 mb, Vector4 mc, Vector4 md, Vector2 alongAxis)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(cc); v.Add(d);
                var col = (Color32)new Color(color.r, color.g, color.b, selfLit ? 1 : 0);
                for (int k = 0; k < 4; k++) { n.Add(normal); c.Add(col); axis.Add(alongAxis); }
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                motion.Add(ma); motion.Add(mb); motion.Add(mc); motion.Add(md);
                bool forward = Vector3.Dot(Vector3.Cross(b - a, cc - a), normal) > 0;
                if (forward) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
                else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
            }
            public Mesh ToMesh(string name, Bounds bounds)
            {
                var mesh = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetUVs(1, motion); mesh.SetUVs(2, axis);
                mesh.SetTriangles(t, 0, false);
                mesh.bounds = bounds;
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        // The board's own picture: the name in white and amber on a deep blue, with a thin amber rule; and the white block.
        private static Texture2D Atlas
        {
            get
            {
                if (atlas != null) return atlas;
                var coverage = ArenaLettering.Rasterize(ArenaLettering.GameName, AtlasWidth, BoardRows, out var word);
                var pixels = new Color32[AtlasWidth * AtlasHeight];
                Color ground = new Color(0.05f, 0.09f, 0.19f), groundTop = new Color(0.09f, 0.15f, 0.29f), ink = new Color(0.97f, 0.98f, 1f), amber = new Color(1f, 0.74f, 0.20f);
                for (int y = 0; y < AtlasHeight; y++)
                    for (int x = 0; x < AtlasWidth; x++)
                    {
                        Color color;
                        if (y >= 88) color = Color.white;
                        else if (y >= BoardRows) color = ground;
                        else
                        {
                            color = Color.Lerp(ground, groundTop, y / (float)BoardRows);
                            if (y >= 4 && y < 7) color = Color.Lerp(color, amber, 0.85f);
                            int i = y * AtlasWidth + x;
                            color = Color.Lerp(color, word[i] == 0 ? ink : amber, coverage[i]);
                        }
                        pixels[y * AtlasWidth + x] = color;
                    }
                atlas = new Texture2D(AtlasWidth, AtlasHeight, TextureFormat.RGBA32, true)
                    { name = "Arena atlas", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave };
                atlas.SetPixels32(pixels); atlas.Apply(true, true);
                return atlas;
            }
        }
    }
}
