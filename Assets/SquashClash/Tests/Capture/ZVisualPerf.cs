using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Diagnostics;
using Unity.Profiling;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Capture
{
    // Editor-only measurement for the art pass: a rally in Demo running freely (no frame cap) with the real components.
    // It reports frame time, render statistics and managed allocation per frame, and the cost of the art-pass components
    // when they exist (looked up by name so the same file also measures a build without them). Not a gate: the iPhone
    // p95 is measured on the device by the PO.
    public sealed class ZVisualPerf
    {
        private AppBootstrap app;
        private UnityEngine.Camera camera;
        private PanelSettings panel;
        private RenderTexture target, previousCameraTarget, previousPanelTarget;
        private float previousAspect;private bool aspectWasAutomatic;
        private int previousVSync, previousFrameRate;
        private bool match;

        [SetUp]
        public void SaveFrameSettings()
        {
            previousVSync = QualitySettings.vSyncCount;
            previousFrameRate = Application.targetFrameRate;
            // Titan Motion (spec 2026-12-25-titan-motion): SQUASH_PERF_MOTION=old measures the figures as they were, flat only drops their
            // silhouettes on the floor; unset, nothing changes.
            string motion = Environment.GetEnvironmentVariable("SQUASH_PERF_MOTION");
            if (motion == "old") AthleteMotion.Enabled = AthleteModel.Hands = false;
            if (motion == "old" || motion == "flat") AthleteLight.Silhouettes = false;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Main") return;
            app = AppBootstrap.Instance;
            if (match) app.DevTools = false;
        }

        [UnityTearDown]
        public IEnumerator RestoreMeasurementState()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            AthleteMotion.Enabled = AthleteModel.Hands = AthleteLight.Silhouettes = true;
            QualitySettings.vSyncCount = previousVSync;
            Application.targetFrameRate = previousFrameRate;
            if (panel != null) panel.targetTexture = previousPanelTarget;
            if (camera != null && target != null)
            {
                camera.targetTexture = previousCameraTarget;
                // Assigning Camera.aspect fixes it: an aspect that was automatic goes back to automatic.
                if (aspectWasAutomatic) camera.ResetAspect(); else camera.aspect = previousAspect;
            }
            if (target != null)
            {
                target.Release();
                UnityEngine.Object.Destroy(target);
            }
            string metrics = app != null ? app.Metrics?.CurrentFilePath : null;
            if (app != null) UnityEngine.Object.Destroy(app.gameObject);
            yield return null;
            if (metrics != null && File.Exists(metrics)) File.Delete(metrics);
        }

        [UnityTest] public IEnumerator Measure()
        {
            string set=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET");if(string.IsNullOrEmpty(set))set="scratch";
            string root=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR");
            if(string.IsNullOrEmpty(root))root=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Logs","capture");
            Directory.CreateDirectory(root);
            if(AppBootstrap.Instance!=null){UnityEngine.Object.Destroy(AppBootstrap.Instance.gameObject);yield return null;}
            match = set.StartsWith("match-", StringComparison.Ordinal);
            SceneManager.sceneLoaded += OnSceneLoaded;
            yield return SceneManager.LoadSceneAsync("Main");
            SceneManager.sceneLoaded -= OnSceneLoaded;
            yield return null;yield return null;
            app.GetComponent<ResumeOverlay>().Continue();app.Clock.Paused=false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults,"Perf",app.Build.Label),new List<string>());
            app.Tuning.Set("launcher.repeatSeconds",0);app.LaunchCurrent();
            // Court looks (spec 2026-12-13-canchas): SQUASH_PERF_THEME=barrio|cobre|noche measures that court; unset, nothing changes.
            string theme=Environment.GetEnvironmentVariable("SQUASH_PERF_THEME");
            if(!string.IsNullOrEmpty(theme))app.SetCourtTheme(SquashClash.Core.Court.CourtThemes.Parse(theme));
            var rally=app.Rally;rally.Autopilot=true;rally.AutopilotTimingSigmaMs=15;rally.Level=AiLevel.Medium;rally.Seed=5;
            if (match)
            {
                // Player HUD, neutral movement and score enabled. The other mode retains
                // the historical unrestricted Demo for comparable measurements.
                rally.AutopilotTimingSigmaMs = 30;
                rally.Seed = 9;
                const string key = SquashClash.Runtime.Players.PlayerSelection.PublicPreferenceKey;
                var saved = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
                PlayerPrefs.SetString(key, SquashClash.Core.Players.PlayerCatalog.ReferenceId);
                try { Assert.That(rally.StartMatch(), Is.True); }
                finally
                {
                    if (saved == null) PlayerPrefs.DeleteKey(key);
                    else PlayerPrefs.SetString(key, saved);
                }
            }
            else Assert.That(rally.StartMode(),Is.True);
            camera = UnityEngine.Camera.main;
            previousCameraTarget = camera.targetTexture;
            previousAspect = camera.aspect;
            aspectWasAutomatic = Mathf.Approximately(previousAspect, previousCameraTarget != null ? previousCameraTarget.width / (float)previousCameraTarget.height : camera.pixelWidth / (float)camera.pixelHeight);
            target = new RenderTexture(1206, 2622, 24);
            target.Create();
            camera.targetTexture = target;
            camera.aspect = 1206f / 2622;
            if (match)
            {
                panel = app.GetComponent<UIDocument>().panelSettings;
                previousPanelTarget = panel.targetTexture;
                panel.targetTexture = target;
            }
            QualitySettings.vSyncCount=0;
            for(int i=0;i<120;i++)yield return null; // warm-up at the app's 60 fps cap
            Application.targetFrameRate=-1;
            for(int i=0;i<60;i++)yield return null;
            // Twenty seconds of real time, so whole points are played whatever the frame rate.
            const int capacity=400000;const double seconds=20;var ms=new double[capacity];int frames=0;long batches=0,setPass=0,triangles=0,maxBatches=0;
            long bytes=0,maxBytes=0;int gen0=GC.CollectionCount(0);
            using var gc=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory,"GC Allocated In Frame");
            var cpu = new FrameTimeStats();
            var gpu = new FrameTimeStats();
            var main = new FrameTimeStats();
            var sampler = app.GetComponent<FrameTimingSampler>();
            var lastSample = sampler.SampleSerial;
            using var thread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
            using var calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var textures = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Texture Memory");
            long drawCalls=0, peakTextures=0;
            app.FrameStats.ResetSession();
            long firstFlight = app.Host.LaunchId;
            double started=Time.realtimeSinceStartupAsDouble;
            while(frames<capacity&&Time.realtimeSinceStartupAsDouble-started<seconds)
            {
                yield return null;ms[frames++]=Time.unscaledDeltaTime*1000.0;
                if (sampler.SampleSerial != lastSample)
                {
                    lastSample = sampler.SampleSerial;
                    if (!double.IsNaN(sampler.CpuMs)) cpu.Add(sampler.CpuMs);
                    if (!double.IsNaN(sampler.GpuMs)) gpu.Add(sampler.GpuMs);
                }
                if (thread.Valid && thread.LastValue > 0) main.Add(thread.LastValue / 1e6);
                if (calls.Valid) drawCalls += calls.LastValue;
                if (textures.Valid) peakTextures = Math.Max(peakTextures, textures.LastValue);
                long frameBytes=gc.Valid?gc.LastValue:-1;bytes+=frameBytes;maxBytes=Math.Max(maxBytes,frameBytes);
#if UNITY_EDITOR
                batches+=UnityEditor.UnityStats.batches;setPass+=UnityEditor.UnityStats.setPassCalls;triangles+=UnityEditor.UnityStats.triangles;
                maxBatches=Math.Max(maxBatches,UnityEditor.UnityStats.batches);
#endif
            }
            int collections=GC.CollectionCount(0)-gen0;
            Array.Resize(ref ms,frames);
            Array.Sort(ms);
            int renderers=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
            // Art-pass components, if present: direct cost of one pose update per figure.
            double figureMicros=-1;long figureBytes=-1;int figures=0;
            var type=Type.GetType("SquashClash.Runtime.Visual.CharacterView, SquashClash.Runtime");
            if(type!=null)
            {
                var animate=type.GetMethod("Animate");var views=UnityEngine.Object.FindObjectsByType(type,FindObjectsSortMode.None);figures=views.Length;
                var call=new List<Action<float>>();
                foreach(var view in views)call.Add((Action<float>)Delegate.CreateDelegate(typeof(Action<float>),view,animate));
                foreach(var c in call)c(1f/60);
                int gcBefore=GC.CollectionCount(0);long before=GC.GetTotalMemory(false);var watch=Stopwatch.StartNew();
                const int loops=2000;
                for(int i=0;i<loops;i++)foreach(var c in call)c(1f/60);
                watch.Stop();figureBytes=GC.CollectionCount(0)!=gcBefore?-2:Math.Max(0,GC.GetTotalMemory(false)-before)/loops;
                figureMicros=watch.Elapsed.TotalMilliseconds*1000/loops;
            }
            // Feel-pass views, if present: managed bytes of one Tick each (stroke effects, impact effects, HUD), measured on this thread.
            long feelBytes=-1;double feelMicros=-1;
            var ticks=new List<Action<float>>();
            foreach(var name in new[]{"SquashClash.Runtime.Visual.StrokeFx","SquashClash.Runtime.Visual.ImpactFx","SquashClash.Runtime.Rally.RallyHud"})
            {
                var view=Type.GetType(name+", SquashClash.Runtime");var tick=view?.GetMethod("Tick",new[]{typeof(float)});var instance=view!=null?app.GetComponent(view):null;
                if(tick!=null&&instance!=null)ticks.Add((Action<float>)Delegate.CreateDelegate(typeof(Action<float>),instance,tick));
            }
            if(ticks.Count>0)
            {
                foreach(var t in ticks)t(1f/240);
                const int loops=2000;long before=GC.GetAllocatedBytesForCurrentThread();var watch=Stopwatch.StartNew();
                for(int i=0;i<loops;i++)foreach(var t in ticks)t(1f/240);
                watch.Stop();feelBytes=(GC.GetAllocatedBytesForCurrentThread()-before)/loops;feelMicros=watch.Elapsed.TotalMilliseconds*1000/loops;
            }
            string F(double v)=>v.ToString("0.###",CultureInfo.InvariantCulture);
            string P95(FrameTimeStats stats) => stats.SessionFrames > 0 && !double.IsInfinity(stats.SessionPercentile(95))
                ? F(stats.SessionPercentile(95)) : "null";
            string json="{\"set\":\""+set+"\",\"seconds\":"+F(seconds)+",\"frames\":"+frames+",\"frameMsP50\":"+F(ms[frames/2])+",\"frameMsP95\":"+F(ms[(int)(frames*.95)])+",\"frameMsP99\":"+F(ms[(int)(frames*.99)])+
                ",\"statsFrames\":"+app.FrameStats.SessionFrames+",\"statsP95Ms\":"+P95(app.FrameStats)+
                ",\"mainThreadP95Ms\":"+P95(main)+",\"cpuSamples\":"+cpu.SessionFrames+",\"cpuP95Ms\":"+P95(cpu)+
                ",\"gpuSamples\":"+gpu.SessionFrames+",\"gpuP95Ms\":"+P95(gpu)+
                ",\"drawCallsAvg\":"+(drawCalls>0?F(drawCalls/(double)frames):"null")+
                ",\"texturePeakBytes\":"+(peakTextures>0?peakTextures.ToString():"null")+",\"textureCurrentBytes\":"+Texture.currentTextureMemory+
                ",\"batchesAvg\":"+F(batches/(double)frames)+",\"batchesMax\":"+maxBatches+",\"setPassAvg\":"+F(setPass/(double)frames)+",\"trianglesAvg\":"+F(triangles/(double)frames)+
                ",\"renderers\":"+renderers+",\"gcBytesPerFrameAvg\":"+F(bytes/(double)frames)+",\"gcBytesPerFrameMax\":"+maxBytes+",\"gen0Collections\":"+collections+
                ",\"feelViews\":"+ticks.Count+",\"feelTickMicrosPerFrame\":"+F(feelMicros)+",\"feelTickBytesPerFrame\":"+feelBytes+",\"figures\":"+figures+",\"figurePoseMicrosPerFrame\":"+F(figureMicros)+",\"figurePoseBytesPerFrame\":"+figureBytes+
                ",\"launches\":"+(app.Host.LaunchId-firstFlight)+",\"pointsPlayed\":"+rally.PointsPlayed+",\"courtTheme\":\""+app.ActiveCourtTheme+"\",\"unity\":\""+Application.unityVersion+"\",\"device\":\""+SystemInfo.deviceModel+"\"}";
            File.WriteAllText(Path.Combine(root,"perf-"+set+".json"),json+"\n");
            UnityEngine.Debug.Log("[SquashClash] perf "+json);
        }
    }
}
