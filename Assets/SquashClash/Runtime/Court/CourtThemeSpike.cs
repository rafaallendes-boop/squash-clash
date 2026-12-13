using UnityEngine;

namespace SquashClash.Runtime.Court
{
    // SPIKE (throwaway): three court looks chosen by a static switch or the SQUASH_COURT env var.
    public enum SpikeCourt { Cobre, Barrio, Noche }

    public static class CourtThemeSpike
    {
        private static SpikeCourt? current;
        public static SpikeCourt Current
        {
            get
            {
                if (current == null)
                {
                    var env = System.Environment.GetEnvironmentVariable("SQUASH_COURT");
                    current = env == "barrio" ? SpikeCourt.Barrio : env == "noche" ? SpikeCourt.Noche : SpikeCourt.Cobre;
                }
                return current.Value;
            }
            set => current = value;
        }

        private static Color32 Rgb(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        public static bool IsCobre => Current == SpikeCourt.Cobre;
        public static string Atlas => Current == SpikeCourt.Barrio ? "Visual/Court-barrio" : Current == SpikeCourt.Noche ? "Visual/Court-noche" : "Visual/Cobre";
        public static Color32 Charcoal => Current == SpikeCourt.Barrio ? Rgb(0x2b3a31) : Current == SpikeCourt.Noche ? Rgb(0x0b0f1c) : Rgb(0x1a1924);
        public static Color32 Brass => Current == SpikeCourt.Barrio ? Rgb(0x4f9a6c) : Current == SpikeCourt.Noche ? Rgb(0xd9b05a) : Rgb(0xb56d44);
        public static Color32 Lamp => Current == SpikeCourt.Barrio ? Rgb(0xf3f6e8) : Current == SpikeCourt.Noche ? Rgb(0xe8f1ff) : Rgb(0xffd69a);
        public static Color32 Line => Current == SpikeCourt.Barrio ? Rgb(0xd8402f) : Current == SpikeCourt.Noche ? Rgb(0xf4f8ff) : new Color32(255, 242, 215, 255);

        // Ambient grade applied to the hand-picked architecture colours (multiply, then add).
        public static Color32 Grade(Color32 c)
        {
            if (Current == SpikeCourt.Cobre) return c;
            float mr, mg, mb, ar, ag, ab;
            if (Current == SpikeCourt.Barrio) { mr = 1.05f; mg = 1.1f; mb = .95f; ar = 34; ag = 40; ab = 30; }
            else { mr = .72f; mg = .86f; mb = 1.15f; ar = 0; ag = 3; ab = 14; }
            return new Color32(B(c.r * mr + ar), B(c.g * mg + ag), B(c.b * mb + ab), 255);
        }
        private static byte B(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v), 0, 255);

        public static int Rows => Current == SpikeCourt.Barrio ? 1 : 4;
        public static bool Aisles => Current == SpikeCourt.Cobre;
        public static float GapChance => Current == SpikeCourt.Barrio ? .42f : 0f;
        public static bool Bunting => Current == SpikeCourt.Noche;
        public static uint[] Shirts => Current == SpikeCourt.Barrio
            ? new uint[] { 0x6b8a7a, 0x9a8f78, 0x7d6a58, 0x5f6f86, 0x8a8a84 }
            : Current == SpikeCourt.Noche
            ? new uint[] { 0xe0463c, 0xf2c230, 0x2fb4a6, 0xf4f4f0, 0x3a6ee0, 0xe8742a, 0xc23a9a, 0x5cc45a, 0x7a52d8 }
            : new uint[] { 0x368179, 0xba664f, 0x875777, 0x986043, 0x514e6e, 0xba957b, 0x78353c, 0x635e56, 0x9c7c48 };
    }
}
