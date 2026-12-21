using SquashClash.Core.Court;
using UnityEngine;

namespace SquashClash.Runtime.Court
{
    public enum LightRig { Towers, TallTowers, Tubes, Gantry }

    // Everything CobreClub paints with vertex colours, per court look (spec 2026-12-13-canchas). The Cobre values are the literals the
    // club always had; a mesh test pins them. Looks only: nothing here reaches the simulation.
    public sealed class CourtPalette
    {
        public Color32 Charcoal, Brass, Lamp;
        public Color32 DeckFar, DeckNear, SurroundA, SurroundB, AisleTop, AisleBottom, AisleLine;
        public Color32 FlankBottom, FlankTop, FlankWall, FlankSkirt, FlankStripe;
        public Color32 RailTop, Tread, Riser, PostTop, BoxTop, LampTop, TubeHousing;
        public uint[] Shirts, Skin, Hair;
        // Court line tint (CourtView) and the three tints of the rear glass reflections.
        public Color32 Line, GlassClear, GlassGlint, GlassReflection;
        public int Rows, AisleEvery;
        public float GapChance, ApplauseGain;
        public LightRig Lights;
        public bool Pennants;
        // The soft halo around the floodlights (Noche and Show), a transparent quad in the glass draw.
        public bool Halo;

