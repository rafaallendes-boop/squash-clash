using System;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Titan;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace SquashClash.Runtime.Menu
{
    // The preview has a camera and a 3D model of its own, neither of which exists during play.
    public sealed class PlayerPicker : IDisposable
    {
        private readonly AppBootstrap app;
        private readonly VisualElement layer, scenery;
        private readonly Label index, title, name, playStyle, plus, minus;
        private readonly Image preview;
        private readonly TraitRadar radar;
        private readonly Action<bool> closed;
        private readonly PlayerCatalog catalog = MatchPlayerMobility.Catalog;
        private PlayerSelection selection;
        private GameObject studio;
        private CharacterView athlete;
        private RenderTexture portrait;
        private int current;

        public static string SavedId => MatchPlayerMobility.PublicProfile.Id;
        public static Color Shirt(string id) => AthleteModel.Kit(id).Shirt;
        public bool Confirmed => PlayerPrefs.GetString(PlayerSelection.PublicPreferenceKey, "") == SavedId;

        public PlayerPicker(AppBootstrap app, VisualElement root, Action<bool> closed)
        {
            this.app = app;
            this.closed = closed;
            layer = new VisualElement { name = "picker-layer" };
            layer.styleSheets.Add(Resources.Load<StyleSheet>("Visual/PlayerPicker"));
            layer.style.display = DisplayStyle.None;
            root.Add(layer);
            app.GetComponent<SafeAreaLayout>()?.Fit(layer, 8, 18);

            var bar = Row(layer, "picker-bar");
            TouchTarget.Extend(Button(bar, "picker-back", Loc.Get("common.back"), () => closed(false)), true);
            index = Label(bar, "picker-index");
            title = Label(layer, "picker-title");
            Relabel();

            var stage = Row(layer, "picker-stage");
            scenery = Row(stage, "picker-sun");
            scenery.generateVisualContent += DrawSun;
            preview = new Image { name = "picker-portrait", scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            stage.Add(preview);
            TouchTarget.Extend(Button(stage, "picker-prev", "", () => Browse(-1))).generateVisualContent += c => Arrow(c, -1, new Color32(255, 243, 220, 255));
            TouchTarget.Extend(Button(stage, "picker-next", "", () => Browse(1))).generateVisualContent += c => Arrow(c, 1, new Color32(255, 243, 220, 255));

            name = Label(layer, "picker-name");
            playStyle = Label(layer, "picker-style");
            radar = new TraitRadar(true) { name = "picker-radar" };
            layer.Add(radar);
            plus = Trait("strength");
            minus = Trait("weakness");
            Label(layer, "picker-motion", Loc.Get("picker.motion"));
            Button(layer, "picker-confirm", Loc.Get("picker.confirm"), Confirm);
        }

        internal void Relabel()
        {
            title.text = Loc.Get("picker.title").ToUpperInvariant();
            radar?.Relabel();
        }

        private Label Trait(string key)
        {
            var line = Row(layer, "picker-" + key);
            line.AddToClassList("picker-trait");
            Label(line, line.name + "-heading", Loc.Get("picker." + key)).AddToClassList("picker-heading");
            var description = Label(line, line.name + "-detail");
            description.AddToClassList("picker-detail");
            return description;
        }

        private static VisualElement Row(VisualElement parent, string id)
        {
            var row = new VisualElement { name = id, pickingMode = PickingMode.Ignore };
            parent.Add(row);
            return row;
        }

        private static Label Label(VisualElement parent, string id, string text = "")
        {
            var label = new Label(text) { name = id, pickingMode = PickingMode.Ignore };
            parent.Add(label);
            return label;
        }

        private static Button Button(VisualElement parent, string id, string text, Action action)
        {
            var button = new Button(action) { name = id, text = text };
            button.RemoveFromClassList("unity-button");
            button.AddToClassList("picker-button");
            parent.Add(button);
            return button;
        }

        public void Show()
        {
            if (studio != null) return;
            selection = new PlayerSelection(catalog, PlayerSelection.PublicPreferenceKey);
            current = 0;
            while (catalog.Players[current] != selection.Saved) current++;
            layer.style.display = DisplayStyle.Flex;
            layer.BringToFront();
            OpenStudio();
            Browse(0);
        }

        private void OpenStudio()
        {
            // Beyond the court's far plane. The untagged lens sees only its own small studio.
            studio = new GameObject("Player studio");
            studio.transform.SetParent(app.transform, false);
            studio.transform.position = new Vector3(0, 150, 0);
            athlete = new GameObject("Portrait").AddComponent<CharacterView>();
            athlete.transform.SetParent(studio.transform, false);
            athlete.InitializePortrait(selection.Saved.Id);
            var lens = new GameObject("Portrait camera").AddComponent<UnityEngine.Camera>();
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
            portrait = new RenderTexture(640, 704, 24, RenderTextureFormat.ARGB32) { name = "Player portrait" };
            portrait.Create();
            lens.targetTexture = portrait;
            preview.image = portrait;
        }

        private void Browse(int delta)
        {
            int count = catalog.Players.Count;
            current = (current + delta + count) % count;
            var player = catalog.Players[current];
            selection.Browse(player.Id);
            string key = "picker." + player.Id;
            name.text = Loc.Get(key + ".name").ToUpperInvariant();
            playStyle.text = Loc.Get(key + ".style");
            plus.text = Loc.Get(key + ".plus");
            minus.text = Loc.Get(key + ".minus");
            index.text = $"{current + 1:00}  /  {count:00}";
            athlete.SetProfile(player.Id);
            radar.Show(player);
            scenery.MarkDirtyRepaint();
        }

        private void Confirm()
        {
            Commit(app, selection);
            // Choosing a classic player here stops playing as the Titan; nothing of it is deleted.
            TitanProfile.SetActive(false);
            closed(true);
        }

        // Saves the previewed player as the chosen one. Shared with «Prepara el partido», which chooses in a compact row.
        internal static void Commit(AppBootstrap app, PlayerSelection selection)
        {
            selection.Confirm();
#if UNITY_EDITOR || SQUASH_DEV
            if (app.DevTools)
            {
                PlayerPrefs.SetString(PlayerSelection.PreferenceKey, selection.Saved.Id);
                MatchPlayerMobility.Enabled = true;
            }
#endif
        }

        internal static PlayerCatalog Catalog => MatchPlayerMobility.Catalog;

        internal static void Arrow(MeshGenerationContext context, int direction, Color32 color)
        {
            var p = context.painter2D;
            var c = context.visualElement.contentRect.center;
            p.lineWidth = 3;
            p.strokeColor = color;
            p.BeginPath();
            p.MoveTo(c + new Vector2(-direction * 4, -9));
            p.LineTo(c + new Vector2(direction * 5, 0));
            p.LineTo(c + new Vector2(-direction * 4, 9));
            p.Stroke();
        }

        // A setting sun cut by the horizontal lines of the front wall.
        private void DrawSun(MeshGenerationContext context)
        {
            if (selection == null) return;
            var p = context.painter2D;
            var r = scenery.contentRect;
            float radius = Mathf.Min(r.width * .46f, r.height * .45f);
            var c = r.center;
            p.fillColor = Color.Lerp(Shirt(selection.Preview.Id), new Color32(255, 236, 194, 255), .58f);
            p.BeginPath();
            p.Arc(c, radius, 0, 360);
            p.Fill();
            p.strokeColor = new Color32(33, 28, 38, 255);
            for (int i=0; i<7; ++i)
            {
                var start = new Vector2(c.x - radius, c.y + (.20f + .121f * i) * radius);
                p.lineWidth = 1 + i * .9f;
                p.BeginPath();
                p.MoveTo(start);
                p.LineTo(start + Vector2.right * 2 * radius);
                p.Stroke();
            }
        }

        public void Hide()
        {
            layer.style.display = DisplayStyle.None;
            if (studio == null) return;
            preview.image = null;
            studio.SetActive(false);
            studio.GetComponentInChildren<UnityEngine.Camera>(true).targetTexture = null;
            Object.Destroy(studio);
            portrait.Release();
            Object.Destroy(portrait);
            studio = null;
            athlete = null;
            portrait = null;
        }

        public void Dispose()
        {
            Hide();
            layer.RemoveFromHierarchy();
        }
    }
}
