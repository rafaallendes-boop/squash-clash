using System;
using SquashClash.Runtime.App;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Titan
{
    // The pieces the sheet and the creator are built from (Resources/Visual/Titan.uss).
    internal static class TitanUi
    {
        public static VisualElement Layer(AppBootstrap app, VisualElement root, string name)
        {
            var layer = new VisualElement { name = name };
            layer.AddToClassList("titan-screen");
            layer.styleSheets.Add(Resources.Load<StyleSheet>("Visual/Titan"));
            layer.style.display = DisplayStyle.None;
            root.Add(layer);
            app.GetComponent<SafeAreaLayout>()?.Fit(layer, 8, 18);
            return layer;
        }

        public static VisualElement Box(VisualElement parent, string name = null, string style = null)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            if (name != null) box.name = name;
            if (style != null) box.AddToClassList(style);
            parent.Add(box);
            return box;
        }

        public static Label Label(VisualElement parent, string name = null, string style = null)
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            if (name != null) label.name = name;
            if (style != null) label.AddToClassList(style);
            parent.Add(label);
            return label;
        }

        public static Button Button(VisualElement parent, string name, Action action, string style = null)
        {
            var button = new Button(action) { name = name };
            button.RemoveFromClassList("unity-button");
            button.AddToClassList("titan-button");
            if (style != null) button.AddToClassList(style);
            parent.Add(button);
            return button;
        }
    }
}
