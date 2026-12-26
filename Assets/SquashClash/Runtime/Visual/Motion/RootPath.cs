using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // Where the body will be: the feet are put down there, so they never have to slide. It steps a copy of the body with the
    // game's own code (PlayerBody.Clone), so the forecast is exact until gameplay gives a new order, and it moves nothing.
    // The forecast is kept while the body follows it, and the copy is written over instead of asking for another one.
    // Without a rally (practice, tests) the body is taken to keep its speed.
    public sealed class RootPath
    {
        private const int Longest = 192, PerFrame = 16;
        private readonly Vector2[] ahead = new Vector2[Longest + 1];
        private PlayerBody body, copy;
        private float stepsPerSecond, behind;
        private int known, now;
        private bool reacting, holds; // `holds`: what is written in `ahead` is still where the body goes
        private Vector2 at, velocity, target;
        private const float Tick = 1f / 60;
        private Stroll walk; private bool walks;

        // Once per frame. Real seconds: stepsPerSecond is the simulation's step rate times its tempo. The body may be drawn up
        // to one step behind the simulation: `stepsBehind` says how much of it, and the forecast starts from the drawn one.
        public void Follow(PlayerBody source, float realStepsPerSecond, float stepsBehind = 0)
        {
            stepsPerSecond = realStepsPerSecond; behind = stepsBehind; walks = false;
            // While it reacts it stands still, and one order can take the place of another without a sign of it.
            bool ordered = source.Reacting || reacting || source.Target != target;
            if (source != body) { copy = null; holds = false; }
            body = source; reacting = source.Reacting; target = source.Target;
            if (!holds) return;
            holds = false; if (ordered) return;
            for (int i = now; i <= Mathf.Min(known, now + PerFrame); i++) if (ahead[i] == source.Position) { now = i; holds = true; return; }
        }

        public void Coast(Vector2 position, Vector2 realVelocity) { body = null; copy = null; holds = walks = false; at = position; velocity = realVelocity; }
        // Between two points: how the walk speeds up, goes round the other player and stops.
        public void Follow(in Stroll walking) { body = null; copy = null; holds = false; walks = true; walk = walking; known = now = 0; ahead[0] = walking.At; }

        public Vector2 After(float seconds)
        {
            if (walks)
            {
                float ticks = Mathf.Clamp(seconds / Tick, 0, Longest - 1); int whole = (int)ticks;
                while (known <= whole) { walk.Go(Tick); ahead[++known] = walk.At; }
                return Vector2.Lerp(ahead[whole], ahead[whole + 1], ticks - whole);
            }
            if (body == null) return at + velocity * seconds;
            // Standing where it was told to: nothing to forecast, and no copy to make.
            if (!body.Reacting && body.Velocity == Vector2.zero && body.Position == body.Target) return body.Position;
            // Between two steps it is interpolated: a landing spot read a frame later is the same spot.
            float exact = Mathf.Clamp(seconds * stepsPerSecond - behind, 0, Longest - 1); int steps = (int)exact;
            if (!holds || now + steps + 1 > Longest)
            {
                if (copy == null) copy = body.Clone(); else body.CopyTo(copy);
                holds = true; known = now = 0; ahead[0] = copy.Position;
            }
            while (known <= now + steps) { copy.Step(); ahead[++known] = copy.Position; }
            return Vector2.Lerp(ahead[now + steps], ahead[now + steps + 1], exact - steps);
        }
    }
}
