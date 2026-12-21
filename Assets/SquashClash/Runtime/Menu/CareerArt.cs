using SquashClash.Core.Rally;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    // Original screen prints on a 320 x 282 board. Only the containing element moves during the reveal.
    internal static class CareerArt
    {
        private static readonly Color Ink = new Color32(22, 17, 30, 255);
        private static readonly Color Chalk = new Color32(255, 243, 220, 255);
        private static readonly Color Gold = new Color32(255, 188, 74, 255);
        private static readonly Color Bronze = new Color32(162, 68, 41, 255);
        // Jade, coral, Pacific magenta (California, RAL-209) and the citrus Lucho keeps for Los Ángeles.
        internal static Color Accent(int chapter) => chapter == 1 ? new Color32(83, 226, 189, 255)
            : chapter == 2 ? new Color32(255, 128, 93, 255) : chapter == 3 ? new Color32(255, 95, 168, 255) : new Color32(234, 250, 82, 255);

        internal static void Draw(MeshGenerationContext ctx, int chapter, bool award, bool miniBoss)
        {
            var rect = ctx.visualElement.contentRect;
            float s = Mathf.Min(rect.width / 320, rect.height / 282);
            if (s <= 0) return;
            var p = ctx.painter2D;
            Vector2 V(float x, float y) => rect.center + new Vector2(x - 160, y - 141) * s;
            void Shape(Color color, params float[] xy)
            {
                p.fillColor = color;
                p.BeginPath();
                p.MoveTo(V(xy[0], xy[1]));
                for (int i = 2; i < xy.Length; i += 2) p.LineTo(V(xy[i], xy[i + 1]));
                p.ClosePath();
                p.Fill();
            }
            void Disc(Color color, float x, float y, float radius)
            {
                p.fillColor = color;
                p.BeginPath();
                p.Arc(V(x, y), radius * s, 0, 360);
                p.Fill();
            }

            Color accent = Accent(chapter);
            Color shade = Color.Lerp(Ink, accent, .32f);
            // A dusk halo behind the shoulders, a different skyline at each stop.
            Disc(shade, 160, 136, 125);
            Disc(accent, 160, 136, 116);
            for (int i = 0; i < 16; i++)
            {
                // The lower diamonds would peek out from under the jersey or the trophy base.
                if (i >= 3 && i <= 5) continue;
                float a = i * Mathf.PI / 8;
                float x = Mathf.Cos(a), y = Mathf.Sin(a);
                Shape(accent, 160+x*129,136+y*129, 160+x*134-y*3,136+y*134+x*3,
                    160+x*137,136+y*137, 160+x*134+y*3,136+y*134-x*3);
            }
            if (chapter == 3)
            {
                // The Pacific at dusk: two rows of swell on the sea and a tall palm at each edge, clear of the shoulders.
                Shape(shade, 0,176, 320,176, 320,239, 0,239);
                Shape(Chalk, 92,190, 228,190, 214,194, 106,194);
                Shape(Chalk, 120,206, 200,206, 190,209, 130,209);
                for (int side = -1; side <= 1; side += 2)
                {
                    float X(float offset) => 160 + side * offset;
                    Shape(Ink, X(126),239, X(137),239, X(137),98, X(132),98);
                    foreach (var (dx, dy) in new[] { (-32f, 14f), (-28f, -10f), (-6f, -24f), (18f, -16f), (26f, 8f) })
                        Shape(Ink, X(134),93, X(134 + dx),96 + dy, X(134),101);
                }
            }
            else if (chapter == 4)
            {
                for (int i = 0; i < 15; i++)
                {
                    int x = 10 + 20*i, y = 102 + i*37 % 75;
                    Shape(shade, x,y, x+17,y, x+17,239, x,239);
                    for (int j = 0; j < 3; j++) Shape(Gold, x+4,y+j*9+4, x+8,y+j*9+4, x+8,y+j*9+7, x+4,y+j*9+7);
                }
            }
            else
            {
                Shape(shade, 0,179, 63,105, 132,161, 230,83, 320,175, 320,231, 0,231);
                Shape(Chalk, 38,134, 63,105, 91,128, 69,121, 58,131, 57,122);
                Shape(Chalk, 191,114, 230,83, 265,119, 230,101, 225,111, 218,104);
                Shape(Ink, 0,183, 49,163, 91,180, 210,132, 278,178, 320,147, 320,239, 0,239);
            }
            if (award)
            {
                // Two open handles, a fluted bowl, and the same star as the stage stamps.
                for (int side = -1; side <= 1; side += 2)
                {
                    float X(float offset) => 160 + side * offset;
                    Shape(Gold, X(54),67, X(112),67, X(109),100, X(89),128, X(48),143,
                        X(48),130, X(80),117, X(94),95, X(96),81, X(54),81);
                }
                Shape(Bronze, 76,51, 244,51, 226,121, 204,155, 174,175, 174,205, 207,223, 113,223,
                    146,205, 146,175, 116,155, 94,121);
                Shape(Gold, 80,51, 229,51, 211,124, 183,158, 163,172, 163,206, 188,218, 118,218,
                    149,204, 149,172, 117,149, 98,117);
                Shape(Chalk, 90,59, 114,59, 121,119, 137,151, 111,125);
                Shape(Chalk, 72,44, 248,44, 248,57, 72,57);
                Shape(Ink, 99,221, 221,221, 233,259, 87,259);
                Shape(Gold, 117,230, 203,230, 203,248, 117,248);
                Star(p, V(163,103), 30*s, Bronze);
                return;
            }

            Color skin = chapter == 1 ? new Color32(231, 151, 103, 255) : chapter == 2 ? new Color32(180, 100, 73, 255)
                : chapter == 3 ? new Color32(150, 92, 64, 255) : new Color32(222, 135, 84, 255);
            Color shadow = Color.Lerp(skin, Ink, .44f);
            Color light = Color.Lerp(skin, Chalk, .38f);
            // Jersey, sleeves, neck and collar.
            Shape(Ink, 62,270, 41,192, 67,147, 128,120, 191,120, 254,147, 279,192, 258,270);
            Shape(shade, 71,263, 50,190, 73,151, 132,129, 189,129, 249,151, 270,190, 249,263);
            Shape(accent, 51,188, 76,151, 125,133, 96,160, 86,196);
            Shape(accent, 202,135, 249,151, 270,190, 236,196, 227,161);
            Shape(Chalk, 48,187, 86,194, 84,201, 45,194);
            Shape(Chalk, 235,194, 273,187, 275,194, 237,201);
            Shape(shadow, 135,89, 185,89, 191,134, 159,158, 129,133);
            Shape(Chalk, 120,132, 129,128, 160,151, 191,128, 200,132, 160,163);
            Shape(accent, 80,255, 228,169, 232,185, 100,264, 80,264);
            // Cheek planes, brows, nose and the line of the mouth.
            Shape(Ink, 115,55, 130,29, 185,28, 205,56, 199,103, 177,128, 147,128, 121,103);
            Shape(skin, 121,61, 134,41, 191,44, 199,63, 194,100, 174,121, 148,120, 126,101);
            Shape(shadow, 160,51, 198,61, 193,100, 173,120, 153,120, 168,109, 160,97);
            Shape(light, 123,65, 139,52, 151,62, 131,79, 128,94);
            Shape(Ink, 128,72, 153,77, 154,82, 134,78);
            Shape(Ink, 167,77, 192,72, 187,78, 166,82);
            Shape(shadow, 158,79, 151,96, 164,97);
            Shape(Ink, 146,105, 177,103, 166,108, 154,108);
            if (miniBoss)
            {
                // Visor and short hair distinguish the challengers from the chapter champions.
                Shape(Ink, 119,76, 109,44, 129,26, 163,21, 196,31, 207,60, 199,78, 188,54, 132,57);
                Shape(accent, 113,50, 130,31, 165,26, 191,34, 201,51, 171,47, 131,53);
                Shape(Ink, 115,48, 175,44, 207,48, 223,59, 176,56, 115,63);
                Shape(Chalk, 117,51, 174,47, 204,51, 212,55, 171,53, 117,59);
                if (chapter == 2) Shape(Ink, 146,112, 172,112, 168,126, 153,126);
                if (chapter == 3) Shape(Ink, 143,100, 160,96, 177,100, 172,105, 160,102, 148,105);
                if (chapter == 4) Shape(Ink, 130,99, 148,114, 174,115, 195,96, 189,116, 174,130, 145,127);
            }
            else if (chapter == 1)
            {
                Shape(Ink, 120,72, 106,37, 131,41, 126,25, 160,32, 181,18, 203,39, 199,65, 177,50, 138,57);
                Shape(Chalk, 116,57, 202,48, 203,58, 118,67);
            }
            else if (chapter == 2)
            {
                for (int i = 0; i < 6; i++) Disc(Ink, 124+i*14, i==0||i==5 ? 43 : 34, 18);
                Shape(Ink, 121,86, 148,112, 174,111, 198,85, 192,116, 170,134, 148,131, 127,113);
            }
            else if (chapter == 3)
            {
                // Cropped hair under a sweatband in the chapter's color.
                Shape(Ink, 120,66, 116,40, 138,24, 182,24, 204,42, 202,62, 186,47, 138,51);
                Shape(accent, 117,54, 203,47, 205,59, 119,66);
                Shape(Chalk, 158,51, 166,50, 167,60, 159,61);
            }
            else
            {
                Shape(Ink, 118,71, 114,39, 136,19, 194,29, 209,46, 199,69, 187,43, 141,51);
                Shape(shade, 119,39, 138,24, 188,30, 146,32);
                Shape(Chalk, 187,58, 199,54, 199,58, 187,62);
            }
            // The far hand wraps over the sleeve. Separate silhouettes keep both elbows and wrists visible.
            Shape(Ink, 278,191, 270,236, 254,253, 220,252, 84,196, 81,167, 122,174, 227,207, 233,194);
            Shape(shadow, 273,195, 264,234, 250,246, 222,245, 92,194, 101,174, 232,215, 239,201);
            Shape(skin, 273,195, 261,228, 237,232, 127,190, 127,182, 232,215, 239,201);
            Shape(light, 120,181, 95,169, 75,173, 71,181, 93,179, 76,186, 94,193, 113,196);
            Shape(Ink, 41,191, 49,236, 67,253, 101,252, 230,199, 242,177, 217,166, 185,180, 92,209, 86,195);
            Shape(skin, 47,195, 55,232, 71,247, 99,246, 213,199, 219,176, 192,183, 89,216, 80,201);
            Shape(light, 47,195, 80,201, 89,216, 191,183, 193,190, 85,230, 70,212);
            Shape(shadow, 66,243, 96,237, 202,200, 195,208, 99,246, 71,247);
            Shape(Chalk, 171,187, 187,182, 199,208, 181,215);
            Shape(light, 189,183, 217,171, 239,177, 242,182, 218,180, 237,186, 234,191, 214,189, 230,195, 211,199, 196,198);
        }

        internal static void Stamp(MeshGenerationContext ctx, CareerStage stage, bool won)
        {
            if (!won && !stage.IsBossMatch) return;
            var p = ctx.painter2D;
            var center = ctx.visualElement.contentRect.center;
            if (won)
            {
                Star(p, center, 10, stage.IsBoss ? Gold : Bronze);
                return;
            }
            if (stage.IsMiniBoss)
            {
                p.fillColor = Bronze;
                p.BeginPath();
                p.MoveTo(center + new Vector2(0, -8));
                p.LineTo(center + new Vector2(7, 0));
                p.LineTo(center + new Vector2(0, 8));
                p.LineTo(center + new Vector2(-7, 0));
                p.ClosePath();
                p.Fill();
                return;
            }
            p.fillColor = Accent(stage.Chapter);
            p.BeginPath();
            p.MoveTo(center + new Vector2(-9,-5));
            p.LineTo(center + new Vector2(-4,0));
            p.LineTo(center + new Vector2(0,-8));
            p.LineTo(center + new Vector2(4,0));
            p.LineTo(center + new Vector2(9,-5));
            p.LineTo(center + new Vector2(7,6));
            p.LineTo(center + new Vector2(-7,6));
            p.ClosePath();
            p.Fill();
        }

        // The gold star beside the road's count in the stage list.
        internal static void ProgressStar(MeshGenerationContext ctx) =>
            Star(ctx.painter2D, ctx.visualElement.contentRect.center, ctx.visualElement.contentRect.height * .5f, Gold);

        private static void Star(Painter2D p, Vector2 center, float radius, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI * (.2f * i - .5f);
                var point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (i % 2 == 0 ? radius : radius * .46f);
                if (i == 0) p.MoveTo(point); else p.LineTo(point);
            }
            p.ClosePath();
            p.Fill();
        }
    }
}
