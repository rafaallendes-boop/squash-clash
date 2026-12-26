using System;
using System.Collections.Generic;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Physics;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.Rendering;

namespace SquashClash.Runtime.Court
{
    public sealed class CourtView : MonoBehaviour
    {
        private static readonly int CrowdMotion = Shader.PropertyToID("_CrowdMotion");
        private static readonly int ArenaCue = Shader.PropertyToID("_ArenaCue");
        private readonly ArenaReaction reaction = new ArenaReaction();
        private Vector4 cue;
        private const float SitBeforeServeSeconds = .5f;
        private GameObject geometry;
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private Material courtMaterial;
        private AppBootstrap app;
        private RallyDirector rally;
        private ReplayPlayer replay;
        private ResumeOverlay resume;
        private Vector4 crowdState;
        private RallyPhase lastCrowdPhase;
        private int lastCrowdPoint;
        private float breathingTime, reactionAge;
        private readonly FloorFigure[] drawn = new FloorFigure[2];
        private readonly CharacterView[] views = new CharacterView[2];
        private readonly MeshRenderer[] skins = new MeshRenderer[2];
        private readonly int[] dressed = new int[2];

        internal void BindCrowd(AppBootstrap app, RallyDirector rally, ReplayPlayer replay)
        {
            if (this.rally != null) this.rally.PointEnded -= PointClosed;
            this.app = app;
            this.rally = rally;
            this.replay = replay;
            rally.PointEnded += PointClosed;
            resume = app.GetComponent<ResumeOverlay>();
        }

        private void PointClosed(PointResult point)
        {
            reactionAge = 0;
            reaction.Close(rally.Match, point);
        }

        private float Remaining => (float)(rally.WaitBetweenPoints - rally.PauseElapsed);

        // Read the phase at draw time, even if the next serve began after LateUpdate.
        internal float CameraPush => rally == null || !rally.Active || replay == null ? 0 :
            reaction.Push(rally.Phase, reactionAge, Remaining, rally.HumanServePause, replay.Playing);

        private void LateUpdate()
        {
            TickCrowd(Mathf.Min(Time.unscaledDeltaTime, .05f));
            TrackFigures();
        }

        // Tells the floor where the drawn players are (the varnish of the Show Court). Public so a test can call it by hand.
        public void TrackFigures()
        {
            if (courtMaterial == null || app == null || Theme != CourtThemeId.Show || !FloorReflection.Enabled) return;
            for (int i = 0; i < drawn.Length; i++)
            {
                var player = i == 0 ? app.Players.Human : app.Players.Rival;
                if (views[i] == null && player != null)
                {
                    views[i] = player.GetComponentInChildren<CharacterView>(true);
                    skins[i] = views[i] != null ? views[i].GetComponentInChildren<MeshRenderer>(true) : null;
                    dressed[i] = 0;
                }
                var figure = drawn[i];
                if (views[i] != null && dressed[i] != views[i].LookVersion)
                {
                    dressed[i] = views[i].LookVersion;
                    var kit = views[i].Look.Kit;
                    figure.Shirt = kit.Shirt;
                    figure.Shorts = kit.Shorts;
                }
                // During a replay the live figures are hidden and the floor belongs to its copies.
                var seen = replay.Playing && replay.Stage != null ? replay.Stage.Figure(i)
                    : skins[i] != null && !skins[i].forceRenderingOff && skins[i].gameObject.activeInHierarchy ? player : null;
                figure.Strength = seen != null ? 1 : 0;
                if (seen != null) figure.Feet = seen == player ? views[i].Standing : replay.Stage.Standing(i);
                figure.Feet.y = 0;
                drawn[i] = figure;
                FloorReflection.Tell(courtMaterial, i, figure);
            }
        }

        public void TickCrowd(float dt)
        {
            if (courtMaterial == null || app == null) return;
            if (replay.Playing || !rally.Active)
            {
                SetCue(Vector4.zero);
                SetCrowdMotion(Vector4.zero);
                return;
            }
            if (app.Clock.Paused || resume.IsVisible || PointEndFreeze.Active) return;

            var phase = rally.Phase;
            if (lastCrowdPhase != phase || lastCrowdPoint != rally.PointsPlayed)
            {
                lastCrowdPhase = phase;
                lastCrowdPoint = rally.PointsPlayed;
                reactionAge = 0;
            }

            breathingTime = Mathf.Repeat(breathingTime + dt, 2f);
            float participation = 0, standing = 1;
            if ((phase == RallyPhase.PointOver || phase == RallyPhase.MatchOver) &&
                rally.LastPoint is PointResult point && point.Winner.HasValue)
            {
                reactionAge = Mathf.Min(reactionAge + dt, 4f);
                if (phase == RallyPhase.MatchOver)
                {
                    participation = .9f;
                }
                else
                {
                    participation = point.Shots <= 3 ? .27f : point.Shots < LongRally.ApplauseShots ? .43f : .63f;
                    standing = Mathf.Clamp01(Remaining / SitBeforeServeSeconds);
                }
            }
            if (rally.Stage != null) participation *= rally.Stage.CrowdScale;
            SetCue(reaction.Cue(phase, reactionAge, Remaining));
            SetCrowdMotion(new Vector4(breathingTime, participation, reactionAge, standing));
        }

        private void SetCue(Vector4 value)
        {
            if (cue == value) return;
            cue = value;
            courtMaterial.SetVector(ArenaCue, cue);
        }

        private void SetCrowdMotion(Vector4 motion)
        {
            if (crowdState == motion) return;
            crowdState = motion;
            courtMaterial.SetVector(CrowdMotion, motion);
        }

