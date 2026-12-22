using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using SquashClash.Core.Diagnostics;
using SquashClash.Core.Config;
using SquashClash.Core.Localization;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Physics;
using SquashClash.Core.Simulation;
using SquashClash.Core.Court;
using SquashClash.Runtime.Camera;
using SquashClash.Runtime.Feedback;
using UnityEngine;
using UnityEngine.UIElements;

// Captures (editor only) restore the boot state they change and keep their metrics out of the app's own folder. The seams they use
// exist only in the editor, so a Player (even one built with its tests) never opens the runtime to the capture assembly.
#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("SquashClash.Capture")]
#endif

namespace SquashClash.Runtime.App
{
    [RequireComponent(typeof(UIDocument), typeof(BallSimulationHost), typeof(ResumeOverlay))]
    public sealed class AppBootstrap : MonoBehaviour
    {
        public static AppBootstrap Instance { get; private set; }
        public BuildInfo Build { get; private set; }
        public SquashClash.Runtime.Ball.BallSimulationHost Host => GetComponent<SquashClash.Runtime.Ball.BallSimulationHost>();
        public ParamSet Params { get; private set; }
        public EffectiveConfig Config { get; private set; }

        public TuningState Tuning { get; private set; }
        public PresetStore Presets { get; private set; }
        public MetricsLog Metrics { get; private set; }
        public UserMetrics UserEvents {get;private set;}
        private SquashClash.Runtime.Rally.RallyDirector userRally;
        private SquashClash.Core.Rally.MatchScore userMatch;
        public FrameTimeStats FrameStats { get; private set; }
        public int MetricsSeed { get; private set; }
        public string ActivePresetName { get; private set; }
        public string ActivePresetFileHash { get; private set; }
        public BallSimulationHost Ball => Host;
        public SimClock Clock => Host.Clock;
        public bool DevHasInputFocus=>diagnosticsFocused&&!diagnosticsPaused;
        [Serializable] private sealed class DevControlRecord
        {
            public string control,stage,reason,activeLaunchHash;
            public double timeReal;public bool accepted,paused,focused,devOpen;
        }
        // Called only by DEV controls; no gesture samples or ball state are changed.
        public void RecordDevControl(string control,bool accepted,string reason,string stage="result")
        {
            if(Metrics==null||Host.ActiveConfig==null)return;
            var input=GetComponent<SquashClash.Runtime.Input.TouchInputAdapter>();
            var record=new DevControlRecord {control=control,stage=stage,reason=reason,accepted=accepted,
                timeReal=input?.ReadRealTime()??Time.realtimeSinceStartupAsDouble,paused=Clock.Paused,
                focused=DevHasInputFocus,devOpen=input?.BlockedByUi??false,activeLaunchHash=Host.ActiveConfig.Hash};
            Metrics.Write("dev-control",EffectiveConfig.From(Tuning.Applied),ActivePresetName,ActivePresetFileHash,
                Tuning.PendingKeys.Count,MetricsSeed,Comparable(0),Clock.DroppedSinceRestart,JsonUtility.ToJson(record));
        }
        public SquashClash.Runtime.Shot.PracticeMode Practice=>GetComponent<SquashClash.Runtime.Shot.PracticeMode>();
        public SquashClash.Runtime.Rally.RallyDirector Rally=>GetComponent<SquashClash.Runtime.Rally.RallyDirector>();
        public SquashClash.Runtime.Shot.ShotDrillMode ShotDrill=>GetComponent<SquashClash.Runtime.Shot.ShotDrillMode>();
        public PlaceholderPlayers Players=>placeholderPlayers;
        // First run: true when the build carries the developer tools (dev, debug, editor). Prod shows only the player's controls.
        public bool DevTools {get;set;}
        public SquashClash.Runtime.Menu.FirstRunFlow FirstRun=>GetComponent<SquashClash.Runtime.Menu.FirstRunFlow>();
        public SquashClash.Runtime.Audio.AudioScape Scape=>GetComponent<SquashClash.Runtime.Audio.AudioScape>();
        public SquashClash.Runtime.Audio.MusicPlayer Music=>GetComponent<SquashClash.Runtime.Audio.MusicPlayer>();
        public void LaunchCurrent()
        {
            if(Practice?.TryLaunchCurrent()==true)return;
            Host.Launch(EffectiveConfig.From(Tuning.ApplyPending()));
        }
        public void ReplayCurrent()
        {
            if(Host.ActiveConfig==null)return;
            if(Practice?.Enabled==true){LaunchCurrent();return;}
            var source=Host.ActiveConfig.Source;
            foreach(var def in ParamCatalog.All)
                if(def.Apply==ApplyClass.Immediate)source=source.With(def.Key,Tuning.Applied.Get(def.Key));
            Host.Replay(EffectiveConfig.From(source));
        }
        public void SetPresetIdentity(string name,string fileHash)
        {
            FlushFrames();ActivePresetName=name;ActivePresetFileHash=fileHash;
        }
        private double repeatElapsed;
        private bool discardRepeatResume;
        public void TickRepeat(double seconds)
        {
            if(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
            if(discardRepeatResume){discardRepeatResume=false;repeatElapsed=0;return;}
            if(Practice?.Enabled==true){repeatElapsed=0;return;}
            var interval=Tuning.Applied.Get("launcher.repeatSeconds");
            if(interval<=0||Clock==null||Clock.Paused||diagnosticsPaused||!diagnosticsFocused){repeatElapsed=0;return;}
            repeatElapsed+=seconds;
            if(repeatElapsed>=interval){repeatElapsed=0;ReplayCurrent();}
        }
        private void OnTuningChanged(string key)
        {
            // Physical edits stay pending. Immediate consumers use the applied set without touching the flight.
            if(!ParamCatalog.TryGet(key,out var def)||def.Apply!=ApplyClass.Immediate||Clock==null)return;
            FlushFrames();Params=Tuning.Applied;
            if(key.StartsWith("camera.",StringComparison.Ordinal))cameraRig.Apply(Params,Config.Court);
            if(key=="placeholders.visible"||key.StartsWith("rival.",StringComparison.Ordinal)||key.StartsWith("human.",StringComparison.Ordinal)&&Practice?.Enabled!=true)
            {
                var drawing=Params;
                if(Practice?.Enabled==true)drawing=drawing.With("human.x",Host.ActiveConfig.Source.Get("human.x")).With("human.z",Host.ActiveConfig.Source.Get("human.z"));
                placeholderPlayers.Apply(drawing);
            }
            if(key=="debug.slowMotion")Clock.DebugSlowMotion=Params.Get(key);
            if(key=="launcher.repeatSeconds")repeatElapsed=0;
        }
        private readonly FrameTimeStats segmentFrames=new FrameTimeStats(),segmentCpu=new FrameTimeStats(),segmentGpu=new FrameTimeStats();
        private ThermalMonitor thermal;
        private FrameTimingSampler timing;
        private EffectiveConfig segmentConfig;
        private double segmentSeconds;
        private long droppedAtSegmentStart,segmentDroppedSinceRestart,lastTimingSerial,over250MsFrames;
        private int gcAtSegmentStart,segmentSeed;
        private string segmentPhase="free";
        private bool diagnosticsPaused,diagnosticsFocused=true,discardDiagnosticsResume;

        public void RecordDiagnosticsFrame(double seconds)
        {
            if(Metrics==null||segmentConfig==null||diagnosticsPaused||!diagnosticsFocused)return;
            if(discardDiagnosticsResume){discardDiagnosticsResume=false;return;}
            if(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
            if(seconds==0)return;
            if(segmentPhase!=Metrics.Phase){FlushFrames();timing.RestartCapture();}
            double ms=seconds*1000;
            FrameStats.Add(ms);segmentFrames.Add(ms);segmentSeconds+=seconds;if(ms>250)over250MsFrames++;
            if(timing.SampleSerial!=lastTimingSerial)
            {
                lastTimingSerial=timing.SampleSerial;
                if(!double.IsNaN(timing.CpuMs))segmentCpu.Add(timing.CpuMs);
                if(!double.IsNaN(timing.GpuMs))segmentGpu.Add(timing.GpuMs);
            }
            segmentDroppedSinceRestart=Host.Clock.DroppedSinceRestart;
            if(segmentSeconds>=10)FlushFrames();
        }
        public void SetMetricsPhase(string phase,int seed=0)
        {
            if(Metrics==null)return;
            if(Metrics.Phase==phase&&MetricsSeed==seed)return;
            FlushFrames();Metrics.Phase=phase;MetricsSeed=seed;ResetSegment();timing.RestartCapture();
        }
        private void ResetSegment()
        {
            segmentFrames.ResetSession();segmentCpu.ResetSession();segmentGpu.ResetSession();segmentSeconds=0;over250MsFrames=0;
            droppedAtSegmentStart=Host.Clock?.DroppedSteps??0;segmentDroppedSinceRestart=Host.Clock?.DroppedSinceRestart??0;
            gcAtSegmentStart=GC.CollectionCount(0);lastTimingSerial=timing?.SampleSerial??0;
            segmentPhase=Metrics?.Phase??"free";segmentSeed=MetricsSeed;
        }
        private bool Comparable(long dropped)=>Build.profile!="debug"&&!Host.Clock.MetricsInvalid&&dropped==0;
        private void FlushFrames()
        {
            if(Metrics==null||segmentConfig==null||segmentFrames.SessionFrames==0)return;
            var cfg=segmentConfig;var phase=segmentPhase;var seed=segmentSeed;var currentPhase=Metrics.Phase;
            long dropped=Host.Clock.DroppedSteps-droppedAtSegmentStart,sinceRestart=segmentDroppedSinceRestart;
            bool valid=Comparable(dropped);
            // Fixed numeric schema; unknown/overflow percentiles are JSON null, never a fabricated zero.
            var payload=FormattableString.Invariant($@"{{
                ""frames"":{segmentFrames.SessionFrames},""seconds"":{Number(segmentSeconds)},
                ""p50Ms"":{Number(segmentFrames.SessionPercentile(50))},""p95Ms"":{Number(segmentFrames.SessionPercentile(95))},""p99Ms"":{Number(segmentFrames.SessionPercentile(99))},
                ""histogramResolutionMs"":0.1,""over250MsFrames"":{over250MsFrames},
                ""longFramesPerMinute33Ms"":{Number(segmentFrames.SessionLongFramesPerMinute(33))},
                ""cpuSamples"":{segmentCpu.SessionFrames},""cpuP95Ms"":{Number(segmentCpu.SessionPercentile(95))},""cpuP95Over250Ms"":{Bool(double.IsInfinity(segmentCpu.SessionPercentile(95)))},
                ""gpuSamples"":{segmentGpu.SessionFrames},""gpuP95Ms"":{Number(segmentGpu.SessionPercentile(95))},""gpuP95Over250Ms"":{Bool(double.IsInfinity(segmentGpu.SessionPercentile(95)))},
                ""gcGen0"":{GC.CollectionCount(0)-gcAtSegmentStart},""thermalCurrent"":""{thermal.Current}"",""thermalWorst"":""{thermal.WorstThisSession}"",
                ""dropped"":{Bool(dropped>0)},""droppedSteps"":{dropped},""sessionFrames"":{FrameStats.SessionFrames},""sessionMinutes"":{Number(FrameStats.SessionMinutes)}
            }}");
            ResetSegment(); // Includes any GC caused by writing this record in the next segment.
            Metrics.Phase=phase;
            Metrics.Write("frames",cfg,ActivePresetName,ActivePresetFileHash,Tuning.PendingKeys.Count,seed,valid,sinceRestart,payload);
            Metrics.Phase=currentPhase;
        }
        private static string Number(double value)=>double.IsNaN(value)||double.IsInfinity(value)?"null":value.ToString("R",CultureInfo.InvariantCulture);
        private static string Bool(bool value)=>value?"true":"false";
        private static string FileHash(string text)
        {
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","").ToLowerInvariant();
        }
        private void LateUpdate()
        {
            if (Host.ActiveConfig != null && !Clock.Paused) cameraRig.Tick(Host.RenderPosition, Time.unscaledDeltaTime);
            RecordDiagnosticsFrame(Time.unscaledDeltaTime);
        }

        [SerializeField] private CourtView courtView;
        [SerializeField] private BallView ballView;
        internal BallView LiveBall => ballView;
        private CourtDimensions shownCourt;
        [SerializeField] private PlaceholderPlayers placeholderPlayers;
        [SerializeField] private CourtCameraRig cameraRig;

        private Label fpsLabel;
        private int frames;
        private float elapsed;
        private double startedAt;
        private bool reportedDisplay;

#if UNITY_EDITOR
        internal static bool? EditorOrBatchOverride { get; set; }
        // Captures: the folder MetricsLog writes to, so a capture never prunes the app's metrics or touches its install-id.txt.
        // Null (the default, and always outside the editor): Application.persistentDataPath/metrics.
        internal static string MetricsDirectoryOverride { get; set; }
#endif
        private static string MetricsDirectory =>
#if UNITY_EDITOR
            MetricsDirectoryOverride ??
#endif
            Path.Combine(Application.persistentDataPath, "metrics");
        internal static bool EditorOrBatch =>
#if UNITY_EDITOR
            EditorOrBatchOverride ??
#endif
            (Application.isEditor || Application.isBatchMode);

        private void Awake()
        {
            Instance = this;
            // English (spec 2026-12-11-ingles): a device build follows the iPhone's language; the editor, the tests and AutoQA stay in Spanish.
            // «Ajustes» (docs/reviews/2026-12-11-ajustes.md): on a device, the player's stored choice (Español / English) wins over the iPhone.
            bool editorOrBatch = EditorOrBatch;
            Loc.Current = LanguageSettings.AtBoot(PlayerPrefs.GetInt(LanguageSettings.Key, 0), Application.systemLanguage.ToString(), editorOrBatch);
            Haptics.LoadPlayerPreference(editorOrBatch);
            Application.targetFrameRate = 60;
            startedAt = Time.realtimeSinceStartupAsDouble;
            var metadata = Resources.Load<TextAsset>("BuildInfo");
            if (metadata != null)
                Build = BuildInfo.FromJson(metadata.text);
#if UNITY_EDITOR
            else
                Build = new BuildInfo { version = Application.version, gitHash = "editor", profile = "editor", unityVersion = Application.unityVersion };
#endif
            if (Build == null)
                throw new InvalidOperationException("Missing build metadata. Use scripts/build-ios.sh.");
            var defaults = Resources.Load<TextAsset>("DefaultPreset");
            if (defaults == null) throw new InvalidOperationException("Missing DefaultPreset.json.");
            var defaultSet=PresetCodec.LoadDefault(defaults.text);
            Presets=new PresetStore(Path.Combine(Application.persistentDataPath,"presets"));
            var warnings=new List<string>();
            Params=Presets.LoadStartup(defaultSet,warnings,out var presetName,out var presetHash);
            ActivePresetName=presetName;ActivePresetFileHash=presetHash??FileHash(defaults.text);
            Tuning=new TuningState(defaultSet,Params);Config=EffectiveConfig.From(Params);
            foreach(var warning in warnings)Debug.LogWarning("[SquashClash] "+warning);
            Metrics=new MetricsLog(MetricsDirectory,Build);FrameStats=new FrameTimeStats();
            UserEvents=new UserMetrics(WriteUserEvent,()=>Time.realtimeSinceStartupAsDouble);UserEvents.StartSession();
            thermal=gameObject.AddComponent<ThermalMonitor>();timing=gameObject.AddComponent<FrameTimingSampler>();
            var hasPanel = Type.GetType("SquashClash.DevPanel.DevPanelBootstrap, SquashClash.DevPanel") != null;
            DevTools = hasPanel;
#if SQUASH_DEV
            const bool squashDev = true;
#else
            const bool squashDev = false;
#endif
            Debug.Log($"[SquashClash] boot {Build.Label} devpanel={(hasPanel ? "present" : "absent")} development={Debug.isDebugBuild} squashDev={squashDev} unity={Application.unityVersion} lang={Loc.Current}");
        }

        private void Start()
        {
            if (courtView == null || placeholderPlayers == null || cameraRig == null || ballView == null)
                throw new InvalidOperationException("The main scene must reference court, camera and players.");

            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;
            root.style.alignItems = Align.Center;
            root.style.paddingTop = 60;
            // Device robustness: from here on the top padding follows the phone's safe area.
            gameObject.AddComponent<SafeAreaLayout>().Initialize(root);
            root.style.backgroundColor = Color.clear;
            var header = new VisualElement { name = "boot-header", pickingMode = PickingMode.Ignore };
            header.style.alignItems = Align.Center;
            header.style.maxWidth = Length.Percent(94);
            header.style.paddingLeft = 12;
            header.style.paddingRight = 12;
            header.style.paddingTop = 8;
            header.style.paddingBottom = 8;
            header.style.backgroundColor = new Color(0.025f, 0.06f, 0.08f, 0.85f);
            root.Add(header);
            var title = new Label(GameBrand.Title + " — First Ball") { name = "boot-title", pickingMode = PickingMode.Ignore };
            title.style.fontSize = 18;
            title.style.color = Color.white;
            header.Add(title);
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.marginTop = 4;
            header.Add(row);
            var buildLabel = new Label(Build.Label) { name = "build-label", pickingMode = PickingMode.Ignore };
            buildLabel.style.fontSize = 13;
            buildLabel.style.color = new Color(0.77f, 0.85f, 0.88f);
            row.Add(buildLabel);
            fpsLabel = new Label("… FPS") { name = "fps-label", pickingMode = PickingMode.Ignore };
            fpsLabel.style.fontSize = 13;
            fpsLabel.style.marginLeft = 12;
            fpsLabel.style.color = new Color(0.72f, 0.93f, 0.83f);
            row.Add(fpsLabel);
            var physX = new PhysXBallSimulationFactory();
            Host.Initialize(new IBallSimulationFactory[] { physX, new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold) },
                new SimClock(Config.Physics.StepHz, Config.Tempo));
            Host.Launched += OnLaunched;
            Tuning.Changed += OnTuningChanged;
            GetComponent<ResumeOverlay>().Initialize(Host.Clock);
            ballView.Initialize(Host, Config.Physics.BallRadius);
            Host.Launch(Config);
            var aids=gameObject.AddComponent<LegibilityAids>();aids.Initialize(Host, Tuning, ballView);
            var input=gameObject.AddComponent<SquashClash.Runtime.Input.TouchInputAdapter>();
            var reticle=new GameObject("First Shot aim").AddComponent<SquashClash.Runtime.Shot.AimReticleView>();
            reticle.transform.SetParent(transform,false);
            var preview=gameObject.AddComponent<SquashClash.Runtime.Shot.GesturePreview>();preview.Initialize(this,input,reticle);
            var shot=gameObject.AddComponent<SquashClash.Runtime.Shot.ShotController>();shot.Initialize(this);preview.AttachShotController(shot);
            gameObject.AddComponent<SquashClash.Runtime.Shot.BoastPreviewView>().Initialize(this,preview,shot);
            gameObject.AddComponent<SquashClash.Runtime.Shot.PracticeTask>().Initialize(this,shot);
            var practice=gameObject.AddComponent<SquashClash.Runtime.Shot.PracticeMode>();practice.Initialize(this,shot);
            var rally=gameObject.AddComponent<SquashClash.Runtime.Rally.RallyDirector>();rally.Initialize(this,shot,practice,placeholderPlayers);
            gameObject.AddComponent<SquashClash.Runtime.Shot.AssistedCoach>().Initialize(shot,rally);
            gameObject.AddComponent<SquashClash.Runtime.Shot.ShotDrillMode>().Initialize(this,shot,practice,rally);
            gameObject.AddComponent<SquashClash.Runtime.Visual.RivalServeRitualView>().Initialize(this,rally,ballView,aids);
            userRally=rally;rally.RallyStarted+=OnUserRallyStarted;rally.PointEnded+=OnUserPointEnded;rally.ModeChanged+=OnUserModeChanged;
            var hud=gameObject.AddComponent<SquashClash.Runtime.Rally.RallyHud>();hud.Initialize(this,rally,header);
            gameObject.AddComponent<SquashClash.Runtime.Visual.ImpactFx>().Initialize(this,cameraRig);
            gameObject.AddComponent<SquashClash.Runtime.Visual.StrokeFx>().Initialize(this,cameraRig);
            var replayRecorder=gameObject.AddComponent<SquashClash.Runtime.Visual.ReplayRecorder>();replayRecorder.Initialize(this,rally,shot,ballView,placeholderPlayers);
            var replayPlayer=gameObject.AddComponent<SquashClash.Runtime.Visual.ReplayPlayer>();
            replayPlayer.Initialize(this,rally,replayRecorder,ballView,placeholderPlayers,aids);
            gameObject.AddComponent<SquashClash.Runtime.Visual.ClipExporter>().Initialize(this,rally,replayRecorder,replayPlayer);
            courtView.BindCrowd(this,rally,replayPlayer);
            cameraRig.Venue = courtView;
            if(Config.Source.GetBool("practice.enabled"))LaunchCurrent();
            // Last: the start menu opens over a court that is already running (and pauses it) on a normal launch.
            gameObject.AddComponent<SquashClash.Runtime.Audio.AudioScape>().Initialize(this);
            gameObject.AddComponent<SquashClash.Runtime.Audio.RallyApplause>().Initialize(this);
            gameObject.AddComponent<SquashClash.Runtime.Menu.FirstRunFlow>().Initialize(this,rally,hud);
            gameObject.AddComponent<SquashClash.Runtime.Audio.MusicPlayer>().Initialize(this);
            Debug.Log($"[SquashClash] ball ready backend={Config.Backend} visualColliders=0 localPhysicsScenes={physX.LiveInstances} config={Config.Hash} predictedSteps={Host.Prediction.States.Count-1}");
        }

