using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    // Three stars drawn by the painter (the fonts carry no star): the won ones in the ball's yellow, the others only their outline.
    public sealed class AcademyStars : VisualElement
    {
        public const int Total = 3;
        private static readonly Color Ink = new Color32(33, 28, 38, 255), Won = new Color32(234, 250, 82, 255);
        private int count;

        public int Count
        {
            get => count;
            set
            {
                count = value;
                MarkDirtyRepaint();
            }
        }

        public AcademyStars()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("sc-academy-stars");
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            var area = contentRect;
            float slot = area.width / Total, radius = Mathf.Min(slot, area.height) * .5f - 1.5f;
            if (radius <= 0)
                return;
            var painter = context.painter2D;
            painter.lineJoin = LineJoin.Round;
            for (int i = 0; i < Total; i++)
            {
                bool won = i < count;
                var center = new Vector2(area.x + slot * (i + .5f), area.center.y + radius * .05f);
                painter.BeginPath();
                for (int k = 0; k < 10; k++)
                {
                    float angle = -Mathf.PI * .5f + k * Mathf.PI * .2f, reach = k % 2 == 0 ? radius : radius * .46f;
                    var point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach;
                    if (k == 0) painter.MoveTo(point);
                    else painter.LineTo(point);
                }
                painter.ClosePath();
                if (won)
                {
                    painter.fillColor = Won;
                    painter.Fill();
                }
                painter.strokeColor = won ? Ink : new Color(Ink.r, Ink.g, Ink.b, .45f);
                painter.lineWidth = won ? 2 : 1.5f;
                painter.Stroke();
            }
        }
    }
}
