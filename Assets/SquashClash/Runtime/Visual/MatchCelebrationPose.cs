using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // Match celebration (spec 2026-12-21-match-intro-vs-psa, §9): poses the two live figures after the racket greeting.
    [DefaultExecutionOrder(70)]
    public sealed class MatchCelebrationPose : MonoBehaviour
    {
        public static bool On { get; set; } = true;
        public bool Active => false;
        public double Elapsed => 0;
        public PlayerId? Winner => null;

        public void Initialize(AppBootstrap app, RallyDirector rally, FirstRunFlow flow, RallyHud hud) { }
        // Called after RacketGreetingPose turned this frame's pose.
        public void Apply(float dt) { }
    }
}
