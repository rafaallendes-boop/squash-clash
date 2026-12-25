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

        // The direction of the head at the ball. Lift: 0 flat, 1 steeply up.
        public static Vector3 Line(float side, float lift) => new Vector3(-side * .22f, lift, -1).normalized;

        // Seconds > 0: before the contact.
        public static Vector3 Before(Vector3 back, Vector3 ball, Vector3 line, float seconds)
        {
            float t = Mathf.Pow(1 - Mathf.Clamp01(seconds / StrokeTiming.SwingFrom), Down);
            return Curve(back, ball - line * Behind, ball, t);
        }

        // Age: seconds since the contact. It leaves the ball as fast as it came.
        public static Vector3 After(Vector3 ball, Vector3 finish, Vector3 line, float age, float through = 1)
        {
            const float slow = Behind * Down / StrokeTiming.SwingFrom * StrokeTiming.SwingOver / Through;
            float t = 1 - Mathf.Pow(1 - Mathf.Clamp01(age / StrokeTiming.SwingOver), slow);
            return Curve(ball, ball + line * (Through * through), finish, t);
        }

        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, float t) => (1 - t) * (1 - t) * a + 2 * t * (1 - t) * b + t * t * c;
    }
}
