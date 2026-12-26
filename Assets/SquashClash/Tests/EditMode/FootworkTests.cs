using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;

namespace SquashClash.Core.Tests
{
    // Titan Motion: the step planner alone. A real PlayerBody runs around the court with the game's own settings and tempo;
    // the feet are put down on the floor of that court and must stay where they land.
    public sealed class FootworkTests
    {
        private const float Tempo = .65f;
        private const int StepHz = 120;
        private static MoveSettings Settings => new MoveSettings(12, 4.8f, 16, .01f, StepHz);
        private static readonly Vector2 Home = new Vector2(3.2f, 5.5f);
        // Short, deep, lateral and back to the T: every direction, with turns before the body has stopped.
        private static readonly (Vector2 target, float seconds)[] Tour =
        {
            (new Vector2(1.2f, 1.9f), 1.9f), (Home, 1.0f), (new Vector2(5.4f, 5.2f), 1.1f), (Home, .5f), (new Vector2(1.1f, 8.2f), 1.8f),
            (Home, 1.6f), (new Vector2(3.6f, 5.1f), .8f), (new Vector2(5.2f, 2.2f), .6f), (new Vector2(1.4f, 6.8f), 1.9f), (Home, 2.2f)
        };
        private sealed class Sample { public Footwork.Foot Left, Right; public Vector2 Root; public float Speed; }

        private static Footwork.Stance Ready => new Footwork.Stance
            { Left = new Vector2(-.24f, 0), Right = new Vector2(.24f, 0), LeftYaw = 12, RightYaw = -12 };

        // The body steps whole simulation steps and is drawn between them, as the game does.
        private sealed class Runner
        {
            public readonly PlayerBody Body = new PlayerBody(PlayerId.Human, Home, Settings);
            public readonly Footwork Feet = new Footwork();
            public Footwork.Stance Stance = Ready;
            public Footwork.Order Stroke;
            private readonly RootPath path = new RootPath();
            private double carry;
            public Vector2 Root => Body.Position - Body.Velocity * ((1 - (float)carry) / StepHz);
            public void Frame(float dt)
            {
                carry += dt * Tempo * StepHz;
                for (; carry >= 1; carry--) Body.Step();
                path.Follow(Body, StepHz * Tempo);
                var velocity = Body.Velocity * Tempo;
                float yaw = velocity.magnitude > .4f && velocity.y < .3f * velocity.magnitude ? Mathf.Atan2(-velocity.x, -velocity.y) * Mathf.Rad2Deg : 0;
                Feet.Step(dt, new Footwork.Frame { Root = Root, Velocity = velocity, Yaw = yaw, Path = path, Stance = Stance, Stroke = Stroke });
            }
            public Sample Read() => new Sample { Left = Feet.Feet[0], Right = Feet.Feet[1], Root = Root, Speed = Body.Speed * Tempo };
        }

        private static List<Sample> Run(float dt)
        {
            var runner = new Runner();var samples = new List<Sample>();
            for (int i = 0; i < 30; i++) runner.Frame(dt);
            foreach (var (target, seconds) in Tour)
            {
                runner.Body.MoveTo(target, 21, BodyPhase.Approaching, BodyPhase.Set);
                for (float t = 0; t < seconds; t += dt) { runner.Frame(dt); samples.Add(runner.Read()); }
            }
            return samples;
        }

        [Test] public void AFootOnTheFloor_NeverSlides([Values(30, 60, 120)] int fps)
        {
            var samples = Run(1f / fps);float worst = 0;int planted = 0;
            for (int i = 1; i < samples.Count; i++)
            {
                if (samples[i].Left.Down && samples[i - 1].Left.Down) { planted++;worst = Mathf.Max(worst, (samples[i].Left.At - samples[i - 1].Left.At).magnitude); }
                if (samples[i].Right.Down && samples[i - 1].Right.Down) { planted++;worst = Mathf.Max(worst, (samples[i].Right.At - samples[i - 1].Right.At).magnitude); }
            }
            Assert.That(planted, Is.GreaterThan(samples.Count / 2), "feet spend time on the floor");
            Assert.That(worst, Is.LessThan(1e-4f), "a planted foot stays where it landed");
        }

