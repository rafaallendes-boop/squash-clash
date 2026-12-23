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
            bool beard = false, bool earrings = false, bool strongJaw = false, bool tiltedMouth = false)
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
            Frame = default;
            Bands = null;
            Lens = null;
        }

        private static Color Dye(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        public AthleteLook WithKit(Palette kit) =>
            new AthleteLook(Build, Hair, Cut, kit, CropLight, CropDark, Beard, Earrings, StrongJaw, TiltedMouth);

        public static AthleteLook Of(string profileId, bool away = false)
        {
            string id = AthleteModel.KnownId(profileId);
            var kit = AthleteModel.Kit(id, away);
            Color light = Dye(0xffce83), brass = Dye(0xffb657);
            switch (id)
            {
                case AthleteModel.Retriever:
                    return new AthleteLook(AthleteBuild.Slim, AthleteHair.Curls, AthleteCut.Runner, kit, light, brass, earrings: true);
                case AthleteModel.Finisher:
                    return new AthleteLook(AthleteBuild.Strong, AthleteHair.Crop, AthleteCut.Attack, kit, light, brass,
                        beard: true, strongJaw: true);
                case AthleteModel.Tactician:
                    return new AthleteLook(AthleteBuild.Lean, AthleteHair.Bun, AthleteCut.Tactic, kit, light, brass,
                        earrings: true, tiltedMouth: true);
                default:
                    return new AthleteLook(AthleteBuild.Medium, AthleteHair.Quiff, AthleteCut.Classic, kit, light, brass);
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
            // Accent, shoes and socks are those of the home kit.
            var kit = AthleteModel.Kit(AthleteModel.AllRound);
            kit.Skin = Dye(Skin(look[TitanSlot.Skin]));
            kit.Hair = Dye(HairDye(look[TitanSlot.HairColor]));
            kit.Shirt = Dye(Shirt(look[TitanSlot.Shirt]));
            kit.Shorts = Dye(Shorts(look[TitanSlot.Shorts]));
            // The ridge is the player's own hair, lifted so it reads over the shaved sides.
            Color cream = Dye(0xfff3d8);
            return new AthleteLook(build, hair, cut, kit, Color.Lerp(kit.Hair, cream, .32f), Color.Lerp(kit.Hair, cream, .18f),
                beard: look[TitanSlot.Beard] == "yes");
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
                default: return 0x113440;
            }
        }
    }
}