        private void Update()
        {
            TickRepeat(Time.unscaledDeltaTime);
            if (fpsLabel == null) return;
            elapsed += Time.unscaledDeltaTime;
            frames++;
            if (elapsed < 0.5f) return;
            var fps = frames / elapsed;
            fpsLabel.text = $"{fps:0} FPS";
            frames = 0;
            elapsed = 0;
            if (!reportedDisplay && Time.realtimeSinceStartupAsDouble - startedAt >= 3)
            {
                reportedDisplay = true;
                Debug.Log($"[SquashClash] display profile={Build.profile} fps={fps:0.0} orientation={Screen.orientation} resolution={Screen.width}x{Screen.height}");
            }
        }

        // The court look on screen. It changes only through SetCourtTheme, which the menu calls when a match or a drill starts, never mid-point.
        public CourtThemeId ActiveCourtTheme { get; private set; } = CourtThemeId.Cobre;
        public void SetCourtTheme(CourtThemeId id)
        {
            if (id == ActiveCourtTheme) return;
            ActiveCourtTheme = id;
            if (shownCourt != null) BuildCourt(shownCourt);
        }
        private void BuildCourt(CourtDimensions court)
        {
            courtView.Build(court, ActiveCourtTheme);
            shownCourt = court;
            UserEvents?.Menu("court", "theme-" + CourtThemes.Key(ActiveCourtTheme));
        }
        private void OnLaunched(EffectiveConfig cfg)
        {
            FlushFrames();repeatElapsed=0;Clock.DebugSlowMotion=cfg.Source.Get("debug.slowMotion");Config=cfg; Params=cfg.Source;segmentConfig=cfg;ResetSegment();timing.RestartCapture();
            Metrics.Write("launch",cfg,ActivePresetName,ActivePresetFileHash,Tuning.PendingKeys.Count,MetricsSeed,Comparable(0),Host.Clock.DroppedSinceRestart,"{}");
            var court=cfg.Court;
            if (shownCourt==null || !shownCourt.Equals(court) || courtView.Theme!=ActiveCourtTheme) BuildCourt(court);
            placeholderPlayers.Apply(cfg.Source); cameraRig.Apply(cfg.Source,court);
        }
        private void OnApplicationPause(bool paused)
        {
            UserEvents?.SetPaused(paused);
            repeatElapsed=0;discardRepeatResume=true;
            if(paused)FlushFrames();diagnosticsPaused=paused;discardDiagnosticsResume=true;
            if(paused)SuspendForSystem();
        }
        // Device robustness: a match pauses into the player's own pause card and a menu already holds the game paused;
        // everything else (practice, developer pauses, the end of a match) keeps the "Toca para continuar" layer.
        private void SuspendForSystem()
        {
            var flow=FirstRun;
            if(flow==null||!flow.HoldSystemPause())GetComponent<ResumeOverlay>().Suspend();
        }
        private void OnApplicationFocus(bool focused)
        {
            UserEvents?.SetFocused(focused);
            repeatElapsed=0;discardRepeatResume=true;
            if(!focused)FlushFrames();diagnosticsFocused=focused;discardDiagnosticsResume=true;
            if(!focused)SuspendForSystem();
        }
        private void WriteUserEvent(string kind,string payload)
        {
            var host=Host;var cfg=host?.ActiveConfig??Config;if(Metrics==null||cfg==null)return;
            var clock=host?.Clock;
            Metrics.Write(kind,cfg,ActivePresetName,ActivePresetFileHash,Tuning==null?0:Tuning.PendingKeys.Count,MetricsSeed,
                clock==null||!clock.MetricsInvalid,clock?.DroppedSinceRestart??0,payload);
        }
        private void OnUserRallyStarted()
        {
            var match=userRally.Match;if(match==null||ReferenceEquals(match,userMatch))return;
            // Under the developer tools the lab's profile is what shows.
            placeholderPlayers.DressForMatch(userRally.MatchProfileId, userRally.Style,
                DevTools ? null : SquashClash.Runtime.Titan.TitanProfile.InUse?.Look);
            userMatch=match;UserEvents.BeginMatch(userRally.Level.ToString(),SquashClash.Runtime.Visual.Handedness.Left?"left":"right");
        }
        private void OnUserPointEnded(SquashClash.Runtime.Rally.PointResult point)
        {
            if(userRally.Match==null)return;
            var rules=userRally.Rules;
            UserEvents.PointEnd(SquashClash.Core.Rally.PointEndFields.Player(point.Winner),SquashClash.Core.Rally.PointEndFields.Cause(point.Cause,point.TinTouched,point.Reception),
                SquashClash.Core.Rally.PointEndFields.Player(rules?.Striker),SquashClash.Core.Rally.PointEndFields.Bounce(rules?.ShotBounce,(Host?.ActiveConfig??Config).Court),SquashClash.Core.Rally.PointEndFields.Reception(point.Cause,point.Reception));
            UserEvents.UpdateMatchScore(userRally.HumanPoints,userRally.RivalPoints);
            if(userRally.Match.Finished){UserEvents.EndMatch(false);UserEvents.Menu("result","open");}
        }
        private void OnUserModeChanged(bool active)
        {
            if(active||userMatch==null)return;
            UserEvents.UpdateMatchScore(userRally.HumanPoints,userRally.RivalPoints);UserEvents.EndMatch(true);userMatch=null;
        }
        private void OnDestroy()
        {
            FlushFrames();UserEvents?.EndSession();
            if(userRally!=null){userRally.RallyStarted-=OnUserRallyStarted;userRally.PointEnded-=OnUserPointEnded;userRally.ModeChanged-=OnUserModeChanged;}
            if (Host != null) Host.Launched -= OnLaunched;
            if(Tuning!=null)Tuning.Changed-=OnTuningChanged;
            if (Instance == this) Instance = null;
        }
    }
}
