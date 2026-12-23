using System.Collections.Generic;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using UnityEngine;

namespace SquashClash.Runtime.Shot
{
    // «Academia de golpes»: the zone the ball in play has to land in, painted on the floor (and its band on the front wall when the stroke
    // asks for a height), and the word under the court: the hint while the ball comes, where it went once it bounces. View only: it reads the
    // drill and the host, and nothing in the game reads it.
    public sealed class AcademyZoneView : MonoBehaviour
    {
        private const float Lift = .012f, Border = .05f;
        private static readonly Color Fill = new Color(.918f, .98f, .322f, .2f), Edge = new Color(.918f, .98f, .322f, .85f);

        private AppBootstrap app;
        private ShotNoteView notes;
        private MeshRenderer body;
        private Mesh mesh;
        private Material material;
        private long shownLaunch = -1;
        private bool landed;

        public bool Shown { get; private set; }
        public AcademyZone Zone { get; private set; }

        public void Initialize(AppBootstrap app)
        {
            if (this.app != null)
                return;
            this.app = app;
            notes = app.GetComponent<ShotNoteView>();
        }

        private void LateUpdate() => Tick();

        public void Tick()
        {
            var mode = app != null ? app.ShotDrill : null;
            var stroke = mode?.Current?.Drill.Stroke;
            Shown = stroke.HasValue && mode.BallLaunch >= 0 && !app.Rally.Active;
            if (!Shown)
            {
                shownLaunch = -1;
                if (body != null)
                    body.enabled = false;
                return;
            }

            if (app.Host.LaunchId != shownLaunch)
            {
                shownLaunch = app.Host.LaunchId;
                landed = false;
                Zone = Academy.Zone(stroke.Value, mode.BallLaunch, app.Host.ActiveConfig.Court);
                Draw(Zone);
                notes?.ShowText(Academy.Hint(stroke.Value));
            }
            body.enabled = true;

            if (landed || mode.LastLanding == AcademyLanding.None || app.Host.Current.Step < mode.LastLandingStep)
                return;
            landed = true;
            string text = Academy.LandingText(mode.LastLanding);
            if (mode.LastLanding == AcademyLanding.Zone)
                notes?.ShowGood(text);
            else
                notes?.ShowText(text);
        }

        private void Draw(AcademyZone zone)
        {
            if (body == null)
            {
                material = new Material(Resources.Load<Shader>("Legibility")) { name = "Academy zone" };
                // Under the timing ring, the reticle and the shadows, which are transparent too.
                material.renderQueue = 2990;
                mesh = new Mesh { name = "Academy zone" };
                var go = new GameObject("Academy zone");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                body = go.AddComponent<MeshRenderer>();
                body.sharedMaterial = material;
                body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                body.receiveShadows = false;
            }

            var points = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            Panel(points, colors, triangles, new Vector3(0, Lift, 0), Vector3.right, Vector3.forward, zone.XMin, zone.XMax, zone.ZMin, zone.ZMax);
            if (zone.HasWall)
                Panel(points, colors, triangles, new Vector3(0, 0, Lift), Vector3.right, Vector3.up, zone.XMin, zone.XMax, zone.WallMin, zone.WallMax);
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        // A translucent rectangle inside a solid line.
        private static void Panel(List<Vector3> points, List<Color> colors, List<int> triangles, Vector3 origin, Vector3 u, Vector3 v, float u0, float u1, float v0, float v1)
        {
            void Quad(float a0, float a1, float b0, float b1, Color color)
            {
                int first = points.Count;
                points.Add(origin + u * a0 + v * b0);
                points.Add(origin + u * a1 + v * b0);
                points.Add(origin + u * a1 + v * b1);
                points.Add(origin + u * a0 + v * b1);
                for (int i = 0; i < 4; i++)
                    colors.Add(color);
                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            Quad(u0 + Border, u1 - Border, v0 + Border, v1 - Border, Fill);
            Quad(u0, u1, v0, v0 + Border, Edge);
            Quad(u0, u1, v1 - Border, v1, Edge);
            Quad(u0, u0 + Border, v0 + Border, v1 - Border, Edge);
            Quad(u1 - Border, u1, v0 + Border, v1 - Border, Edge);
        }

        private void OnDestroy()
        {
            if (mesh != null)
                Destroy(mesh);
            if (material != null)
                Destroy(material);
        }
    }
}