        // The court look this view was built with (set at the top of every Build).
        public CourtThemeId Theme { get; private set; } = CourtThemeId.Cobre;
        // The court's shared material, for the scenery only the clip draws (ClipBackdrop).
        internal Material SceneryMaterial => courtMaterial;
        public void Build(CourtDimensions d) => Build(d, CourtThemeId.Cobre);
        public void Build(CourtDimensions d, CourtThemeId theme)
        {
            Theme = theme;
            var palette = CourtPalette.For(theme);
            AthleteLight.Apply(VisualKit.Toon, theme);
            AthleteLight.ApplyCast(VisualKit.Silhouette, theme);
            Clear();
            geometry = new GameObject("Geometry");
            geometry.transform.SetParent(transform, false);

            // Keep the individual, named planes and bands inspectable. The rear glass
            // (including its inward-facing out line) must not obscure the spectator view.
            var club = new CobreClub(palette);
            Surface(SurfaceId.Floor, d.Width, d.Length, CobreClub.Floor);
            Surface(SurfaceId.FrontWall, d.Width, d.WallHeight, CobreClub.Front);
            Surface(SurfaceId.LeftWall, d.Length, d.WallHeight, CobreClub.Side);
            Surface(SurfaceId.RightWall, d.Length, d.WallHeight, CobreClub.Side);
            Surface(SurfaceId.BackWall, d.Width, d.WallHeight, CobreClub.White);

            var lines = new GameObject("Lines");
            lines.transform.SetParent(geometry.transform, false);
            foreach (var band in CourtLines.Build(d))
            {
                var normal = CourtDimensions.InwardNormal(band.Surface);
                var offset = normal * .001f;
                var growth = band.Growth * band.Width;
                Quad(band.Id.ToString(), lines.transform, new[] {
                    World(band.Surface, band.A, d) + offset,
                    World(band.Surface, band.B, d) + offset,
                    World(band.Surface, band.B + growth, d) + offset,
                    World(band.Surface, band.A + growth, d) + offset },
                    normal, CobreClub.White, palette.Line, band.Surface != SurfaceId.BackWall);
            }

            Quad("TinPanel", geometry.transform, new[] {
                new Vector3(0, 0, .0005f), new Vector3(d.Width, 0, .0005f),
                new Vector3(d.Width, d.TinTop, .0005f), new Vector3(0, d.TinTop, .0005f) },
                Vector3.forward, CobreClub.Tin, Color.white);

            courtMaterial = Keep(new Material(Resources.Load<Shader>("Visual/CobreCourt")) { name = "Cobre" });
            courtMaterial.SetTexture("_BaseMap", Resources.Load<Texture2D>(CourtPalette.AtlasPath(theme)));
            ArenaReaction.Light(courtMaterial, d, palette);
            FloorReflection.Apply(courtMaterial, d, theme);
            courtMaterial.SetVector(ArenaCue, cue);
            courtMaterial.SetVector(CrowdMotion, crowdState);
            Draw(club.Build(d), courtMaterial);
            var glass = Keep(VisualKit.NewFx("Reflections", Color.white, false, Texture2D.whiteTexture));
            Draw(CobreClub.Glass(d, palette), glass);

            void Surface(SurfaceId id, float width, float height, Rect patch)
            {
                var vertices = new[] { World(id, Vector2.zero, d), World(id, new Vector2(width, 0), d),
                    World(id, new Vector2(width, height), d), World(id, new Vector2(0, height), d) };
                // The back plane has its own transparent draw, only where the glass catches light.
                Quad(id.ToString(), geometry.transform, vertices, CourtDimensions.InwardNormal(id), patch,
                    Color.white, id != SurfaceId.BackWall).AddComponent<SurfaceTag>().Surface = id;
            }

            GameObject Quad(string name, Transform parent, Vector3[] vertices, Vector3 normal, Rect patch,
                Color32 tint, bool opaque = true)
            {
                var mesh = Keep(new Mesh { name = name, vertices = vertices });
                var forward = Vector3.Dot(Vector3.Cross(vertices[1] - vertices[0], vertices[2] - vertices[0]), normal) > 0;
                mesh.triangles = forward ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 };
                mesh.RecalculateNormals();
                if (opaque) club.Face(vertices[0], vertices[1], vertices[2], vertices[3], tint, tint, patch);
                var item = new GameObject(name, typeof(MeshFilter));
                item.transform.SetParent(parent, false);
                item.GetComponent<MeshFilter>().sharedMesh = mesh;
                return item;
            }
        }

        private void Draw(Mesh mesh, Material material)
        {
            var item = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(geometry.transform, false);
            item.GetComponent<MeshFilter>().sharedMesh = Keep(mesh);
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        private static Vector3 World(SurfaceId surface, Vector2 uv, CourtDimensions d)
        {
            switch (surface)
            {
                case SurfaceId.FrontWall: return new Vector3(uv.x, uv.y, 0);
                case SurfaceId.BackWall: return new Vector3(uv.x, uv.y, d.Length);
                case SurfaceId.LeftWall: return new Vector3(d.Width, uv.y, uv.x);
                case SurfaceId.RightWall: return new Vector3(0, uv.y, uv.x);
                case SurfaceId.Floor: return new Vector3(uv.x, 0, uv.y);
                default: throw new ArgumentOutOfRangeException(nameof(surface));
            }
        }

        private T Keep<T>(T resource) where T : UnityEngine.Object { owned.Add(resource); return resource; }

        private void Clear()
        {
            courtMaterial = null;
            if (geometry != null)
            {
                geometry.SetActive(false);
                geometry.transform.SetParent(null);
                Destroy(geometry);
                geometry = null;
            }
            foreach (var resource in owned) if (resource != null) Destroy(resource);
            owned.Clear();
        }
        private void OnDestroy()
        {
            if (rally != null) rally.PointEnded -= PointClosed;
            Clear();
        }
    }
}
