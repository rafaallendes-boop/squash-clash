using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Rally
{
    // «Puntos por lado» (spec 2026-12-15, P7e): a row of the result layer, outside the card and out of the flow, under the replay pill.
    public sealed partial class RallyHud
    {
        private const float SidesGap = 8f;
        private VisualElement resultSides;
        private Label sidesLabel, sidesForehand, sidesSeparator, sidesBackhand;
        private bool sidesFollowPill;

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

        // Called on every Refresh, after the pill has decided whether it shows. The pill can appear after the card is up (the recorder
        // closes its tail first) and its box is only known after layout, so its geometry change places the row too, in the same layout pass.
        private void PlaceSides()
        {
            if (replayRow == null) return;
            if (!sidesFollowPill)
            {
                sidesFollowPill = true;
                replayRow.RegisterCallback<GeometryChangedEvent>(_ => PlaceSides());
            }
            float top = 0;
            if (replayRow.style.display.value == DisplayStyle.Flex)
            {
                var pill = replayRow.layout;
                if (float.IsNaN(pill.yMax) || pill.height <= 0) return;
                top = pill.yMax + SidesGap;
            }
            if (!Mathf.Approximately(top, resultSides.style.top.value.value)) resultSides.style.top = top;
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
