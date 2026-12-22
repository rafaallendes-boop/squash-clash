using System;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Visual
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, sections 6.2 and 6.4): draws the best point at 1080x1920 off screen, with the replay's cameras
    // and the Squash Titans graphics, and hands every frame to the platform's encoder. VIEW ONLY: ReplayPlayer owns hiding and giving back the court.
    //
    // Preparing   purge, textures, bake the graphics (3 frames), open the encoder.
    // Rendering   each Update reads back the frame drawn in the previous one and then moves to the next. A frame is never skipped: a read is asked only with
    //             room (fewer than 3 in flight and a free slot); without it the pose is repeated and waited.
    // Finishing   the court comes back as soon as drawing ends; the encoder closes the file and its State is polled.
    // Ready       the last frame stays in the RenderTexture and the file stays on disk until the result screen is left (Discard).
    public sealed class ClipExporter : MonoBehaviour
    {
        public const float StallSeconds = 10f;
        public const int MaxInFlight = 3;
        private const int BakeFrames = 3;
        private const int Width = ClipFormat.Width, Height = ClipFormat.Height, Stride = Width * 4;

        public Func<IClipEncoder> EncoderFactory { get; set; }
        public IClipSharer Sharer { get; set; }
        // The clock of the stall watch (tests replace it).
        public Func<double> Now { get; set; } = () => Time.unscaledTimeAsDouble;
        public bool Available => EncoderFactory != null;
        public ClipState State => session.State;
        public ClipError Error => session.Error;
        public float Progress => session.Progress;
        public int InFlight => pending;
        // The clip's frames as they are drawn: the preview of the layer. Null without an export.
        public RenderTexture Preview => frame;
        public string Path => encoder != null && (State == ClipState.Ready || State == ClipState.Sharing) ? encoder.Path : null;
        // Real milliseconds from Export to the finished file, the cancellation or the failure.
        public double ExportMs { get; private set; }
        // The share sheet reported a completed share of this clip at least once.
        public bool Shared { get; private set; }
        public BestPointKind Kind { get; private set; }
        public int Point { get; private set; }
        public int Shots { get; private set; }
        public event Action Changed;

        private AppBootstrap app; private RallyDirector rally; private ReplayRecorder recorder; private ReplayPlayer player;
        private ClipSession session = new ClipSession();
        private IClipEncoder encoder;
        private ReplayBuffer clip;
        private ClipTimeline timeline;
        private ClipOverlay overlay;
        private ClipBallTrail trail;
        private ClipBackdrop backdrop;
        private RenderTexture frame;
        private byte[] bytes;
        private uint[] row;
        private bool readsBgra;
        // A read that failed, or a frame the encoder did not take: acted on in the next Update, never inside the read's callback (failing waits for the
        // other reads).
        private ClipError broken;
        private int bake, shown, requested, pending, generation, shownAt, sleepBefore;
        private double advanced, startedAt;
        private bool holdingSleep, releasing, open;

        public void Initialize(AppBootstrap app, RallyDirector rally, ReplayRecorder recorder, ReplayPlayer player)
        {
            if (this.app != null) return;
            this.app = app; this.rally = rally; this.recorder = recorder; this.player = player;
#if UNITY_IOS && !UNITY_EDITOR
            EncoderFactory = () => new IosClipEncoder(); Sharer = new IosClipSharer();
#endif
            // A clip left by a session that was closed or killed does not stay (spec 6.4).
            if (Available) { using var platform = EncoderFactory(); platform.Purge(); }
            player.Ended += OnPlayerEnded;
            rally.RallyStarted += Discard;
            rally.ModeChanged += OnModeChanged;
        }

        private void OnDestroy()
        {
            if (player != null) player.Ended -= OnPlayerEnded;
            if (rally != null) { rally.RallyStarted -= Discard; rally.ModeChanged -= OnModeChanged; }
            Discard();
        }

        private void OnModeChanged(bool active) => Discard();
        // A point that begins, the mode or the Demo cut the driven replay under the export: it is cancelled, with no notice.
        private void OnPlayerEnded(bool completed)
        {
            if (!releasing && State == ClipState.Rendering) Cancel();
        }

        // The app left the screen: an export is interrupted. A finished clip stays (going to WhatsApp is part of the flow).
        private void OnApplicationPause(bool paused) { if (paused) Fail(ClipError.Interrupted); }
        private void OnApplicationFocus(bool focused) { if (!focused) Fail(ClipError.Interrupted); }

        // The best point the recorder kept.
        public bool Export()
        {
            if (recorder == null || recorder.Recording || !recorder.Tally.HasSelection) return false;
            var tally = recorder.Tally;
            return Export(recorder.Best, tally.Kind, tally.PointNumber, tally.Shots);
        }

        public bool Export(ReplayBuffer clip, BestPointKind kind, int point, int shots)
        {
            if (!Available || clip == null || clip.Count < 2 || session.Busy) return false;
            Discard();
            session = new ClipSession();
            session.Prepare();
            this.clip = clip; Kind = kind; Point = point; Shots = shots;
            encoder = EncoderFactory();
            encoder.Purge();
            sleepBefore = Screen.sleepTimeout; Screen.sleepTimeout = SleepTimeout.NeverSleep; holdingSleep = true;
            frame = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { name = "Clip frame" };
            frame.Create();
            var document = app.GetComponent<UIDocument>();
            overlay = ClipOverlay.Create(document.panelSettings.themeStyleSheet, kind, point, shots);
            bytes = new byte[Width * Height * 4];
            readsBgra = SystemInfo.IsFormatSupported(GraphicsFormat.B8G8R8A8_UNorm, GraphicsFormatUsage.ReadPixels);
            if (!readsBgra) row = new uint[Width];
            timeline = ClipTimeline.For(clip, kind == BestPointKind.HumanWon);
            bake = 0; requested = -1; shown = -1; broken = ClipError.None; Shared = false; ExportMs = 0;
            startedAt = advanced = Now();
            Changed?.Invoke();
            return true;
        }

        private void Update()
        {
            if (broken != ClipError.None) { var error = broken; broken = ClipError.None; Fail(error); }
            switch (State)
            {
                case ClipState.Preparing:
                    if (++bake >= BakeFrames) Begin();
                    break;
                case ClipState.Rendering:
                    Render();
                    break;
                case ClipState.Finishing:
                    if (encoder.State == ClipEncoderState.Done) Complete();
                    else if (encoder.State == ClipEncoderState.Failed || encoder.State == ClipEncoderState.Cancelled) Fail(encoder.Error);
                    break;
                case ClipState.Sharing:
                    ShareWatch();
                    break;
            }
            if (session.Busy && Now() - advanced > StallSeconds) Fail(ClipError.Other);
        }

        private void Begin()
        {
            if (!encoder.Begin(ClipFormat.Standard)) { Fail(encoder.Error); return; }
            overlay.ReleasePanels();
            if (!player.OpenDriven(clip, frame)) { Fail(ClipError.Other); return; }
            open = true;
            overlay.Attach(player.LensCamera);
            var ball = UnityEngine.Object.FindFirstObjectByType<SquashClash.Runtime.Ball.BallView>();
            trail = new ClipBallTrail(ball != null ? ball.transform.lossyScale.x : .04f);
            var court = UnityEngine.Object.FindFirstObjectByType<SquashClash.Runtime.Court.CourtView>();
            if (court != null) backdrop = new ClipBackdrop(court, app.Config.Court);
            session.Render(timeline.FrameCount);
            advanced = Now();
            Show(0);
            Changed?.Invoke();
        }

        // Puts frame k of the video on the camera: the scene, its graphics and the trail.
        private void Show(int k)
        {
            float source = timeline.SourceAt(k);
            player.ShowAt(source);
            if (State != ClipState.Rendering) return;
            overlay.Fit(player.LensCamera);
            overlay.SetClosing(timeline.ClosingAt(k));
            trail.Show(clip, source);
            shown = k; shownAt = Time.frameCount;
        }

        private void Render()
        {
            if (encoder.State == ClipEncoderState.Failed) { Fail(encoder.Error); return; }
            // The frame shown in an earlier Update is on the texture now.
            if (Time.frameCount > shownAt && requested < shown && pending < MaxInFlight && encoder.Free > pending) Request(shown);
            if (State == ClipState.Rendering && requested == shown && shown + 1 < timeline.FrameCount) Show(shown + 1);
        }

        private void Request(int index)
        {
            requested = index; pending++;
            int from = generation;
            AsyncGPUReadback.Request(frame, 0, readsBgra ? TextureFormat.BGRA32 : TextureFormat.RGBA32, request => Read(request, index, from));
        }

        private void Read(AsyncGPUReadbackRequest request, int index, int from)
        {
            if (from != generation) return;
            pending--;
            if (State != ClipState.Rendering || broken != ClipError.None) return;
            if (request.hasError) { broken = ClipError.Other; return; }
            CopyTopDown(request);
            if (!encoder.Append(bytes, index)) { broken = encoder.Error == ClipError.None ? ClipError.Other : encoder.Error; return; }
            session.Accepted(index + 1);
            advanced = Now();
            if (index + 1 < timeline.FrameCount) return;
            session.Finish();
            ReleaseDrawing();
            encoder.Finish();
            Changed?.Invoke();
        }

        // The one place that turns the readback into the encoder's frame: the readback's row 0 is the bottom of the texture and the encoder's is the top,
        // and the encoder takes BGRA (a device that cannot read BGRA gives RGBA, and red and blue are swapped here).
        private void CopyTopDown(AsyncGPUReadbackRequest request)
        {
            if (readsBgra)
            {
                var data = request.GetData<byte>();
                for (int y = 0; y < Height; y++) NativeArray<byte>.Copy(data, (Height - 1 - y) * Stride, bytes, y * Stride, Stride);
                return;
            }
            var pixels = request.GetData<uint>();
            for (int y = 0; y < Height; y++)
            {
                NativeArray<uint>.Copy(pixels, (Height - 1 - y) * Width, row, 0, Width);
                for (int x = 0; x < Width; x++)
                {
                    uint v = row[x];
                    row[x] = (v & 0xFF00FF00u) | ((v & 0x000000FFu) << 16) | ((v & 0x00FF0000u) >> 16);
                }
                Buffer.BlockCopy(row, 0, bytes, y * Stride, Stride);
            }
        }

        private void Complete()
        {
            if (!session.Complete()) return;
            ExportMs = (Now() - startedAt) * 1000d;
            Changed?.Invoke();
        }

        public void Cancel()
        {
            if (!session.Cancel()) return;
            Abort();
        }

        private void Fail(ClipError error)
        {
            if (!session.Fail(error == ClipError.None ? ClipError.Other : error)) return;
            Abort();
        }

        // Cancelled or failed: the file is deleted and everything is given back.
        private void Abort()
        {
            ExportMs = (Now() - startedAt) * 1000d;
            if (encoder != null) { encoder.Cancel(); encoder.Purge(); encoder.Dispose(); encoder = null; }
            ReleaseAll();
            Changed?.Invoke();
        }

        // Opens the share sheet with the finished file. False: the sheet could not be presented (the clip stays ready).
        public bool Share()
        {
            if (State != ClipState.Ready || Sharer == null || !Sharer.Show(Path)) return false;
            session.Share();
            Changed?.Invoke();
            return true;
        }

        private void ShareWatch()
        {
            var state = Sharer.State;
            if (state != ClipShareState.Completed && state != ClipShareState.Dismissed && state != ClipShareState.Failed) return;
            if (state == ClipShareState.Completed) Shared = true;
            session.ShareClosed();
            Changed?.Invoke();
        }

        // The result screen is left (a point, a mode change, a new export): nothing of the export stays, not even the file.
        public void Discard()
        {
            if (session.State == ClipState.Idle && encoder == null && frame == null) return;
            if (session.Busy) Cancel();
            if (encoder != null) { encoder.Cancel(); encoder.Purge(); encoder.Dispose(); encoder = null; }
            ReleaseAll();
            session = new ClipSession();
            Changed?.Invoke();
        }

        // What drawing needed (the court, the graphics, the trail, the pixel buffer and the screen kept awake). Safe to call again.
        private void ReleaseDrawing()
        {
            if (open)
            {
                open = false;
                releasing = true;
                player.Cut();
                releasing = false;
            }
            trail?.Dispose(); trail = null;
            backdrop?.Dispose(); backdrop = null;
            overlay?.Dispose(); overlay = null;
            bytes = null;
            row = null;
            clip = null;
            if (holdingSleep) { Screen.sleepTimeout = sleepBefore; holdingSleep = false; }
        }

        // Drawing plus the pending reads and the preview texture.
        private void ReleaseAll()
        {
            generation++;
            if (pending > 0) AsyncGPUReadback.WaitAllRequests();
            pending = 0;
            ReleaseDrawing();
            if (frame != null) { frame.Release(); Destroy(frame); frame = null; }
        }
    }
}
