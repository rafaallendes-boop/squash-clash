// Editor only: like ZStylizedPlayerCapture, it restores state through runtime seams that exist only in the editor.
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace SquashClash.Capture
{
    // Titan Motion evidence: a seeded Demo rally as a frame sequence at 60 frames per real second, so a set taken before a change and one taken
    // after it show the same play, frame by frame. Streams: the whole phone through the unchanged match camera and HUD (match), crops of that
    // same picture at full resolution, still over the court (court) and around each player (human, rival), and a close camera at the side of each
    // player (human-side, rival-side). frames.csv has what was drawn: bodies, hips, shoes, racket and contacts. Separate capture assembly: no regression counts.
    //   scripts/capture.sh <set> <dir> ZMotionCapture.SeededRallyFrameByFrame
    // and FrozenMoments_CostOfDrawing measures that same rally instead of filming it (cost.json).
    // Environment: SQUASH_MOTION_SEED (5), SQUASH_MOTION_SKIP seconds (2), SQUASH_MOTION_SECONDS (12), SQUASH_MOTION_LEVEL Easy|Medium|Hard.
    // To look at one stroke quickly: SQUASH_MOTION_STREAMS (all, or a list as rival-side,match) and SQUASH_MOTION_DRAW from-to,from-to in frames: the
    // rest of the rally still runs and frames.csv is still whole. SQUASH_MOTION_OLD=1 draws the previous figures with the same play;
    // SQUASH_MOTION_RACKET=1 the proposal about rule E1 (the player's racket meets the ball as it is hit).
    // SQUASH_MOTION_MATCH=points plays a match with its serves instead of a rally; SQUASH_MOTION_LEFT=1 gives the player the left hand;
    // SQUASH_MOTION_STYLE=Fondista|Definidor|Completo picks the rival and SQUASH_MOTION_ENERGY=0..100 starts both with that energy;
    // SQUASH_MOTION_MISS=ms is the player's timing error, so points end; SQUASH_MOTION_COURT=Barrio|Cobre|Noche|Show picks the court;
    // SQUASH_MOTION_LINE=Straight|Cross|Drop|Boast and SQUASH_MOTION_POWER=Medium|Strong say what the player hits (the rival volleys strong cross drives).
    public sealed class ZMotionCapture
    {
        private const int Width = 1206, Height = 2622, Top = 186, Bottom = 102;
        private const int CropWidth = 520, CropHeight = 620, SideWidth = 520, SideHeight = 620;
        private const int FirstLayer = 28;
        private const float Frame = 1f / 60;
        private AppBootstrap app; private ShotController controller; private SwingView swing; private StrokeFx fx; private RallyDirector rally;
        private readonly CharacterView[] figures = new CharacterView[2];
        private readonly PointReactionPose[] poses = new PointReactionPose[2];
        private readonly UnityEngine.Camera[] side = new UnityEngine.Camera[2];
        private readonly RenderTexture[] sideTarget = new RenderTexture[2];
        private readonly float[] from = { 1, 1 };
        private readonly Vector2[] centre = new Vector2[2];
        private UnityEngine.Camera camera; private RenderTexture target; private PanelSettings panel;
        private double now;
        private int humanStrokes, rivalStrokes;
        private long posing; // stopwatch ticks spent posing both figures in the last frame
        private ProfilerRecorder garbage; // the project's reliable counter of allocations: GC.GetAllocatedBytesForCurrentThread is always 0 here

        private static readonly string[] TouchedPrefs = { FirstRunFlow.LevelKey, "sc.firstRun.guidedRally", Handedness.Key };
        private sealed class Saved
        {
            public int?[] Prefs; public int FrameRate; public float Volume, CaptureDelta; public bool? OpenAtBoot;
            public (bool on, Vector2 screen, Rect safe) SafeArea; public string MetricsOverride, Metrics; public bool Motion, Tired;
        }
        private Saved saved;

        private static string Env(string name, string fallback)
        {
            string value = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
        private static readonly string[] Folders = { "match", "human", "rival", "human-side", "rival-side", "court" };
        private static bool Wanted(string folder)
        {
            string streams = Env("SQUASH_MOTION_STREAMS", "all");
            return streams == "all" || Array.IndexOf(streams.Split(','), folder) >= 0;
        }
        private static float Number(string name, float fallback) =>
            float.Parse(Env(name, fallback.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);

        private void SaveState()
        {
            if (saved != null) return;
            saved = new Saved
            {
                Prefs = Array.ConvertAll(TouchedPrefs, key => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null),
                FrameRate = Application.targetFrameRate, Volume = AudioListener.volume, CaptureDelta = Time.captureDeltaTime,
                OpenAtBoot = FirstRunFlow.OpenAtBootOverride, SafeArea = SafeAreaLayout.Simulation,
                MetricsOverride = AppBootstrap.MetricsDirectoryOverride, Motion = AthleteMotion.Enabled, Tired = TiredPose.Enabled,
                Metrics = Path.Combine(Path.GetTempPath(), "squashclash-capture-metrics-" + Guid.NewGuid().ToString("N"))
            };
            Directory.CreateDirectory(saved.Metrics);
            AppBootstrap.MetricsDirectoryOverride = saved.Metrics;
        }

        private void RestoreState()
        {
            if (saved == null) return;
            var s = saved; saved = null;
            try
            {
                for (int i = 0; i < TouchedPrefs.Length; i++)
                    if (s.Prefs[i].HasValue) PlayerPrefs.SetInt(TouchedPrefs[i], s.Prefs[i].Value); else PlayerPrefs.DeleteKey(TouchedPrefs[i]);
                PlayerPrefs.Save();
            }
            finally
            {
                PointEndFreeze.Reset(); AthleteLight.Silhouettes = AthleteModel.Hands = true; AthleteMotion.RacketMeetsTheBall = false; AthleteMotion.Enabled = s.Motion; TiredPose.Enabled = s.Tired;
                Application.targetFrameRate = s.FrameRate; AudioListener.volume = s.Volume; Time.captureDeltaTime = s.CaptureDelta;
                FirstRunFlow.OpenAtBootOverride = s.OpenAtBoot; SafeAreaLayout.Simulation = s.SafeArea;
                AppBootstrap.MetricsDirectoryOverride = s.MetricsOverride;
                if (Directory.Exists(s.Metrics)) Directory.Delete(s.Metrics, true);
            }
        }

        private IEnumerator Boot()
        {
            SaveState(); FirstRunFlow.OpenAtBoot = false; AthleteMotion.Enabled = AthleteLight.Silhouettes = AthleteModel.Hands = Env("SQUASH_MOTION_OLD", "0") != "1";
            AthleteMotion.RacketMeetsTheBall = Env("SQUASH_MOTION_RACKET", "0") == "1";
            if (AppBootstrap.Instance != null) { UnityEngine.Object.Destroy(AppBootstrap.Instance.gameObject); yield return null; }
            SafeAreaLayout.Simulate(new Vector2(Width, Height), new Rect(0, Bottom, Width, Height - Top - Bottom));
            yield return SceneManager.LoadSceneAsync("Main"); yield return null; yield return null;
            app = AppBootstrap.Instance; app.GetComponent<ResumeOverlay>().Continue(); app.Clock.Paused = false; app.DevTools = false;
            app.SetCourtTheme((CourtThemeId)Enum.Parse(typeof(CourtThemeId), Env("SQUASH_MOTION_COURT", nameof(CourtThemeId.Show))));
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults, "motion capture", app.Build.Label), new List<string>());
            float energy = Number("SQUASH_MOTION_ENERGY", -1); if (energy >= 0) { TiredPose.Enabled = true; app.Tuning.Set("fatigue.enabled", 1); }
            app.Tuning.Set("launcher.repeatSeconds", 0); app.LaunchCurrent();
            controller = app.GetComponent<ShotController>(); swing = app.GetComponent<SwingView>(); fx = app.GetComponent<StrokeFx>(); rally = app.Rally;
            for (int f = 0; f < 2; f++)
            {
                var player = f == 0 ? app.Players.Human : app.Players.Rival;
                figures[f] = player.Find("Figure").GetComponent<CharacterView>();
                poses[f] = figures[f].GetComponent<PointReactionPose>();
            }
            figures[0].SetProfile(PlayerCatalog.ReferenceId); figures[1].SetProfile(PlayerCatalog.FinisherId);
            yield return null; yield return null;
            app.enabled = app.Host.enabled = controller.enabled = swing.enabled = fx.enabled = rally.enabled = false;
            for (int f = 0; f < 2; f++) figures[f].enabled = poses[f].enabled = false;
            Application.targetFrameRate = -1; Time.captureDeltaTime = Frame;
            now = 1000; PointEndFreeze.Now = () => now;
            camera = UnityEngine.Camera.main; target = new RenderTexture(Width, Height, 24); target.Create();
            camera.targetTexture = target; camera.aspect = Width / (float)Height;
            for (int f = 0; f < 2; f++)
            {
                sideTarget[f] = new RenderTexture(SideWidth, SideHeight, 24) { antiAliasing = 4 }; sideTarget[f].Create();
                side[f] = new GameObject("Motion side camera " + f).AddComponent<UnityEngine.Camera>(); side[f].CopyFrom(camera);
                side[f].targetTexture = sideTarget[f]; side[f].aspect = SideWidth / (float)SideHeight; side[f].fieldOfView = 34;
                // Each close camera leaves the other player out: they cross in front of it.
                foreach (var part in figures[f].GetComponentsInChildren<Transform>(true)) part.gameObject.layer = FirstLayer + f;
                camera.cullingMask |= 1 << (FirstLayer + f);
            }
            for (int f = 0; f < 2; f++) side[f].cullingMask = camera.cullingMask & ~(1 << (FirstLayer + 1 - f));
            var document = app.GetComponent<UIDocument>(); panel = document.panelSettings; panel.targetTexture = target;
            var root = document.rootVisualElement; root.Q("dev-bar")?.RemoveFromHierarchy();
            foreach (var id in new[] { "dev-toggle", "dev-panel", "shot-overlay" }) { var e = root.Q(id); if (e != null) e.style.display = DisplayStyle.None; }
            rally.Autopilot = true; rally.AutopilotTimingSigmaMs = Number("SQUASH_MOTION_MISS", 0); rally.Seed = (long)Number("SQUASH_MOTION_SEED", 5);
            rally.Level = (AiLevel)Enum.Parse(typeof(AiLevel), Env("SQUASH_MOTION_LEVEL", nameof(AiLevel.Medium)));
            Handedness.Left = Env("SQUASH_MOTION_LEFT", "0") == "1";
            string style = Env("SQUASH_MOTION_STYLE", ""); if (style != "") rally.StyleOverride = (RivalStyleId)Enum.Parse(typeof(RivalStyleId), style);
            if (energy >= 0) rally.SetTestEnergy(energy);
            rally.AutopilotLine = (ShotLine)Enum.Parse(typeof(ShotLine), Env("SQUASH_MOTION_LINE", rally.AutopilotLine.ToString()));
            rally.AutopilotPower = (ShotPower)Enum.Parse(typeof(ShotPower), Env("SQUASH_MOTION_POWER", rally.AutopilotPower.ToString()));
            int points = (int)Number("SQUASH_MOTION_MATCH", 0);
            if (points > 0) { rally.SetParams(new RallyParams { MatchTarget = points, MatchMargin = 1 }); Assert.That(rally.StartMatch(), Is.True); }
            else Assert.That(rally.StartMode(), Is.True);
            humanStrokes = fx.HumanStrokes; rivalStrokes = fx.RivalStrokes;
            yield return null; yield return null;
        }

        private IEnumerator Shutdown()
        {
            try
            {
                if (panel != null) panel.targetTexture = null;
                if (camera != null) camera.targetTexture = null;
                for (int f = 0; f < 2; f++)
                {
                    if (side[f] != null) { UnityEngine.Object.Destroy(side[f].gameObject); side[f] = null; }
                    if (sideTarget[f] != null) { sideTarget[f].Release(); UnityEngine.Object.Destroy(sideTarget[f]); sideTarget[f] = null; }
                }
                if (target != null) { target.Release(); UnityEngine.Object.Destroy(target); target = null; }
                if (app != null) { UnityEngine.Object.Destroy(app.gameObject); app = null; }
                yield return null;
            }
            finally { RestoreState(); }
        }
        [UnityTearDown] public IEnumerator Cleanup() { yield return Shutdown(); }

        // One frame of the app at 60 fps, in the order the app runs it.
        private void Advance()
        {
            app.Host.Advance(1d / 60); controller.ProcessPending(); rally.Tick(); now += 1d / 60;
            swing.Tick(Frame); fx.Tick(Frame);
            if (garbage.Valid) { garbage.Reset(); garbage.Start(); }
            long start = Stopwatch.GetTimestamp();
            if (!PointEndFreeze.Active) foreach (var figure in figures) figure.Animate(Frame);
            posing = Stopwatch.GetTimestamp() - start;
            if (garbage.Valid) garbage.Stop();
            foreach (var pose in poses) pose.Apply();
        }

        private static void Write(RenderTexture source, RectInt r, string path)
        {
            var previous = RenderTexture.active; RenderTexture.active = source;
            var image = new Texture2D(r.width, r.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(r.x, r.y, r.width, r.height), 0, 0, false);
            RenderTexture.active = previous;
            File.WriteAllBytes(path, image.EncodeToJPG(92)); UnityEngine.Object.Destroy(image);
        }

        // What a frame costs on this machine. Moments of the rally are drawn many times over with one thing changed at a time, in turns, so that a
        // machine that is busy or hot hurts every variant alike; the GPU is waited for. The phone's own numbers need the phone.
        [UnityTest, Timeout(600000)] public IEnumerator FrozenMoments_CostOfDrawing()
        {
            const int moments = 10, rounds = 6, draws = 24;
            string directory = Path.Combine(Env("SQUASH_CAPTURE_DIR", Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "capture")), Env("SQUASH_CAPTURE_SET", "motion"));
            Directory.CreateDirectory(directory);
            yield return Boot();
            for (int f = 0; f < 2; f++) side[f].gameObject.SetActive(false);
            var smooth = new RenderTexture(Width, Height, 24) { antiAliasing = 4 }; smooth.Create();
            var probe = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            bool silhouettes = AthleteLight.Silhouettes; var theme = app.ActiveCourtTheme;
            string[] names = { "drawn", "no silhouettes", "msaa 4x" };
            var spent = new[] { new List<double>(), new List<double>(), new List<double>() }; var stats = new long[3, 3]; var pose = new List<double>();
            void Use(int v)
            {
                AthleteLight.Silhouettes = silhouettes && v != 1; AthleteLight.ApplyCast(VisualKit.Silhouette, theme);
                camera.targetTexture = v == 2 ? smooth : target;
            }
            for (int i = 0; i < 120; i++) { Advance(); if (i % 60 == 0) yield return null; }
            garbage = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "GC.Alloc", 64, ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            GC.KeepAlive(new byte[64]); garbage.Stop(); Assert.That(garbage.Count, Is.EqualTo(1), "control: the counter sees one allocation");
            int allocated = 0, allocating = 0;
            for (int m = 0; m < moments; m++)
            {
                for (int i = 0; i < 72; i++) { Advance(); pose.Add(posing * 1e6 / Stopwatch.Frequency); allocated += garbage.Count; if (garbage.Count > 0) allocating++; }
                for (int v = 0; v < 3; v++)
                {
                    Use(v); yield return null; yield return null;
                    stats[v, 0] += UnityEditor.UnityStats.drawCalls; stats[v, 1] += UnityEditor.UnityStats.setPassCalls; stats[v, 2] += UnityEditor.UnityStats.triangles;
                }
                for (int r = 0; r < rounds; r++)
                    for (int k = 0; k < 3; k++)
                    {
                        int v = r % 2 == 0 ? k : 2 - k; Use(v);
                        camera.Render(); Wait(); // nothing of the variant before it is left in the queue
                        long start = Stopwatch.GetTimestamp();
                        for (int d = 0; d < draws; d++) camera.Render();
                        Wait();
                        spent[v].Add((Stopwatch.GetTimestamp() - start) * 1e3 / Stopwatch.Frequency / draws);
                    }
            }
            void Wait() { var was = RenderTexture.active; RenderTexture.active = camera.targetTexture; probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = was; }
            string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
            double At(List<double> list, double part) { var sorted = new List<double>(list); sorted.Sort(); return sorted[Mathf.Min(sorted.Count - 1, (int)(sorted.Count * part))]; }
            var json = new StringBuilder("{\"device\":\"" + SystemInfo.graphicsDeviceName + "\",\"size\":\"" + Width + "x" + Height + "\",\"poseMicrosP50\":" + N(At(pose, .5)) + ",\"poseMicrosP95\":" + N(At(pose, .95)) + ",\"poseAllocations\":" + allocated + ",\"framesThatAllocate\":" + allocating + ",\"frames\":" + pose.Count);
            for (int v = 0; v < 3; v++)
                json.Append(",\"" + names[v] + "\":{\"msP25\":" + N(At(spent[v], .25)) + ",\"msP50\":" + N(At(spent[v], .5)) + ",\"msP75\":" + N(At(spent[v], .75)) + ",\"drawCalls\":" + N(stats[v, 0] / (double)moments) +
                    ",\"setPass\":" + N(stats[v, 1] / (double)moments) + ",\"triangles\":" + N(stats[v, 2] / (double)moments) + "}");
            File.WriteAllText(Path.Combine(directory, "cost.json"), json.Append("}\n").ToString());
            garbage.Dispose(); Use(0); smooth.Release(); UnityEngine.Object.Destroy(smooth); UnityEngine.Object.Destroy(probe);
            yield return Shutdown();
            Debug.Log("[SquashClash] motion cost: " + json);
        }

        private void PlaceSideCameras()
        {
            for (int f = 0; f < 2; f++)
            {
                // The side is chosen when a reception begins and kept until the next one, away from the nearer wall.
                bool own = rally.Phase == (f == 0 ? RallyPhase.HumanReception : RallyPhase.RivalReception);
                var body = f == 0 ? rally.Human : rally.Rival;
                if (own && body.Reacting) from[f] = (f == 0 ? rally.HumanPlan.Stance.x : rally.RivalPlan.Stance.x) < 3.2f ? 1 : -1;
                var look = figures[f].transform.parent.position; look.y = .78f;
                var offset = new Vector3(3.0f * from[f], .75f, 1.55f);
                side[f].transform.SetPositionAndRotation(look + offset, Quaternion.LookRotation(-offset, Vector3.up));
            }
        }

        [UnityTest, Timeout(1800000)] public IEnumerator SeededRallyFrameByFrame()
        {
            string directory = Path.Combine(Env("SQUASH_CAPTURE_DIR", Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "capture")),
                Env("SQUASH_CAPTURE_SET", "motion"));
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
            Directory.CreateDirectory(directory);
            foreach (string folder in Folders) if (Wanted(folder)) Directory.CreateDirectory(Path.Combine(directory, folder));
            yield return Boot();
            int skip = Mathf.RoundToInt(Number("SQUASH_MOTION_SKIP", 2) * 60), count = Mathf.RoundToInt(Number("SQUASH_MOTION_SECONDS", 12) * 60);
            for (int i = 0; i < skip; i++) { Advance(); if (i % 60 == 0) yield return null; }
            var small = new RenderTexture(Width / 2, Height / 2, 0); small.Create();
            var csv = new StringBuilder("frame,rally,who,bodyPhase,rootX,rootZ,speed,hipX,hipY,hipZ,lX,lY,lZ,rX,rY,rZ,racketX,racketY,racketZ,racketSign,lunge,split,prep,recover,yaw,move,stroke,shape,power,due,lead,lDown,rDown,coil,ballX,ballY,ballZ,meetX,meetY,meetZ,neckX,neckY,neckZ,headX,headY,headZ,handX,handY,handZ,hipU,hipV,neckU,neckV,headU,headV,racketU,racketV,handU,handV\n");
            string N(float v) => v.ToString("0.0000", CultureInfo.InvariantCulture);
            var ranges = Array.ConvertAll(Env("SQUASH_MOTION_DRAW", "0-" + (count - 1)).Split(','), range => Array.ConvertAll(range.Split('-'), int.Parse));
            var arms = Array.ConvertAll(figures, figure => new FigureArms(figure.transform));
            for (int f = 0; f < 2; f++) side[f].gameObject.SetActive(Wanted(Folders[3 + f]));
            for (int i = 0; i < count; i++)
            {
                Advance(); PlaceSideCameras();
                bool drawn = Array.Exists(ranges, range => i >= range[0] && i <= range[1]);
                if (drawn) { app.GetComponent<RallyHud>().Refresh(); yield return null; } // the cameras draw
                string name = i.ToString("0000") + ".jpg";
                if (drawn && Wanted("match"))
                {
                    Graphics.Blit(target, small);
                    Write(small, new RectInt(0, 0, small.width, small.height), Path.Combine(directory, "match", name));
                }
                if (drawn && Wanted("court")) Write(target, new RectInt(63, 592, 1080, 800), Path.Combine(directory, "court", name));
                for (int f = 0; f < 2; f++)
                {
                    var root = figures[f].transform.parent.position;
                    var at = camera.WorldToViewportPoint(new Vector3(root.x, .78f, root.z));
                    var wanted = new Vector2(at.x * Width, at.y * Height);
                    centre[f] = i == 0 || (wanted - centre[f]).magnitude > 240 ? wanted : Vector2.Lerp(centre[f], wanted, .25f);
                    if (drawn && Wanted(Folders[1 + f])) Write(target, new RectInt(Mathf.Clamp((int)centre[f].x - CropWidth / 2, 0, Width - CropWidth),
                        Mathf.Clamp((int)centre[f].y - CropHeight / 2, 0, Height - CropHeight), CropWidth, CropHeight), Path.Combine(directory, Folders[1 + f], name));
                    if (drawn && Wanted(Folders[3 + f])) Write(sideTarget[f], new RectInt(0, 0, SideWidth, SideHeight), Path.Combine(directory, Folders[3 + f], name));
                    var figure = figures[f]; var body = f == 0 ? rally.Human : rally.Rival;
                    int strokes = f == 0 ? fx.HumanStrokes : fx.RivalStrokes; bool struck = strokes != (f == 0 ? humanStrokes : rivalStrokes);
                    if (f == 0) humanStrokes = strokes; else rivalStrokes = strokes;
                    var hip = figure.transform.TransformPoint(figure.HipLocal);
                    var left = figure.transform.TransformPoint(figure.ShoeLocal(0)); var right = figure.transform.TransformPoint(figure.ShoeLocal(1));
                    var racket = figure.transform.TransformPoint(figure.RacketLocalPosition);
                    csv.Append(i).Append(',').Append(rally.Phase).Append(',').Append(f == 0 ? "human" : "rival").Append(',').Append(body.Phase);
                    foreach (float v in new[] { root.x, root.z, body.Speed, hip.x, hip.y, hip.z, left.x, left.y, left.z, right.x, right.y, right.z, racket.x, racket.y, racket.z,
                        figure.RacketSign, figure.Lunge, figure.SplitOpen, figure.EarlyPrep, figure.Recover, figure.Yaw, figure.Move })
                        csv.Append(',').Append(N(v));
                    csv.Append(',').Append(struck ? 1 : 0).Append(',').Append(figure.Shape).Append(',').Append(N(figure.StrokePower));
                    // The contact the body is preparing for: seconds to it (99 when there is none) and where it is.
                    var feet = figure.Motion.Feet.Feet; var cue = figure.Stroke; var ball = app.Host.RenderPosition;
                    csv.Append(',').Append(N(cue.Exists ? cue.Seconds : 99)).Append(',').Append(figure.Motion.LeadFoot).Append(',').Append(feet[0].Down ? 1 : 0).Append(',').Append(feet[1].Down ? 1 : 0);
                    foreach (float v in new[] { figure.Motion.Coil, ball.x, ball.y, ball.z, cue.Contact.x, cue.Contact.y, cue.Contact.z }) csv.Append(',').Append(N(v));
                    // The trunk, the head and the racket hand, in the court and in pixels of the match picture.
                    var torso = figure.transform.Find("Torso"); var neck = torso.TransformPoint(new Vector3(0, .5f, 0)); var head = figure.transform.Find("Head").position;
                    var hand = figure.transform.TransformPoint(arms[f].Wrist(figure.RacketHand < 0 ? 1 : 0));
                    foreach (var at3 in new[] { neck, head, hand }) csv.Append(',').Append(N(at3.x)).Append(',').Append(N(at3.y)).Append(',').Append(N(at3.z));
                    foreach (var at3 in new[] { hip, neck, head, racket, hand }) { var seen = camera.WorldToViewportPoint(at3); csv.Append(',').Append(N(seen.x * Width)).Append(',').Append(N(seen.y * Height)); }
                    csv.Append('\n');
                }
            }
            File.WriteAllText(Path.Combine(directory, "frames.csv"), csv.ToString());
            small.Release(); UnityEngine.Object.Destroy(small);
            yield return Shutdown();
            Debug.Log("[SquashClash] motion capture: " + directory + " (" + count + " frames)");
        }
    }
}
#endif
