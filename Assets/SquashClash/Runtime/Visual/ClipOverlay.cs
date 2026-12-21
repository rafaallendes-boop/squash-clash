using System;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Lens = UnityEngine.Camera;

namespace SquashClash.Runtime.Visual
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, sections 4.3 to 4.5 and 6.2): the label and the closing of the clip. Built with UI Toolkit and
    // the Hud.uss styles in two panels of their own at the video's size (1 unit = 1 pixel), baked once into two transparent textures, and drawn by the clip
    // camera on two planes in front of it. The panels are released as soon as they are baked. UI Toolkit leaves the colour premultiplied over the clear
    // background, so the planes blend One / OneMinusSrcAlpha and a fade multiplies the four channels.
    public sealed class ClipOverlay : IDisposable
    {
        private const float Distance = .1f;
        public const int LabelQueue = 3005, ClosingQueue = 4000;

        private sealed class Panel
        {
            public PanelSettings Settings;
            public GameObject Host;
            public VisualElement Root;
            public RenderTexture Texture;
            public Material Material;
            public GameObject Plane;
        }

        private readonly Panel label, closing;
        private Mesh quad;
        private bool disposed;

        public VisualElement Label => label.Root;
        public VisualElement Closing => closing.Root;

        private ClipOverlay(ThemeStyleSheet theme)
        {
            var sheet = Resources.Load<StyleSheet>("Visual/Hud");
            label = Make(theme, sheet, "Clip label");
            closing = Make(theme, sheet, "Clip closing");
        }

        public static ClipOverlay Create(ThemeStyleSheet theme, BestPointKind kind, int point, int shots)
        {
            var overlay = new ClipOverlay(theme);
            overlay.BuildLabel(kind, point, shots);
            overlay.BuildClosing();
            return overlay;
        }

        private static Panel Make(ThemeStyleSheet theme, StyleSheet sheet, string name)
        {
            var panel = new Panel();
            panel.Texture = new RenderTexture(ClipFormat.Width, ClipFormat.Height, 24, RenderTextureFormat.ARGB32) { name = name };
            panel.Texture.Create();
            panel.Settings = ScriptableObject.CreateInstance<PanelSettings>();
            panel.Settings.name = name;
            panel.Settings.themeStyleSheet = theme;
            panel.Settings.targetTexture = panel.Texture;
            panel.Settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            panel.Settings.scale = 1f;
            panel.Settings.clearColor = true;
            panel.Settings.colorClearValue = new Color(0f, 0f, 0f, 0f);
            panel.Settings.clearDepthStencil = true;
            panel.Host = new GameObject(name + " panel");
            panel.Host.SetActive(false);
            var document = panel.Host.AddComponent<UIDocument>();
            document.panelSettings = panel.Settings;
            panel.Host.SetActive(true);
            panel.Root = document.rootVisualElement;
            if (sheet != null) panel.Root.styleSheets.Add(sheet);
            panel.Root.AddToClassList("sc-clip");
            panel.Root.pickingMode = PickingMode.Ignore;
            return panel;
        }

        private static VisualElement Box(VisualElement parent, string name, string style)
        {
            var box = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            box.AddToClassList(style);
            parent.Add(box);
            return box;
        }

        private static void Text(VisualElement parent, string name, string style, string text)
        {
            var label = new Label(text) { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            parent.Add(label);
        }

        private void BuildLabel(BestPointKind kind, int point, int shots)
        {
            var box = Box(label.Root, "clip-label", "sc-clip-label");
            var wall = Box(box, "clip-wall", "sc-clip-wall");
            Text(wall, "clip-title", "sc-clip-title", ClipText.Title(kind));
            Text(wall, "clip-context", "sc-clip-context", ClipText.Context(point, shots));
            var plate = Box(box, "clip-plate", "sc-clip-plate");
            Text(plate, "clip-plate-text", "sc-clip-plate-text", ClipText.Plate);
        }

        private void BuildClosing()
        {
            Box(closing.Root, "clip-veil", "sc-clip-veil");
            var plate = Box(closing.Root, "clip-closing-plate", "sc-clip-closing-plate");
            Text(plate, "clip-wordmark", "sc-clip-wordmark", GameBrand.Wordmark);
            var account = Box(closing.Root, "clip-account", "sc-clip-account");
            Text(account, "clip-account-text", "sc-clip-account-text", ClipText.Handle);
        }

        // The panels go once their textures are drawn: they would only draw them again every frame.
        public void ReleasePanels()
        {
            foreach (var panel in new[] { label, closing })
            {
                if (panel.Host != null) { panel.Host.SetActive(false); UnityEngine.Object.Destroy(panel.Host); panel.Host = null; }
                if (panel.Settings != null) { panel.Settings.targetTexture = null; UnityEngine.Object.Destroy(panel.Settings); panel.Settings = null; }
                panel.Root = null;
            }
        }

        // Two planes 0.1 m in front of the clip camera, children of it; Fit keeps them on the whole field of view.
        public void Attach(Lens camera)
        {
            quad = new Mesh { name = "Clip plane" };
            quad.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            quad.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            Plane(label, camera, "Clip label plane", LabelQueue);
            Plane(closing, camera, "Clip closing plane", ClosingQueue);
            Fit(camera);
            SetClosing(0f);
        }

        private void Plane(Panel panel, Lens camera, string name, int queue)
        {
            panel.Material = new Material(Resources.Load<Shader>("Visual/Fx")) { name = name, renderQueue = queue };
            panel.Material.SetFloat("_SrcBlend", (float)BlendMode.One);
            panel.Material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            panel.Material.SetTexture("_BaseMap", panel.Texture);
            panel.Plane = VisualKit.Part(name, camera.transform, quad, panel.Material).gameObject;
            panel.Plane.transform.localPosition = new Vector3(0f, 0f, Distance);
            panel.Plane.transform.localRotation = Quaternion.identity;
        }

        public void Fit(Lens camera)
        {
            float height = 2f * Distance * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
            var scale = new Vector3(height * camera.aspect, height, 1f);
            if (label.Plane != null) label.Plane.transform.localScale = scale;
            if (closing.Plane != null) closing.Plane.transform.localScale = scale;
        }

        // The label gives way to the closing with one cross-fade.
        public void SetClosing(float amount)
        {
            Fade(label, 1f - amount);
            Fade(closing, amount);
        }

        private static void Fade(Panel panel, float alpha)
        {
            if (panel.Plane == null) return;
            var renderer = panel.Plane.GetComponent<MeshRenderer>();
            renderer.enabled = alpha > 0f;
            panel.Material.SetColor("_BaseColor", new Color(alpha, alpha, alpha, alpha));
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            ReleasePanels();
            foreach (var panel in new[] { label, closing })
            {
                if (panel.Plane != null) UnityEngine.Object.Destroy(panel.Plane);
                if (panel.Material != null) UnityEngine.Object.Destroy(panel.Material);
                panel.Texture.Release();
                UnityEngine.Object.Destroy(panel.Texture);
            }
            if (quad != null) UnityEngine.Object.Destroy(quad);
        }
    }
}
