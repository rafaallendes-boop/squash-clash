using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // The way of a player between two points, on the floor: from where it was to where the next point needs it, in time, and stopping there.
    // It moves a drawing. Gameplay has its own body, which it puts on the same spot when the point starts.
    public struct Stroll
    {
        private const float Gains = 7, Brakes = 4.5f, Slowest = 1.3f, Fastest = 4.9f, Apart = 1.1f;
        public Vector2 At, Velocity, Goal;
        public float Left => (Goal - At).magnitude;

        // Seconds: until it has to be there. Other: the player whose way it may cross.
        public void Step(Vector2 goal, float seconds, Vector2 other, float dt)
        {
            Goal = goal;
            if (dt <= 0) return;
            var way = goal - At; float far = way.magnitude;
            if (far < .012f && Velocity.magnitude < .25f) { At = goal; Velocity = Vector2.zero; return; }
            // Early enough to be there, and slowing down for the spot.
            float speed = Mathf.Min(Mathf.Clamp(far / Mathf.Max(seconds, .15f) * 1.3f, Slowest, Fastest), Mathf.Sqrt(2 * Brakes * far));
            var wanted = far > 1e-4f ? way / far * speed : Vector2.zero;
            // Around the other one, not through it.
            var off = At - other; float near = off.magnitude;
            if (near < Apart && near > 1e-3f && far > .3f)
            {
                var past = new Vector2(-off.y, off.x) / near; if (Vector2.Dot(past, way) < 0) past = -past;
                wanted += (off / near * 1.4f + past) * (speed * (1 - near / Apart));
            }
            Velocity = Vector2.MoveTowards(Velocity, wanted, Gains * dt);
            // A long frame does not carry it past the spot.
            if (Velocity.magnitude * dt >= far) { At = goal; Velocity = Vector2.zero; }
            else At += Velocity * dt;
        }
    }
}
