using SquashClash.Core.Titan;
using UnityEngine;
using Palette = SquashClash.Runtime.Visual.CharacterView.Palette;

namespace SquashClash.Runtime.Visual
{
    internal enum AthleteBuild { Medium, Slim, Lean, Strong }
    internal enum AthleteHair { Quiff, Curls, Crop, Bun }
    internal enum AthleteCut { Classic, Runner, Attack, Tactic }

    internal readonly struct AthleteLook
    {
        public readonly AthleteBuild Build;
        public readonly AthleteHair Hair;
        public readonly bool Beard, Earrings, StrongJaw, TiltedMouth;
        public readonly Color CropLight, CropDark;
        public readonly AthleteCut Cut;
        public readonly Palette Kit;

        public static AthleteLook Of(string profileId, bool away = false) => default;
        public static AthleteLook Of(TitanLook look) => default;
    }
}
