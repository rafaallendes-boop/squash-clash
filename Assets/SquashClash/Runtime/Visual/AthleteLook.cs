using SquashClash.Core.Titan;
using UnityEngine;
using Palette = SquashClash.Runtime.Visual.CharacterView.Palette;

namespace SquashClash.Runtime.Visual
{
    internal enum AthleteBuild { Medium, Slim, Lean, Strong }
    internal enum AthleteHair { Quiff, Curls, Crop, Bun }
    // The sash, hem, cuff and sleeves of each of the four kits.
    internal enum AthleteCut { Classic, Runner, Attack, Tactic }

    // What an athlete looks like, apart from how it plays. The four profiles are four looks; a Titan is another. The pose is not
    // part of it: that still follows the profile.
    internal readonly struct AthleteLook
    {
        public readonly AthleteBuild Build;
        public readonly AthleteHair Hair;
        public readonly bool Beard, Earrings, StrongJaw, TiltedMouth;
        // The two alternating tones of the cropped ridge.
        public readonly Color CropLight, CropDark;
        public readonly AthleteCut Cut;
        public readonly Palette Kit;
        // The racket's frame; the headband and wristbands (null: each in its kit colour); the lenses (null: no eyewear).
        public readonly Color Frame;
        public readonly Color? Bands, Lens;

        private AthleteLook(AthleteBuild build, AthleteHair hair, AthleteCut cut, Palette kit, Color cropLight, Color cropDark,
            Color frame, bool beard = false, bool earrings = false, bool strongJaw = false, bool tiltedMouth = false,
            Color? bands = null, Color? lens = null)
        {
            Build = build;
            Hair = hair;
            Cut = cut;
            Kit = kit;
            CropLight = cropLight;
            CropDark = cropDark;
            Beard = beard;
            Earrings = earrings;
            StrongJaw = strongJaw;
            TiltedMouth = tiltedMouth;
            Frame = frame;
            Bands = bands;
            Lens = lens;
        }

        private static Color Dye(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        // The two rackets of the match: the player's warm one (the Titan's "ember") and the rival's turquoise.
        private static readonly Color Ember = new Color(1f, .66f, .24f), Turquoise = new Color(.13f, .92f, .78f);

        public AthleteLook WithKit(Palette kit) =>
            new AthleteLook(Build, Hair, Cut, kit, CropLight, CropDark, Frame, Beard, Earrings, StrongJaw, TiltedMouth,
                Bands, Lens);

        public static AthleteLook Of(string profileId, bool away = false)
        {
            string id = AthleteModel.KnownId(profileId);
            var kit = AthleteModel.Kit(id, away);
            Color light = Dye(0xffce83), brass = Dye(0xffb657);
            // The away side is the rival: the racket goes with the side, not with the profile.
            var frame = away ? Turquoise : Ember;
            switch (id)
            {
                case AthleteModel.Retriever:
                    return new AthleteLook(AthleteBuild.Slim, AthleteHair.Curls, AthleteCut.Runner, kit, light, brass, frame, earrings: true);
                case AthleteModel.Finisher:
                    return new AthleteLook(AthleteBuild.Strong, AthleteHair.Crop, AthleteCut.Attack, kit, light, brass, frame,
                        beard: true, strongJaw: true);
                case AthleteModel.Tactician:
                    return new AthleteLook(AthleteBuild.Lean, AthleteHair.Bun, AthleteCut.Tactic, kit, light, brass, frame,
                        earrings: true, tiltedMouth: true);
                default:
                    return new AthleteLook(AthleteBuild.Medium, AthleteHair.Quiff, AthleteCut.Classic, kit, light, brass, frame);
            }
        }

        public static AthleteLook Of(TitanLook look)
        {
            var build = look[TitanSlot.Build] == "slim" ? AthleteBuild.Slim :
                look[TitanSlot.Build] == "strong" ? AthleteBuild.Strong : AthleteBuild.Medium;
            var hair = look[TitanSlot.Hair] == "curls" ? AthleteHair.Curls : look[TitanSlot.Hair] == "crop" ? AthleteHair.Crop :
                look[TitanSlot.Hair] == "bun" ? AthleteHair.Bun : AthleteHair.Quiff;
            var cut = look[TitanSlot.Cut] == "runner" ? AthleteCut.Runner : look[TitanSlot.Cut] == "attack" ? AthleteCut.Attack :
                look[TitanSlot.Cut] == "tactic" ? AthleteCut.Tactic : AthleteCut.Classic;
            // Accent, socks and the "white" shoes are those of the home kit.
            var kit = AthleteModel.Kit(AthleteModel.AllRound);
            kit.Skin = Dye(Skin(look[TitanSlot.Skin]));
            kit.Hair = Dye(HairDye(look[TitanSlot.HairColor]));
            kit.Shirt = Dye(Shirt(look[TitanSlot.Shirt]));
            kit.Shorts = Dye(Shorts(look[TitanSlot.Shorts]));
            var shoes = Shoes(look[TitanSlot.Shoes]);
            if (shoes.HasValue) kit.Shoes = shoes.Value;
            // The ridge is the player's own hair, lifted so it reads over the shaved sides.
            Color cream = Dye(0xfff3d8);
            return new AthleteLook(build, hair, cut, kit, Color.Lerp(kit.Hair, cream, .32f), Color.Lerp(kit.Hair, cream, .18f),
                Racket(look[TitanSlot.Racket]), beard: look[TitanSlot.Beard] == "yes", bands: Bandana(look[TitanSlot.Bands]),
                lens: Glass(look[TitanSlot.Eyewear]));
        }

        private static int Skin(string id)
        {
            switch (id)
            {
                case "umber": return 0x9a5238;
                case "olive": return 0xc3734e;
                case "peach": return 0xffbb8b;
                case "deep": return 0x6b3a2a;
                case "fair": return 0xf3cfae;
                default: return 0xdf8652;
            }
        }

        private static int HairDye(string id)
        {
            switch (id)
            {
                case "brown": return 0x4a2c22;
                case "auburn": return 0x752b2d;
                case "copper": return 0xb5532a;
                case "blond": return 0xc98f45;
                case "silver": return 0x8b8791;
                default: return 0x201c2b;
            }
        }

        private static Color Racket(string id)
        {
            switch (id)
            {
                case "crimson": return Dye(0xff3b3b);
                case "lime": return Dye(0xd4f03c);
                case "magenta": return Dye(0xff4fa3);
                case "violet": return Dye(0x9b5cff);
                default: return Ember;
            }
        }

        private static Color? Shoes(string id)
        {
            switch (id)
            {
                case "black": return Dye(0x26222f);
                case "coral": return Dye(0xff7b56);
                case "yellow": return Dye(0xf2d63a);
                case "violet": return Dye(0x8b54d9);
                default: return null;
            }
        }

        private static Color? Bandana(string id)
        {
            switch (id)
            {
                case "chalk": return Dye(0xfff3dc);
                case "yellow": return Dye(0xeafa52);
                case "coral": return Dye(0xff7b56);
                default: return null;
            }
        }

        private static Color? Glass(string id)
        {
            switch (id)
            {
                case "clear": return Dye(0xbfe3ea);
                case "smoke": return Dye(0x3a3444);
                case "amber": return Dye(0xffb23e);
                default: return null;
            }
        }

        private static int Shirt(string id)
        {
            switch (id)
            {
                case "amber": return 0xf59f25;
                case "red": return 0xfb462d;
                case "violet": return 0x8b54d9;
                case "blue": return 0x2f6fdb;
                case "pink": return 0xd93a7c;
                case "green": return 0x3f9b3a;
                case "navy": return 0x35488a;
                case "forest": return 0x1f5a3c;
                case "rust": return 0xa8481f;
                case "burgundy": return 0x7a1f3d;
                case "black": return 0x26222f;
                default: return 0x009885;
            }
        }

        private static int Shorts(string id)
        {
            switch (id)
            {
                case "wine": return 0x512239;
                case "night": return 0x292237;
                case "plum": return 0x35204b;
                case "coral": return 0xc8452f;
                case "ochre": return 0xb8742a;
                default: return 0x113440;
            }
        }
    }
}
