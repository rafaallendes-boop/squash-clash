using System;
using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    public sealed class MatchIntroStudio : IDisposable
    {
        public UnityEngine.Camera Camera => null;
        public RenderTexture Texture => null;
        public CharacterView Player => null;
        public CharacterView Rival => null;
        public static MatchIntroStudio Open(Transform parent, MatchIntroSide player, MatchIntroSide rival, bool playerLeftHanded,
            int width, int height) => new MatchIntroStudio();
        public void Show(float time, float entry, float cameraPush) { }
        public void StopRendering() { }
        public void Dispose() { }
    }
}
