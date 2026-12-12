using UnityEngine;

namespace SquashClash.Core.Court
{
    public readonly struct CrowdLook
    {
        public readonly int Shirt, Skin, Hair, Body; public readonly float Phase;
        public CrowdLook(int shirt, int skin, int hair, int body, float phase) { Shirt = shirt; Skin = skin; Hair = hair; Body = body; Phase = phase; }
    }

    public static class CrowdPalette
    {
        public const int Bodies = 3;
        public static readonly Vector3[] Shirts = new Vector3[0], Skins = new Vector3[0], Hairs = new Vector3[0];
        public static CrowdLook Look(int seed, int index) => default;
    }

    public static class CrowdMotion
    {
        public const float SwayAmplitude = 0, Period = 64, CheerRise = 0.3f, CheerSeconds = 0, CheerLift = 0, ArmRaise = 0;
        public static float Frequency(float phase) => 0;
        public static float Sway(float time, float phase) => 0;
        public static float CheerLevel(float age) => 0;
        public static float Local(float level, float phase) => 0;
    }

    public sealed class CrowdClock
    {
        public float Time { get; private set; }
        public bool Cheering => false;
        public float Cheer => 0;
        public void Advance(float dt, bool paused, int applauseRequests, bool replayPlaying) { }
    }
}