        [Test] public void TheFeetKeepUpWithTheBody_AndNeverJump()
        {
            var samples = Run(1f / 60);float far = 0, jump = 0;
            for (int i = 1; i < samples.Count; i++)
            {
                foreach (var foot in new[] { samples[i].Left, samples[i].Right }) if (foot.Down) far = Mathf.Max(far, (foot.At - samples[i].Root).magnitude);
                jump = Mathf.Max(jump, Mathf.Max((samples[i].Left.At - samples[i - 1].Left.At).magnitude, (samples[i].Right.At - samples[i - 1].Right.At).magnitude));
            }
            Assert.That(far, Is.LessThan(.68f), "a planted foot is never further from the body than a leg can reach");
            Assert.That(jump, Is.LessThan(.17f), "a swinging foot travels, it does not jump");
        }

        [Test] public void AtTopSpeed_TheFeetAlternateAtARunningCadence()
        {
            var runner = new Runner();runner.Body.Teleport(new Vector2(.8f, 9f));for (int i = 0; i < 30; i++) runner.Frame(1f / 60);
            runner.Body.MoveTo(new Vector2(5.6f, 1f), 0, BodyPhase.Approaching, BodyPhase.Set);
            for (int i = 0; i < 45; i++) runner.Frame(1f / 60);
            var order = new List<int>();var was = new[] { true, true };int from = runner.Feet.Steps;
            for (int i = 0; i < 90; i++)
            {
                runner.Frame(1f / 60);
                for (int f = 0; f < 2; f++) { if (was[f] && !runner.Feet.Feet[f].Down) order.Add(f);was[f] = runner.Feet.Feet[f].Down; }
            }
            Assert.That(runner.Feet.Steps - from, Is.InRange(5, 8), "steps in a second and a half at top speed");
            for (int i = 1; i < order.Count; i++) Assert.That(order[i], Is.Not.EqualTo(order[i - 1]), "left, right, left: step " + i);
        }

        [Test] public void Standing_TakesNoSteps()
        {
            var runner = new Runner();for (int i = 0; i < 60; i++) runner.Frame(1f / 60);
            int steps = runner.Feet.Steps;Assert.That(steps, Is.Zero, "it was put down in its stance");
            for (int i = 0; i < 240; i++) runner.Frame(1f / 60);
            Assert.That(runner.Feet.Steps, Is.EqualTo(steps));
            Assert.That(runner.Feet.Feet[0].At.x, Is.LessThan(Home.x));Assert.That(runner.Feet.Feet[1].At.x, Is.GreaterThan(Home.x));
        }

        [Test] public void AfterEveryRun_TheFeetEndInTheirStance_OnTheirOwnSide()
        {
            var runner = new Runner();
            foreach (var target in new[] { new Vector2(1.2f, 1.9f), new Vector2(5.4f, 5.2f), new Vector2(1.1f, 8.2f), Home })
            {
                runner.Body.MoveTo(target, 0, BodyPhase.Approaching, BodyPhase.Set);
                int steps = runner.Feet.Steps;
                for (int i = 0; i < 200; i++) runner.Frame(1f / 60);
                Assert.That(runner.Feet.Steps - steps, Is.GreaterThanOrEqualTo(2), "it walked there");
                Assert.That((runner.Feet.Feet[0].At - Footwork.Place(target, 0, Ready.Left)).magnitude, Is.LessThan(.11f), "left foot at " + target);
                Assert.That((runner.Feet.Feet[1].At - Footwork.Place(target, 0, Ready.Right)).magnitude, Is.LessThan(.11f), "right foot at " + target);
            }
        }

        [Test] public void WithoutTime_NothingMoves()
        {
            var runner = new Runner();for (int i = 0; i < 20; i++) runner.Frame(1f / 60);
            runner.Body.MoveTo(new Vector2(1.2f, 1.9f), 0, BodyPhase.Approaching, BodyPhase.Set);
            int moving = 0;
            for (int i = 0; i < 90; i++)
            {
                runner.Frame(1f / 60);var before = runner.Read();runner.Frame(0);var after = runner.Read();
                Assert.That(after.Left, Is.EqualTo(before.Left));Assert.That(after.Right, Is.EqualTo(before.Right));
                if (!before.Left.Down || !before.Right.Down) moving++;
            }
            Assert.That(moving, Is.GreaterThan(20), "paused in the middle of real steps");
        }

