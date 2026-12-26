using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // Between two points of a match gameplay leaves the bodies at the T and puts each one on its spot at the instant of the serve. VIEW ONLY: the
    // figure walks there from where the point ended, carrying itself as the one who won it or lost it; the one who serves bounces the ball (the
    // ritual's own) and hits it with the racket as the game launches it. No body, clock or ball is touched. A player who is not there in time is put
    // there, as always.
    public sealed partial class CharacterView
    {
        // The game launches the ball from the middle of the server's body: the server is drawn beside it, and makes room as it swings.
        private const float Beside = .36f, Room = .12f, Never = 9, HeldServe = .2f, ServeTurn = 1.05f, ServeTurnAfterTheBounce = .5f, ServeFinish = .42f, ServeOver = .95f;
        // The player may serve as soon as it likes: it goes to its box at once.
        private const float ToTheBox = 1.1f;
        private Stroll stroll;
        private bool strolling, serves, arrived, seen, hopped;
        private float serveClock = Never, serveAge = -1, spirit, holdsBall, untilNext;
        private Vector2 apart, drift, drawnAt, drawnVelocity, serveFrom;
        private Vector3 serveBall, hold;
        private float serveSide;
        private CharacterView opponent;

        // Where the figure is drawn, on the floor of the court: between two points it is not where gameplay has the body.
        public Vector2 DrawnAt => drawnAt;
        public Vector3 Standing => transform.position + Apart;
        private Vector3 Apart => new Vector3(apart.x, 0, apart.y);
        // The stroke of a serve, and the way back from it.
        private bool ServeStroke => serveAge >= 0;
        private bool Free => !human || meets || strolling || ServeStroke;

        private void ReadThePause(float dt, PlayerBody body, Vector2 position)
        {
            // In a pause it is still on its way, as fast as it was.
            holdsBall = 0; if (dt > 0) drift = Vector2.zero; arrived = false;
            var spot = Vector2.zero; bool mine = false; double left = 0;
            bool pause = AthleteMotion.Enabled && body != null && rally.NextPoint(human ? PlayerId.Human : PlayerId.Rival, out spot, out mine, out left);
            // The last stroke is finished first: until then the racket belongs to it.
            if (pause && !strolling && !mine && Swinging && rally.PauseElapsed < .8) pause = false;
            float mood = 0;
            if (AthleteMotion.Enabled && body != null && rally.Phase == RallyPhase.PointOver && rally.LastPoint.HasValue && rally.LastPoint.Value.Winner.HasValue)
                mood = ((rally.LastPoint.Value.Winner.Value == PlayerId.Human) == human ? 1 : -1) * Smooth(((float)(rally.WaitBetweenPoints - rally.PauseElapsed) - .65f) / .5f);
            spirit = Mathf.MoveTowards(spirit, mood, dt * 2.6f);
            if (!pause) { StartThePoint(dt, position); return; }

            untilNext = (float)left; serves = mine;
            // The rival bounces the ball with its free hand and hits it there; the player stands on the side of the T.
            serveSide = !mine ? 0 : !human ? 1 : spot.x < host.ActiveConfig.Court.Width * .5f ? -1 : 1;
            serveFrom = spot - new Vector2(serveSide * (Beside + Room), 0);
            var goal = spot - new Vector2(serveSide * (Beside + Room * Smooth((.45f - untilNext) / .35f)), 0);
            // A boss makes its gesture at the T while the player chooses the serve.
            if (!mine && !human && rally.PersonaId != RivalPersonaId.None) goal = position;
            if (!strolling)
            {
                strolling = true; serveAge = -1; serveClock = untilNext;
                // From where it was when the point ended, if it was drawn then.
                bool here = seen && rally.PauseElapsed < .8;
                stroll = new Stroll { At = here ? drawnAt : goal, Velocity = here ? drawnVelocity : Vector2.zero };
            }
            if (opponent == null && app.Players != null) { var other = human ? app.Players.Rival : app.Players.Human; if (other != null) opponent = other.GetComponentInChildren<CharacterView>(); }
            stroll.Step(goal, mine && human ? ToTheBox - (float)rally.PauseElapsed : untilNext - (mine ? (float)RivalServeRitual.Lead : .6f), opponent != null ? opponent.DrawnAt : new Vector2(99, 99), opponent != null ? opponent.drawnVelocity : Vector2.zero, dt);
            apart = stroll.At - position;
            if (!mine)
            {
                serveClock = Never;
                // It lands as the ball is served.
                if (untilNext > SplitLead) hopped = false; else if (!hopped && dt > 0 && untilNext > 0) { hopped = true; TriggerSplitStep(); }
                return;
            }

            // With a finger on the wall the serve comes as soon as it lets go: loaded, with the racket behind the ball.
            float due = human && preview != null && preview.M24 != null && preview.M24.Active ? Mathf.Min(untilNext, HeldServe) : untilNext;
            serveClock = serveClock > due ? Mathf.Max(due, serveClock - dt * 3) : Mathf.Min(due, serveClock + dt * 3);
            float hand = (float)rally.Params.ServeHandHeight; serveBall = new Vector3(spot.x, hand, spot.y); Shape = StrokeShape.Drive;
            if (human || !RivalServeRitual.Enabled || !RivalServeRitual.Fits(rally.WaitBetweenPoints)) return;
            // The free hand waits for the ball where it comes from, goes with the top of every bounce, and lets it go to the racket.
            double starts = RivalServeRitual.Start(rally.WaitBetweenPoints);
            if (!RivalServeRitual.Sample(rally.WaitBetweenPoints, System.Math.Max(starts, rally.PauseElapsed), spot, hand, .02f, out var ball)) return;
            hold = new Vector3(ball.x, Mathf.Max(ball.y + .05f, .84f), ball.z);
            holdsBall = Smooth(((float)RivalServeRitual.Lead + .4f - untilNext) / .35f) * Smooth((untilNext - .02f) / .14f);
        }

        private void StartThePoint(float dt, Vector2 position)
        {
            if (strolling)
            {
                strolling = false; apart = stroll.At - position; bool begins = AthleteMotion.Enabled && rally.Active, serve = serves && begins && rally.Phase == (human ? RallyPhase.RivalReception : RallyPhase.HumanReception);
                // The serve that the pause announced is hit beside this body; the one of a new match may be somewhere else.
                serve &= (stroll.Goal - position).magnitude < Beside + Room + .3f;
                // Not there yet: a cut, to where it is needed.
                arrived = begins && (serve ? stroll.Left < .3f : apart.magnitude < 1);
                if (!arrived) apart = serve ? stroll.Goal - position : Vector2.zero;
                if (serve)
                {
                    serveAge = 0; serveClock = Mathf.Min(serveClock, HeldServe); strokePower = .35f; leaves = true;
                    Shape = rally.LastServeType == ServeType.Lob ? StrokeShape.Lob : StrokeShape.Drive;
                }
                else serveClock = Never;
            }
            else if (ServeStroke) serveAge += dt;
            if (ServeStroke)
            {
                // Let go by a finger, the ball leaves at once and the racket goes through it in the next frames.
                float due = -serveAge, next = Mathf.Max(due, serveClock - dt * CatchUpPace);
                if (dt > 0 && serveClock > due) serveClock = serveClock > 0 && next < 0 ? 0 : next;
                if (serveAge > ServeOver || human && swing != null && swing.Phase != SwingPhase.Idle || !rally.Active) { serveAge = -1; serveClock = Never; }
            }
            if (apart == Vector2.zero || dt <= 0) return;
            // Off to the T, the drawing joins the body. A stroke is played where the body is (rule E1).
            var was = apart; apart = human && Swinging ? Vector2.zero : Vector2.MoveTowards(apart, Vector2.zero, dt * 1.3f * (ServeStroke ? Smooth((serveAge - .1f) / .3f) : 1));
            drift = (apart - was) / dt;
        }

        // What this player looks at, on the court: the ball. Between two points the one who serves has it, and the other one looks at the server.
        private Vector3 Watched()
        {
            if (!strolling) return host.RenderPosition;
            if (serves) return holdsBall > .5f && untilNext > ServeTurnAfterTheBounce ? hold : serveClock < ServeTurn ? serveBall : Standing + new Vector3(0, 1.4f, -3);
            if (untilNext < 1.5f && opponent != null) return opponent.Standing + new Vector3(0, 1.1f, 0);
            var way = Quaternion.Euler(0, motion.ChestYaw, 0) * Vector3.back; return Standing + new Vector3(0, 1.4f, 0) + way * 3;
        }

        // Which way that is, over the shoulder when it is behind: the chest opens and the head goes the rest of the way. It keeps to that shoulder
        // until the ball is well past the middle of its back.
        private const float Neck = 72, PastTheBack = 28;
        private float gaze;
        private float LookOver(float yaw)
        {
            if (yaw * gaze < 0 && Mathf.Abs(yaw) > 180 - PastTheBack && Mathf.Abs(gaze) > 90) yaw += yaw < 0 ? 360 : -360;
            gaze = yaw;
            return Mathf.Clamp(yaw, motion.ChestYaw - Neck, motion.ChestYaw + Neck);
        }

        // The serve as the pause announces it, and for a moment after it.
        private bool ReadServe(bool across)
        {
            if (serveClock > (human ? ServeTurn : ServeTurnAfterTheBounce)) return false;
            cue = new StrokeCue { Exists = true, Seconds = serveClock, Contact = serveBall, Body = serveFrom, Side = serveSide, Across = across, Shape = StrokeShape.Drive };
            return true;
        }

        // Where the racket is carried while nobody plays, and where a serve takes it.
        private Vector3 RacketInThePause(float holds, float sign, bool across, Vector3 finish, out float rate)
        {
            // The player's own racket goes on from where SwingView has it.
            var ready = human && swing != null && swing.Rig != null ? transform.InverseTransformPoint(swing.Rig.TransformPoint(swing.RacketLocalPosition)) : ReadyPose(holds);
            rate = 16;
            if (ServeStroke) { if (serveAge < ServeFinish) return finish; rate = 10; return ready; }
            if (serves && serveClock < (human ? ServeTurn - .1f : ServeTurnAfterTheBounce)) { rate = 14; return across ? BackhandPrepPose(sign, .5f) : BackPose(sign) + new Vector3(sign * .03f, .10f, .07f); }
            rate = 8;
            if (untilNext < .6f) return ready;
            var carried = RelaxedPose(holds) + new Vector3(0, .1f, -.08f);
            return spirit > 0 ? Vector3.Lerp(carried, new Vector3(holds * .36f, 1.04f, -.46f), spirit) : Vector3.Lerp(carried, new Vector3(holds * .34f, .47f, -.10f), -spirit);
        }
    }
}
