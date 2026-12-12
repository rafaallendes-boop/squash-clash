using UnityEngine;

namespace SquashClash.Core.Court
{
    // Arena pass (12 dec): how one spectator looks. Indices into CrowdPalette's colours and one of its body shapes, plus the
    // phase of its idle sway (0..1). Presentation only.
    public readonly struct CrowdLook
    {
        public readonly int Shirt, Skin, Hair, Body; public readonly float Phase;
        public CrowdLook(int shirt, int skin, int hair, int body, float phase) { Shirt = shirt; Skin = skin; Hair = hair; Body = body; Phase = phase; }
    }

    // A seeded palette for the crowd: muted club colours (the game's blue and red among them), a range of skin tones and
    // hair. The view dims every colour with the seat's light, so the lit court stays the brightest thing on screen.
    public static class CrowdPalette
    {
        public const int Bodies = 3;
        public static readonly Vector3[] Shirts =
        {
            new Vector3(0.18f, 0.42f, 0.82f), new Vector3(0.80f, 0.24f, 0.20f), new Vector3(0.88f, 0.88f, 0.86f), new Vector3(0.12f, 0.13f, 0.16f),
            new Vector3(0.92f, 0.64f, 0.18f), new Vector3(0.20f, 0.56f, 0.38f), new Vector3(0.48f, 0.50f, 0.54f), new Vector3(0.12f, 0.18f, 0.36f),
            new Vector3(0.14f, 0.55f, 0.58f), new Vector3(0.46f, 0.26f, 0.52f)
        };
        public static readonly Vector3[] Skins =
        {
            new Vector3(0.96f, 0.80f, 0.66f), new Vector3(0.87f, 0.66f, 0.50f), new Vector3(0.72f, 0.52f, 0.38f), new Vector3(0.52f, 0.36f, 0.25f), new Vector3(0.36f, 0.24f, 0.17f)
        };
        public static readonly Vector3[] Hairs =
        {
            new Vector3(0.08f, 0.07f, 0.07f), new Vector3(0.24f, 0.15f, 0.10f), new Vector3(0.42f, 0.27f, 0.15f), new Vector3(0.78f, 0.64f, 0.38f), new Vector3(0.62f, 0.62f, 0.60f)
        };

        public static CrowdLook Look(int seed, int index) => new CrowdLook(
            (int)(Hash(seed, index, 1) % (uint)Shirts.Length), (int)(Hash(seed, index, 2) % (uint)Skins.Length),
            (int)(Hash(seed, index, 3) % (uint)Hairs.Length), (int)(Hash(seed, index, 4) % Bodies), Unit(seed, index, 5));

        // A small integer hash (no System.Random, so the crowd is the same on every runtime).
        public static uint Hash(int seed, int index, int salt)
        {
            unchecked
            {
                uint x = (uint)seed * 0x9E3779B1u ^ (uint)index * 0x85EBCA77u ^ (uint)salt * 0xC2B2AE3Du;
                x ^= x >> 16; x *= 0x7FEB352Du; x ^= x >> 15; x *= 0x846CA68Bu; x ^= x >> 16;
                return x;
            }
        }
        // 0..1, never 1.
        public static float Unit(int seed, int index, int salt) => (Hash(seed, index, salt) >> 8) / 16777216f;
    }

    // The crowd's motion. The arena shader (Resources/Visual/Crowd.shader) evaluates Sway and Local per vertex with the same
    // numbers; the CPU only feeds it the clock's time and cheer level. Keep both in step.
    public static class CrowdMotion
    {
        // Lateral sway at the head, in metres, and the loop it repeats on (every Frequency is a whole number of cycles in it).
        public const float SwayAmplitude = 0.05f, Period = 64f;
        // The cheer after the long-rally applause: up in CheerRise, held until CheerHoldEnd, seated again at CheerSeconds.
        public const float CheerRise = 0.3f, CheerHoldEnd = 1.3f, CheerSeconds = 2.1f;
        // At the peak the body rises CheerLift (standing up) and the hands another ArmRaise (arms up), in metres.
        public const float CheerLift = 0.3f, ArmRaise = 0.8f;
        // Some spectators stand a beat later: the phase delays the cheer by up to this share of its level.
        public const float CheerStagger = 0.4f;

        // 18/64 .. 26/64 Hz: slow, different from seat to seat, and periodic on Period.
        public static float Frequency(float phase) => (18 + Mathf.Floor(9 * Frac(phase * 7.31f))) / 64f;
        public static float Sway(float time, float phase) => Mathf.Sin((time * Frequency(phase) + phase) * 2 * Mathf.PI) * SwayAmplitude;
        public static float CheerLevel(float age)
        {
            if (age < 0) return 0;
            if (age < CheerRise) return Smooth(age / CheerRise);
            if (age < CheerHoldEnd) return 1;
            if (age < CheerSeconds) return 1 - Smooth((age - CheerHoldEnd) / (CheerSeconds - CheerHoldEnd));
            return 0;
        }
        public static float Local(float level, float phase) => Mathf.Clamp01(level * (1 + CheerStagger) - phase * CheerStagger);

        private static float Frac(float x) => x - Mathf.Floor(x);
        private static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
    }

    // Drives the crowd from the view's LateUpdate. Time runs only while the game runs (it waits with the paused simulation
    // clock and the point-end freeze, like the camera's shake) and loops on CrowdMotion.Period. A cheer starts when the
    // long-rally applause asks to play (its request count grows) and the best-point replay drops it, as it cuts the applause.
    public sealed class CrowdClock
    {
        private int seen = -1;
        private float age = -1;
        public float Time { get; private set; }
        public bool Cheering => age >= 0;
        public float Cheer => CrowdMotion.CheerLevel(age);

        public void Advance(float dt, bool paused, int applauseRequests, bool replayPlaying)
        {
            if (seen < 0 || applauseRequests < seen) seen = applauseRequests;
            if (replayPlaying) { age = -1; seen = applauseRequests; }
            else if (applauseRequests > seen) { age = 0; seen = applauseRequests; }
            if (paused || !(dt > 0) || float.IsInfinity(dt)) return;
            Time = (Time + dt) % CrowdMotion.Period;
            if (age >= 0) { age += dt; if (age >= CrowdMotion.CheerSeconds) age = -1; }
        }
    }
}