        // The stroke orders a step: the lead foot is on its spot just before the ball arrives, whatever the feet were doing and wherever the
        // spot goes while the foot is in the air.
        [Test] public void AnOrderedStep_LandsOnTime_FromAStanceAndFromARun([Values(0f, .35f, .7f)] float waits, [Values(0, 1)] int lead, [Values(0f, .2f)] float shifts)
        {
            var target = new Vector2(1.6f, 2.2f);var probe = new PlayerBody(PlayerId.Human, Home, Settings);
            float arrives = probe.StepsToReach(target, 21, out _) / (StepHz * Tempo), contact = arrives + waits, dt = 1f / 60;
            var runner = new Runner();for (int i = 0; i < 30; i++) runner.Frame(dt);
            runner.Body.MoveTo(target, 21, BodyPhase.Approaching, BodyPhase.Set);
            float side = lead == 0 ? -1 : 1;
            var planned = Footwork.Place(target, 40, new Vector2(side * .12f, .40f));var leadAt = planned;var rearAt = Footwork.Place(target, 40, new Vector2(-side * .12f, -.46f));
            float landed = float.NaN;bool rearDown = false;
            for (float t = dt; t < contact; t += dt)
            {
                leadAt = planned + new Vector2(.8f, .6f) * (shifts * Mathf.Clamp01((.45f - contact + t) / .3f));
                runner.Stroke = new Footwork.Order { Active = contact - t < .9f, Last = lead, LastAt = leadAt, FirstAt = rearAt, LastYaw = 40, FirstYaw = 70, LandIn = contact - t - .06f };
                runner.Frame(dt);
                var foot = runner.Feet.Feet[lead];
                bool on = foot.Down && (foot.At - leadAt).magnitude < .02f;
                if (on && float.IsNaN(landed)) landed = contact - t;
                rearDown = runner.Feet.Feet[1 - lead].Down;
            }
            Assert.That(landed, Is.Not.NaN, "the lead foot reached its spot");
            Assert.That(landed, Is.InRange(.02f, .16f), "it lands just before the contact, not long before it");
            Assert.That(rearDown, Is.True, "over a planted back foot");
        }

        // The body at the hit does not depend on how many pictures a second the phone draws: at 60, the game's rate, it is the same to the
        // eye; at 30 the back foot may come down one picture apart.
        [Test] public void AtTheContact_TheBodyIsTheSame_AtEveryFrameRate([Values(-1f, 1f)] float side, [Values(false, true)] bool across)
        {
            (Vector3 hip, Quaternion spine, Vector2 lead, Vector2 back) At(int fps)
            {
                float dt = 1f / fps; const float contact = 1.5f; var target = new Vector2(1.9f, 2.6f);
                var body = new PlayerBody(PlayerId.Rival, Home, Settings); var path = new RootPath(); var motion = new AthleteMotion();
                body.MoveTo(target, 6, BodyPhase.Approaching, BodyPhase.Set);
                var cue = new StrokeCue
                {
                    Exists = true, Body = target, Contact = new Vector3(target.x + side * .8f, .45f, target.y - .35f), Side = side, Across = across, Depth = .8f, Shape = CharacterView.StrokeShape.Drive
                };
                double carry = 0;
                // The last picture is the one of the contact.
                for (int left = Mathf.RoundToInt(contact * fps); left >= 0; left--)
                {
                    var root = body.Position - body.Velocity * ((1 - (float)carry) / StepHz); cue.Seconds = Mathf.Max(left * dt, 1e-4f); path.Follow(body, StepHz * Tempo, 1 - (float)carry);
                    motion.Step(new AthleteMotion.Input
                    {
                        Dt = dt, Root = root, Velocity = body.Velocity * Tempo, Target = body.Target, Path = path, Approaching = true, Ready = true, Crouch = .05f, Stroke = cue
                    });
                    motion.SolveLegs(motion.Hip, 0);
                    for (carry += dt * Tempo * StepHz; carry >= 1; carry--) body.Step();
                }
                return (motion.Hip, motion.Spine, motion.Feet.Feet[motion.LeadFoot].At, motion.Feet.Feet[1 - motion.LeadFoot].At);
            }
            var fine = At(120);
            foreach (int fps in new[] { 30, 60 })
            {
                var one = At(fps); string all = $"{fps}: hips {(one.hip - fine.hip).magnitude * 100:F1} cm, trunk {Quaternion.Angle(one.spine, fine.spine):F1} degrees, feet {(one.lead - fine.lead).magnitude * 100:F1} and {(one.back - fine.back).magnitude * 100:F1} cm";
                TestContext.WriteLine(all);
                float slack = fps == 60 ? 1 : 4;
                Assert.That((one.hip - fine.hip).magnitude, Is.LessThan(.015f * slack), all); Assert.That(Quaternion.Angle(one.spine, fine.spine), Is.LessThan(2 * slack), all);
                Assert.That((one.lead - fine.lead).magnitude, Is.LessThan(.02f), all); Assert.That((one.back - fine.back).magnitude, Is.LessThan(.02f * slack), all);
            }
        }

