using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Rally
{
    public sealed partial class RallyHud
    {
        private VisualElement tourResult, tourIcons;
        private Label cupLine, goalLine;
        private int cupMask, newCups;

        private void ShowTourResult()
        {
            tourResult?.RemoveFromHierarchy();
            var flow = app.FirstRun;
            if (flow == null || string.IsNullOrEmpty(flow.ResultCups)) return;
            if (tourResult == null)
            {
                tourResult = new VisualElement { name = "world-result", pickingMode = PickingMode.Ignore };
                tourResult.style.width = Length.Percent(100);
                tourResult.style.marginTop = 4;
                tourResult.style.paddingTop = tourResult.style.paddingBottom = 3;
                tourResult.style.alignItems = Align.Center;
                tourResult.style.backgroundColor = (Color)new Color32(37, 31, 46, 255);
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                tourResult.Add(row);
                tourIcons = new VisualElement { pickingMode = PickingMode.Ignore };
                tourIcons.style.width = 60;
                tourIcons.style.height = 20;
                tourIcons.style.marginRight = 7;
                tourIcons.generateVisualContent += ctx => WorldTourArt.Cups(ctx, cupMask, newCups);
                row.Add(tourIcons);
                cupLine = Text("", "sc-result-record");
                cupLine.name = "world-result-cups";
                cupLine.style.width = StyleKeyword.Auto;
                row.Add(cupLine);
                goalLine = Text("", "sc-result-last");
                goalLine.name = "world-result-goals";
                goalLine.style.fontSize = 12;
                goalLine.style.color = (Color)new Color32(255, 244, 225, 255);
                tourResult.Add(goalLine);
            }
            newCups = flow.EarnedMask;
            cupMask = flow.ResultMask;
            cupLine.text = flow.ResultCups;
            cupLine.style.color = newCups != 0 ? (Color)new Color32(234, 250, 82, 255) : (Color)new Color32(255, 193, 70, 255);
            goalLine.text = flow.ResultGoals;
            tourIcons.MarkDirtyRepaint();
            resultCard.Insert(resultCard.IndexOf(resultCareer) + 1, tourResult);
        }
    }
}
