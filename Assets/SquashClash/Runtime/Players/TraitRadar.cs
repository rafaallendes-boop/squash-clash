using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Players
{
    // The six visible ratings of a player (0-100) as a radar, with the reference player (50 on every axis) as a faint hexagon underneath, so
    // what is above or below average reads at a glance. Only the six axes that act in the match are drawn (spec 2026-12-13, section 6).
    // With labels, each axis shows its name and its number (trait-<axis>-name / trait-<axis>-value); without them it is just the shape.
    public sealed class TraitRadar : VisualElement
    {
        private const float LabelHeight = 15f, LabelGap = 3f, SideGap = 6f;
        private static readonly Color32 DarkInk = new Color32(255, 243, 220, 255), Lime = new Color32(234, 250, 82, 255), Ink = new Color32(33, 28, 38, 255);
        private readonly bool labels, onDark;
        private readonly VisualElement[] rows = new VisualElement[6];
        private readonly Label[] names = new Label[6], values = new Label[6];
        private readonly int[] ratings = new int[6];

        public TraitRadar(bool labels, bool onDark = true)
        {
            this.labels = labels;
            this.onDark = onDark;
            pickingMode = PickingMode.Ignore;
            AddToClassList("trait-radar");
            generateVisualContent += Draw;
            if (!labels) return;
            for (int i = 0; i < 6; i++)
            {
                string axis = PlayerTraits.Axes[i].ToString();
                var row = new VisualElement { name = "trait-" + axis, pickingMode = PickingMode.Ignore };
                row.AddToClassList("trait-row");
                names[i] = new Label { name = "trait-" + axis + "-name", pickingMode = PickingMode.Ignore };
                names[i].AddToClassList("trait-name");
                values[i] = new Label { name = "trait-" + axis + "-value", pickingMode = PickingMode.Ignore };
                values[i].AddToClassList("trait-value");
                row.Add(names[i]);
                row.Add(values[i]);
                Add(row);
                rows[i] = row;
            }
            RegisterCallback<GeometryChangedEvent>(_ => Layout());
        }

        public int Rating(PlayerAttribute axis)
        {
            int at = System.Array.IndexOf(PlayerTraits.Axes, axis);
            return at < 0 ? PlayerCatalog.Neutral : ratings[at];
        }

        public void Show(PlayerProfile profile)
        {
            for (int i = 0; i < 6; i++) ratings[i] = profile == null ? PlayerCatalog.Neutral : profile.Rating(PlayerTraits.Axes[i]);
            Relabel();
            MarkDirtyRepaint();
        }

        public void Relabel()
        {
            if (!labels) return;
            for (int i = 0; i < 6; i++)
            {
                names[i].text = Loc.Get("trait." + PlayerTraits.Axes[i].ToString().ToLowerInvariant());
                values[i].text = ratings[i].ToString();
            }
        }

        // The hexagon's centre and radius inside the element; with labels the radius leaves room for the top and bottom rows.
        private void Geometry(out Vector2 center, out float radius)
        {
            var r = contentRect;
            center = r.size * .5f;
            radius = labels ? (r.height - 2 * (LabelHeight + LabelGap)) * .5f : Mathf.Min(r.width, r.height) * .44f;
            radius = Mathf.Max(8f, Mathf.Min(radius, r.width * .5f));
        }

        private static Vector2 Vertex(Vector2 center, float radius, int axis)
        {
            float angle = (-90f + 60f * axis) * Mathf.Deg2Rad;
            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        // Axis 0 at the top, then clockwise: 1 upper right, 2 lower right, 3 bottom, 4 lower left, 5 upper left.
        private void Layout()
        {
            Geometry(out var c, out float radius);
            float side = Mathf.Cos(30f * Mathf.Deg2Rad) * radius;
            for (int i = 0; i < 6; i++)
            {
                var row = rows[i];
                row.style.position = Position.Absolute;
                row.style.height = LabelHeight;
                row.style.left = StyleKeyword.Null;
                row.style.right = StyleKeyword.Null;
                row.style.top = StyleKeyword.Null;
                row.style.bottom = StyleKeyword.Null;
                if (i == 0 || i == 3)
                {
                    row.style.left = 0;
                    row.style.right = 0;
                    row.style.justifyContent = Justify.Center;
                    if (i == 0) row.style.top = 0; else row.style.bottom = 0;
                    continue;
                }
                float y = Vertex(c, radius, i).y - LabelHeight * .5f;
                row.style.top = y;
                if (i == 1 || i == 2)
                {
                    row.style.left = c.x + side + SideGap;
                    row.style.justifyContent = Justify.FlexStart;
                }
                else
                {
                    row.style.right = resolvedStyle.width - (c.x - side - SideGap);
                    row.style.justifyContent = Justify.FlexEnd;
                }
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            Geometry(out var c, out float radius);
            var p = context.painter2D;
            Color32 line = onDark ? DarkInk : Ink, fill = onDark ? Lime : Ink;
            Color Faint(float a) { var col = (Color)line; col.a = a; return col; }
            void Polygon(System.Func<int, float> scale)
            {
                p.BeginPath();
                for (int i = 0; i < 6; i++)
                {
                    var v = Vertex(c, radius * scale(i), i);
                    if (i == 0) p.MoveTo(v); else p.LineTo(v);
                }
                p.ClosePath();
            }
            p.lineWidth = 1;
            p.strokeColor = Faint(.14f);
            Polygon(_ => 1f);
            p.Stroke();
            for (int i = 0; i < 6; i++)
            {
                p.BeginPath();
                p.MoveTo(c);
                p.LineTo(Vertex(c, radius, i));
                p.Stroke();
            }
            p.lineWidth = 1.5f;
            p.strokeColor = Faint(.42f);
            Polygon(_ => .5f);
            p.Stroke();
            Polygon(i => ratings[i] / 100f);
            var shape = (Color)fill;
            shape.a = onDark ? .30f : .20f;
            p.fillColor = shape;
            p.Fill();
            p.lineWidth = labels ? 2.5f : 2f;
            p.strokeColor = onDark ? (Color)Lime : (Color)Ink;
            p.Stroke();
            if (!labels) return;
            p.fillColor = Lime;
            for (int i = 0; i < 6; i++)
            {
                p.BeginPath();
                p.Arc(Vertex(c, radius * ratings[i] / 100f, i), 3f, 0, 360);
                p.Fill();
            }
        }
    }
}
