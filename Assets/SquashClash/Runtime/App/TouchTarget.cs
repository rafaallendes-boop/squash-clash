using UnityEngine.UIElements;

namespace SquashClash.Runtime.App
{
    // RAL-211: the touch area grows to 44 pt on the iPhone SE while the drawing stays. UI Toolkit picks a child that sticks out of its button and
    // Clickable counts it as the button, so a transparent pad is enough; how far it sticks out is set per context in Hud.uss.
    public static class TouchTarget
    {
        private const string PadClass = "sc-touch-pad", TextClass = "sc-touch-text";

        public static Button Extend(Button button, bool keepTextSize = false)
        {
            if (button.Q(className: PadClass) != null) return button;
            if (keepTextSize) KeepTextSize(button);
            var pad = new VisualElement { pickingMode = PickingMode.Position };
            pad.AddToClassList(PadClass);
            button.Add(pad);
            return button;
        }

        // A Button with children no longer measures its text: a hidden copy measures it instead, for the buttons whose width or height comes from it.
        private static void KeepTextSize(Button button)
        {
            var copy = new TextElement { pickingMode = PickingMode.Ignore, text = button.text };
            copy.AddToClassList(TextClass);
            button.Add(copy);
            button.RegisterCallback<ChangeEvent<string>>(e => { if (e.target == button) copy.text = button.text; });
            // Off the panel the text changes without an event.
            button.RegisterCallback<AttachToPanelEvent>(_ => copy.text = button.text);
        }
    }
}
