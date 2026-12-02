using SquashClash.Core.Config;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.Players;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.EditorTools
{
    public sealed class PlayerSelectionWindow : EditorWindow
    {
        private const string Folder = "Assets/SquashClash/Editor/PlayerSelection/";

        [MenuItem("Squash Clash/Player Selection Lab")]
        public static void Open() => GetWindow<PlayerSelectionWindow>("Selector de jugadores");

        public void CreateGUI()
        {
            minSize = new Vector2(320, 480);
            Compose(rootVisualElement);
        }

        public static void Compose(VisualElement root)
        {
            var catalog = PlayerCatalog.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(Folder + "Players.v1.json").text);
            var defaults = PresetCodec.LoadDefault(Resources.Load<TextAsset>("DefaultPreset").text);
            var context = new RallyContext(EffectiveConfig.From(defaults), new RallyParams(),
                new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
            var surface = new PlayerSelectorView(catalog, new PlayerSelection(catalog), context.Move,
                AssetDatabase.LoadAssetAtPath<StyleSheet>(Folder + "PlayerSelector.uss"));
            // A portrait surface in editor points. The footer stays above the simulated home indicator.
            var viewport = new ScrollView(ScrollViewMode.VerticalAndHorizontal);
            viewport.style.width = Length.Percent(100);
            viewport.style.flexGrow = 1;
            surface.style.flexGrow = 0;
            surface.style.flexShrink = 0;
            void Frame(int width, int height, int top, int bottom)
            {
                viewport.style.maxWidth = width + 16;
                surface.style.width = width;
                surface.style.height = height;
                surface.style.paddingTop = top;
                surface.style.paddingBottom = bottom;
            }
            var devices = new VisualElement();
            devices.style.flexDirection = FlexDirection.Row;
            devices.Add(new Button(() => Frame(375, 667, 0, 0)) { text = "iPhone SE" });
            devices.Add(new Button(() => Frame(402, 874, 62, 34)) { text = "iPhone Pro" });
            Frame(375, 667, 0, 0);
            root.style.alignItems = Align.Center;
            root.style.backgroundColor = new Color(.12f, .15f, .16f);
            root.Add(devices);
            viewport.Add(surface);
            root.Add(viewport);
        }
    }
}
