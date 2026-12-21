using System;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 6.2). Stub.
    public sealed class ClipExporter : MonoBehaviour
    {
        public const float StallSeconds = 0f;
        public const int MaxInFlight = 0;
        public Func<IClipEncoder> EncoderFactory { get; set; }
        public IClipSharer Sharer { get; set; }
        public Func<double> Now { get; set; } = () => Time.unscaledTimeAsDouble;
        public bool Available => false;
        public ClipState State => ClipState.Idle;
        public ClipError Error => ClipError.None;
        public float Progress => 0f;
        public int InFlight => 0;
        public RenderTexture Preview => null;
        public string Path => null;
        public event Action Changed;
        public void Initialize(AppBootstrap app, RallyDirector rally, ReplayRecorder recorder, ReplayPlayer player) { _ = Changed; }
        public bool Export() => false;
        public bool Export(ReplayBuffer clip, BestPointKind kind, int point, int shots) => false;
        public void Cancel() { }
        public bool Share() => false;
        public void Discard() { }
    }
}
