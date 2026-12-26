using SquashClash.Core.Rally;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    // Vector screen prints in the same ink as the court posters. Drawn only on repaint.
    internal static class WorldTourArt
    {
        private static readonly Color Ink = new Color32(27, 22, 36, 255);
        private static readonly Color Gold = new Color32(255, 193, 70, 255);
        private static readonly Color Paper = new Color32(255, 241, 214, 255);

        internal static Color Accent(WorldDestination tour)
            => ColorUtility.TryParseHtmlString(tour.Accent, out var color) ? color : Gold;

        internal static void Lock(MeshGenerationContext context)
        {
            var p = context.painter2D;
            var center = context.visualElement.contentRect.center;
            p.lineWidth = 1.5f;
            p.strokeColor = p.fillColor = new Color32(219, 202, 211, 255);
            p.BeginPath();
            p.Arc(center - new Vector2(0, 2), 3.4f, 180, 360);
            p.Stroke();
            p.BeginPath();
            p.MoveTo(center + new Vector2(-5, -2));
            p.LineTo(center + new Vector2(5, -2));
            p.LineTo(center + new Vector2(5, 5));
            p.LineTo(center + new Vector2(-5, 5));
            p.ClosePath();
            p.Fill();
            p.fillColor = Ink;
            p.BeginPath();
            p.Arc(center + new Vector2(0, 1), 1.2f, 0, 360);
            p.Fill();
        }

        internal static void Cups(MeshGenerationContext context, int mask, int fresh = 0, int count = 3)
        {
            var r = context.visualElement.contentRect;
            var p = context.painter2D;
            float unit = Mathf.Min(r.width / count, r.height) / 22;
            for (int i = 0; i < count; i++)
            {
                var center = new Vector2(r.x + (i + .5f) * r.width / count, r.center.y);
                Vector2 At(float x, float y) => center + new Vector2(x - 11, y - 11) * unit;
                bool held = (mask & (1 << i)) != 0;
                Color fill = (fresh & (1 << i)) != 0 ? new Color32(234, 250, 82, 255) :
                    held ? Gold : new Color32(132, 126, 145, 255);
                p.lineWidth = unit * 1.65f;
                p.strokeColor = fill;
                p.fillColor = fill;
                p.BeginPath();
                p.MoveTo(At(5, 5)); p.LineTo(At(2, 5)); p.QuadraticCurveTo(At(2, 11), At(8, 12));
                p.MoveTo(At(17, 5)); p.LineTo(At(20, 5)); p.QuadraticCurveTo(At(20, 11), At(14, 12));
                p.MoveTo(At(11, 14)); p.LineTo(At(11, 18));
                p.MoveTo(At(6, 19)); p.LineTo(At(16, 19));
                p.Stroke();
                p.BeginPath();
                p.MoveTo(At(5, 3)); p.LineTo(At(17, 3)); p.QuadraticCurveTo(At(17, 14), At(11, 14));
                p.QuadraticCurveTo(At(5, 14), At(5, 3)); p.ClosePath();
                if (held) p.Fill(); else p.Stroke();
                if (!held) continue;
                p.strokeColor = Paper;
                p.BeginPath(); p.MoveTo(At(7, 5)); p.LineTo(At(8, 9)); p.Stroke();
            }
        }

        // Coordinates describe a 360 by 100 travel print. A skyline is the default for new stops.
        internal static void Horizon(MeshGenerationContext context, WorldDestination tour)
        {
            var r = context.visualElement.contentRect;
            if (r.width <= 0 || r.height <= 0) return;
            var p = context.painter2D;
            var bright = Accent(tour);
            var shade = Color.Lerp(Ink, bright, .34f);
            var dark = Color.Lerp(Ink, bright, .12f);
            Vector2 Pt(float x, float y) => new Vector2(r.x + x * r.width / 360, r.y + y * r.height / 100);
            void Shape(Color color, params float[] coordinates)
            {
                p.fillColor = color;
                p.BeginPath(); p.MoveTo(Pt(coordinates[0], coordinates[1]));
                for (int i = 2; i < coordinates.Length; i += 2) p.LineTo(Pt(coordinates[i], coordinates[i + 1]));
                p.ClosePath();
                p.Fill();
            }
            void Bar(Color color, float x, float y, float w, float h)
                => Shape(color, x,y, x+w,y, x+w,y+h, x,y+h);
            void Sun(float x, float y, float radius)
            {
                p.fillColor = bright; p.BeginPath(); p.Arc(Pt(x, y), radius * r.height / 100, 0, 360); p.Fill();
            }
            Bar(dark, 0, 0, 360, 100);
            for (int i = 0; i < 14; i++)
            {
                float x = 142 + i * 12;
                Shape(shade, x,70, x+38,0, x+39,0, x+1,70);
            }
            Sun(271, 36, 32);
            if (tour.Landscape == WorldLandscape.Pyramids)
            {
                Shape(shade, 175,70, 220,25, 266,70, 314,15, 360,64, 360,77, 175,77);
                Shape(Ink, 205,74, 263,18, 325,74);
                Shape(Paper, 263,18, 325,74, 296,74);
                Shape(Ink, 287,74, 328,37, 360,68, 360,76);
                Shape(bright, 328,37, 360,68, 360,74, 350,74);
            }
            else if (tour.Landscape == WorldLandscape.Foothills || tour.Landscape == WorldLandscape.Mountains)
            {
                Shape(shade, 146,76, 207,35, 226,44, 260,23, 288,36, 329,11, 360,31, 360,77);
                Shape(Ink, 153,78, 211,49, 227,57, 279,12, 312,44, 333,30, 360,57, 360,82);
                Shape(Paper, 245,42, 279,12, 304,36, 282,24, 284,33, 272,26, 266,35, 261,33);
                Shape(shade, 279,12, 312,44, 333,30, 360,57, 360,68, 308,54, 292,59, 305,48);
                if (tour.Landscape == WorldLandscape.Foothills)
                {
                    Shape(bright, 297,72, 301,38, 305,72);
                    for (int x = 232; x < 360; x += 9) Bar(Ink, x, 54 + x % 12, 7, 22);
                    Shape(Ink, 274,74, 280,38, 285,74);
                }
                else Shape(bright, 186,70, 226,55, 250,63, 233,60, 207,70);
            }
            else
            {
                if (tour.Landscape != WorldLandscape.Coast)
                {
                    for (int x = 218; x <= 338; x += 15)
                    {
                        int y = 21 + x * 7 % 33;
                        Bar(shade, x, y, 13, 56);
                        Bar(Ink, x, y, 4, 56);
                        for (int b = y + 4; b < 64; b += 7) Bar(bright, x + 6, b, 4, 1);
                    }
                }
                else
                {
                    Bar(shade, 184, 53, 176, 22);
                    Bar(bright, 228, 56, 74, 2); Bar(Paper, 248, 61, 54, 2); Bar(bright, 230, 66, 40, 2);
                }
                foreach (int x in new[] { 226, 326 })
                {
                    int y = x == 226 ? 35 : 22;
                    Shape(Ink, x-8,74, x,y, x+1,y, x-2,74);
                    for (int d = -1; d <= 1; d += 2)
                    {
                        Shape(Ink, x,y, x+9*d,y-9, x+19*d,y-11, x+7*d,y-4, x,y+2);
                        Shape(Ink, x,y, x+12*d,y-4, x+23*d,y+6, x+10*d,y+1, x,y+2);
                        Shape(Ink, x,y, x+9*d,y+4, x+13*d,y+16, x+5*d,y+7);
                    }
                }
            }
            Shape(Ink, 0,0, 165,0, 125,75, 0,75);
            Bar(Ink, 0, 72, 360, 28);
            Bar(bright, 0, 98, 360, 2);
        }
    }
}