        private static Color32 Rgb(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        private static readonly uint[] DefaultSkin = { 0x96573e, 0xc5805d, 0x844532, 0xc89678 };
        private static readonly uint[] DefaultHair = { 0x211e26, 0x42282d, 0x342128, 0x774839 };

        public static string AtlasPath(CourtThemeId id) =>
            id == CourtThemeId.Barrio ? "Visual/Court-barrio" : id == CourtThemeId.Noche ? "Visual/Court-noche" :
            id == CourtThemeId.Show ? "Visual/Court-show" : "Visual/Cobre";

        public static CourtPalette For(CourtThemeId id)
        {
            switch (id)
            {
                case CourtThemeId.Barrio: return Barrio();
                case CourtThemeId.Noche: return Noche();
                case CourtThemeId.Show: return Show();
                default: return Cobre();
            }
        }

        private static CourtPalette Cobre() => new CourtPalette
        {
            Charcoal = Rgb(0x1a1924), Brass = Rgb(0xb56d44), Lamp = Rgb(0xffd69a),
            DeckFar = Rgb(0x422c37), DeckNear = Rgb(0x0e1019), SurroundA = Rgb(0x695153), SurroundB = Rgb(0x583337),
            AisleTop = Rgb(0x241e29), AisleBottom = Rgb(0x111620), AisleLine = Rgb(0x44313c),
            FlankBottom = Rgb(0x251e29), FlankTop = Rgb(0x5b3b3b), FlankWall = Rgb(0x352635), FlankSkirt = Rgb(0x573439), FlankStripe = Rgb(0x57414a),
            RailTop = Rgb(0x613e39), Tread = Rgb(0x362833), Riser = Rgb(0x402739),
            PostTop = Rgb(0x553037), BoxTop = Rgb(0x955034), LampTop = Rgb(0xfff4ce), TubeHousing = Rgb(0x553037),
            Shirts = new uint[] { 0x368179, 0xba664f, 0x875777, 0x986043, 0x514e6e, 0xba957b, 0x78353c, 0x635e56, 0x9c7c48 },
            Skin = DefaultSkin, Hair = DefaultHair,
            Line = new Color32(255, 242, 215, 255),
            GlassClear = new Color32(255, 235, 215, 0), GlassGlint = new Color32(255, 237, 219, 25), GlassReflection = new Color32(255, 236, 206, 17),
            Rows = 4, AisleEvery = 9, GapChance = 0, ApplauseGain = 1f, Lights = LightRig.Towers, Pennants = false, Halo = false
        };

        // Midday, humble: pale wood and green, one sparse row of fans, bare tubes.
        private static CourtPalette Barrio() => new CourtPalette
        {
            Charcoal = Rgb(0x2b3a31), Brass = Rgb(0x4f9a6c), Lamp = Rgb(0xf3f6e8),
            DeckFar = Rgb(0x675852), DeckNear = Rgb(0x313a36), SurroundA = Rgb(0x90816d), SurroundB = Rgb(0x7e6052),
            AisleTop = Rgb(0x484945), AisleBottom = Rgb(0x34403c), AisleLine = Rgb(0x695e57),
            FlankBottom = Rgb(0x494945), FlankTop = Rgb(0x826956), FlankWall = Rgb(0x5a5250), FlankSkirt = Rgb(0x7d6154), FlankStripe = Rgb(0x7d7064),
            RailTop = Rgb(0x886c54), Tread = Rgb(0x5b544e), Riser = Rgb(0x655354),
            PostTop = Rgb(0x7b5d52), BoxTop = Rgb(0xbe804f), LampTop = Rgb(0xffffe2), TubeHousing = Rgb(0x6b7a70),
            Shirts = new uint[] { 0x6b8a7a, 0x9a8f78, 0x7d6a58, 0x5f6f86, 0x8a8a84 },
            Skin = DefaultSkin, Hair = DefaultHair,
            Line = Rgb(0xd8402f),
            GlassClear = new Color32(255, 235, 215, 0), GlassGlint = new Color32(255, 237, 219, 25), GlassReflection = new Color32(255, 236, 206, 17),
            Rows = 1, AisleEvery = 0, GapChance = .42f, ApplauseGain = .6f, Lights = LightRig.Tubes, Pennants = false, Halo = false
        };

        // Night final: cold steel and navy with gold, a full house with pennants, tall white towers with a halo.
        private static CourtPalette Noche() => new CourtPalette
        {
            Charcoal = Rgb(0x0b0f1c), Brass = Rgb(0xd9b05a), Lamp = Rgb(0xe8f1ff),
            DeckFar = Rgb(0x30294d), DeckNear = Rgb(0x0a112b), SurroundA = Rgb(0x4c496d), SurroundB = Rgb(0x3f2f4d),
            AisleTop = Rgb(0x1a1d3d), AisleBottom = Rgb(0x0c1633), AisleLine = Rgb(0x312d53),
            FlankBottom = Rgb(0x1b1d3d), FlankTop = Rgb(0x423652), FlankWall = Rgb(0x26244b), FlankSkirt = Rgb(0x3f3050), FlankStripe = Rgb(0x3f3b63),
            RailTop = Rgb(0x463850), Tread = Rgb(0x272549), Riser = Rgb(0x2e2550),
            PostTop = Rgb(0x3d2c4d), BoxTop = Rgb(0x2a3550), LampTop = Rgb(0xffffff), TubeHousing = Rgb(0x3d2c4d),
            Shirts = new uint[] { 0xe0463c, 0xf2c230, 0x2fb4a6, 0xf4f4f0, 0x3a6ee0, 0xe8742a, 0xc23a9a, 0x5cc45a, 0x7a52d8 },
            Skin = DefaultSkin, Hair = DefaultHair,
            Line = Rgb(0xf4f8ff),
            GlassClear = new Color32(225, 236, 255, 0), GlassGlint = new Color32(225, 238, 255, 25), GlassReflection = new Color32(215, 230, 255, 17),
            Rows = 4, AisleEvery = 0, GapChance = 0, ApplauseGain = 1.25f, Lights = LightRig.TallTowers, Pennants = true, Halo = true
        };

        // The grand final's exhibition court (spec 2026-12-21-show-court-trails-shadows): navy trims, tournament red, cold white LEDs on an
        // overhead gantry, a full house in muted colours so the citron ball stays the brightest thing on screen.
        private static CourtPalette Show() => new CourtPalette
        {
            Charcoal = Rgb(0x0a1124), Brass = Rgb(0xd8232c), Lamp = Rgb(0xeef4ff),
            DeckFar = Rgb(0x1b2140), DeckNear = Rgb(0x070b18), SurroundA = Rgb(0x2a3358), SurroundB = Rgb(0x1d2546),
            AisleTop = Rgb(0x121831), AisleBottom = Rgb(0x080d1c), AisleLine = Rgb(0x2a3156),
            FlankBottom = Rgb(0x111833), FlankTop = Rgb(0x2a3156), FlankWall = Rgb(0x151d3c), FlankSkirt = Rgb(0x8f1820), FlankStripe = Rgb(0x232c52),
            RailTop = Rgb(0x2b3358), Tread = Rgb(0x161d39), Riser = Rgb(0x1b2242),
            PostTop = Rgb(0x2a3156), BoxTop = Rgb(0x1d2546), LampTop = Rgb(0xffffff), TubeHousing = Rgb(0x1d2546),
            Shirts = new uint[] { 0x2c3e6e, 0xc9d1e0, 0x8a1d26, 0x3d5a8a, 0x5c6170, 0xd8232c, 0x1f2a44, 0x7f8aa3, 0xe8e8ea },
            Skin = DefaultSkin, Hair = DefaultHair,
            Line = Rgb(0xe8262e),
            GlassClear = new Color32(225, 236, 255, 0), GlassGlint = new Color32(225, 238, 255, 25), GlassReflection = new Color32(215, 230, 255, 17),
            Rows = 4, AisleEvery = 0, GapChance = 0, ApplauseGain = 1.25f, Lights = LightRig.Gantry, Pennants = false, Halo = true
        };
    }
}
