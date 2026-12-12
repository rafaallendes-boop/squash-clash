using UnityEngine;

namespace SquashClash.Core.Court
{
    public static class ArenaLettering
    {
        public const string GameName = "";
        public static bool Supports(char c) => false;
        public static Vector2[] Cells(string text, int width, int height) => new Vector2[0];
        public static float[] Rasterize(string text, int width, int height, out byte[] word) { word = new byte[width * height]; return new float[width * height]; }
    }
}