        // The rival volleys without stopping: the ball is met a metre ahead of a body that still runs to the back wall.
        [Test] public void HittingOnTheWayBack_TheBackFootLandsLast_AndTheHipsStayUp([Values(-1f, 1f)] float side, [Values(false, true)] bool across)
        {
            const float dt = 1f / 60, contact = .8f;
            var body = new PlayerBody(PlayerId.Rival, new Vector2(3.6f, 5.4f), Settings); var path = new RootPath(); var motion = new AthleteMotion();
            body.MoveTo(new Vector2(3.2f, 8.8f), 6, BodyPhase.Approaching, BodyPhase.Set);
            var there = body.Clone(); for (int i = 0; i < Mathf.RoundToInt(contact * Tempo * StepHz); i++) there.Step();
            Assert.That(there.Speed, Is.GreaterThan(4), "it is still running");
            var cue = new StrokeCue
            {
                Exists = true, Body = there.Position, Contact = new Vector3(there.Position.x + side * .25f, .8f, there.Position.y - .95f), Side = side, Across = across, Depth = .5f,
                Shape = CharacterView.StrokeShape.Volley
            };
            double carry = 0; float lowest = 9; Vector2 root = default;
            for (float left = contact; left > 0; left -= dt)
            {
                root = body.Position - body.Velocity * ((1 - (float)carry) / StepHz); cue.Seconds = left; path.Follow(body, StepHz * Tempo, 1 - (float)carry);
                motion.Step(new AthleteMotion.Input
                {
                    Dt = dt, Root = root, Velocity = body.Velocity * Tempo, Target = body.Target, Path = path, Approaching = true, Ready = true, Crouch = .05f, Stroke = cue
                });
                motion.SolveLegs(motion.Hip, 0); lowest = Mathf.Min(lowest, motion.Hip.y);
                for (carry += dt * Tempo * StepHz; carry >= 1; carry--) body.Step();
            }
            var lead = motion.Feet.Feet[motion.LeadFoot]; var back = motion.Feet.Feet[1 - motion.LeadFoot];
            Assert.That(lowest, Is.GreaterThan(.5f), "it does not sit down between its feet");
            Assert.That(back.At.y, Is.GreaterThan(root.y + .1f), "the back foot is there to stop the body");
            Assert.That(lead.At.y, Is.LessThan(root.y - .1f), "and the lead foot is on the side of the ball");
        }

