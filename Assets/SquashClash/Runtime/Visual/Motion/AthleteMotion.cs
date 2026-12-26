using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // Titan Motion: how the body of a drawn player is carried. The feet are planted on the court (Footwork), the hips travel
    // over them, the legs join the two, and the trunk turns apart from the hips. A stroke is prepared before the ball
    // arrives because gameplay already knows when and where it will: the weight goes back, the lead foot lands just before
    // the contact and the hips lead the shoulders through it. VIEW ONLY: it reads copies and returns a pose; the drawn hips
    // may lean away from the point gameplay gives the body, never move that point.
    // Figure space: x lateral, y from the floor, -z toward the front wall; positive yaw turns toward -x.
    public sealed class AthleteMotion
    {
        // DEV toggle, on by default: off draws the previous legs and hips, for a side by side comparison.
        public static bool Enabled { get; set; } = true;
        // A proposal waiting for the PO, off by default: it changes rule E1 (16 Nov), by which the player's racket stays where SwingView has it until the
        // ball has been hit and gets to it 60 ms later. On, the racket is prepared for the contact the rally already knows, waits close behind the ball
        // until the finger lets go, and goes through it as it is hit. A ball nobody hits is let go without a stroke.
        public static bool RacketMeetsTheBall { get; set; }

        public struct Input
        {
            public float Dt;
            // The drawn root, its real speed and where gameplay is taking it.
            public Vector2 Root, Velocity, Target;
            public RootPath Path;
            // Ready: a rally is on. Still: the figure stands where it is told (waiting to serve).
            public bool Approaching, Ready, Still;
            public StrokeCue Stroke;
            // How low the player stands without a stroke, and what the split step adds.
            public float Crouch, SplitHip, Tired;
            // The seconds left until the opponent hits, or until nobody is playing any more.
            public float Spare;
            // The end of a point, while the player reacts to it: above 0 it was won, below 0 it was lost.
            public float Mood;
            // The same between two points, for the whole way to the next one.
            public float Spirit;
            // Where the ball is seen from the body, in degrees of yaw.
            public float BallYaw;
            // How far a finger has pulled the stroke back (0 when nobody is aiming).
            public float Pull;
            // The racket shoulder from the hips, upright, and how far the arm and the racket reach from it.
            public Vector3 Shoulder;
            public float Arm;
            // The human's racket stays where the finger holds it until the ball is hit: the shoulder cannot leave it before.
            public bool Held;
            public Vector3 Racket;
        }

        public const float ThighLength = .40f, ShinLength = .40f, HipJoint = .095f, StandingHip = .80f, AnkleHeight = .08f;
        // A leg is never drawn straighter than this.
        private const float LegReach = .785f;
        private const float ToePivot = .195f, HeelPivot = .085f;
        // Degrees a second a sole rolls by itself. A body that goes away takes it faster.
        private const float RollSpeed = 320, FastestRoll = 720;
        // The springs answer this much later than they are asked: the stroke asks that much earlier.
        private const float BodySpeed = 22, Ahead = 2 / BodySpeed;
        private const float StepsCounted = .72f;
        // Degrees from upright that the trunk folds to: ahead and sideways, and toward the camera behind the court, which looks down on it and
        // would see it lying flat. While a finger holds the racket up it waits higher, clear of the racket, and goes down with the swing.
        private const float LowestTrunk = 44, LowestBack = 26, HeldTrunk = 24;
        // The hips over a knee bent square, and how far from them the back foot can stay without pulling them further down.
        private const float LowestHip = .50f, LongestTrail = .82f;
        // The player is allowed a ball a metre and a half away from the body: the hips go as far as this for it.
        private const float FarthestReach = .95f;

        public readonly Footwork Feet = new Footwork();
        private Spring swayX, swayZ, drop, pelvis, chest, pitch, tiltX, tiltZ, low, fold;
        private Vector2 lastVelocity, accel, root;
        private float clock, breath, coil, rest, before = float.MaxValue;
        private bool started, leaving;

        // The pose, in figure space.
        public Vector3 Hip { get; private set; }
        public Quaternion Spine { get; private set; } = Quaternion.identity;
        public Quaternion Lean { get; private set; } = Quaternion.identity;
        public float Pitch => pitch.X;
        public float PelvisYaw => pelvis.X;
        public float ChestYaw => chest.X;
        // 0 standing .. 1 running, and which leg is ahead (-1 .. 1, positive when the +x foot leads) for the arms.
        public float Run { get; private set; }
        public float Swing { get; private set; }
        // The full lunge of a short ball, 0 .. 1, and the ordinary step into any other one.
        public float Lunge { get; private set; }
        public float Drive { get; private set; }
        public float Load { get; private set; }
        // How much the shoulders are turned for a stroke, 0 .. 1.
        public float Coil => coil;
        // Worn out and with a moment to spare, 0 .. 1: bent over, a hand on the leg, breathing with the whole trunk.
        public float Rest => Smooth(0, 1, rest);
        public int LeadFoot { get; private set; }
        public readonly Vector3[] Joint = new Vector3[2], Knee = new Vector3[2], Ankle = new Vector3[2], ShoeAt = new Vector3[2];
        public readonly Quaternion[] Shoe = { Quaternion.identity, Quaternion.identity };
        private readonly float[] roll = new float[2], lifted = new float[2], off = new float[2];

        private static Vector2 Toward(float yaw) => Footwork.Place(Vector2.zero, yaw, Vector2.up);
        private static float Smooth(float from, float to, float x) { float t = Mathf.Clamp01((x - from) / (to - from)); return t * t * (3 - 2 * t); }

        // 1 for a ball at the front wall, 0 from mid court back (the same court distances as MobilityPose).
        public static float Frontness(float z) => 1 - Smooth(2.2f, 3.6f, z);

        // What the stroke, the run and the ready stance ask of the body in this frame; the springs carry it there.
        private struct Aim
        {
            public float Pelvis, Chest, Drop, Pitch, FootYaw;
            public Vector2 Sway, Tilt;
            public Footwork.Stance Stance;
            public Footwork.Order Order;
        }

        // A cut: the player is simply standing on the new spot, with nothing left of what it was doing.
        public int Placed { get; private set; }
        public void Place() { Placed++; started = false; loose = -1; roll[0] = roll[1] = lifted[0] = lifted[1] = off[0] = off[1] = 0; Feet.Reset(); }
        // Planted, and not pulled off the floor by a body that went on without it.
        public bool OnTheFloor(int i) => Feet.Feet[i].Down && off[i] <= 0;

        public void Step(in Input x)
        {
            float dt = step = x.Dt;
            if ((x.Root - root).magnitude > Footwork.Teleport) Place();
            root = x.Root;
            if (!started) { lastVelocity = x.Velocity; accel = Vector2.zero; coil = 0; }
            if (dt > 0)
            {
                clock += dt;
                var now = Vector2.ClampMagnitude((x.Velocity - lastVelocity) / dt, 9);
                accel = Vector2.Lerp(accel, x.Still ? Vector2.zero : now, 1 - Mathf.Exp(-dt * 9));
                lastVelocity = x.Velocity;
            }
            // It is up again before the opponent hits.
            bool spare = x.Spare > .42f && x.Tired > 0 && !(x.Stroke.Exists && x.Stroke.Seconds > -.5f) && !x.Still && x.Velocity.magnitude < .3f;
            rest = Mathf.MoveTowards(rest, spare ? Smooth(.1f, .6f, x.Tired) : 0, dt * (spare ? 2.6f : 4));
            breath += dt * Mathf.Lerp(2.4f, 6.4f, x.Tired);
            var aim = Carry(x);
            if (!started)
            {
                started = true;
                pelvis.Snap(aim.Pelvis); chest.Snap(aim.Chest); drop.Snap(aim.Drop); pitch.Snap(aim.Pitch); low.Snap(0); fold.Snap(LowestTrunk);
                swayX.Snap(0); swayZ.Snap(0); tiltX.Snap(0); tiltZ.Snap(0);
            }
            var cue = x.Stroke;
            Lunge = Drive = Load = 0;
            // The turn builds up from the first step toward the ball and is let go slowly.
            bool played = cue.Exists && cue.Seconds <= 0;
            float early = Early(cue);
            float turn = !cue.Exists || x.Still ? 0 : played ? 1 - StrokeTiming.Released(early) :
                Mathf.Max(x.Ready ? StrokeTiming.EarlyTurn : 0, StrokeTiming.Between(StrokeTiming.TurnFrom, StrokeTiming.TurnBy, early));
            coil = turn > coil ? Mathf.MoveTowards(coil, turn, dt * (cue.Sudden ? 14 : 4.5f)) : Mathf.MoveTowards(coil, turn, dt * (played ? 9 : 1.6f));
            if (cue.Exists && !x.Still) Stroke(x, cue, early, ref aim);
            if (dt > 0) before = cue.Exists ? cue.Seconds : float.MaxValue;

            pelvis.Step(aim.Pelvis, 16, dt); chest.Step(aim.Chest, x.Still ? 80 : BodySpeed, dt); drop.Step(aim.Drop, cue.Sudden || x.Mood > 0 ? 26 : 18, dt); pitch.Step(aim.Pitch, 18, dt);
            swayX.Step(aim.Sway.x, 18, dt); swayZ.Step(aim.Sway.y, 18, dt);
            float bow = Mathf.Lerp(12, 20, coil); tiltX.Step(aim.Tilt.x, bow, dt); tiltZ.Step(aim.Tilt.y, bow, dt);
            bool held = x.Held && cue.Exists && cue.Seconds > 0; fold.Step(held ? HeldTrunk : LowestTrunk, held ? 14 : 40, dt);
            Feet.Step(dt, new Footwork.Frame
            {
                Root = x.Root, Velocity = x.Still ? Vector2.zero : x.Velocity, Yaw = aim.FootYaw, Path = x.Path, Stance = aim.Stance, Stroke = aim.Order
            });
            Balance(x);
        }

        // The springs answer late, so the body is asked early. A stroke nobody announced is played through from its start instead.
        private static float Early(in StrokeCue cue) => cue.Seconds + Ahead * (cue.Sudden ? Mathf.Lerp(1, -1, -cue.Seconds / .16f) : -1);

        // Running, stopping and waiting: where the body faces, how it leans and where the feet rest.
        private Aim Carry(in Input x)
        {
            float speed = x.Velocity.magnitude;
            Run = Smooth(.35f, 1.4f, speed);
            float facing = 0;
            if (speed > .05f)
            {
                float course = Mathf.Atan2(-x.Velocity.x, -x.Velocity.y) * Mathf.Rad2Deg, away = Mathf.Abs(course);
                // Forward and sideways it runs where it is going. Back to the T it backpedals; to a deep ball it turns and goes.
                bool deep = x.Approaching && (x.Target - x.Root).magnitude > .9f;
                facing = Mathf.Sign(course) * (away <= 110 ? Mathf.Min(away, 78) : deep ? 96 : Mathf.Lerp(78, 0, (away - 110) / 55)) * Run;
            }
            float ready = x.Ready ? 1 : 0, wide = Mathf.Lerp(.17f, .25f, ready);
            // On its toes while the rally is on: a quick small spring in the knees, never quite still.
            float spring = Mathf.Sin(clock * 10.5f) * .009f * ready * (1 - Run) * (1 - Rest);
            // A point won goes through the knees: they give and push the body up onto its toes. A lost one takes them away.
            // On the way to the next point the one who lost it is still bent, with its weight in the legs.
            float won = Mathf.Clamp01(x.Mood), lost = Mathf.Max(0, -x.Mood) * (1 - .3f * Run), heavy = Mathf.Max(0, -x.Spirit);
            return new Aim
            {
                Pelvis = facing, FootYaw = facing, Sway = new Vector2(-Mathf.Sign(x.Shoulder.x) * .05f * lost, 0),
                // The trunk opens to the ball, more the further behind the player it is.
                Chest = Mathf.Lerp(Mathf.Clamp(x.BallYaw, -150, 150) * .32f * ready, facing * .62f, Run),
                Drop = Mathf.Lerp(x.Crouch + .02f * Run + spring + .045f * Rest, -.02f, won) + .75f * won * (1 - won) + .075f * lost + .03f * heavy,
                Pitch = -8 - 45 * x.Crouch - 6 * Run * Mathf.Clamp01(Vector2.Dot(x.Velocity, Toward(pelvis.X)) / 3) - (13 + 4 * Mathf.Sin(breath)) * Rest + (x.Spirit > 0 ? 4 : 13) * x.Spirit,
                Tilt = Vector2.ClampMagnitude(accel * 1.9f, 13) - new Vector2(Mathf.Sign(x.Shoulder.x) * 8 * Rest, 0),
                Stance = new Footwork.Stance { Left = new Vector2(-wide, 0), Right = new Vector2(wide, 0) }
            };
        }

        private void Stroke(in Input x, in StrokeCue cue, float early, ref Aim aim)
        {
            float s = cue.Seconds, depth = Mathf.Clamp01(cue.Depth), toBall = -cue.Side;
            // Still running, the legs run: only the shoulders prepare.
            float there = s < .36f ? 1 : 1 - Smooth(.35f, 1.3f, (cue.Body - x.Root).magnitude);
            float hold = coil * there, drive = StrokeTiming.Drive(early), load = StrokeTiming.Load(early) * there;
            float finish = StrokeTiming.Between(0, StrokeTiming.FinishBy, early);
            Drive = StrokeTiming.Drive(s); Load = StrokeTiming.Load(s) * there; Lunge = Drive * Frontness(cue.Body.y);

            // The racket leg leads every backhand and the lunges; with time, a forehand is hit off the other foot, side on.
            int near = cue.Side < 0 ? 0 : 1;
            // A stroke nobody announced leaves no time to cross.
            bool open = cue.Sudden || !cue.Across && depth > .5f;
            // Chosen before the last steps are counted, or on the spot for a stroke nobody announced, and then kept.
            if (s > StepsCounted || before > StepsCounted || s > before + .02f) LeadFoot = open ? near : 1 - near;
            open = LeadFoot == near;

            // Degrees toward the ball side: loaded, at the contact, at the finish.
            var hips = cue.Across ? open ? new Vector3(58, 50, 40) : new Vector3(76, 62, 50) : open ? new Vector3(56, 44, 22) : new Vector3(70, 54, 26);
            var shoulders = cue.Across ? new Vector3(106, cue.Sudden ? 102 : 80, cue.Sudden ? 80 : 62) : open ? new Vector3(88, 34, -26) : new Vector3(96, 40, -20);
            // A ball at the front is run onto: the last step goes to the front wall more than across the court.
            float front = Frontness(cue.Body.y);
            hips = Vector3.Lerp(hips, new Vector3(Mathf.Min(hips.x, 52), Mathf.Min(hips.y, 40), Mathf.Min(hips.z, 22)), front);
            float quiet = cue.Shape == CharacterView.StrokeShape.Volley ? .55f : cue.Shape == CharacterView.StrokeShape.Drop ? .7f : 1, square = shoulders.y;
            shoulders = new Vector3(square + (shoulders.x - square) * quiet, square, square + (shoulders.z - square) * quiet);
            // Down the wall the body stays side on; across the court it opens after the ball.
            shoulders.z -= 20 * cue.Crossed * quiet; hips.z -= 10 * cue.Crossed;
            if (cue.Missed) shoulders.z -= 34;
            if (cue.Sudden) { hips.x = hips.y; shoulders.x = shoulders.y; }
            else
            {
                // The whole body opens to a ball that is met ahead of it and turns further round for one that has gone past: a far
                // one is chased toward the back corner, facing it.
                var way = new Vector2(cue.Contact.x, cue.Contact.z) - cue.Body;
                float round = Mathf.Atan2(Mathf.Max(.05f, way.x * cue.Side), -way.y) * Mathf.Rad2Deg - 90, past = Mathf.Clamp(round - 25, 0, 45);
                round = (Mathf.Clamp(round, -50, 25) * .5f + past * .9f) * Mathf.Clamp01(way.magnitude / .5f);
                hips.x = Mathf.Min(hips.x + round, 100 + past * .5f); hips.y = Mathf.Min(hips.y + round, 92 + past * .7f); hips.z += round * .6f;
                shoulders.x = Mathf.Min(shoulders.x + round, 120 + past * .4f); shoulders.y = Mathf.Min(shoulders.y + round, 104 + past * .6f); shoulders.z += round * .4f;
            }
            aim.Pelvis = Mathf.Lerp(aim.Pelvis, toBall * StrokeTiming.Turn(early, StrokeTiming.PelvisFrom, hips.x, hips.y, hips.z), hold);
            aim.Chest = Mathf.Lerp(aim.Chest, toBall * StrokeTiming.Turn(early, StrokeTiming.ChestFrom, shoulders.x + 10 * x.Pull, shoulders.y, shoulders.z), coil);

            // The hips wait behind the point of the body, over the back foot, and go through it with the ball.
            var into = Toward(toBall * hips.y);
            float back = -Mathf.Lerp(.15f, .26f, depth), through = Mathf.Lerp(.05f, .15f, depth);
            float rock = Mathf.Sin(clock * 6.3f) * .012f * load;
            aim.Sway = into * Mathf.Lerp((back + rock) * load, through + .03f * finish, drive);
            // The front leg pushes the body away: the hips stay over it a moment after gameplay has started the way back.
            if (s <= 0) aim.Sway += Vector2.ClampMagnitude(cue.Body - x.Root, .24f) * (.7f * (1 - StrokeTiming.Between(-.12f, -.52f, s)));
            float bottom = Mathf.Lerp(Mathf.Lerp(.10f, .24f, depth), .385f, front) + (cue.Shape == CharacterView.StrokeShape.Drop ? .03f : cue.Shape == CharacterView.StrokeShape.Volley ? -.03f : 0);
            aim.Drop = Mathf.Lerp(aim.Drop, .095f + .03f * StrokeTiming.Between(StrokeTiming.TurnBy, StrokeTiming.CoilBy, early), load);
            aim.Drop = Mathf.Lerp(aim.Drop, bottom - (cue.Shape == CharacterView.StrokeShape.Lob ? .05f : .015f) * finish, drive);
            float bend = 15 + 15 * depth + 14 * Mathf.Clamp01((.75f - cue.Contact.y) / .4f);
            aim.Pitch = Mathf.Lerp(aim.Pitch, -11, load);
            aim.Pitch = Mathf.Lerp(aim.Pitch, -Mathf.Lerp(bend, 9 + 9 * depth, finish), drive);
            var side = new Vector2(cue.Side, 0) * (cue.Across ? 3 : 7 + 5 * depth);
            aim.Tilt = Vector2.Lerp(aim.Tilt, side, drive);
            // A ball beyond the arm: the trunk leans to it and the hips go the rest of the way, together with the step.
            var stretch = Stretch(x, cue, new Vector3(into.x * through, StandingHip - bottom, into.y * through), Upright(LeanTo(side) * Quaternion.Euler(-bend, toBall * shoulders.y, 0), LowestTrunk), out var bow, out var step);
            float far = StrokeTiming.Between(StrokeTiming.DriveFrom, StrokeTiming.DriveBy, early) * (1 - StrokeTiming.Between(-.06f, -.45f, early));
            aim.Sway += new Vector2(stretch.x, stretch.z) * far; aim.Drop = Mathf.Min(aim.Drop - stretch.y * far, Mathf.Max(aim.Drop, StandingHip - LowestHip)); aim.Tilt += bow * far;

            // The spots on the floor, along the way the hips face at the contact and each foot on its own side.
            if (there < .5f || cue.Offered && Run > .2f) return;
            float lead = LeadFoot == 0 ? -1 : 1, spot = toBall * hips.y, wide = open || cue.Across ? .11f : .16f;
            float behind = -Mathf.Lerp(.42f, .62f, depth), ahead = through + Mathf.Lerp(.27f, .43f, depth);
            aim.Order = new Footwork.Order
            {
                Active = !cue.Offered && s > StrokeTiming.HoldUntil - (cue.Sudden ? .08f : .04f * depth), Last = LeadFoot, LandIn = cue.Sudden ? s + StrokeTiming.SuddenStep : s - StrokeTiming.LandBefore,
                LastAt = Footwork.Place(cue.Body, spot, new Vector2(lead * wide, ahead)) + step * .8f, FirstAt = Footwork.Place(cue.Body, spot, new Vector2(-lead * wide, behind)) + step * .4f,
                LastYaw = spot - lead * 4, FirstYaw = spot + lead * 30, Stretch = step.magnitude * .7f
            };
            // The back leg follows hips that go far: left behind it would pull them down to the floor.
            var over = cue.Body + into * through + new Vector2(stretch.x, stretch.z);
            aim.Order.FirstAt = over + Vector2.ClampMagnitude(aim.Order.FirstAt - over, LongestTrail);
            // The last foot down is the one that stops the body: the lead foot, or the back one of a player who hits while still
            // running away from the ball.
            if (s > .2f || cue.Sudden) leaving = !cue.Sudden && Vector2.Dot(x.Path.After(s) - x.Path.After(s - .1f), (aim.Order.LastAt - aim.Order.FirstAt).normalized) < -.12f;
            if (leaving) aim.Order = aim.Order.Reversed();
            if (s <= 0 || coil < .25f) return;
            // Waiting for it side on: over the back foot, the front one light and close. The back foot steps out to its spot
            // just before the front one goes to the ball.
            aim.FootYaw = spot;
            Vector2 push = new Vector2(-lead * wide, Mathf.Max(behind, -.34f)), light = new Vector2(lead * (wide + .02f), push.y + .36f);
            aim.Stance = lead < 0 ? new Footwork.Stance { Left = light, Right = push, LeftYaw = 4, RightYaw = -30 } :
                new Footwork.Stance { Left = push, Right = light, LeftYaw = 30, RightYaw = -4 };
        }

        // What is missing for the racket to get to the ball from the ordinary pose of the contact: how far the hips go, the lean, and
        // how much further out the step is.
        private static Vector3 Stretch(in Input x, in StrokeCue cue, Vector3 hip, Quaternion spine, out Vector2 bow, out Vector2 step)
        {
            bow = step = Vector2.zero;
            if (x.Arm <= 0 || cue.Sudden) return Vector3.zero;
            var ball = new Vector3(cue.Contact.x - cue.Body.x, cue.Contact.y, cue.Contact.z - cue.Body.y) - hip;
            var shoulder = spine * x.Shoulder; float reach = x.Arm * .97f, missing = (ball - shoulder).magnitude - reach;
            if (missing <= 0) return Vector3.zero;
            var way = new Vector2(ball.x - shoulder.x, ball.z - shoulder.z); float off = way.magnitude;
            // The legs take it there: a trunk that is already low does not fold any further.
            float room = Mathf.Max(0, Lowest(way) - Vector3.Angle(spine * Vector3.up, Vector3.up));
            if (off > .01f) { bow = way / off * Mathf.Min(room, missing * 90); shoulder = Upright(LeanTo(bow) * spine, LowestTrunk) * x.Shoulder; }
            var gap = ball - shoulder; gap -= Vector3.ClampMagnitude(gap, reach);
            step = Vector2.ClampMagnitude(new Vector2(gap.x, gap.z), FarthestReach);
            if (x.Held)
            {
                // From where it is held to the ball the shoulder hardly has time to move: it waits within reach of both.
                var racket = x.Racket - hip; var at = shoulder + gap;
                for (int n = 0; n < 8; n++) { at = racket + Vector3.ClampMagnitude(at - racket, reach); at = ball + Vector3.ClampMagnitude(at - ball, reach); }
                gap = at - shoulder;
            }
            // Down no further than the knees go; what that leaves is gone along the floor.
            float down = Mathf.Clamp(gap.y, Mathf.Min(0, LowestHip - hip.y), x.Held ? .3f : .1f), high = ball.y - shoulder.y - down;
            var flat = new Vector2(gap.x, gap.z);
            if (down > gap.y && off > .01f)
            {
                way = new Vector2(ball.x - shoulder.x, ball.z - shoulder.z);
                flat = way * Mathf.Max(0, 1 - Mathf.Sqrt(Mathf.Max(0, reach * reach - high * high)) / way.magnitude);
            }
            flat = Vector2.ClampMagnitude(flat, FarthestReach);
            return new Vector3(flat.x, down, flat.y);
        }

        // As low as the arm may take the hips.
        public float Floor => LowestHip - .02f;
        private static float Lowest(Vector2 way) => Mathf.Lerp(LowestTrunk, LowestBack, way.sqrMagnitude > 1e-8f ? Mathf.Clamp01(way.normalized.y * 1.4f) : 0);
        private static Quaternion Upright(Quaternion spine, float most)
        {
            var up = spine * Vector3.up; float angle = Vector3.Angle(up, Vector3.up), limit = Mathf.Min(most, Lowest(new Vector2(up.x, up.z)));
            return angle <= limit ? spine : Quaternion.AngleAxis(angle - limit, Vector3.Cross(up, Vector3.up)) * spine;
        }
        // The same trunk, no lower than a player holds it, whatever has bent it.
        public Quaternion Upheld(Quaternion spine) => Upright(spine, fold.X);

        // The trunk leant that many degrees toward a side of the court.
        private static Quaternion LeanTo(Vector2 tilt)
        {
            float angle = tilt.magnitude;
            return angle > .01f ? Quaternion.AngleAxis(angle, Vector3.Cross(Vector3.up, new Vector3(tilt.x, 0, tilt.y) / angle)) : Quaternion.identity;
        }

        // Where the hand without the racket goes, in figure space, and which way its elbow points. Arm: 0 at -x, 1 at +x.
        private Spring looseX, looseY, looseZ;
        private int loose = -1;
        private float step;
        public Vector3 FreeHand(int arm, Vector3 hip, Quaternion spine, in StrokeCue cue, out Vector3 elbow)
        {
            float s = arm == 0 ? -1 : 1;
            elbow = spine * new Vector3(s * .7f, -.5f, .5f);
            var guard = new Vector3(s * .27f, .27f, -.30f);
            // Running, each arm goes with the opposite leg.
            var run = new Vector3(s * .27f, .24f + .06f * Mathf.Abs(Swing), -.10f - s * Swing * .26f);
            var hand = Vector3.Lerp(guard, run, Run * (1 - .6f * coil));
            if (cue.Exists)
            {
                float early = Early(cue), drive = StrokeTiming.Drive(early), finish = StrokeTiming.Between(0, StrokeTiming.FinishBy, early);
                // Forehand: it points at the ball while the shoulders are turned, then gets out of the way. Backhand: it helps to
                // take the racket back and opens behind as the racket comes through. Low lunges need it out for balance.
                var point = cue.Across ? new Vector3(s * .06f, .42f, -.32f) : new Vector3(s * .30f, .50f, -.40f);
                var through = cue.Across ? new Vector3(s * .66f, .52f, .24f) : new Vector3(s * .52f, .40f, .02f);
                var end = cue.Across ? new Vector3(s * .60f, .44f, .22f) : new Vector3(s * .40f, .26f, -.04f);
                hand = Vector3.Lerp(hand, point, coil * (1 - drive));
                hand = Vector3.Lerp(hand, Vector3.Lerp(through, end, finish), drive);
            }
            // The arm hangs from the trunk and follows it with its own weight: another ball, or none, changes where it goes, not where it is.
            if (loose != arm) { loose = arm; looseX.Snap(hand.x); looseY.Snap(hand.y); looseZ.Snap(hand.z); }
            hand = hip + spine * new Vector3(looseX.Step(hand.x, 22, step), looseY.Step(hand.y, 22, step), looseZ.Step(hand.z, 22, step));
            if (Rest <= 0) return hand;
            // On the thigh, as near to the knee as the arm gets.
            Vector3 shoulder = hip + spine * new Vector3(s * .205f, .50f, 0), up = Joint[arm], over = new Vector3(s * .02f, .055f, -.045f), leg = Knee[arm] - up;
            float from = .3f, to = .95f;
            for (int n = 0; n < 7; n++)
            {
                float middle = (from + to) * .5f;
                if ((up + leg * middle + over - shoulder).magnitude > .515f) to = middle; else from = middle;
            }
            elbow = Vector3.Lerp(elbow, spine * new Vector3(s, .1f, .25f), Rest);
            return Vector3.Lerp(hand, up + leg * from + over, Rest);
        }

        // The hips over the feet: they never rise above what the planted legs can reach.
        private void Balance(in Input x)
        {
            var ahead = Toward(pelvis.X);
            float left = Vector2.Dot(Feet.Feet[0].At - x.Root, ahead), right = Vector2.Dot(Feet.Feet[1].At - x.Root, ahead);
            // A foot that came along with a straight leg did so after this: in a pause it is not read again.
            if (x.Dt > 0) Swing = Mathf.Clamp((right - left) / .6f, -1, 1);
            // Down when a foot passes under the body, up when the legs are apart: the weight of every step.
            float bounce = (Mathf.Abs(Swing) - .5f) * .035f * Run;
            float alive = Mathf.Sin(breath) * (.006f + .012f * x.Tired) * (1 - Run) * (1 - Drive);
            var hip = new Vector3(swayX.X, StandingHip - drop.X + bounce + alive + x.SplitHip, swayZ.X);
            // Not under the height of a bent knee, whatever the leg behind would need: its foot comes along instead.
            float knee = Mathf.Lerp(.48f, .42f, Frontness(root.y)); hip.y = Mathf.Max(hip.y, knee); float spare = hip.y - knee;
            low.Step(Mathf.Min(Sink(hip, x.Path), spare), 24, x.Dt); low.X = Mathf.Min(low.X, spare); hip.y -= low.X;
            Hip = hip;
            var lean = LeanTo(new Vector2(tiltX.X, tiltZ.X));
            Lean = lean; Spine = Upheld(lean * Quaternion.Euler(pitch.X, chest.X, 0));
        }

        // How far down the feet hold them. A foot that is about to land already counts: the body goes down with the step.
        private float Sink(Vector3 hip, RootPath path)
        {
            float sink = 0; var turn = Quaternion.Euler(0, pelvis.X, 0);
            for (int i = 0; i < 2; i++)
            {
                var foot = Feet.Feet[i]; float share = 1;
                if (!foot.Down)
                {
                    share = Smooth(.1f, 1, foot.Phase); foot = Feet.Coming(i, out float left);
                    foot.At += root - path.After(left);
                }
                var joint = hip + turn * new Vector3(i == 0 ? -HipJoint : HipJoint, 0, 0); float least = float.MaxValue;
                // With the heel as high as it helps.
                for (int angle = 0; angle <= 48; angle += 12)
                {
                    var ankle = AnkleOf(foot, angle); float flat = new Vector2(ankle.x - joint.x, ankle.z - joint.z).sqrMagnitude;
                    least = Mathf.Min(least, hip.y - ankle.y - Mathf.Sqrt(Mathf.Max(.01f, LegReach * LegReach - flat)));
                }
                sink = Mathf.Max(sink, share * least);
            }
            return sink;
        }

        // The ankle of a shoe on the floor, rolled over its toes (positive pitch) or over its heel (negative).
        private Vector3 AnkleOf(in Footwork.Foot foot, float roll)
        {
            var pivot = new Vector3(0, 0, roll >= 0 ? -ToePivot : HeelPivot);
            var ankle = pivot + Quaternion.Euler(-roll, 0, 0) * (new Vector3(0, AnkleHeight, 0) - pivot);
            return new Vector3(foot.At.x - root.x, foot.Height, foot.At.y - root.y) + Quaternion.Euler(0, foot.Yaw, 0) * ankle;
        }

        // The legs, once the hips are final (the racket arm may still have pulled them). Heel: how much the finish of a stroke
        // lifts the back heel, 0 .. 1.
        public void SolveLegs(Vector3 hip, float heel)
        {
            var turn = Quaternion.Euler(0, pelvis.X, 0);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1; ref var foot = ref Feet.Feet[i];
                Joint[i] = hip + turn * new Vector3(side * HipJoint, 0, 0);
                // The heel comes up when a body on its way has gone over the toes, and further if the leg needs it.
                float behind = Vector2.Dot(new Vector2(hip.x, hip.z) + root - foot.At, Toward(foot.Yaw));
                float raise = 34 * Smooth(.12f, .52f, behind) * (1 - .8f * Load) * Mathf.Max(Run, Drive);
                if (i == LeadFoot) raise = Mathf.Max(raise, 20 * Load); else raise += 14 * heel;
                if (foot.Down)
                {
                    // It goes on from the way it came down. The whole sole is on the floor before the heel comes up.
                    float next = Mathf.MoveTowards(roll[i], Mathf.Max(0, raise), step * RollSpeed);
                    if (step > 0) roll[i] = Mathf.MoveTowards(roll[i], Reached(foot, Joint[i], roll[i] < 0 && next > 0 ? 0 : next), step * FastestRoll);
                    lifted[i] = roll[i];
                }
                else
                {
                    // It leaves the floor as it was, and one that comes down behind the body lands on its toes.
                    float kept = lifted[i] * (1 - Smooth(0, .45f, foot.Phase)), swung = kept < 0 ? foot.Pitch + kept : Mathf.Max(foot.Pitch, kept);
                    var landed = foot; landed.Height = 0;
                    roll[i] = Mathf.Lerp(swung, Reached(landed, Joint[i], raise > 1 ? raise : foot.Pitch), Smooth(.55f, 1, foot.Phase));
                }
                var ankle = AnkleOf(foot, roll[i]);
                // The longest lunges: the leg behind is straight and the body still goes on. Its foot leaves the floor, the toes last, and comes
                // along until the body stops.
                ankle.y += off[i];
                var after = new Vector2(Joint[i].x - ankle.x, Joint[i].z - ankle.z); float high = Joint[i].y - ankle.y, missing = after.magnitude - Mathf.Sqrt(Mathf.Max(.01f, LegReach * LegReach - high * high));
                if (step > 0 && foot.Down && missing > .001f)
                {
                    after *= missing / after.magnitude; foot.At += after; float up = Mathf.Min(missing * .5f, .05f - off[i]); off[i] += up;
                    ankle += new Vector3(after.x, up, after.y);
                }
                else { float down = Mathf.Min(off[i], step * .4f); off[i] -= down; ankle.y -= down; }
                var pose = Quaternion.Euler(0, foot.Yaw, 0) * Quaternion.Euler(-roll[i], 0, 0);
                var knee = Quaternion.Euler(0, Mathf.LerpAngle(pelvis.X, foot.Yaw, .5f), 0) * new Vector3(side * .16f, 0, -1);
                Knee[i] = VisualKit.Joint(Joint[i], ankle, ThighLength, ShinLength, knee, out var end);
                Ankle[i] = end; Shoe[i] = pose; ShoeAt[i] = end + pose * new Vector3(0, -.03f, -.05f);
            }
        }

        // Where the soft shadow belongs: under the feet and the hips, long when the legs are apart. Nothing at all for a player
        // who stands, whose shadow is the one it always was. Stretch in metres along Yaw.
        public void Shade(out Vector3 shift, out float yaw, out float stretch)
        {
            const float slack = .05f;
            var a = Feet.Feet[0].At - root; var b = Feet.Feet[1].At - root;
            var under = (a + b) * .3f + new Vector2(Hip.x, Hip.z) * .4f; float off = under.magnitude;
            under = off > slack ? under * ((off - slack) / off) : Vector2.zero;
            shift = new Vector3(under.x, 0, under.y);
            var apart = b - a;
            stretch = Mathf.Max(0, apart.magnitude - .58f);
            // The quad is long across the court: it turns with the feet as they open.
            yaw = stretch > 0 ? -Mathf.Atan2(apart.y, apart.x) * Mathf.Rad2Deg * Smooth(0, .22f, stretch) : 0;
        }

        // The first roll from the wanted one that lets the leg reach the ankle, or else the best there is: over the toes under a body that is
        // above the foot or has gone past it, over the heel under one that goes back from it.
        private float Reached(in Footwork.Foot foot, Vector3 joint, float wanted)
        {
            float Far(in Footwork.Foot at, float angle) => (AnkleOf(at, angle) - joint).magnitude;
            if (Far(foot, wanted) <= LegReach) return wanted;
            // Which way brings the ankle nearer; a sole that is already rolling goes on the same way.
            var up = joint - AnkleOf(foot, 0); float back = -Vector2.Dot(new Vector2(up.x, up.z), Toward(foot.Yaw));
            float way = wanted > 2 ? 1 : wanted < -2 && back > 0 || back > .69f * up.y ? -1 : 1, most = way > 0 ? 62 - wanted : 32 + wanted;
            const float part = 5; float before = 0, best = 0, nearest = float.MaxValue;
            for (float turn = 0; turn < most; before = turn)
            {
                turn = Mathf.Min(turn + part, most); float far = Far(foot, wanted + way * turn);
                if (far <= LegReach)
                {
                    for (int n = 0; n < 6; n++) { float middle = (before + turn) * .5f; if (Far(foot, wanted + way * middle) > LegReach) before = middle; else turn = middle; }
                    return wanted + way * turn;
                }
                if (far < nearest) { nearest = far; best = turn; }
            }
            float low = Mathf.Max(0, best - part), high = Mathf.Min(most, best + part);
            for (int n = 0; n < 6; n++)
            {
                float third = (high - low) / 3;
                if (Far(foot, wanted + way * (low + third)) > Far(foot, wanted + way * (high - third))) low += third; else high -= third;
            }
            return wanted + way * (low + high) * .5f;
        }
    }
}
