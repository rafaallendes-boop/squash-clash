using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    // An athlete as a flat poster, dressed with the same AthleteLook as the figure on the court: the Titan that fronts the start menu,
    // its silhouette before it is created, and the faces of the player and the next rival. Same board as CareerArt (320 wide, the
    // chest centred on x = 160). Painted once with the panel mesh: no camera, no texture, nothing per frame.
    internal static class AthletePoster
    {
        private static readonly Color Ink = new Color32(22, 17, 30, 255);
        private static readonly Color Chalk = new Color32(255, 243, 220, 255);
        private static readonly Color Citron = new Color32(234, 250, 82, 255);
        // The part of the board each drawing shows. The figure is cut at the shorts by whatever stands in front of it.
        internal static readonly Rect FigureBoard = new Rect(14, -8, 312, 352);
        private static readonly Rect FaceBoard = new Rect(92, 4, 136, 136);

        // From the waist up with folded arms and the racket behind the shoulder, standing on the bottom edge of its element.
        internal static void Figure(MeshGenerationContext context, AthleteLook look, bool unknown)
        {
            var rect = context.visualElement.contentRect;
            float s = Mathf.Min(rect.width / FigureBoard.width, rect.height / FigureBoard.height);
            if (!(s > 0)) return;
            var origin = new Vector2(rect.center.x - FigureBoard.center.x * s, rect.yMax - FigureBoard.yMax * s);
            var pen = new Pen(context.painter2D, origin, s, unknown, Breadth(look.Build));
            Racket(pen, look.Frame);
            Shorts(pen, look);
            Torso(pen, look);
            Head(pen, look);
            Arms(pen, look);
            if (unknown) Question(pen);
        }

        // Head and collar, filling a square element.
        internal static void Face(MeshGenerationContext context, AthleteLook look)
        {
            var rect = context.visualElement.contentRect;
            float s = Mathf.Min(rect.width, rect.height) / FaceBoard.width;
            if (!(s > 0)) return;
            var pen = new Pen(context.painter2D, rect.center - FaceBoard.center * s, s, false, 1);
            Torso(pen, look);
            Head(pen, look);
        }

        private static float Breadth(AthleteBuild build) => build == AthleteBuild.Strong ? 1.06f : build == AthleteBuild.Slim ? .93f :
            build == AthleteBuild.Lean ? .96f : 1;

        private readonly struct Pen
        {
            private readonly Painter2D p;
            private readonly Vector2 origin;
            private readonly float s, breadth;
            private readonly bool unknown;

            public Pen(Painter2D p, Vector2 origin, float s, bool unknown, float breadth)
            {
                this.p = p;
                this.origin = origin;
                this.s = s;
                this.unknown = unknown;
                this.breadth = breadth;
            }

            // The board's own units, without the build.
            public Pen Plain => new Pen(p, origin, s, unknown, 1);

            private Vector2 V(float x, float y) => origin + new Vector2(160 + (x - 160) * breadth, y) * s;

            // Before it is created the Titan is one dark shape: its facets are barely told apart.
            private Color Tone(Color color) => unknown ? Color.Lerp(Ink, Color.gray, .22f * color.grayscale) : color;

            public void Shape(Color color, params float[] xy)
            {
                p.fillColor = Tone(color);
                p.BeginPath();
                p.MoveTo(V(xy[0], xy[1]));
                for (int i = 2; i < xy.Length; i += 2) p.LineTo(V(xy[i], xy[i + 1]));
                p.ClosePath();
                p.Fill();
            }

            public void Disc(Color color, float x, float y, float radius)
            {
                p.fillColor = Tone(color);
                p.BeginPath();
                p.Arc(V(x, y), radius * s, 0, 360);
                p.Fill();
            }

            public void Line(Color color, float weight, params float[] xy) => Draw(Tone(color), weight, false, xy);
            public void Loop(Color color, float weight, params float[] xy) => Draw(Tone(color), weight, true, xy);
            public void Mark(Color color, float weight, params float[] xy) => Draw(color, weight, false, xy);

            private void Draw(Color color, float weight, bool closed, float[] xy)
            {
                p.strokeColor = color;
                p.lineWidth = weight * s;
                p.lineJoin = LineJoin.Round;
                p.BeginPath();
                p.MoveTo(V(xy[0], xy[1]));
                for (int i = 2; i < xy.Length; i += 2) p.LineTo(V(xy[i], xy[i + 1]));
                if (closed) p.ClosePath();
                p.Stroke();
            }
        }

        // A shirt as dark as the outline would swallow the sleeves.
        private static Color Dye(AthleteLook look) =>
            look.Kit.Shirt.maxColorComponent < .3f ? Color.Lerp(look.Kit.Shirt, Chalk, .24f) : look.Kit.Shirt;

        private static Color Band(AthleteLook look) => look.Bands ?? look.Kit.Accent;

        // Leaning on the shoulder: an oval head on a shaft, tilted 16 degrees.
        private static void Racket(Pen pen, Color frame)
        {
            var body = pen.Plain;
            const float cos = .9613f, sin = .2756f;
            float[] Tilt(params float[] xy)
            {
                var turned = new float[xy.Length];
                for (int i = 0; i < xy.Length; i += 2)
                {
                    float x = xy[i] - 262, y = xy[i + 1] - 120;
                    turned[i] = 262 + x * cos - y * sin;
                    turned[i + 1] = 120 + x * sin + y * cos;
                }
                return turned;
            }
            var oval = new float[64];
            for (int i = 0; i < 32; i++)
            {
                float angle = i * Mathf.PI / 16;
                oval[2 * i] = 262 + Mathf.Cos(angle) * 27;
                oval[2 * i + 1] = 48 + Mathf.Sin(angle) * 40;
            }
            body.Line(Chalk, 8, Tilt(262, 214, 262, 92));
            body.Shape(Color.Lerp(Ink, frame, .25f), Tilt(oval));
            for (int i = -1; i <= 1; i++)
            {
                body.Line(Chalk, 1.6f, Tilt(262 + i * 12, i == 0 ? 9 : 14, 262 + i * 12, i == 0 ? 87 : 82));
                float reach = i == 0 ? 26 : 24;
                body.Line(Chalk, 1.6f, Tilt(262 - reach, 48 + i * 14, 262 + reach, 48 + i * 14));
            }
            body.Loop(frame, 8, Tilt(oval));
            body.Line(frame, 7, Tilt(247, 84, 262, 104, 277, 84));
        }

        private static void Shorts(Pen pen, AthleteLook look)
        {
            Color cloth = look.Kit.Shorts, stripe = Dye(look);
            pen.Shape(Ink, 64,256, 256,256, 266,358, 172,364, 160,318, 148,364, 54,358);
            pen.Shape(cloth, 73,256, 247,256, 257,350, 179,355, 164,304, 156,304, 141,355, 63,350);
            pen.Shape(Color.Lerp(cloth, Ink, .35f), 164,304, 172,262, 247,262, 257,350, 179,355);
            pen.Shape(stripe, 73,256, 86,256, 78,351, 63,350);
            pen.Shape(stripe, 247,256, 234,256, 242,351, 257,350);
        }

        private static void Torso(Pen pen, AthleteLook look)
        {
            Color dye = Dye(look), chest = Color.Lerp(Ink, dye, .42f), trim = look.Kit.Accent;
            Color skin = look.Kit.Skin, shadow = Color.Lerp(skin, Ink, .44f);
            // The runner's and the attacker's shirts have no sleeves, as on the court.
            bool tank = look.Cut == AthleteCut.Runner || look.Cut == AthleteCut.Attack;
            pen.Shape(Ink, 62,270, 41,192, 67,147, 128,120, 191,120, 254,147, 279,192, 258,270);
            pen.Shape(chest, 71,263, 50,190, 73,151, 132,129, 189,129, 249,151, 270,190, 249,263);
            pen.Shape(dye, 51,188, 76,151, 125,133, 96,160, 86,196);
            pen.Shape(dye, 202,135, 249,151, 270,190, 236,196, 227,161);
            if (tank)
            {
                pen.Shape(skin, 51,188, 74,151, 92,144, 88,164, 82,197);
                pen.Shape(skin, 230,144, 249,151, 270,190, 240,197, 234,164);
                pen.Shape(trim, 92,144, 97,142, 93,164, 87,197, 82,197, 88,164);
                pen.Shape(trim, 230,144, 225,142, 229,164, 235,197, 240,197, 234,164);
            }
            else
            {
                pen.Shape(trim, 48,187, 86,194, 84,201, 45,194);
                pen.Shape(trim, 235,194, 273,187, 275,194, 237,201);
            }
            pen.Shape(shadow, 135,89, 185,89, 191,134, 159,158, 129,133);
            pen.Shape(trim, 120,132, 129,128, 160,151, 191,128, 200,132, 160,163);
            if (look.Cut == AthleteCut.Attack) pen.Shape(trim, 74,236, 246,236, 248,252, 72,252);
            else if (look.Cut != AthleteCut.Runner)
                pen.Shape(look.Cut == AthleteCut.Tactic ? trim : dye, 80,255, 228,169, 232,185, 100,264, 80,264);
        }

        private static void Head(Pen build, AthleteLook look)
        {
            var pen = build.Plain;
            Color skin = look.Kit.Skin, shadow = Color.Lerp(skin, Ink, .44f), light = Color.Lerp(skin, Chalk, .38f);
            pen.Shape(Ink, 115,55, 130,29, 185,28, 205,56, 199,103, 177,128, 147,128, 121,103);
            pen.Shape(skin, 121,61, 134,41, 191,44, 199,63, 194,100, 174,121, 148,120, 126,101);
            pen.Shape(shadow, 160,51, 198,61, 193,100, 173,120, 153,120, 168,109, 160,97);
            pen.Shape(light, 123,65, 139,52, 151,62, 131,79, 128,94);
            pen.Shape(Ink, 128,72, 153,77, 154,82, 134,78);
            pen.Shape(Ink, 167,77, 192,72, 187,78, 166,82);
            pen.Shape(shadow, 158,79, 151,96, 164,97);
            pen.Shape(Ink, 146,105, 177,103, 166,108, 154,108);
            if (look.Beard) pen.Shape(look.Kit.Hair, 121,86, 148,112, 174,111, 198,85, 192,116, 170,134, 148,131, 127,113);
            Hair(pen, look);
            if (look.Lens.HasValue) Lenses(pen, look.Lens.Value);
        }

        private static void Hair(Pen pen, AthleteLook look)
        {
            Color hair = look.Kit.Hair, band = Band(look);
            switch (look.Hair)
            {
                case AthleteHair.Curls:
                    for (int i = 0; i < 6; i++) pen.Disc(hair, 124 + i * 14, i == 0 || i == 5 ? 43 : 34, 18);
                    pen.Shape(band, 117,56, 202,48, 203,57, 118,66);
                    break;
                case AthleteHair.Crop:
                    pen.Shape(hair, 120,66, 116,40, 138,24, 182,24, 204,42, 202,62, 186,47, 138,51);
                    pen.Shape(look.CropDark, 128,34, 140,21, 182,21, 194,33, 180,31, 142,31);
                    pen.Shape(band, 117,54, 203,47, 205,59, 119,66);
                    break;
                case AthleteHair.Bun:
                    pen.Disc(hair, 196, 20, 17);
                    pen.Shape(hair, 118,72, 112,42, 134,22, 184,20, 206,42, 203,70, 188,46, 139,52);
                    pen.Shape(band, 117,56, 202,48, 203,57, 118,66);
                    break;
                default:
                    pen.Shape(hair, 120,72, 106,37, 131,41, 126,25, 160,32, 181,18, 203,39, 199,65, 177,50, 138,57);
                    pen.Shape(band, 116,57, 202,48, 203,58, 118,67);
                    break;
            }
        }

        private static void Lenses(Pen pen, Color lens)
        {
            var glass = new Color(lens.r, lens.g, lens.b, .34f);
            pen.Shape(glass, 125,69, 157,71, 155,90, 131,91);
            pen.Shape(glass, 165,71, 199,66, 195,86, 168,90);
            // The dark pair gets a light edge, or it would be lost over the brows.
            Color rim = lens.maxColorComponent < .35f ? Color.Lerp(lens, Chalk, .3f) : lens;
            pen.Loop(rim, 5, 125,69, 157,71, 155,90, 131,91);
            pen.Loop(rim, 5, 165,71, 199,66, 195,86, 168,90);
            pen.Line(rim, 5, 157,75, 165,75);
        }

        // The far hand wraps over the sleeve. Separate silhouettes keep both elbows and wrists visible (as in CareerArt).
        private static void Arms(Pen pen, AthleteLook look)
        {
            Color skin = look.Kit.Skin, shadow = Color.Lerp(skin, Ink, .44f), light = Color.Lerp(skin, Chalk, .38f);
            pen.Shape(Ink, 278,191, 270,236, 254,253, 220,252, 84,196, 81,167, 122,174, 227,207, 233,194);
            pen.Shape(shadow, 273,195, 264,234, 250,246, 222,245, 92,194, 101,174, 232,215, 239,201);
            pen.Shape(skin, 273,195, 261,228, 237,232, 127,190, 127,182, 232,215, 239,201);
            pen.Shape(light, 120,181, 95,169, 75,173, 71,181, 93,179, 76,186, 94,193, 113,196);
            pen.Shape(Ink, 41,191, 49,236, 67,253, 101,252, 230,199, 242,177, 217,166, 185,180, 92,209, 86,195);
            pen.Shape(skin, 47,195, 55,232, 71,247, 99,246, 213,199, 219,176, 192,183, 89,216, 80,201);
            pen.Shape(light, 47,195, 80,201, 89,216, 191,183, 193,190, 85,230, 70,212);
            pen.Shape(shadow, 66,243, 96,237, 202,200, 195,208, 99,246, 71,247);
            pen.Shape(Band(look), 171,187, 187,182, 199,208, 181,215);
            pen.Shape(light, 189,183, 217,171, 239,177, 242,182, 218,180, 237,186, 234,191, 214,189, 230,195, 211,199, 196,198);
        }

        // Across the folded arms, in the ball's yellow: someone is missing here.
        private static void Question(Pen pen)
        {
            var hook = new float[22];
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI * (1.02f + i * 1.36f / 9);
                hook[2 * i] = 162 + Mathf.Cos(angle) * 27;
                hook[2 * i + 1] = 190 + Mathf.Sin(angle) * 27;
            }
            hook[20] = 158;
            hook[21] = 240;
            pen.Plain.Mark(Citron, 15, hook);
            pen.Plain.Mark(Citron, 16, 156,252, 154,268);
        }

        // Behind the figure: the sun of the poster with its clay bands, and two ridges that close on the plate below. The board is
        // 402 x 300; it fills the element from the bottom edge, so a taller screen gets a bigger sun.
        internal static void Dusk(MeshGenerationContext context)
        {
            var rect = context.visualElement.contentRect;
            if (!(rect.width > 0 && rect.height > 0)) return;
            var p = context.painter2D;
            float s = Mathf.Max(rect.width / 402, rect.height / 300);
            Vector2 V(float x, float y) => new Vector2(rect.center.x + (x - 201) * s, rect.yMax - (300 - y) * s);
            void Shape(Color color, params float[] xy)
            {
                p.fillColor = color;
                p.BeginPath();
                p.MoveTo(V(xy[0], xy[1]));
                for (int i = 2; i < xy.Length; i += 2) p.LineTo(V(xy[i], xy[i + 1]));
                p.ClosePath();
                p.Fill();
            }
            Color coral = new Color32(255, 123, 86, 255), clay = new Color32(198, 69, 47, 255), lit = new Color32(184, 67, 47, 255);
            p.fillColor = coral;
            p.BeginPath();
            p.Arc(V(290, 128), 104 * s, 0, 360);
            p.Fill();
            // Each band ends on the sun's edge.
            for (int i = 0; i < 4; i++)
            {
                float top = 150 + i * (15 + i), bottom = top + 4 + 2 * i;
                float from = Mathf.Sqrt(104 * 104 - (top - 128) * (top - 128)), to = Mathf.Sqrt(104 * 104 - (bottom - 128) * (bottom - 128));
                Shape(clay, 290 - from,top, 290 + from,top, 290 + to,bottom, 290 - to,bottom);
            }
            Shape(new Color32(107, 48, 51, 255), 0,214, 44,176, 96,220, 150,190, 210,232, 262,196, 330,170, 402,206, 402,300, 0,300);
            Shape(lit, 44,176, 72,200, 58,206, 96,220, 66,226);
            Shape(lit, 330,170, 372,192, 350,198, 330,190, 312,206);
            Shape(new Color32(61, 36, 46, 255), 0,246, 70,226, 150,252, 236,228, 320,250, 402,232, 402,300, 0,300);
        }
    }
}
