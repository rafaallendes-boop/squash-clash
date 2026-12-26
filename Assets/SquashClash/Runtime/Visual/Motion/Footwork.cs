using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // The feet of a drawn player. A foot is either planted, and then it stays on its spot of the court floor until it is
    // lifted, or it is on its way to the next spot, which follows where the body is going to be (RootPath).
    // Nothing here moves the body: gameplay places it and the feet follow. World x and z, real seconds, no scene access.
    //
    // Three reasons to take a step:
    //  - Gait: the body moves. The foot left behind is lifted, one after the other, faster and longer with speed.
    //  - Settle: the body stands. A foot that is out of its stance is put back, one at a time.
    //  - Stroke: a contact is coming. The last two steps are counted back from it, and the last one lands on its spot on time.
    public sealed class Footwork
    {
        public struct Foot
        {
            public Vector2 At;    // under the ankle
            public float Yaw;     // degrees, 0 toward the front wall, positive toward -x (the player's right)
            public float Height;  // of the sole over the floor
            public float Pitch;   // degrees: positive with the heel up, negative with the toes up
            public float Since;   // seconds since it landed, or since it was lifted
            public float Phase;   // of its last swing, 0 .. 1
            public bool Down;
        }

        // Where the feet rest, in the frame of the pelvis: x to its side (figure +x at yaw 0), y ahead of it.
        public struct Stance
        {
            public Vector2 Left, Right;
            public float LeftYaw, RightYaw;
        }

        // The step into the ball: one foot gets under the body first, and the last one lands as LandIn gets to zero.
        public struct Order
        {
            public bool Active;
            public int Last;
            public Vector2 LastAt, FirstAt;
            public float LastYaw, FirstYaw, LandIn;
            // How far off its point the body will be over that step: the feet may land that much further out.
            public float Stretch;
            // The body is running away from the ball: a foot that stays behind is left behind.
            public bool Leaving;

            public Order Reversed()
            {
                var other = this; other.Leaving = !Leaving;
                other.Last = 1 - Last; other.LastAt = FirstAt; other.FirstAt = LastAt; other.LastYaw = FirstYaw; other.FirstYaw = LastYaw;
                return other;
            }
        }

        public struct Frame
        {
            public Vector2 Root, Velocity;
            public float Yaw;
            public RootPath Path;
            public Stance Stance;
            public Order Stroke;
        }

        private struct Swing
        {
            public Vector2 To;
            public float ToYaw, Clock, Length, Lift, Kick, Strike;
            // The stroke or the split step chose the spot: the gait leaves it alone. A stroke that is called off gives it back.
            public bool Set, ForStroke;
            public float Left => Mathf.Max(0, Length - Clock);
        }

        // Below this the body is standing or shuffling into place, not running (metres per real second).
        private const float WalkSpeed = .45f, TopSpeed = 3.1f;
        // No player runs this far in one frame: it has been put somewhere else.
        public const float Teleport = .6f;
        private const float HopSeconds = .19f, HopWidth = .11f;
        // The step into the ball from a stance; from a run it may be longer. Before it, the back foot still has time to step.
        private const float StrokeStep = .30f, LongestStep = .46f, BackStep = .74f;
        // A player that stands this long after a step has taken it to stand.
        private const float Stopping = .16f;
        // Two feet of a moving player are never on the floor together for longer than this.
        private const float DoubleSupport = .10f;
        // A planted foot is lifted before the body gets this far from it.
        private const float Reach = .60f, NearestFeet = .15f, Farthest = .68f;
        // The back foot of a lunge may trail this far behind the body; further than that it takes another step.
        private const float Trailing = .86f;
        // This close to the floor it is let down where it was going: another step is quicker than turning it round in the air.
        private const float Landed = .05f;
        // No foot travels faster than this (metres per second), whatever the body decides at the last moment.
        private const float FastestFoot = 8.8f;

        public readonly Foot[] Feet = new Foot[2];
        private readonly Swing[] swings = new Swing[2];
        private Vector2 lastRoot;
        private bool placed, hop, running;
        private float lastLand;

        // Steps taken, for the tests.
        public int Steps { get; private set; }

        // The split step: both feet leave the floor and land apart.
        public void Hop() => hop = true;
        public void Reset() { placed = false; hop = false; }

        // A foot in the air as it will land, in the given time.
        public Foot Coming(int i, out float left)
        {
            left = swings[i].Left;
            return new Foot { At = swings[i].To, Yaw = swings[i].ToYaw, Phase = 1, Down = true };
        }

        // A point of the pelvis frame on the floor of the court.
        public static Vector2 Place(Vector2 root, float yaw, Vector2 offset)
        {
            float a = yaw * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            return root + new Vector2(cos, -sin) * offset.x + new Vector2(-sin, -cos) * offset.y;
        }

        public void Step(float dt, in Frame given)
        {
            var x = given;
            // Once the ball is hit, a body that runs off its lunge takes the back foot along: left on the floor it would pull the hips down.
            running = x.Stroke.Active && x.Stroke.LandIn < -.1f && (running || RunsOff(1 - x.Stroke.Last, x));
            if (running) x.Stroke.Active = false;
            // A new point or a practice placement: the player is simply standing there.
            if (!placed || (x.Root - lastRoot).magnitude > Teleport) Stand(x);
            lastRoot = x.Root;
            if (dt <= 0) return;
            for (int i = 0; i < 2; i++) Advance(i, dt);
            if (!x.Stroke.Active || x.Stroke.LandIn > lastLand + .05f) for (int i = 0; i < 2; i++) if (swings[i].ForStroke) swings[i].Set = swings[i].ForStroke = false;
            lastLand = x.Stroke.Active ? x.Stroke.LandIn : float.MaxValue;
            if (hop) { hop = false; if (!x.Stroke.Active) Jump(x); }
            if (!x.Stroke.Active || !StepIntoTheBall(x))
            {
                // The nearer it is to the floor, the less its spot can still change.
                for (int i = 0; i < 2; i++)
                    if (!Feet[i].Down && !swings[i].Set)
                        swings[i].To += Vector2.ClampMagnitude(Landing(i, swings[i].Left, x, out swings[i].ToYaw) - swings[i].To, swings[i].Left * 1.2f);
                // A body that is about to stop takes its feet to the places where it will stand, not one more step along the way.
                if (x.Velocity.magnitude > WalkSpeed && (Pace(x.Path, Stopping) > WalkSpeed || LeftBehind(0, x) || LeftBehind(1, x))) Gait(x); else Settle(x);
            }
            for (int i = 0; i < 2; i++) if (Feet[i].Down && !Feet[1 - i].Down) Hurry(1 - i, Feet[i].At, x);
            for (int i = 0; i < 2; i++) if (!Feet[i].Down) { Near(i, x); Limit(i); }
        }

        private void Stand(in Frame x)
        {
            placed = true;
            for (int i = 0; i < 2; i++)
                Feet[i] = new Foot { At = Place(x.Root, x.Yaw, Rest(x.Stance, i)), Yaw = x.Yaw + RestYaw(x.Stance, i), Down = true, Since = 1 };
        }

        private static Vector2 Rest(in Stance stance, int i) => i == 0 ? stance.Left : stance.Right;
        private static float RestYaw(in Stance stance, int i) => i == 0 ? stance.LeftYaw : stance.RightYaw;
        private static float Side(int i) => i == 0 ? -1 : 1;
        private static float Ease(float t) => t * t * (3 - 2 * t);
        // A swing leaves the floor already moving and slows down into its landing.
        private static float Travel(float t) => .25f * t + .75f * Ease(t);
        private static float TravelRate(float t) => .25f + 4.5f * t * (1 - t);

        private void Advance(int i, float dt)
        {
            ref var foot = ref Feet[i]; ref var swing = ref swings[i];
            foot.Since += dt;
            if (foot.Down)
            {
                // The heel lands first and the sole follows.
                foot.Pitch = Mathf.MoveTowards(foot.Pitch, 0, dt * 320);
                return;
            }
            float before = Mathf.Clamp01(swing.Clock / swing.Length);
            swing.Clock += dt;
            float now = Mathf.Clamp01(swing.Clock / swing.Length);
            foot.Phase = now;
            if (now >= 1)
            {
                foot.At = swing.To; foot.Yaw = swing.ToYaw; foot.Height = 0; foot.Pitch = -swing.Strike; foot.Down = true; foot.Since = 0;
                return;
            }
            // The share of what is left, so a target that changes on the way bends the path instead of breaking it.
            float share = (Travel(now) - Travel(before)) / Mathf.Max(1e-5f, 1 - Travel(before));
            foot.At = Vector2.Lerp(foot.At, swing.To, share);
            foot.Yaw = Mathf.LerpAngle(foot.Yaw, swing.ToYaw, share);
            foot.Height = swing.Lift * Mathf.Sin(Mathf.PI * Mathf.Pow(now, .85f));
            // The heel comes up behind, then the toes come up for the landing.
            float kick = Mathf.Sin(Mathf.PI * Mathf.Clamp01(now / .72f)), strike = Ease(Mathf.Clamp01((now - .62f) / .38f));
            foot.Pitch = swing.Kick * kick - swing.Strike * strike;
        }

        private void Lift(int i, Vector2 to, float yaw, float length, float lift, float kick, float strike, bool set, bool forStroke = false)
        {
            Steps++;
            Feet[i].Down = false; Feet[i].Since = 0; Feet[i].Phase = 0;
            swings[i] = new Swing { To = to, ToYaw = yaw, Length = Mathf.Max(.05f, length), Lift = lift, Kick = kick, Strike = strike, Set = set, ForStroke = forStroke };
        }

        // A step the body asks for. With a contact close it becomes one of the last two, on the spot the stroke needs.
        private void Begin(int i, float length, float lift, float kick, float strike, in Frame x)
        {
            var order = x.Stroke;
            if (order.Active && i == order.Last)
            {
                if (order.LandIn <= LongestStep && (order.LandIn <= StrokeStep || Holds(1 - i, x))) { LastStep(order); return; }
                // Another two steps still fit if this one is quick.
                if (order.LandIn <= BackStep + .08f) length = Mathf.Min(length, .17f);
            }
            else if (order.Active && order.LandIn <= BackStep) { FirstStep(order); return; }
            var to = Landing(i, length, x, out float yaw);
            Lift(i, to, yaw, length, lift, kick, strike, false);
        }

        private void LastStep(in Order order) =>
            Lift(order.Last, order.LastAt, order.LastYaw, order.LandIn > 0 ? Mathf.Max(.13f, order.LandIn) : .15f, .08f, 20, 16, true, true);
        private void FirstStep(in Order order) =>
            Lift(1 - order.Last, order.FirstAt, order.FirstYaw, Mathf.Clamp(order.LandIn - .24f, .11f, .28f), .06f, 26, 4, true, true);

        // Whether a foot can carry the body until the contact without another step.
        private bool Holds(int i, in Frame x) => (x.Path.After(x.Stroke.LandIn) - Feet[i].At).magnitude < (x.Stroke.Leaving ? Farthest : Trailing);

        // Where a foot that lands in `left` seconds belongs: ahead of the body, so that the body passes over it half way
        // through the time it stands there; in its stance if the body will have stopped.
        private Vector2 Landing(int i, float left, in Frame x, out float yaw)
        {
            const float moment = .06f;
            var root = x.Path.After(left); var going = (x.Path.After(left + moment) - root) / moment;
            float speed = going.magnitude, run = Ease(Mathf.Clamp01((speed - .3f) / 1.1f));
            Cadence(going, x.Yaw, out float stride, out float duty);
            var rest = Rest(x.Stance, i);
            var spot = Vector2.Lerp(rest, new Vector2(Side(i) * Mathf.Lerp(.15f, .075f, speed / TopSpeed), 0), run);
            if (speed > .01f) root += going / speed * (duty * stride * .5f * run);
            float stay = 1 - Ease(Mathf.Clamp01((Pace(x.Path, left + Stopping) - .3f) / .9f));
            yaw = x.Yaw + RestYaw(x.Stance, i) * Mathf.Lerp(Mathf.Lerp(1, .35f, run), 1, stay);
            return Clear(i, Vector2.Lerp(Place(root, x.Yaw, spot), Place(x.Path.After(left + .25f), x.Yaw, rest), stay), x.Yaw);
        }

        // The speed of the body in that many seconds.
        private static float Pace(RootPath path, float seconds) => (path.After(seconds + .03f) - path.After(seconds - .03f)).magnitude / .06f;

        // Short quick steps sideways and backwards, long ones running straight ahead. Metres per full cycle and the share of
        // it a foot spends on the floor: over a half it walks, under a half it runs.
        private static float Cadence(Vector2 velocity, float yaw, out float stride, out float duty)
        {
            float speed = velocity.magnitude;
            float facing = speed > .01f ? Vector2.Dot(velocity / speed, Place(Vector2.zero, yaw, Vector2.up)) : 1;
            stride = (.55f + .30f * speed) * Mathf.Lerp(.72f, 1, Mathf.InverseLerp(0, .8f, facing));
            duty = Mathf.Lerp(.62f, .42f, speed / TopSpeed);
            return facing;
        }

        // Keeps the foot that lands off the one that stands, on whichever side it is coming down: crossing over is a step too.
        private Vector2 Clear(int i, Vector2 to, float yaw)
        {
            var other = Feet[1 - i].Down ? Feet[1 - i].At : swings[1 - i].To;
            var apart = to - other; float near = apart.magnitude;
            if (near >= NearestFeet) return to;
            var away = near > .02f ? apart / near : Place(Vector2.zero, yaw, new Vector2(Side(i), 0));
            return other + away * NearestFeet;
        }

        private void Jump(in Frame x)
        {
            var root = x.Path.After(HopSeconds + .04f);
            for (int i = 0; i < 2; i++)
            {
                var rest = Rest(x.Stance, i);
                rest.x = Side(i) * (Mathf.Max(.22f, Mathf.Abs(rest.x)) + HopWidth);
                Lift(i, Place(root, x.Yaw, rest), x.Yaw + RestYaw(x.Stance, i), HopSeconds, .055f, 14, 0, true);
            }
        }

        private void Gait(in Frame x)
        {
            // The step is taken for the speed the body is about to have: explosive starts, short steps into a stop.
            var soon = (x.Path.After(.20f) - x.Path.After(.12f)) / .08f;
            var going = soon.magnitude > x.Velocity.magnitude ? soon : x.Velocity;
            float speed = going.magnitude, pace = Mathf.Clamp01(speed / TopSpeed);
            float forward = Mathf.Clamp01(Cadence(going, x.Yaw, out float stride, out float duty));
            float cycle = stride / speed, travel = duty * stride;
            var along = x.Velocity.normalized;

            int next = -1; float most = float.MinValue;
            for (int i = 0; i < 2; i++)
            {
                if (!Feet[i].Down) continue;
                float behind = Vector2.Dot(x.Root - Feet[i].At, along);
                if (behind > most) { most = behind; next = i; }
            }
            if (next < 0) return;
            int other = 1 - next;
            bool both = Feet[other].Down;
            // A body that is thrown off its front leg leaves it before the other foot is down: the leg does not get any longer.
            bool thrown = !both && swings[other].Left < .16f && LeftBehind(next, x);
            bool supported = both || thrown || swings[other].Left <= Mathf.Max(0, .5f - duty) * cycle;
            bool waited = both && Mathf.Min(Feet[0].Since, Feet[1].Since) > DoubleSupport;
            if (!supported || most < travel * .5f && !waited && !thrown) return;

            // Half a cycle after the other foot: whatever the start, the steps even out.
            float swing = (1 - duty) * cycle, due = both ? cycle * .5f - Feet[other].Since : swings[other].Left + cycle * .5f;
            swing = Mathf.Clamp(Mathf.Clamp(due, swing * .8f, swing * 1.2f), .13f, .32f);
            float effort = pace * forward;
            Begin(next, swing, Mathf.Lerp(.05f, .15f, effort), Mathf.Lerp(12, 58, effort), Mathf.Lerp(4, 20, effort), x);
        }

        // In a tenth of a second the leg would be too short for the body that goes away from it.
        private bool RunsOff(int i, in Frame x)
        {
            float soon = (x.Path.After(.1f) - Feet[i].At).magnitude;
            return Feet[1 - i].Down && soon > Farthest && soon > (x.Root - Feet[i].At).magnitude + .04f;
        }

        private bool LeftBehind(int i, in Frame x) => Feet[i].Down && (x.Root - Feet[i].At).magnitude > Reach;

        private void Settle(in Frame x)
        {
            // One that the body has left far behind goes as soon as the other one takes the weight.
            for (int i = 0; i < 2; i++) if (LeftBehind(i, x) && (Feet[1 - i].Down || swings[1 - i].Left < .04f)) { Begin(i, .22f, .07f, 24, 3, x); return; }
            if (!Feet[0].Down || !Feet[1].Down) return;
            var root = x.Path.After(.25f);
            int next = -1; float worst = 1, far = 0;
            for (int i = 0; i < 2; i++)
            {
                var place = Place(root, x.Yaw, Rest(x.Stance, i)); float off = (place - Feet[i].At).magnitude;
                float turned = Mathf.Abs(Mathf.DeltaAngle(Feet[i].Yaw, x.Yaw + RestYaw(x.Stance, i)));
                float need = Mathf.Max(off / .075f, turned / 30);
                // First the foot that opens the base: the other one would come down beside it.
                if (need > 1) need = Mathf.Max(1.01f, need * Mathf.Lerp(.25f, 1, (place - Feet[1 - i].At).magnitude / .36f));
                if (need > worst) { worst = need; next = i; far = off; }
            }
            if (next < 0 || Feet[1 - next].Since < .05f) return;
            Begin(next, Mathf.Lerp(.15f, .24f, far / .5f), Mathf.Lerp(.035f, .07f, far / .5f), 16, 3, x);
        }

        // The planted foot is about to be left behind: the other one comes down in time to take over.
        private void Hurry(int i, Vector2 standing, in Frame x)
        {
            ref var swing = ref swings[i];
            // Coming out of a lunge it is already far away, and that is no hurry until the body leaves it further behind.
            float left = swing.Left, reach = Mathf.Max(Reach, (x.Root - standing).magnitude + .05f);
            for (float t = .02f; t < left; t += .02f)
                if ((x.Path.After(t) - standing).magnitude > reach) { Within(ref swing, t); return; }
        }

        // No foot comes down where the leg of the body that will be there cannot follow it.
        private void Near(int i, in Frame x)
        {
            ref var swing = ref swings[i];
            var body = x.Path.After(swing.Left); var off = swing.To - body; float far = off.magnitude;
            float farthest = Farthest + (swing.ForStroke ? x.Stroke.Stretch : 0);
            if (far > farthest) swing.To = body + off * (farthest / far);
        }

        // A landing spot that moved away takes longer to reach.
        private void Limit(int i)
        {
            ref var swing = ref swings[i];
            float done = Mathf.Clamp(swing.Clock / swing.Length, 0, .99f), far = (swing.To - Feet[i].At).magnitude;
            // The fastest moment of the way left: the middle of the swing, or now if that is over.
            float length = far * TravelRate(Mathf.Max(.5f, done)) / ((1 - Travel(done)) * FastestFoot);
            if (length > swing.Length) { swing.Length = length; swing.Clock = done * length; }
        }

        // The way left is shared over a new time left.
        private static void Within(ref Swing swing, float left)
        {
            float done = Mathf.Clamp01(swing.Clock / swing.Length);
            if (done >= 1) return;
            swing.Length = Mathf.Max(1e-3f, left) / (1 - done);
            swing.Clock = done * swing.Length;
        }

        // Let it land where it was going: it is nearly down, or its new spot would stop it in the air and there is time to step again.
        private bool Leaving(int i, Vector2 to, float left)
        {
            if ((swings[i].To - to).magnitude <= .15f) return false;
            if (swings[i].Left < Landed) return true;
            var rest = swings[i].To - Feet[i].At; float far = rest.magnitude;
            return left > swings[i].Left + .22f && (far < .15f ? Feet[i].Phase > .5f : Vector2.Dot(to - Feet[i].At, rest) < .35f * far * far);
        }

        // Returns true while the stroke owns the feet.
        private bool StepIntoTheBall(in Frame x)
        {
            var order = x.Stroke; int last = order.Last, first = 1 - last; float left = order.LandIn;
            if (left > BackStep) return false;

            // A foot that was already in the air lands where the stroke needs it.
            if (!Feet[first].Down && left > 0 && !(Leaving(first, order.FirstAt, left) && left > StrokeStep + .16f))
            {
                ref var swing = ref swings[first];
                swing.To = order.FirstAt; swing.ToYaw = order.FirstYaw; swing.Set = swing.ForStroke = true;
                if (swing.Left > left - .16f) Within(ref swing, Mathf.Max(.04f, left - .16f));
            }
            if (!Feet[last].Down)
            {
                ref var swing = ref swings[last];
                if (!swing.Set && (left > LongestStep || left > StrokeStep && !Holds(first, x))) return false;
                if (Leaving(last, order.LastAt, left) && left > .20f) return true;
                swing.To = order.LastAt; swing.ToYaw = order.LastYaw; swing.Set = swing.ForStroke = true; swing.Strike = 16;
                Within(ref swing, left);
                return true;
            }
            // Down for this stroke, it stays: a finger that lets go late moves the ball, not the foot the body stands on.
            if (left <= StrokeStep && (swings[last].ForStroke || (Feet[last].At - order.LastAt).magnitude < .04f)) return true;
            if (Feet[first].Down)
            {
                bool holds = Holds(first, x);
                if (left <= StrokeStep && (holds || left < .18f)) { LastStep(order); return true; }
                if (!holds ? left <= StrokeStep + .14f : left < BackStep - .06f && (Feet[first].At - order.FirstAt).magnitude > .16f && x.Velocity.magnitude < 1.2f) { FirstStep(order); return true; }
                return false;
            }
            // No time to wait for the back foot.
            if (left <= .15f) LastStep(order);
            return true;
        }
    }
}
