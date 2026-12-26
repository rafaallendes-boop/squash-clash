using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // The way of a player between two points, on the floor: from where it was to where the next point needs it, in time, and stopping there.
    // It moves a drawing. Gameplay has its own body, which it puts on the same spot when the point starts.
    public struct Stroll
    {
        private const float Gains = 7, Brakes = 4.5f, Slowest = 1.3f, Fastest = 4.9f, Room = 1.2f, Ahead = .6f, Aside = 9;
        public Vector2 At, Velocity, Goal;
        private Vector2 other, otherGoes; private float seconds;
        public float Left => (Goal - At).magnitude;

        // Seconds: until it has to be there. Other: the player whose way it may cross, and how that one goes.
        public void Step(Vector2 goal, float seconds, Vector2 other, Vector2 otherGoes, float dt)
        {
            Goal = goal; this.seconds = seconds; this.other = other; this.otherGoes = otherGoes;
            Go(dt);
        }

        // On with the same walk, the other one keeping its course: a copy of it tells where this one will be (RootPath).
        public void Go(float dt)
        {
            if (dt <= 0) return;
            var way = Goal - At; float far = way.magnitude;
            if (far < .012f && Velocity.magnitude < .25f) { At = Goal; Velocity = Vector2.zero; return; }
            // Early enough to be there, and slowing down for the spot.
            float speed = Mathf.Min(Mathf.Clamp(far / Mathf.Max(seconds, .15f) * 1.3f, Slowest, Fastest), Mathf.Sqrt(2 * Brakes * far));
            var wanted = far > 1e-4f ? way / far * speed : Vector2.zero;
            // Around the other one, not through it: each of them makes room where the two would be closest if both went on like this.
            Vector2 off = At - other, runs = Velocity - otherGoes; float meet = Mathf.Clamp(-Vector2.Dot(off, runs) / Mathf.Max(runs.sqrMagnitude, 1e-4f), 0, Ahead);
            var gap = off + runs * meet; float near = gap.magnitude;
            if (near < Room && far > .3f)
            {
                // Head on, each one to the same hand.
                var aside = near > .05f ? gap / near : new Vector2(-runs.y, runs.x).normalized;
                wanted = Vector2.ClampMagnitude(wanted + aside * (Aside * (1 - near / Room) * (1 - .5f * meet / Ahead)), Fastest);
            }
            Velocity = Vector2.MoveTowards(Velocity, wanted, Gains * dt);
            // A long frame does not carry it past the spot.
            if (Velocity.magnitude * dt >= far) { At = Goal; Velocity = Vector2.zero; }
            else At += Velocity * dt;
            other += otherGoes * dt; seconds -= dt;
        }
    }
}
