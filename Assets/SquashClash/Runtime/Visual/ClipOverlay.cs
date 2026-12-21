using System;
using SquashClash.Core.Rally;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Visual
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, sections 4.3 to 4.5 and 6.2). Stub.
    public sealed class ClipOverlay : IDisposable
    {
        public static ClipOverlay Create(ThemeStyleSheet theme, BestPointKind kind, int point, int shots) => new ClipOverlay();
        public VisualElement Label => null;
        public VisualElement Closing => null;
        public void Dispose() { }
    }
}
