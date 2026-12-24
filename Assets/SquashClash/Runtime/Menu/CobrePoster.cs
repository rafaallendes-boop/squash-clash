using System;
using SquashClash.Core.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    // The home poster and wordmark. All coordinates in the illustration are in a 390 x 160 artboard.
    // Painter2D caches the result with the panel mesh. No clock, camera, textures or per-frame draw loop.
    internal static class CobrePoster
    {
        private static readonly Color Ink = new Color32(33, 28, 38, 255);
        private static readonly Color Night = new Color32(24, 19, 32, 255);
        private static readonly Color Clay = new Color32(186, 66, 46, 255);
        private static readonly Color Coral = new Color32(255, 123, 86, 255);
        private static readonly Color Sunlight = new Color32(255, 178, 98, 255);
        private static readonly Color Chalk = new Color32(255, 243, 220, 255);
        private static readonly Color Citron = new Color32(234, 250, 82, 255);
        private static readonly Color Jade = new Color32(43, 193, 156, 255);

        internal static void AddTo(VisualElement hero, string tagline)
        {
            var art = new VisualElement { name = "menu-art", pickingMode = PickingMode.Ignore };
            art.AddToClassList("sc-menu-art");
            art.generateVisualContent += Draw;
            hero.Add(art);

            var title = new Label(GameBrand.Wordmark) { name = "menu-title", pickingMode = PickingMode.Ignore };
            title.AddToClassList("sc-menu-title");
            hero.Add(title);
            var subtitle = new Label(tagline) { name = "menu-tagline", pickingMode = PickingMode.Ignore };
            subtitle.AddToClassList("sc-menu-tagline");
            hero.Add(subtitle);
        }

        private static void Draw(MeshGenerationContext context)
        {
            var r = context.visualElement.contentRect;
            if (r.width <= 0 || r.height <= 0) return;
            var p = context.painter2D;
            float s = Mathf.Min(r.width / 390, r.height / 160);
            Vector2 V(float x, float y) => new Vector2(r.center.x + (x - 195) * s, r.center.y + (y - 80) * s);
            void Shape(Color color, params float[] points)
            {
                p.fillColor = color;
                p.BeginPath();
                p.MoveTo(V(points[0], points[1]));
                for (int i = 2; i < points.Length; i += 2) p.LineTo(V(points[i], points[i+1]));
                p.ClosePath();
                p.Fill();
            }
            void Dot(Color color, float x, float y, float radius)
            {
                p.fillColor = color;
                p.BeginPath();
                p.Arc(V(x,y), radius * s, 0, 360);
                p.Fill();
            }
            void Stroke(Color color, float x, float y, float endX, float endY, float weight)
            {
                p.strokeColor = color;
                p.lineWidth = weight * s;
                p.BeginPath();
                p.MoveTo(V(x,y));
                p.LineTo(V(endX,endY));
                p.Stroke();
            }

            // A handful of points of light along the ridge, as in the club at dusk.
            Dot(Chalk,34,47,1.3f);
            Dot(Coral,83,26,1);
            Dot(Chalk,96,39,.8f);
            Dot(Chalk,210,15,1);
            Dot(Coral,362,50,1.3f);
            Dot(Chalk,338,63,.8f);

            // A low sun seen through the mountain pass. Spokes spaced like the crest in the arena.
            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI / 12;
                float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                Stroke(i % 3 == 0 ? Coral : Clay, 164+x*65, 79+y*65, 164+x*74, 79+y*74, i % 3 == 0 ? 4 : 2);
            }
            Dot(Coral,164,79,60);
            for (int i = 0; i < 6; i++)
            {
                float h = 62 + 8 * i;
                float half = Mathf.Sqrt(3600 - (h-79) * (h-79));
                Stroke(Clay,164-half,h,164+half,h,1+i*.9f);
            }

            // Two ridgelines. Extend the first and last peaks to the edges on wider panels.
            float edge = 195 - r.width / (2*s);
            Shape(new Color32(102, 47, 52, 255), edge,80, 25,69, 64,97, 108,80, 162,110, 199,95, 250,67,
                271,79, 305,56, 390-edge,93, 390-edge,146, edge,146);
            Shape(Clay, 251,67, 271,79, 305,56, 277,86, 260,87);
            Shape(Coral, 274,79, 305,56, 325,65, 307,63, 296,70, 297,66);
            Shape(Clay, 25,69, 64,97, 40,88);
            Shape(new Color32(61,35,46,255), edge,107, 38,101, 81,118, 148,90, 184,112, 226,99, 249,113,
                282,86, 292,88, 340,74, 390-edge,90, 390-edge,154, edge,154);
            Shape(Ink, edge,134, 50,129, 100,145, 200,116, 259,130, 325,103, 390-edge,120, 390-edge,160, edge,160);
            Stroke(Clay,0,119,90,119,1);
            Stroke(Clay,273,119,390,119,1);
            Shape(Night, 11,146, 176,140, 328,149, 158,156);

            // Long lunge and counterbalancing arm. Flat facets keep the silhouette readable at phone size.
            Shape(Night, 131,60, 102,69, 81,54, 71,53, 70,56, 78,60, 99,81, 130,76);
            Shape(Sunlight, 87,60, 79,56, 73,56, 71,53, 81,54, 102,68, 125,61, 102,72);
            Shape(Chalk, 84,56, 89,59, 84,65, 80,62);
            Shape(Night, 116,95, 133,109, 82,134, 47,138, 38,143, 27,129, 34,126, 45,129, 76,123);
            Shape(Coral, 106,101, 78,126, 50,130, 75,122);
            Shape(Chalk, 51,128, 46,138, 37,144, 25,128, 32,125, 40,131);
            Shape(Jade, 29,132, 41,139, 38,142);
            Shape(Night, 132,94, 186,100, 191,105, 203,136, 218,140, 217,146, 190,146, 184,137, 176,116, 128,118);
            Shape(Clay, 178,112, 184,105, 196,134, 188,129);
            Shape(Chalk, 185,132, 201,129, 204,136, 220,141, 220,146, 190,146);
            Shape(Jade, 193,139, 219,142, 219,145, 199,145);
            Shape(Night, 113,79, 152,87, 163,96, 153,121, 128,117, 117,124, 97,103);
            Shape(Chalk, 116,85, 120,86, 105,106, 101,103);
            // Three-quarter profile, swept hair, neck and folded jersey.
            Shape(Night, 146,55, 154,45, 153,35, 162,26, 174,27, 180,34, 180,39, 184,44,
                180,45, 177,54, 166,53, 159,66);
            Shape(Night, 161,31, 144,23, 125,27, 117,23, 126,32, 143,29, 152,38);
            Shape(Clay, 146,26, 134,27, 126,28, 118,24, 125,24, 143,22);
            Dot(Night,154,32,7);
            Shape(Chalk, 153,37, 179,32, 180,36, 154,40);
            Shape(Sunlight, 174,37, 179,37, 182,43, 179,44, 176,51, 168,48, 168,42);
            Shape(Clay, 174,37, 168,42, 168,48, 164,44);
            Shape(Night, 172,40, 178,38, 176,41);
            Shape(new Color32(16,103,98,255), 146,51, 166,56, 173,69, 157,79, 150,98, 110,94, 122,73, 123,61);
            Shape(Jade, 121,62, 146,51, 163,57, 142,71, 148,82, 118,88, 126,71);
            Shape(Chalk, 124,60, 145,50, 151,52, 125,65);
            Shape(Chalk, 119,83, 155,69, 152,74, 115,88);
            Shape(Night, 162,57, 194,60, 227,42, 236,44, 235,50, 198,71, 166,71);
            Shape(Sunlight, 175,59, 196,62, 227,42, 228,46, 198,66);
            Shape(Jade, 160,56, 178,56, 178,73, 163,75, 154,66);
            Shape(Chalk, 175,56, 180,57, 180,73, 176,73);
            Shape(Chalk, 213,48, 220,45, 225,56, 218,60);
            Shape(Sunlight, 224,43, 229,41, 234,43, 235,48, 230,50);

            // Foreshortened strings and throat. The ball breaks away along a pair of parallel streaks.
            Stroke(Chalk,234,43,251,35,3);
            Stroke(Chalk,240,40,253,26,2);
            Stroke(Chalk,240,40,260,39,2);
            p.BeginPath();
            p.MoveTo(V(250,35));
            p.BezierCurveTo(V(244,21),V(277,3),V(285,15));
            p.BezierCurveTo(V(296,29),V(257,48),V(250,35));
            p.strokeColor = Citron;
            p.lineWidth = 3*s;
            p.Stroke();
            for (int i=0;i<4;i++) Stroke(Chalk,255+i*6,24-i*3,261+i*6,36-i*3,.9f);
            Stroke(Chalk,252,33,282,17,.9f);
            Stroke(Chalk,257,36,285,22,.9f);
            Shape(Citron, 278,47, 319,30, 320,34);
            Shape(Chalk, 302,30, 320,24, 321,27);
            Dot(Citron,327,26,10);
            Dot(Ink,328,23,1.6f);
            Dot(Ink,332,27,1.6f);
            Stroke(Coral,332,11,334,5,2);
            Stroke(Coral,342,19,351,14,2);
            Stroke(Coral,343,29,350,31,2);
        }

        internal static VisualElement AddSymbol(Button button, Action<MeshGenerationContext> paint)
        {
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("sc-menu-symbol");
            icon.generateVisualContent += paint;
            button.Add(icon);
            return icon;
        }

        internal static void Play(MeshGenerationContext context)
        {
            var p = context.painter2D;
            p.fillColor = Ink;
            p.BeginPath();
            p.MoveTo(new Vector2(5,2));
            p.LineTo(new Vector2(21,12));
            p.LineTo(new Vector2(5,22));
            p.ClosePath();
            p.Fill();
        }

        internal static void Shirt(MeshGenerationContext context)
        {
            var p = context.painter2D;
            p.fillColor = context.visualElement.resolvedStyle.color;
            p.BeginPath();
            p.MoveTo(new Vector2(0,8));
            p.LineTo(new Vector2(7,3));
            p.LineTo(new Vector2(12,6));
            p.LineTo(new Vector2(17,3));
            p.LineTo(new Vector2(24,8));
            p.LineTo(new Vector2(21,13));
            p.LineTo(new Vector2(18,11));
            p.LineTo(new Vector2(18,22));
            p.LineTo(new Vector2(6,22));
            p.LineTo(new Vector2(6,11));
            p.LineTo(new Vector2(3,13));
            p.ClosePath();
            p.Fill();
        }

        internal static void Peak(MeshGenerationContext context)
        {
            var p = context.painter2D;
            p.strokeColor = Coral;
            p.lineWidth = 2;
            p.BeginPath();
            p.MoveTo(new Vector2(2,20));
            p.LineTo(new Vector2(10,5));
            p.LineTo(new Vector2(14,13));
            p.LineTo(new Vector2(17,9));
            p.LineTo(new Vector2(23,20));
            p.ClosePath();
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

        // «Mi Titán»: head and shoulders.
        internal static void Titan(MeshGenerationContext context)
        {
            var p = context.painter2D;
            p.fillColor = Coral;
            p.BeginPath();
            p.Arc(new Vector2(12,7), 5, 0, 360);
            p.Fill();
            p.BeginPath();
            p.MoveTo(new Vector2(1,22));
            p.LineTo(new Vector2(4,15));
            p.LineTo(new Vector2(9,13));
            p.LineTo(new Vector2(15,13));
            p.LineTo(new Vector2(20,15));
            p.LineTo(new Vector2(23,22));
            p.ClosePath();
            p.Fill();
        }

        internal static void Level(MeshGenerationContext context)
        {
            var p = context.painter2D;
            p.lineWidth = 4;
            p.strokeColor = Coral;
            for (int i = 0; i < 3; i++)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(5 + i*7, 20));
                p.LineTo(new Vector2(5 + i*7, 15 - i*5));
                p.Stroke();
            }
        }
    }
}
