using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    // A name the player typed can be wider than the room a label has: the font comes down until it fits.
    internal static class TextFit
    {
        // Call once the label has a size; it does nothing while the text already fits.
        public static void Line(Label label, string text)
        {
            float room = label.contentRect.width, size = label.resolvedStyle.fontSize;
            if (!(room > 0 && size > 0) || string.IsNullOrEmpty(text)) return;
            float need = label.MeasureTextSize(text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
            if (need > room + .5f) label.style.fontSize = UnityEngine.Mathf.Floor(size * room / need);
        }

        // For a label that wraps: keeps its first word whole, at the style's size again whenever the text changes.
        public static void FirstWord(Label label)
        {
            label.RegisterValueChangedCallback(_ => label.style.fontSize = StyleKeyword.Null);
            label.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                string text = label.text ?? "";
                int space = text.IndexOf(' ');
                Line(label, space < 0 ? text : text.Substring(0, space));
            });
        }
    }
}
