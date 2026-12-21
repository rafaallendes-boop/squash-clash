using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    /// <summary>
    /// How the racket trail is drawn (spec 2026-12-21-show-court-trails-shadows, section 5): a subtle cue of fast swings. Its opacity follows the
    /// racket head's speed, nothing below <see cref="SlowSpeed"/> and at most <see cref="MaxAlpha"/>, and it keeps the tone of its case lifted
    /// toward white. Pure art: when the trail is on stays with CharacterView, and nothing here reads or writes the game.
    /// </summary>
    public static class RacketTrailLook
    {
        /// <summary>Head speeds in metres per second: below SlowSpeed (walking, running, preparing) nothing; at FastSpeed and above, all of it.</summary>
        public const float SlowSpeed = 2.5f, FastSpeed = 7f;
        public const float MaxAlpha = .46f, MinWidth = .06f, MaxWidth = .11f;
        private const float TowardWhite = .5f;

        public static float Alpha(float headSpeed)
        {
            float t = Mathf.Clamp01((headSpeed - SlowSpeed) / (FastSpeed - SlowSpeed));
            return MaxAlpha * t * t * (3 - 2 * t);
        }

        /// <param name="power">The stroke's power, 0 to 1.</param>
        public static float Width(float power) => Mathf.Lerp(MinWidth, MaxWidth, Mathf.Clamp01(power));

        public static Color Tint(Color side) => Color.Lerp(side, Color.white, TowardWhite);
    }
}
