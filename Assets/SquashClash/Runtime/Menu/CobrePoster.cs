using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    // The marks of the start menu's buttons, on a 24 x 24 board that grows with the element. AthletePoster draws the figures.
    // Painter2D caches the result with the panel mesh. No clock, camera, textures or per-frame draw loop.
    internal static class CobrePoster
    {
        private static readonly Color Coral = new Color32(255, 123, 86, 255);
        private static readonly Color Chalk = new Color32(255, 243, 220, 255);

        internal static VisualElement AddSymbol(Button button, Action<MeshGenerationContext> paint)
        {
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("sc-menu-symbol");
            icon.generateVisualContent += paint;
            button.Add(icon);
            return icon;
        }

        internal static void Peak(MeshGenerationContext context)
        {
            var p = context.painter2D;
            float s = context.visualElement.contentRect.width / 24;
            p.strokeColor = Coral;
            p.lineWidth = 2 * s;
            p.BeginPath();
            p.MoveTo(new Vector2(2,20) * s);
            p.LineTo(new Vector2(10,5) * s);
            p.LineTo(new Vector2(14,13) * s);
            p.LineTo(new Vector2(17,9) * s);
            p.LineTo(new Vector2(23,20) * s);
            p.ClosePath();
            p.Stroke();
        }

        // «Ajustes»: three sliders. The knobs are open, so the plate shows through them.
        internal static void Sliders(MeshGenerationContext context)
        {
            var p = context.painter2D;
            p.strokeColor = Chalk;
            p.lineWidth = 2;
            for (int i = 0; i < 3; i++)
            {
                float y = 5 + 7 * i, knob = i == 0 ? 8 : i == 1 ? 16 : 7;
                p.BeginPath();
                p.MoveTo(new Vector2(2, y));
                p.LineTo(new Vector2(knob - 3, y));
                p.Stroke();
                p.BeginPath();
                p.MoveTo(new Vector2(knob + 3, y));
                p.LineTo(new Vector2(22, y));
                p.Stroke();
                p.BeginPath();
                p.Arc(new Vector2(knob, y), 2.4f, 0, 360);
                p.Stroke();
            }
        }

        // Points into the screen the plate opens, in the colour of the plate's words.
        internal static void Chevron(MeshGenerationContext context)
        {
            var p = context.painter2D;
            p.strokeColor = context.visualElement.resolvedStyle.color;
            p.lineWidth = 3.4f;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(2, 2));
            p.LineTo(new Vector2(10, 10));
            p.LineTo(new Vector2(2, 18));
            p.Stroke();
        }

        internal static void Target(MeshGenerationContext context)
        {
            var p = context.painter2D;
            p.strokeColor = Coral;
            p.lineWidth = 2;
            p.BeginPath();
            p.Arc(new Vector2(12,12), 9, 0, 360);
            p.Stroke();
            p.fillColor = Coral;
            p.BeginPath();
            p.Arc(new Vector2(12,12), 4, 0, 360);
            p.Fill();
        }

        // «Desafío diario»: a calendar leaf whose day is the ball.
        internal static void Calendar(MeshGenerationContext context)
        {
            var p = context.painter2D;
            p.strokeColor = Coral;
            p.lineWidth = 2;
            p.BeginPath();
            p.MoveTo(new Vector2(3,6));
            p.LineTo(new Vector2(21,6));
            p.LineTo(new Vector2(21,21));
            p.LineTo(new Vector2(3,21));
            p.ClosePath();
            p.Stroke();
            p.BeginPath();
            p.MoveTo(new Vector2(3,10));
            p.LineTo(new Vector2(21,10));
            p.Stroke();
            p.BeginPath();
            p.MoveTo(new Vector2(8,3));
            p.LineTo(new Vector2(8,8));
            p.Stroke();
            p.BeginPath();
            p.MoveTo(new Vector2(16,3));
            p.LineTo(new Vector2(16,8));
            p.Stroke();
            p.fillColor = Coral;
            p.BeginPath();
            p.Arc(new Vector2(12,15.5f), 2.6f, 0, 360);
            p.Fill();
        }
    }
}
