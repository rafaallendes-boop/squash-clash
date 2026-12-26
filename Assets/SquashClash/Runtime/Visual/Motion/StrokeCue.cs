using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // The stroke that is coming, or the one just played, as the game has already planned it. Plain values read every frame:
    // the drawing prepares for them and never decides them.
    public struct StrokeCue
    {
        public bool Exists;
        // Real seconds to the contact; negative once it has happened.
        public float Seconds;
        // The ball at the contact and the floor point (x, z) where gameplay will have the body then, in the court.
        public Vector3 Contact;
        public Vector2 Body;
        // -1 when the ball passes on the player's right (-x), +1 on the left.
        public float Side;
        // The racket arm reaches across the body: a backhand.
        public bool Across;
        // Which way the ball left: -1 down its own side wall, 1 across the court. 0 until it has: nothing in the body tells it before.
        public float Crossed;
        // 0 a comfortable drive, 1 a full lunge.
        public float Depth;
        public CharacterView.StrokeShape Shape;
        public bool Missed;
        // Nobody announced it (a serve, a stroke outside a rally): the body has to catch up with it.
        public bool Sudden;
        // A volley the human may still leave to bounce: worth turning for, not worth breaking the run.
        public bool Offered;
    }

    // The choreography of a stroke against the time left to its contact. Pure curves, one instant in, one weight out, so the
    // pose at the contact is the same at any frame rate and a paused clock holds it.
    //   turn (shoulders and racket back) > load (weight on the back foot) > step (lead foot) > pelvis > chest > contact >
    //   finish (held low) > push back
    public static class StrokeTiming
    {
        // The side is known as soon as the player runs to the ball: the shoulders are already this much turned.
        public const float EarlyTurn = .5f;
        public const float TurnFrom = 1.05f, TurnBy = .55f;
        // It keeps winding a little until the weight is spent, so a player who waits is never a statue.
        public const float CoilBy = .30f;
        // The weight goes from the back foot to the front one and the hips lead the shoulders.
        public const float DriveFrom = .32f, DriveBy = .03f, PelvisFrom = .24f, ChestFrom = .15f;
        // The lead foot is down this long before the ball: the stroke is hit over a planted leg.
        public const float LandBefore = .06f;
        // A stroke nobody announced has its step after it has started.
        public const float SuddenStep = .16f;
        public const float FinishBy = -.20f, HoldUntil = -.25f, ReleasedBy = -.62f;
        // The racket leaves its place behind the shoulder, meets the ball at zero, and has gone round by then.
        public const float SwingFrom = .19f, SwingOver = .28f, RacketHeldUntil = .42f;

        // 0 at `from`, 1 at `to`, smooth in between. Time runs down, so `from` is the larger number.
        public static float Between(float from, float to, float seconds)
        {
            float t = Mathf.Clamp01((from - seconds) / (from - to));
            return t * t * (3 - 2 * t);
        }
        public static float Released(float seconds) => Between(HoldUntil, ReleasedBy, seconds);
        // Weight over the front leg.
        public static float Drive(float seconds) => Between(DriveFrom, DriveBy, seconds) * (1 - Released(seconds));
        // Weight on the back leg, before it is spent.
        public static float Load(float seconds) => Between(TurnFrom, TurnBy, seconds) * (1 - Between(DriveFrom, DriveBy, seconds));
        // Loaded, at the contact and at the finish, one after the other.
        public static float Turn(float seconds, float from, float loaded, float contact, float finish)
        {
            loaded *= Mathf.Lerp(.84f, 1, Between(TurnBy, CoilBy, seconds));
            return Mathf.Lerp(Mathf.Lerp(loaded, contact, Between(from, 0, seconds)), finish, Between(0, FinishBy, seconds));
        }
    }

    // A critically damped spring solved exactly, so 30, 60 and 120 frames per second follow the same path.
    public struct Spring
    {
        public float X, V;
        public void Snap(float x) { X = x; V = 0; }
        public float Step(float target, float speed, float dt)
        {
            if (dt <= 0) return X;
            float y = X - target, k = (V + speed * y) * dt, e = Mathf.Exp(-speed * dt);
            X = target + (y + k) * e; V = (V - speed * k) * e;
            return X;
        }
    }

    // The way of the racket head through a free stroke (the rival's), in figure space: back and up behind the shoulder, down
    // behind the ball, through it toward the front wall and round to the finish, with one speed across the contact.
    public static class RacketPath
    {
        private const float Behind = .55f, Through = .70f, Down = 2.1f;

        // The direction of the head at the ball. Lift: 0 flat, 1 steeply up. Across: how far over the court for every metre toward the front wall.
        public const float Ordinary = .22f;
        public static Vector3 Line(float side, float lift, float across = Ordinary) => new Vector3(-side * across, lift, -1).normalized;

        // Seconds > 0: before the contact. Round: the straight way down is through the body.
        public static Vector3 Before(Vector3 back, Vector3 ball, Vector3 line, float seconds, in RoundTheBody body, in RoundTheBody began, float side, bool round)
        {
            float t = Mathf.Pow(1 - Mathf.Clamp01(seconds / StrokeTiming.SwingFrom), Down);
            return round ? body.Curve(back, ball - line * Behind, ball, t, side, began) : Curve(back, ball - line * Behind, ball, t);
        }

        // From behind the back to a ball in front of the other hip, or right at the feet.
        public static bool ThroughTheBody(Vector3 back, Vector3 ball, Vector3 line, in RoundTheBody body)
        {
            for (int i = 1; i < 8; i++) if (body.Holds(Curve(back, ball - line * Behind, ball, i / 8f))) return true;
            return false;
        }

        // Age: seconds since the contact. It leaves the ball as fast as it came, and ends across the front of the body.
        public static Vector3 After(Vector3 ball, Vector3 finish, Vector3 line, float age, float through, in RoundTheBody body, in RoundTheBody began, float side)
        {
            const float slow = Behind * Down / StrokeTiming.SwingFrom * StrokeTiming.SwingOver / Through;
            float t = 1 - Mathf.Pow(1 - Mathf.Clamp01(age / StrokeTiming.SwingOver), slow);
            return body.Curve(ball, ball + line * (Through * through), finish, t, side, began);
        }

        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, float t) => (1 - t) * (1 - t) * a + 2 * t * (1 - t) * b + t * t * c;
    }

    // The places a racket can be in, around a body that stands or leans: how far round it from straight ahead, how high, and how far from
    // its middle. Going from one to another this way it passes in front of the body, never through it or behind its back.
    public readonly struct RoundTheBody
    {
        private const float Clear = .34f, Tall = .9f;
        private readonly Vector3 hip, up;
        public RoundTheBody(Vector3 hip, Quaternion spine) { this.hip = hip; up = spine * Vector3.up; }

        // Side: where the stroke is, for a racket that comes from right behind the back.
        public Vector3 Between(Vector3 from, Vector3 to, float share, float side = 0)
        {
            if (share <= 0) return from;
            if (share >= 1) return to;
            Vector3 a = Around(from, side), b = Around(to);
            // Both right behind the back: that is next to each other, not all the way round the front.
            if (Mathf.Abs(b.x - a.x) > 1.5f * Mathf.PI) a.x += Mathf.Sign(b.x - a.x) * 2 * Mathf.PI;
            // Clear of the body while there is a way round it to go. At the end of it, where it was sent.
            var way = Vector3.Lerp(a, b, share);
            return At(way, Mathf.Min(Clear, Mathf.Max(a.z, b.z)) * Mathf.Clamp01(Mathf.Abs(b.x - way.x) / .8f));
        }

        // Began: the body as it was when the racket set out. The way round is chosen then: the hips that go on do not turn it to the other side.
        public Vector3 Curve(Vector3 from, Vector3 by, Vector3 to, float t, float side, in RoundTheBody began)
        {
            Vector3 a = Around(from, side), b = began.Around(by, side), c = Around(to); float set = began.Around(from, side).x - a.x;
            if (Mathf.Abs(set) > Mathf.PI) a.x += Mathf.Sign(set) * 2 * Mathf.PI;
            // It leaves straight from the ball, wherever that is.
            float clear = Mathf.Lerp(Mathf.Min(Clear, a.z), Mathf.Min(Clear, Mathf.Max(a.z, c.z)), t * 4);
            return At((1 - t) * (1 - t) * a + 2 * t * (1 - t) * b + t * t * c, clear);
        }

        // In the trunk, or against it.
        public bool Holds(Vector3 at)
        {
            var off = at - Middle(at.y); return at.y > hip.y && at.y < hip.y + up.y * .5f && new Vector2(off.x, off.z).magnitude < .2f;
        }

        private Vector3 Middle(float height) => hip + up * Mathf.Clamp((height - hip.y) / Mathf.Max(.3f, up.y), 0, Tall);
        private Vector3 Around(Vector3 at, float side = 0)
        {
            var off = at - Middle(at.y); float turn = Mathf.Atan2(off.x, -off.z);
            if (turn * side < -Mathf.PI / 2) turn += side * 2 * Mathf.PI;
            return new Vector3(turn, at.y, new Vector2(off.x, off.z).magnitude);
        }
        private Vector3 At(Vector3 around, float clear)
        {
            var middle = Middle(around.y); float off = Mathf.Max(around.z, clear);
            return new Vector3(middle.x + Mathf.Sin(around.x) * off, around.y, middle.z - Mathf.Cos(around.x) * off);
        }
    }
}
