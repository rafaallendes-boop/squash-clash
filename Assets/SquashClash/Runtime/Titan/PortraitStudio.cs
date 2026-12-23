using System;
using SquashClash.Core.Titan;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace SquashClash.Runtime.Titan
{
    // The one athlete drawn by itself, with a camera and a texture of its own: «Tu jugador», the Titan's sheet and its creator.
    // It does not exist during play, and the screens keep at most one alive.
    internal sealed class PortraitStudio : IDisposable
    {
        public const int Width = 640, Height = 704;
        private readonly GameObject studio;
        private readonly UnityEngine.Camera lens;
        public CharacterView Athlete { get; }
        public RenderTexture Texture { get; }

        public PortraitStudio(Transform parent, string profileId, TitanLook titan = null)
        {
            // Beyond the court's far plane. The untagged lens sees only its own small studio.
            studio = new GameObject("Player studio");
            studio.transform.SetParent(parent, false);
            studio.transform.position = new Vector3(0, 150, 0);
            Athlete = new GameObject("Portrait").AddComponent<CharacterView>();
            Athlete.transform.SetParent(studio.transform, false);
            Athlete.InitializePortrait(profileId, titan);
            lens = new GameObject("Portrait camera").AddComponent<UnityEngine.Camera>();
            lens.transform.SetParent(studio.transform, false);
            lens.transform.localPosition = new Vector3(0, .18f, -4f);
            lens.transform.LookAt(studio.transform.position + Vector3.up * .06f);
            lens.orthographic = true;
            lens.orthographicSize = 1.10f;
            lens.nearClipPlane = 1;
            lens.farClipPlane = 7;
            lens.allowHDR = false;
            lens.allowMSAA = false;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Color.clear;
            lens.depth = -10;
            Texture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { name = "Player portrait" };
            Texture.Create();
            lens.targetTexture = Texture;
        }

        // Sizes the image so the figure's feet sit on the bottom edge of the stage, as large as the stage allows. The empty strip under
        // the feet hangs below the stage, behind whatever comes next.
        public void Stand(Image image, VisualElement stage)
        {
            float width = stage.layout.width, height = stage.layout.height;
            if (!(width > 0 && height > 0)) return;
            float under = lens.WorldToViewportPoint(Athlete.transform.position).y;
            float drawn = Mathf.Min(height / (1 - under), width * Height / Width);
            image.style.width = drawn * Width / Height;
            image.style.height = drawn;
            image.style.left = (width - drawn * Width / Height) * .5f;
            image.style.top = height - drawn * (1 - under);
        }

        public void Dispose()
        {
            studio.SetActive(false);
            lens.targetTexture = null;
            Object.Destroy(studio);
            Texture.Release();
            Object.Destroy(Texture);
        }
    }
}
