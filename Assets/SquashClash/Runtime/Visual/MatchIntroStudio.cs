using System;
using SquashClash.Core.Rally;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SquashClash.Runtime.Visual
{
    // The intro's own little studio (spec 2026-12-21-match-intro-vs-psa, §4.4): two portrait figures, one lens and one texture, far
    // from the court and from the selector's studio, built like PlayerPicker.OpenStudio and destroyed whole. The court's camera is not
    // touched (AX-1). The lens looks along +z, so the player stands on -x (screen left) and the rival on +x.
    public sealed class MatchIntroStudio : IDisposable
    {
        public const float Distance = 5.2f, FrameWidth = 2.3f, SideX = .52f, TurnDegrees = 48;
        public const int MaxTextureHeight = 1440;
        public static readonly Vector3 Origin = new Vector3(0, 190, 0);
        // Where the players come from, and how close to the bottom of the picture the floor sits.
        private const float EntryMetres = 1.2f, FloorMargin = .07f;

        public UnityEngine.Camera Camera { get; private set; }
        public RenderTexture Texture { get; private set; }
        public CharacterView Player { get; private set; }
        public CharacterView Rival { get; private set; }

        private GameObject root;
        private readonly Transform[] stands = new Transform[2];
        private readonly MatchIntroPose[] poses = new MatchIntroPose[2];
        private float eyeHeight;

        // width, height: the scene's area in device pixels. The rival is always right-handed.
        public static MatchIntroStudio Open(Transform parent, MatchIntroSide player, MatchIntroSide rival, bool playerLeftHanded,
            int width, int height)
        {
            var studio = new MatchIntroStudio();
            try { studio.Build(parent, player, rival, playerLeftHanded, width, height); }
            catch { studio.Dispose(); throw; }
            return studio;
        }

        private void Build(Transform parent, MatchIntroSide player, MatchIntroSide rival, bool playerLeftHanded, int width, int height)
        {
            if (height > MaxTextureHeight) { width = Mathf.RoundToInt(width * (MaxTextureHeight / (float)height)); height = MaxTextureHeight; }
            width = Mathf.Max(1, width); height = Mathf.Max(1, height);
            root = new GameObject("Match intro studio");
            root.transform.SetParent(parent, false);
            root.transform.position = Origin;
            Player = Figure(0, player, false, playerLeftHanded);
            Rival = Figure(1, rival, true, false);

            float aspect = width / (float)height, halfWidth = FrameWidth / 2, halfHeight = halfWidth / aspect;
            eyeHeight = halfHeight * (1 - 2 * FloorMargin);
            Camera = new GameObject("Match intro camera").AddComponent<UnityEngine.Camera>();
            Camera.transform.SetParent(root.transform, false);
            Camera.orthographic = false;
            Camera.fieldOfView = 2 * Mathf.Atan(halfHeight / Distance) * Mathf.Rad2Deg;
            Camera.nearClipPlane = 1;
            Camera.farClipPlane = 12;
            Camera.allowHDR = false;
            Camera.allowMSAA = false;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = Color.clear;
            Camera.depth = -10;
            Texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "Match intro scene" };
            Texture.Create();
            Camera.targetTexture = Texture;
            Show(0, 0, 0);
        }

        private CharacterView Figure(int index, MatchIntroSide side, bool away, bool leftHanded)
        {
            stands[index] = new GameObject(index == 0 ? "Player stand" : "Rival stand").transform;
            stands[index].SetParent(root.transform, false);
            // Each turns toward the other and still shows its face to the lens.
            stands[index].localRotation = Quaternion.Euler(0, index == 0 ? -TurnDegrees : TurnDegrees, 0);
            var figure = new GameObject("Figure").AddComponent<CharacterView>();
            figure.transform.SetParent(stands[index], false);
            figure.InitializePortrait(side.ProfileId, away);
            poses[index] = figure.gameObject.AddComponent<MatchIntroPose>();
            poses[index].Initialize(figure, side.Stance, leftHanded);
            return figure;
        }

        // time: the intro's presentation time. entry: 0 outside, 1 on the line. cameraPush: metres the lens has come closer.
        public void Show(float time, float entry, float cameraPush)
        {
            if (root == null) return;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                // CharacterView sets its figure .9 m under its parent, the gameplay body's centre: the stand puts the feet on the floor.
                stands[i].localPosition = new Vector3(side * (SideX + (1 - Mathf.Clamp01(entry)) * EntryMetres), .9f, 0);
                poses[i].Apply(time);
            }
            Camera.transform.localPosition = new Vector3(0, eyeHeight, -Distance + cameraPush);
        }

        // After the launch the last picture stays and only the court is drawn.
        public void StopRendering() { if (Camera != null) Camera.enabled = false; }

        public void Dispose()
        {
            if (root != null)
            {
                root.SetActive(false);
                if (Camera != null) Camera.targetTexture = null;
                Object.Destroy(root);
            }
            if (Texture != null) { Texture.Release(); Object.Destroy(Texture); }
            root = null; Camera = null; Texture = null; Player = null; Rival = null;
        }
    }
}
