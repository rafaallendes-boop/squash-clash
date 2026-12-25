using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // Where the body will be: the feet are put down there, so they never have to slide. It steps a copy of the body with the
    // game's own code (PlayerBody.Clone), so the forecast is exact until gameplay gives a new order, and it moves nothing.
    // The forecast is kept while the body follows it, so a run costs one copy and not one per frame.
    // Without a rally (practice, tests) the body is taken to keep its speed.
    public sealed class RootPath
    {
        private const int Longest = 192, PerFrame = 16;
        private readonly Vector2[] ahead = new Vector2[Longest + 1];
        private PlayerBody body, copy;
        private float stepsPerSecond, behind;
        private int known, now;
        private bool reacting;
        private Vector2 at, velocity, target;

        // Once per frame. Real seconds: stepsPerSecond is the simulation's step rate times its tempo. The body may be drawn up
        // to one step behind the simulation: `stepsBehind` says how much of it, and the forecast starts from the drawn one.
        public void Follow(PlayerBody source, float realStepsPerSecond, float stepsBehind = 0)
        {
            stepsPerSecond = realStepsPerSecond; behind = stepsBehind;
            bool ordered = source != body || source.Reacting || reacting || source.Target != target;
            body = source; reacting = source.Reacting; target = source.Target;
            if (copy == null) return;
            if (ordered) { copy = null; return; }
            for (int i = now; i <= Mathf.Min(known, now + PerFrame); i++) if (ahead[i] == source.Position) { now = i; return; }
            copy = null;
        }

        public void Coast(Vector2 position, Vector2 realVelocity) { body = null; copy = null; at = position; velocity = realVelocity; }

        public Vector2 After(float seconds)
        {
            if (body == null) return at + velocity * seconds;
            // Standing where it was told to: nothing to forecast, and no copy to make.
            if (!body.Reacting && body.Velocity == Vector2.zero && body.Position == body.Target) return body.Position;
            // Between two steps it is interpolated: a landing spot read a frame later is the same spot.
            float exact = Mathf.Clamp(seconds * stepsPerSecond - behind, 0, Longest - 1); int steps = (int)exact;
            if (copy == null || now + steps + 1 > Longest) { copy = body.Clone(); known = now = 0; ahead[0] = copy.Position; }
            while (known <= now + steps) { copy.Step(); ahead[++known] = copy.Position; }
            return Vector2.Lerp(ahead[now + steps], ahead[now + steps + 1], exact - steps);
        }
    }
}
