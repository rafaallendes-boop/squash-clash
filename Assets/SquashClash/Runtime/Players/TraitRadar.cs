using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Players
{
    // The eight visible ratings of a player (0-100) as a radar, with the reference player (50 on every axis) as a faint octagon underneath, so
    // what is above or below average reads at a glance. The six ratings plus Forehand and Backhand (the pair adds up to 100) are drawn: all act in the match (spec 2026-12-13, sections 6 and 13).
    // With labels, each axis shows its name and its number (trait-<axis>-name / trait-<axis>-value); without them it is just the shape.
    public sealed class TraitRadar : VisualElement
    {
        private const float LabelHeight = 15f, LabelGap = 3f, SideGap = 6f, SideReserve = 58f;
        private const int N = 8;
        private static readonly Color32 DarkInk = new Color32(255, 243, 220, 255), Lime = new Color32(234, 250, 82, 255), Ink = new Color32(33, 28, 38, 255);
        private readonly bool labels, onDark;
        private readonly VisualElement[] rows = new VisualElement[N];
        private readonly Label[] names = new Label[N], values = new Label[N];
        private readonly int[] ratings = new int[N];

        public TraitRadar(bool labels, bool onDark = true)
        {
            this.labels = labels;
            this.onDark = onDark;
            pickingMode = PickingMode.Ignore;
            AddToClassList("trait-radar");
            generateVisualContent += Draw;
            if (!labels) return;
            for (int i = 0; i < N; i++)
            {
                string axis = PlayerTraits.RadarAxes[i].ToString();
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
            int at = System.Array.IndexOf(PlayerTraits.RadarAxes, axis);
            return at < 0 ? PlayerCatalog.Neutral : ratings[at];
        }

        public void Show(PlayerProfile profile)
        {
            for (int i = 0; i < N; i++) ratings[i] = profile == null ? PlayerCatalog.Neutral : profile.Rating(PlayerTraits.RadarAxes[i]);
            Relabel();
            MarkDirtyRepaint();
        }

        public void Relabel()
        {
            if (!labels) return;
            for (int i = 0; i < N; i++)
            {
                names[i].text = Loc.Get("trait." + PlayerTraits.RadarAxes[i].ToString().ToLowerInvariant());
                values[i].text = ratings[i].ToString();
            }
        }

        // The hexagon's centre and radius inside the element; with labels the radius leaves room for the top and bottom rows.
        private void Geometry(out Vector2 center, out float radius)
        {
            var r = contentRect;
            center = r.size * .5f;
            radius = labels ? (r.height - 2 * (LabelHeight + LabelGap)) * .5f : Mathf.Min(r.width, r.height) * .44f;
            // The east and west axes reach the full radius, so with labels the width also leaves room for their names.
            float widthLimit = labels ? r.width * .5f - SideGap - SideReserve : r.width * .5f;
            radius = Mathf.Max(8f, Mathf.Min(radius, widthLimit));
        }

        private static Vector2 Vertex(Vector2 center, float radius, int axis)
        {
            float angle = (-90f + 360f / N * axis) * Mathf.Deg2Rad;
            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        // Axis 0 at the top, then clockwise every 45 degrees: 1 upper right, 2 right, 3 lower right, 4 bottom, 5 lower left, 6 left, 7 upper left.
        private void Layout()
        {
            Geometry(out var c, out float radius);
            for (int i = 0; i < N; i++)
            {
                var row = rows[i];
                row.style.position = Position.Absolute;
                row.style.height = LabelHeight;
                row.style.left = StyleKeyword.Null;
                row.style.right = StyleKeyword.Null;
                row.style.top = StyleKeyword.Null;
                row.style.bottom = StyleKeyword.Null;
                if (i == 0 || i == N / 2)
                {
                    row.style.left = 0;
                    row.style.right = 0;
                    row.style.justifyContent = Justify.Center;
                    if (i == 0) row.style.top = 0; else row.style.bottom = 0;
                    continue;
                }
                var v = Vertex(c, radius, i);
                row.style.top = v.y - LabelHeight * .5f;
                if (i < N / 2)
                {
                    row.style.left = v.x + SideGap;
                    row.style.justifyContent = Justify.FlexStart;
                }
                else
                {
                    row.style.right = resolvedStyle.width - (v.x - SideGap);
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
                for (int i = 0; i < N; i++)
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
            for (int i = 0; i < N; i++)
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
            for (int i = 0; i < N; i++)
            {
                p.BeginPath();
                p.Arc(Vertex(c, radius * ratings[i] / 100f, i), 3f, 0, 360);
                p.Fill();
            }
        }
    }
}
