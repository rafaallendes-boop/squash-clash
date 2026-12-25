#if SQUASH_ANDROID_PROBE
using System.Collections;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.App
{
    // TEMPORARY: which of the ways of drawing a texture or a letter works on the emulator? Rows from top to bottom:
    // default font / Rubik asset / bitmap font asset made now / atlas, checker and gradient as pictures / the same atlas and a word by IMGUI.
    internal sealed class AndroidProbe : MonoBehaviour
    {
        private Texture2D atlas, checker;
        private bool show;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => new GameObject("probe").AddComponent<AndroidProbe>();
        private IEnumerator Start()
        {
            Debug.Log($"[probe] api={SystemInfo.graphicsDeviceType} device={SystemInfo.graphicsDeviceName} version={SystemInfo.graphicsDeviceVersion} level={SystemInfo.graphicsShaderLevel} npot={SystemInfo.npotSupport} maxTex={SystemInfo.maxTextureSize} threading={SystemInfo.renderingThreadingMode}");
            yield return new WaitForSecondsRealtime(15f);
            FontAsset rubik = null;
            foreach (var font in Resources.FindObjectsOfTypeAll<FontAsset>()) if (font.name == "Rubik-Bold SDF") rubik = font;
            checker = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) checker.SetPixel(x, y, ((x + y) & 1) == 0 ? Color.red : Color.blue);
            checker.Apply();
            var document = FindAnyObjectByType<UIDocument>();
            var box = new VisualElement();
            box.style.position = Position.Absolute; box.style.left = 0; box.style.right = 0; box.style.top = 0; box.style.height = Length.Percent(46);
            box.style.backgroundColor = Color.white;
            document.rootVisualElement.Add(box);
            box.BringToFront();
            AddLabel(box, "Default ABC 123", null);
            if (rubik != null) { atlas = rubik.atlasTextures[0]; AddLabel(box, "Rubik ABC 123", rubik); }
            var source = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var bitmap = source == null ? null : FontAsset.CreateFontAsset(source, 32, 4, GlyphRenderMode.SMOOTH, 512, 512);
            Debug.Log($"[probe] rubik={rubik != null} source={source != null} bitmap={bitmap != null}");
            if (bitmap != null) AddLabel(box, "Bitmap ABC 123", bitmap);
            var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; box.Add(row);
            if (atlas != null) AddPicture(row, atlas);
            AddPicture(row, checker);
            show = true;
            yield return new WaitForSecondsRealtime(10f);
            Debug.Log($"[probe] frame={Time.frameCount} shown");
        }
        private static void AddLabel(VisualElement box, string text, FontAsset font)
        {
            var label = new Label(text);
            label.style.fontSize = 34; label.style.color = Color.black;
            if (font != null) label.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
            box.Add(label);
        }
        private static void AddPicture(VisualElement row, Texture2D texture)
        {
            var picture = new VisualElement();
            picture.style.width = 120; picture.style.height = 120; picture.style.marginRight = 8;
            picture.style.backgroundImage = new StyleBackground(texture);
            picture.style.unityBackgroundImageTintColor = Color.white;
            picture.style.backgroundColor = new Color(0f, 0.6f, 0f);
            row.Add(picture);
        }
        private void OnGUI()
        {
            if (!show) return;
            float size = Screen.width * 0.22f, top = Screen.height * 0.5f;
            GUI.DrawTexture(new Rect(0, top, size, size), checker);
            if (atlas != null) GUI.DrawTexture(new Rect(size + 8, top, size, size), atlas);
            GUI.skin.label.fontSize = 28;
            GUI.contentColor = Color.magenta;
            GUI.Label(new Rect(size * 2 + 16, top, size * 3, size), "IMGUI ABC 123");
        }
    }
}
#endif
