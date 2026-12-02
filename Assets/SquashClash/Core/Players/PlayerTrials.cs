using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Core.Players
{
    // Isolated, well-rested trials. No rally state, ball, reaction delay or gesture input.
    public static class PlayerTrials
    {
        private static float Offset(PlayerProfile profile, PlayerAttribute axis) =>
            (profile.Rating(axis) - PlayerCatalog.Neutral) / 50f;

        public static int RunSteps(PlayerProfile profile, MoveSettings baseline, float meters)
        {
            var settings = baseline;
            var runner = new PlayerBody(PlayerId.Human, Vector2.zero, settings);
            return runner.StepsToReach(new Vector2(0, meters), 0, out _);
        }

        // Illustration of an existing 20 cm position error, not a shot or a prediction of ball landing.
        public static float BackhandDropErrorCm(PlayerProfile profile)
        {
            float technique = .5f * Offset(profile, PlayerAttribute.Control)
                            + .25f * Offset(profile, PlayerAttribute.Backhand)
                            + .25f * Offset(profile, PlayerAttribute.Drop);
            return 20f;
        }
    }
}