        // After the hit the game sends the body off at once, here over its front leg: the back foot goes along, or the leg it leaves behind
        // would pull the hips down in the middle of the way up.
        [Test] public void RunningOffALunge_TheBackFootComesAlong_AndTheHipsOnlyRise([Values(-1f, 1f)] float side)
        {
            const float dt = 1f / 60, contact = 1.2f; var stand = new Vector2(3.2f - side * .97f, 5.45f);
            var body = new PlayerBody(PlayerId.Human, stand, Settings); var path = new RootPath(); var motion = new AthleteMotion();
            var cue = new StrokeCue
            {
                Exists = true, Body = stand, Contact = new Vector3(stand.x + side * .6f, .37f, stand.y + .52f), Side = side, Across = true, Depth = .8f, Shape = CharacterView.StrokeShape.Drive
            };
            double carry = 0; float high = 0, drop = 0, trail = 0; bool sent = false;
            for (float left = contact; left > -.5f; left -= dt)
            {
                if (left <= 0 && !sent) { sent = true; body.MoveTo(new Vector2(3.2f, 5.465f), 6, BodyPhase.Recovering, BodyPhase.Waiting); }
                var root = body.Position - body.Velocity * ((1 - (float)carry) / StepHz); cue.Seconds = left; path.Follow(body, StepHz * Tempo, 1 - (float)carry);
                motion.Step(new AthleteMotion.Input
                {
                    Dt = dt, Root = root, Velocity = body.Velocity * Tempo, Target = body.Target, Path = path, Approaching = !sent, Ready = true, Crouch = .05f, Stroke = cue
                });
                motion.SolveLegs(motion.Hip, 0);
                if (left < -.05f)
                {
                    high = Mathf.Max(high, motion.Hip.y); drop = Mathf.Max(drop, high - motion.Hip.y);
                    foreach (var foot in motion.Feet.Feet) if (foot.Down) trail = Mathf.Max(trail, (root - foot.At).magnitude);
                }
                for (carry += dt * Tempo * StepHz; carry >= 1; carry--) body.Step();
            }
            string all = $"the hips drop {drop * 100:F1} cm on the way up, a planted foot is left {trail:F2} m behind"; TestContext.WriteLine(all);
            Assert.That(drop, Is.LessThan(.03f), all); Assert.That(trail, Is.LessThan(.68f), all);
        }

        // A ball that was met right behind the back: the racket comes round by the side of the stroke and across the front.
        [Test] public void FromBehindTheBack_TheRacketComesRoundTheSideOfTheStroke([Values(-1f, 1f)] float side)
        {
            var round = new RoundTheBody(new Vector3(0, .6f, 0), Quaternion.identity); float least = 9;
            Vector3 from = new Vector3(-side * .10f, .9f, .32f), to = new Vector3(-side * .45f, 1.7f, -.40f);
            for (float share = .25f; share < .7f; share += .05f) least = Mathf.Min(least, round.Between(from, to, share, side).x * side);
            Assert.That(least, Is.GreaterThan(0), "it never goes behind the back");
        }

        // From one place behind the back to another one next to it there is no need to go round the front.
        [Test] public void BehindTheBack_TheRacketTakesTheShortWay([Values(-1f, 1f)] float side, [Values(-1f, 0f, 1f)] float stroke)
        {
            var round = new RoundTheBody(new Vector3(0, .6f, 0), Quaternion.identity); float worst = 0;
            Vector3 from = new Vector3(side * .03f, 1.1f, .40f), to = new Vector3(-side * .02f, 1.2f, .42f), at = from;
            for (int i = 1; i <= 20; i++) { var next = round.Between(from, to, i / 20f, stroke); worst = Mathf.Max(worst, (next - at).magnitude); at = next; }
            Assert.That(worst, Is.LessThan(.03f), "metres in a twentieth of the way");
        }

