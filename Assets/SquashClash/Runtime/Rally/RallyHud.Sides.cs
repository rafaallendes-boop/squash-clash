using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Rally
{
    // «Puntos por lado» (spec 2026-12-15, P7a): a row of the result layer, outside the card and right before it.
    public sealed partial class RallyHud
    {
        private VisualElement resultSides;
        private Label sidesLabel, sidesForehand, sidesSeparator, sidesBackhand;

        // In the tree for as long as the card is: shown and hidden with display.
        private void BuildSidesRow(VisualElement layer, VisualElement card)
        {
            resultSides = new VisualElement { name = "match-result-sides", pickingMode = PickingMode.Ignore };
            resultSides.AddToClassList("sc-result-sides");
            resultSides.style.display = DisplayStyle.None;
            layer.Insert(layer.IndexOf(card), resultSides);
            sidesLabel = SidesText("label");
            sidesForehand = SidesText("forehand");
            sidesSeparator = SidesText("separator");
            sidesBackhand = SidesText("backhand");
        }

        private Label SidesText(string part)
        {
            var label = new Label { name = "match-result-sides-" + part, pickingMode = PickingMode.Ignore };
            resultSides.Add(label);
            return label;
        }

        private void ShowSides(bool extended)
        {
            var parts = extended ? SidePointTally.Parts(rally.SidePoints.Forehand, rally.SidePoints.Backhand, Loc.Current) : null;
            resultSides.style.display = parts != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (parts == null) return;
            sidesLabel.text = parts[0];
            sidesForehand.text = parts[1];
            sidesSeparator.text = parts[2];
            sidesBackhand.text = parts[3];
            var strong = SidePointTally.StrongSide(rally.MatchProfile);
            sidesForehand.EnableInClassList("sc-result-side--strong", strong == StrokeSide.Drive);
            sidesBackhand.EnableInClassList("sc-result-side--strong", strong == StrokeSide.Backhand);
        }
    }
}