        // Two players on their way to the next point from anywhere on the court: they go round each other, and are there in time.
        [Test] public void TwoPlayersWalking_GoRoundEachOther_AndArrive()
        {
            var random = new System.Random(20261226); float Any(float from, float to) => from + (float)random.NextDouble() * (to - from);
            int close = 0, late = 0, pauses = 0; float least = 9, dt = 1f / 60; string where = "";
            while (pauses < 3000)
            {
                var one = new Stroll { At = new Vector2(Any(.6f, 5.8f), Any(2.6f, 9.1f)), Velocity = new Vector2(Any(-2, 2), Any(-2, 2)) };
                var two = new Stroll { At = new Vector2(Any(.6f, 5.8f), Any(2.6f, 9.1f)), Velocity = new Vector2(Any(-2, 2), Any(-2, 2)) };
                if ((one.At - two.At).magnitude < 1) continue;
                // One serves, from the box of either side; the other one waits for the serve at the back of the other side. A player has 1.1 s to be in
                // its box; the rival, until it bounces the ball.
                pauses++; bool right = random.Next(2) == 0, rival = random.Next(2) == 0; float left = rival ? 2.5f : 3, near = 9; string from = $"{one.At:F1} and {two.At:F1}";
                var box = new Vector2(right ? .9f : 5.5f, 5.79f) - new Vector2((rival || !right ? 1 : -1) * .36f, 0); var back = new Vector2(right ? 4.8f : 1.6f, 7.65f);
                for (; left > 0; left -= dt)
                {
                    Vector2 a = one.At, va = one.Velocity;
                    one.Step(box, rival ? left - 1.35f : left - 1.9f, two.At, two.Velocity, dt); two.Step(back, left - .6f, a, va, dt); near = Mathf.Min(near, (one.At - two.At).magnitude);
                }
                if (near < .4f) close++; if (one.Left > .3f || two.Left > .5f) late++;
                if (near < least) { least = near; where = from; }
            }
            Debug.Log($"walks: {close} of {pauses} pass closer than 40 cm, {late} late, the closest {least:F2} m from {where}");
            Assert.That(late, Is.Zero, "one of them is not there in time"); Assert.That(close, Is.LessThanOrEqualTo(3), $"of {pauses}, the closest {least:F2} m from {where}");
        }

        // The feet are put down where the walk will be: how it speeds up, goes round the other one and stops.
        [Test] public void AWalk_IsForecast_AsItWillGo()
        {
            var random = new System.Random(26); float Any(float from, float to) => from + (float)random.NextDouble() * (to - from);
            var path = new RootPath(); float sum = 0, dt = 1f / 60; int count = 0, wrong = 0; const int ahead = 12;
            for (int walk = 0; walk < 300; walk++)
            {
                var one = new Stroll { At = new Vector2(Any(.6f, 5.8f), Any(2.6f, 9.1f)) }; var two = new Stroll { At = new Vector2(Any(.6f, 5.8f), Any(2.6f, 9.1f)) }; if ((one.At - two.At).magnitude < 1) continue;
                var told = new List<Vector2>(); float left = 2.5f;
                for (int i = 0; left > 0; i++, left -= dt)
                {
                    Vector2 a = one.At, va = one.Velocity; one.Step(new Vector2(5.14f, 5.79f), left - 1.35f, two.At, two.Velocity, dt); two.Step(new Vector2(1.6f, 7.65f), left - .6f, a, va, dt);
                    if (i >= ahead) { float off = (told[i - ahead] - one.At).magnitude; sum += off; count++; if (off > .05f) wrong++; }
                    path.Follow(one); told.Add(path.After(ahead * dt));
                }
            }
            // It cannot know that the other one is about to change its course.
            Debug.Log($"forecast of a walk, a fifth of a second ahead: {sum / count * 100:F2} cm off on average, over 5 cm in {100f * wrong / count:F2} % of the frames");
            Assert.That(sum / count, Is.LessThan(.01f), "metres, on average"); Assert.That((float)wrong / count, Is.LessThan(.01f), "share of the frames that are off by more than 5 cm");
        }

        [Test] public void ARacketTakenRoundTheBody_ArrivesWhereItWasSent_ByTheChestToo()
        {
            var round = new RoundTheBody(new Vector3(0, .6f, 0), Quaternion.identity);
            foreach (float side in new[] { -1f, 1f })
            foreach (float near in new[] { .12f, .22f, .30f, .45f })
            {
                Vector3 at = new Vector3(side * .30f, .9f, -.05f), to = new Vector3(side * near * .6f, 1.0f, -near * .8f);
                for (int i = 0; i < 60; i++) at = round.Between(at, to, .3f);
                Assert.That((at - to).magnitude, Is.LessThan(.002f), $"side {side}, {near} m from the middle of the body");
            }
        }

        // From behind the back to a ball at the feet or by the other hip the straight way is through the body.
        [Test] public void ARacketTakenToAJammedBall_GoesRoundTheFrontOfTheBody()
        {
            var hip = new Vector3(0, .55f, 0); var round = new RoundTheBody(hip, Quaternion.identity); int jammed = 0;
            foreach (float side in new[] { -1f, 1f })
            for (float away = -.2f; away < .65f; away += .1f)
            for (float z = -.7f; z < -.3f; z += .1f)
            {
                Vector3 back = new Vector3(side * .30f, 1.5f, .38f), ball = new Vector3(side * away, .3f, z), line = RacketPath.Line(side, .18f), at = back; float near = 9, top = 0; string which = $"side {side}, ball at {ball}";
                bool through = RacketPath.ThroughTheBody(back, ball, line, round); if (through) jammed++;
                for (int n = 0; n <= 12; n++)
                {
                    var next = RacketPath.Before(back, ball, line, Mathf.Max(0, .19f - n / 60f), round, round, side, through); top = Mathf.Max(top, (next - at).magnitude * 60); at = next;
                    if (at.y > hip.y && at.y < hip.y + .5f) near = Mathf.Min(near, new Vector2(at.x, at.z).magnitude);
                }
                Assert.That((at - ball).magnitude, Is.LessThan(.001f), which); Assert.That(near, Is.GreaterThan(.18f), which); Assert.That(top, Is.LessThan(40), which);
            }
            Assert.That(jammed, Is.InRange(8, 60), "balls the straight way does not get to");
        }

        // A ball met late can be behind the player: the racket leaves it round the side it was hit on, not in one frame round the other.
        [Test] public void AfterABallMetBehindTheBody_TheRacketComesRoundTheSideOfTheStroke()
        {
            // The hips stand still, or go on to one side while the racket comes round.
            int fast = 0, balls = 0; float worst = 0; string where = "";
            foreach (var hips in new[] { Vector3.zero, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            foreach (float side in new[] { -1f, 1f })
            foreach (float height in new[] { .2f, .6f, 1.2f })
            for (float x = 0; x < .75f; x += .1f)
            for (float z = -.6f; z < .95f; z += .1f)
            {
                var ball = new Vector3(side * x, height, z); if (new Vector2(x, z).magnitude < .3f) continue;
                var at = ball; float top = 0; balls++;
                for (int n = 1; n <= 18; n++)
                {
                    var round = new RoundTheBody(new Vector3(0, .6f, 0) + hips * (n / 60f), Quaternion.identity);
                    var next = RacketPath.After(ball, new Vector3(-side * .45f, 1.25f, -.35f), RacketPath.Line(side, .18f), n / 60f, 1, round, new RoundTheBody(new Vector3(0, .6f, 0), Quaternion.identity), side);
                    top = Mathf.Max(top, (next - at).magnitude * 60); at = next;
                }
                if (top > 40) fast++; if (top > worst) { worst = top; where = $"{worst:F0} m/s from a ball at {ball}, hips {hips:F0}"; }
            }
            Assert.That(fast, Is.Zero, $"{fast} of {balls} balls, {where}");
        }

        [Test] public void AHop_LiftsBothFeet_AndLandsWider()
        {
            var runner = new Runner();for (int i = 0; i < 30; i++) runner.Frame(1f / 60);
            float width = Mathf.Abs(runner.Feet.Feet[1].At.x - runner.Feet.Feet[0].At.x);
            runner.Feet.Hop();bool air = false;float widest = 0;
            for (int i = 0; i < 24; i++)
            {
                runner.Frame(1f / 60);air |= !runner.Feet.Feet[0].Down && !runner.Feet.Feet[1].Down;
                if (runner.Feet.Feet[0].Down && runner.Feet.Feet[1].Down) widest = Mathf.Max(widest, Mathf.Abs(runner.Feet.Feet[1].At.x - runner.Feet.Feet[0].At.x));
            }
            Assert.That(air, Is.True);Assert.That(widest, Is.GreaterThanOrEqualTo(width + .15f));
        }

        [Test] public void ATeleport_PutsTheFeetUnderTheBody_WithoutASingleStep()
        {
            var runner = new Runner();for (int i = 0; i < 30; i++) runner.Frame(1f / 60);
            int steps = runner.Feet.Steps;runner.Body.Teleport(new Vector2(1, 8));runner.Frame(1f / 60);
            Assert.That(runner.Feet.Steps, Is.EqualTo(steps));
            Assert.That((runner.Feet.Feet[0].At - Footwork.Place(new Vector2(1, 8), 0, Ready.Left)).magnitude, Is.LessThan(.01f));
        }
    }
}
