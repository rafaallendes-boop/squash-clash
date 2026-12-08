using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // SP-57 «Recepción del saque» (docs/superpowers/specs/2026-12-08-recepcion-del-saque.md), criteria (c) to (g), (i) and P9.
    // The runs are driven by hand (Cycle / Tick), as the spec's section 4 says. The reference is written here from the
    // director's own calls; ServeDrillBalls and ShotDrillMode are never the oracle.
    public sealed class ZServeDrillTests : ZFirstRunFixture
    {
        private const string LaunchKey = "practice.launch";
        private const int PreviousRecipe = 2;
        private const string ErrorText = "No se pudo empezar la tanda. Vuelve al menú e inténtalo otra vez.";
        private static readonly int[] Sequence = { 0, 3, 2, 1, 0, 3, 2, 1 };
        private static readonly ServiceBox[] Boxes = { ServiceBox.Right, ServiceBox.Left, ServiceBox.Right, ServiceBox.Left };
        private static readonly ServeType[] Types = { ServeType.Lob, ServeType.Lob, ServeType.Drive, ServeType.Drive };

        [Serializable] private sealed class Line { public string kind, payload; }
        [Serializable] private sealed class DrillPayload { public string drill, reason; public int total, played; }

        private enum Order { None, Perfect, EarlyValid, Limit }

        private sealed class Reference
        {
            public RallyContext Context;
            public ServiceBox Box;
            public BallState Ball;
            public PointRules Rules;
            public ReceptionPlan Plan;
            public Vector2[] Path;
            public EffectiveConfig RefConfig;
            public ContactPlan Fixed;
            public Vector2 RivalPosition;
        }

        private sealed class Seen
        {
            public long Id;
            public BallState Initial;
            public EffectiveConfig Config;
        }

        private Action<EffectiveConfig, BallState, int, StopCondition> originalHost;
        private Func<RallyContext, int, ServeDrillBall> originalBuild;
        private Action originalPractice;
        private readonly List<Seen> launches = new List<Seen>();
        private readonly List<(string hash, int index)> built = new List<(string, int)>();

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        private ShotDrillMode Mode => app.ShotDrill;
        private double Repeat => app.Tuning.Applied.Get("practice.repeatSeconds");
        private double Observe => app.Host.ActiveConfig.Source.Get("practice.observeMaxSeconds");
        private ReceptionCaptionView Caption => controller.GetComponent<ReceptionCaptionView>();
        private ShotDrill Serve => ShotDrills.All.FirstOrDefault(drill => drill.Id == "serve");

        [UnitySetUp]
        public IEnumerator Setup()
        {
            ResetRecords();
            yield return Boot(true);
            app.Tuning.Set(LaunchKey, PreviousRecipe);
            app.LaunchCurrent();
            originalHost = Mode.HostLaunch;
            originalBuild = Mode.BuildServe;
            originalPractice = Mode.LaunchPractice;
            launches.Clear();
            built.Clear();
            app.Host.Launched += config => launches.Add(new Seen { Id = app.Host.LaunchId, Initial = app.Host.Current, Config = config });
            Mode.BuildServe = (context, index) =>
            {
                built.Add((context.Config.Hash, index));
                return ServeDrillBalls.Build(context, index);
            };
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (app != null && Mode != null)
            {
                Mode.HostLaunch = originalHost;
                Mode.BuildServe = originalBuild;
                Mode.LaunchPractice = originalPractice;
            }
            ResetRecords();
            yield return Shutdown();
            ResetRecords();
        }

        private static void ResetRecords()
        {
            PersonalRecords.Enabled = true;
            foreach (var drill in ShotDrills.All)
                PlayerPrefs.DeleteKey(PersonalRecords.DrillKey(drill.Id));
            PlayerPrefs.DeleteKey(PersonalRecords.DrillKey("serve"));
            PlayerPrefs.Save();
        }

        // ---- the harness ----

        private void Cycle(double dt)
        {
            app.Host.Advance(dt);
            if (app.Practice.isActiveAndEnabled)
                app.Practice.Tick(dt);
            flow.TickDrillEnd(dt);
        }

        private EffectiveConfig PrepareConfig()
        {
            double preset = app.Tuning.Defaults.Get("fatigue.enabled");
            app.Tuning.Set("fatigue.enabled", preset);
            Assert.That(preset, Is.EqualTo(1), "the preset has the fatigue on");
            var config = EffectiveConfig.From(app.Tuning.ApplyPending());
            Assert.That(app.Tuning.Applied.GetBool("fatigue.enabled"), Is.True, "applied");
            Assert.That(config.Source.GetBool("fatigue.enabled"), Is.True, "effective");
            return config;
        }

        private static Reference MakeReference(EffectiveConfig config, int index)
        {
            var ctx = new RallyContext(config, new RallyParams(), new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
            Assert.That(ctx.ServeKindOn, Is.True);
            var effects = FatigueEffects.For(ctx.Fatigue.Factor(100), ctx.Fatigue);
            Assert.That(effects.ExtraSteps, Is.Zero);
            Assert.That(effects.MovementFactor, Is.EqualTo(1f));
            var box = Boxes[index];
            var ball = ctx.Serve(box, Types[index]);
            var rules = ctx.NewRules();
            rules.BeginServe(PlayerId.Rival, box);
            var body = new PlayerBody(PlayerId.Human, ServePlanner.ReceiverPosition(ctx, box), ctx.Move);
            int delay = ctx.Steps(ctx.Params.ReactionS);
            var trajectory = ctx.Predict(ball);
            var plan = ReceptionPlanner.Plan(ctx, trajectory, rules, body, delay, 1);
            body.MoveTo(plan.Stance, delay, BodyPhase.Approaching, BodyPhase.Set);
            var path = body.PositionsAfter(trajectory.States.Count);
            var refConfig = EffectiveConfig.From(config.Source.With("human.x", plan.BodyAtContact.x).With("human.z", plan.BodyAtContact.y));
            var legal = new LegalSettings((float)refConfig.Source.Get("legal.minHeight"), (float)refConfig.Source.Get("legal.maxHeight"),
                refConfig.Physics.StepHz, refConfig.Physics.Gravity, refConfig.Physics.BallRadius, refConfig.Court);
            return new Reference
            {
                Context = ctx, Box = box, Ball = ball, Rules = rules, Plan = plan, Path = path, RefConfig = refConfig,
                Fixed = ContactPlanner.Plan(trajectory, BodyFrame.From(refConfig.Source), refConfig.Court, legal, 1),
                RivalPosition = ServePlanner.BoxPosition(ctx, box),
            };
        }

        private static Reference[] MakeReferences(EffectiveConfig config) =>
            Enumerable.Range(0, 4).Select(index => MakeReference(config, index)).ToArray();

        // The four serves must differ by their initial velocity, so that the order check cannot pass by position alone.
        private static void AssertDiscriminant(Reference[] references)
        {
            for (int i = 0; i < 4; i++)
                for (int j = i + 1; j < 4; j++)
                    Assert.That(references[i].Ball.Velocity, Is.Not.EqualTo(references[j].Ball.Velocity), $"serves {i} and {j}");
        }

        private void StartBySelector()
        {
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            flow.OpenDrills();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills));
            Assert.That(Serve, Is.Not.Null, "the catalog has the serve drill");
            Click("drills-item-serve");
            Click("drills-start");
        }

        private double Real(SimTime time)
        {
            Assert.That(app.Host.ClockMap.TrySimToReal(time.Step, time.Fraction, out double real), Is.True);
            return real;
        }

        private void AdvanceTo(double target)
        {
            for (int i = 0; i < 6000 && app.Host.ObservedRealTime + StepReal < target - 1e-10; i++)
                app.Host.Advance(StepReal);
            double left = target - app.Host.ObservedRealTime;
            if (left > 0)
                app.Host.Advance(left);
        }

        private ShotRecord Submit(double release)
        {
            AdvanceTo(release);
            controller.Enqueue(new ClosedGesture(app.Host.LaunchId, Guid.NewGuid().ToString("N"), 1, Math.Max(app.Host.LaunchRealTime, release - .05),
                release, true, GestureOutcome.Swing, new Vector2(3.2f, 2.2f), .5f, controller.Snapshot.Reception, "serve-drill", release));
            controller.ProcessPending();
            var record = controller.LastRecord;
            for (int i = 0; i < 1200 && controller.WaitingForContact && app.Host.IsRunning; i++)
                app.Host.Advance(StepReal);
            return record;
        }

        private double LatencyS => app.Host.ActiveConfig.Source.Get("timing.latencyCompMs") / 1000;

        // Gives one order to the ball on the court (or none) and returns its record.
        private ShotRecord Play(Order order)
        {
            if (order == Order.None)
            {
                Assert.That(Drive(() => !app.Host.IsRunning), Is.True, "the flight stops");
                Assert.That(app.Practice.isActiveAndEnabled, Is.True);
                app.Practice.Tick(0);
                return controller.LastRecord;
            }
            double release;
            switch (order)
            {
                case Order.Perfect: release = Real(SimTime.FromSteps(controller.Plan.TStarStep)); break;
                case Order.EarlyValid: release = Real(controller.Plan.KIn) - .0125 + LatencyS; break;
                default: release = Real(controller.Plan.KIn) - .0375 + LatencyS; break;
            }
            return Submit(release);
        }

        private void WaitForLaunch(int count)
        {
            for (int i = 0; i < 600 && launches.Count < count; i++)
                Cycle(.05);
            Assert.That(launches.Count, Is.EqualTo(count), "the next ball is launched");
        }

        // (c) and (e) per ball: the launch is the serve of the match, with the match's configuration, plan and margin.
        private void AssertServeLaunch(int position, Reference[] references, EffectiveConfig config)
        {
            var seen = launches[position];
            var reference = references[Sequence[position]];
            string at = "ball " + (position + 1);
            Assert.That(seen.Initial.Position, Is.EqualTo(reference.Ball.Position), at + " position");
            Assert.That(seen.Initial.Velocity, Is.EqualTo(reference.Ball.Velocity), at + " velocity");
            Assert.That(built.Count, Is.EqualTo(position + 1), at + " BuildServe calls");
            Assert.That(built[position].index, Is.EqualTo(Sequence[position]), at + " BuildServe index");
            Assert.That(built[position].hash, Is.EqualTo(config.Hash), at + " calculation side configuration");
            var launched = app.Host.ActiveConfig;
            var expected = reference.RefConfig.Source.With("rival.x", reference.RivalPosition.x).With("rival.z", reference.RivalPosition.y);
            Assert.That(launched.Hash, Is.EqualTo(expected.Hash), at + " launch side configuration");
            Assert.That(launched.Source.GetBool("fatigue.enabled"), Is.True, at + " fatigue");
            Assert.That(controller.ServeReception, Is.True, at + " serve mark");
            Assert.That(controller.ServeReceptionEarlyMs, Is.EqualTo(25), at + " margin");
            Assert.That(controller.Volley.Exists, Is.False, at + " no volley");
            Assert.That(controller.Plan.Exists, Is.True, at + " plan");
            Assert.That(controller.Plan.KIn, Is.EqualTo(reference.Fixed.KIn), at + " K-in");
            Assert.That(controller.Plan.TStarStep, Is.EqualTo(reference.Fixed.TStarStep), at + " T*");
            Assert.That(controller.Plan.KOut, Is.EqualTo(reference.Fixed.KOut), at + " K-out");
        }

        private DrillPayload[] DrillLines() =>
            File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<Line>)
                .Where(line => line.kind == "drill-run").Select(line => JsonUtility.FromJson<DrillPayload>(line.payload)).ToArray();

        // ---- (c) plan and verdict = match; (d) caption ----

        [Test]
        public void Reception_IsTheMatchsPlanAndVerdict_ForEveryBall()
        {
            var config = PrepareConfig();
            var references = MakeReferences(config);
            StartBySelector();
            Assert.That(Mode.Active, Is.True);
            var seenFirst = new HashSet<int>();
            for (int position = 0; position < 8; position++)
            {
                WaitForLaunch(position + 1);
                AssertServeLaunch(position, references, config);
                bool first = seenFirst.Add(Sequence[position]);
                var record = Play(first ? Order.EarlyValid : Order.Limit);
                if (first)
                {
                    Assert.That(record.Result, Is.EqualTo("Valid"), record.Reason);
                    Assert.That(record.EarlyGeometry, Is.True, "inside the margin");
                }
                else
                {
                    Assert.That(record.Result, Is.EqualTo("Failed"));
                    Assert.That(record.Reason, Is.EqualTo("before-k-in"), "the margin is 25 ms and no more");
                }
                Assert.That(Mode.Current.Played, Is.EqualTo(position + 1));
            }
        }

        [Test]
        public void Caption_ShowsOnTheWhiteRing_InTheServeDrill()
        {
            PrepareConfig();
            StartBySelector();
            Assert.That(Mode.Active, Is.True);
            bool shown = false;
            for (int i = 0; i < 1500 && app.Host.IsRunning; i++)
            {
                app.Host.Advance(StepReal);
                controller.ProcessPending();
                var ring = controller.GetComponent<TimingRingView>();
                Caption.Tick();
                if (ring.Visible && ring.Tint != ShotController.VolleyTint)
                {
                    shown = true;
                    Assert.That(Caption.IsShown, Is.True, "the white ring carries the caption");
                }
                else
                    Assert.That(Caption.IsShown, Is.False, "no white ring, no caption");
            }
            Assert.That(shown, Is.True, "the white ring was on the court");
        }

        [TestCase("drive")]
        [TestCase("volley")]
        public void Caption_NeverShowsInDriveOrVolley(string id)
        {
            flow.OpenDrills();
            Click("drills-item-" + id);
            Click("drills-start");
            Assert.That(Mode.Active, Is.True);
            for (int i = 0; i < 1500 && app.Host.IsRunning; i++)
            {
                app.Host.Advance(StepReal);
                controller.ProcessPending();
                Caption.Tick();
                Assert.That(Caption.IsShown, Is.False);
            }
        }

        // ---- (e) a real run, from the selector, in order ----

        [UnityTest]
        public IEnumerator RealRun_FromTheSelector_PlaysTheOrderOfP4_AndEndsWithTheCard()
        {
            var config = PrepareConfig();
            var references = MakeReferences(config);
            AssertDiscriminant(references);
            StartBySelector();
            Assert.That(Mode.Active, Is.True);
            yield return Settle();
            Assert.That(Shown(Find("drill-bar")), Is.True);
            Assert.That(Find<Label>("drill-bar-name").text, Is.EqualTo("Recepción"));
            var orders = new[] { Order.Perfect, Order.EarlyValid, Order.Limit, Order.None, Order.Perfect, Order.EarlyValid, Order.Limit, Order.None };
            var records = new List<ShotRecord>();
            var ids = new HashSet<long>();
            for (int position = 0; position < 8; position++)
            {
                WaitForLaunch(position + 1);
                AssertServeLaunch(position, references, config);
                Assert.That(ids.Add(launches[position].Id), Is.True, "each LaunchId counts once");
                Refresh();
                Assert.That(Find<Label>("drill-bar-count").text, Is.EqualTo($"Pelota {position + 1} de 8"));
                var record = Play(orders[position]);
                records.Add(record);
                Assert.That(Mode.Current.Played, Is.EqualTo(position + 1));
            }
            Assert.That(records[0].Result, Is.EqualTo("Perfect"));
            var run = Mode.Current;
            Assert.That(run.Finished, Is.True);
            var expected = records.Select(record => ShotDrills.Classify(record)).ToArray();
            foreach (ShotDrillVerdict verdict in Enum.GetValues(typeof(ShotDrillVerdict)))
                Assert.That(run.Count(verdict), Is.EqualTo(expected.Count(item => item == verdict)), verdict.ToString());
            Assert.That(run.Count(ShotDrillVerdict.Perfect), Is.GreaterThan(0));
            Assert.That(run.Count(ShotDrillVerdict.NoSwing), Is.GreaterThan(0));
            Assert.That(run.Count(ShotDrillVerdict.AfterBounce), Is.Zero);

            // No ninth ball: only Cycle advances, and it yields frames so the Update of the enabled components runs.
            Assert.That(app.Practice.enabled, Is.False);
            Assert.That(Mode.EndReason, Is.EqualTo("finished"));
            long before = app.Host.LaunchId;
            int builtBefore = built.Count;
            double total = Observe + Repeat + .1 + .5;
            for (double elapsed = 0; elapsed < total; elapsed += .05)
            {
                Cycle(.05);
                yield return null;
            }
            Assert.That(app.Host.LaunchId, Is.EqualTo(before));
            Assert.That(built.Count, Is.EqualTo(builtBefore));
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
            Refresh();
            Assert.That(Find<Label>("drill-end-title").text, Is.EqualTo("Recepción"));
            Assert.That(Find<Label>("drill-end-text").text, Is.EqualTo("8 pelotas jugadas."));
            var rows = ShotDrillSummary.Rows(run);
            Assert.That(rows.Select(row => row.Id), Does.Not.Contain("afterbounce"));
            foreach (var row in rows)
                Assert.That(Find<Label>("drill-end-row-" + row.Id + "-count").text, Is.EqualTo(row.Count.ToString()));
            Assert.That(Find<Label>("drill-end-record").text, Is.EqualTo("¡Nuevo récord! " + PersonalRecords.PerfectsText(run.Count(ShotDrillVerdict.Perfect))));
            Assert.That(PersonalRecords.DrillBest("serve"), Is.EqualTo(run.Count(ShotDrillVerdict.Perfect)));
            Assert.That(app.Host.LaunchId, Is.EqualTo(before), "still no ninth ball");
        }

        // ---- the no-swing run, by hand, for the cut and transition tests ----

        private void CloseBall()
        {
            Assert.That(Drive(() => !app.Host.IsRunning), Is.True, "the flight stops");
            Assert.That(app.Practice.isActiveAndEnabled, Is.True);
            app.Practice.Tick(0);
        }

        private void FeedNext()
        {
            long before = app.Host.LaunchId;
            app.Practice.Tick(Repeat + .1);
            Assert.That(app.Host.LaunchId, Is.EqualTo(before + 1));
        }

        private void ReachLastBall()
        {
            var run = Mode.Current;
            for (int i = 1; i < run.Drill.Launches.Count; i++)
            {
                CloseBall();
                Assert.That(run.Played, Is.EqualTo(i));
                FeedNext();
            }
        }

        private void FinishWithoutSwing()
        {
            ReachLastBall();
            CloseBall();
            Assert.That(Mode.Current.Finished, Is.True);
            flow.TickDrillEnd(0);
            flow.TickDrillEnd(Repeat + .1);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
        }

        // ---- (f) cuts, rejection and restoration ----

        [Test]
        public void Cuts_ExitMatchAndDirectLaunch_EndTheRun()
        {
            PrepareConfig();
            StartBySelector();
            Click("drill-exit");
            Assert.That(Mode.EndReason, Is.EqualTo("stopped"));
            Assert.That(app.Practice.LaunchOverride, Is.Null);
            Assert.That(DrillLines().Count(line => line.drill == "serve"), Is.EqualTo(1));

            app.Clock.Paused = false;
            Assert.That(Mode.Begin(Serve), Is.True);
            Assert.That(rally.StartMatch(), Is.True);
            Assert.That(Mode.EndReason, Is.EqualTo("rally"));
            Assert.That(app.Practice.LaunchOverride, Is.Null);
            rally.StopMode();

            Assert.That(Mode.Begin(Serve), Is.True);
            app.Host.Launch(EffectiveConfig.From(app.Tuning.ApplyPending()));
            Assert.That(Mode.EndReason, Is.EqualTo("foreign-launch"));
            Assert.That(app.Practice.LaunchOverride, Is.Null);
        }

        [TestCase("launch")]
        [TestCase("replay")]
        [TestCase("apply-relaunch")]
        public void DevEntryPoints_AreForeign_AndLaunchTheRecipe(string how)
        {
            PrepareConfig();
            app.DevTools = true;
            StartBySelector();
            Assert.That(Mode.Active, Is.True);
            CloseBall();
            FeedNext();
            if (how == "launch")
                app.LaunchCurrent();
            else if (how == "replay")
                app.ReplayCurrent();
            else
                Click("apply-relaunch");
            Assert.That(Mode.EndReason, Is.EqualTo("foreign-launch"));
            Assert.That(Mode.Active, Is.False);
            Assert.That(app.Practice.LaunchOverride, Is.Null);
            Assert.That(app.Tuning.Applied.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe));
            Assert.That(app.Host.ActiveConfig.Source.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe));
            Assert.That(controller.ServeReception, Is.False);
            Assert.That(controller.ServeReceptionEarlyMs, Is.Zero);
            Assert.That(DrillLines().Count(line => line.drill == "serve"), Is.EqualTo(1));
        }

        // «Tanda cortada», the counter hidden and «Salir» visible, read from the styles that flow.Refresh() sets (no layout pass needed).
        private void AssertCutBar(string at)
        {
            Assert.That(Find("drill-bar").style.display.value, Is.EqualTo(DisplayStyle.Flex), at + ": the bar is on");
            Assert.That(Find<Label>("drill-bar-name").text, Is.EqualTo("Tanda cortada"), at);
            Assert.That(Find("drill-bar-count").style.display.value, Is.EqualTo(DisplayStyle.None), at + ": the counter is hidden");
            Assert.That(Find("drill-exit").style.display.value, Is.Not.EqualTo(DisplayStyle.None), at + ": «Salir» is visible");
        }

        private static void Reject(EffectiveConfig config, BallState ball, int horizon, StopCondition stop) =>
            throw new ArgumentOutOfRangeException("rejected by the test");

        // After a failed serve launch the next launch (explicit, or the automatic one of the recovery) must carry none of the three pending
        // values. One assertion per value, so that forgetting any cleanup fails its own assertion.
        private void AssertNeutralLaunch(Reference rejected, EffectiveConfig config)
        {
            Caption.Tick();
            Assert.That(controller.ServeReception, Is.False, "serve mark leaked");
            Assert.That(Caption.IsShown, Is.False, "caption leaked");
            Assert.That(controller.ServeReceptionEarlyMs, Is.Zero, "margin leaked");
            Assert.That(controller.CausalReference, Is.Not.Null, "the neutral launch maps its plan");
            var states = app.Host.Prediction.States;
            long first = states[0].Step;
            bool differs = false;
            foreach (var state in states)
            {
                var own = controller.Plan.Body;
                Assert.That(controller.CausalReference.BodyAt(state.Step), Is.EqualTo(own), "body path leaked at step " + state.Step);
                var leaked = rejected.Context.FrameAt(rejected.Path[(int)Math.Max(0, Math.Min(rejected.Path.Length - 1, state.Step - first))]);
                differs |= !leaked.Equals(own);
            }
            Assert.That(differs, Is.True, "discriminant: the rejected serve's body path differs from the fixed body");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Rejection_OnTheFirstBall_LeavesNothingForTheNextLaunch(bool buildThrows)
        {
            var config = PrepareConfig();
            var references = MakeReferences(config);
            app.Clock.Paused = false;
            Assert.That(Serve, Is.Not.Null);
            if (buildThrows)
                Mode.BuildServe = (context, index) => throw new InvalidOperationException("build rejected by the test");
            else
                Mode.HostLaunch = Reject;
            if (buildThrows)
                Assert.Throws<InvalidOperationException>(() => Mode.Begin(Serve));
            else
                Assert.Throws<ArgumentOutOfRangeException>(() => Mode.Begin(Serve));
            Assert.That(Mode.Active, Is.False);
            Assert.That(Mode.Current, Is.Null);
            Assert.That(Mode.EndReason, Is.EqualTo("stopped"));
            Assert.That(app.Practice.LaunchOverride, Is.Null);
            Mode.HostLaunch = originalHost;
            app.LaunchCurrent();
            AssertNeutralLaunch(references[Sequence[0]], config);
        }

        [UnityTest]
        public IEnumerator Rejection_InAnAdvance_ThrowsAndTheRecipeComesBack([Values(false, true)] bool buildThrows)
        {
            var config = PrepareConfig();
            var references = MakeReferences(config);
            var neutral = PracticeLaunchDefinitions.At(config, PreviousRecipe).Initial;
            foreach (var reference in references)
                Assert.That(neutral.Position != reference.Ball.Position || neutral.Velocity != reference.Ball.Velocity, Is.True, "discriminant: the recipe is not a serve");
            StartBySelector();
            Assert.That(Mode.Active, Is.True);
            CloseBall();
            Assert.That(Mode.Current.Played, Is.EqualTo(1));
            if (buildThrows)
                Mode.BuildServe = (context, index) => { built.Add((context.Config.Hash, index)); throw new InvalidOperationException("build rejected by the test"); };
            else
                Mode.HostLaunch = Reject;
            double wait = Repeat;
            Assert.That(wait, Is.GreaterThanOrEqualTo(.5));
            if (buildThrows)
                Assert.Throws<InvalidOperationException>(() => app.Practice.Tick(wait + .1));
            else
                Assert.Throws<ArgumentOutOfRangeException>(() => app.Practice.Tick(wait + .1));
            Assert.That(Mode.Active, Is.False);
            Assert.That(Mode.Current, Is.Null);
            Assert.That(Mode.EndReason, Is.EqualTo("stopped"));
            Assert.That(app.Practice.LaunchOverride, Is.Null);
            Assert.That(app.Practice.isActiveAndEnabled, Is.True);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None), "the run was on the court when the advance failed");
            Mode.HostLaunch = originalHost;

            // §4 (f): from the exception on, no frame is yielded: only Cycle gives time to the recovery.
            long id0 = app.Host.LaunchId;
            int launchesBefore = launches.Count, builtBefore = built.Count;
            // Control point 1 (§4 (f) step 5): what the player sees right after the exception. flow.Refresh() reads the state and the styles are
            // set synchronously, so no frame is yielded (PracticeMode.Update would add real time to the wait) and the reference stays valid.
            flow.Refresh();
            AssertCutBar("right after the exception");
            Assert.That(app.Host.LaunchId, Is.EqualTo(id0), "reading the bar launches nothing");
            Assert.That(launches.Count, Is.EqualTo(launchesBefore));
            Assert.That(built.Count, Is.EqualTo(builtBefore));
            for (double elapsed = 0; elapsed < wait - .1 - 1e-9; elapsed += .05)
            {
                Cycle(.05);
                Assert.That(app.Host.LaunchId, Is.EqualTo(id0), "no launch before the wait");
                Assert.That(launches.Count, Is.EqualTo(launchesBefore));
                Assert.That(built.Count, Is.EqualTo(builtBefore), "the serve is not retried");
            }
            Cycle(.2);
            Assert.That(launches.Count, Is.EqualTo(launchesBefore + 1), "exactly one launch once the wait is over");
            Assert.That(app.Host.LaunchId, Is.Not.EqualTo(id0));
            Assert.That(app.Host.ActiveConfig.Source.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe));
            var seen = launches[launches.Count - 1];
            Assert.That(seen.Initial.Position, Is.EqualTo(neutral.Position), "the recipe's ball");
            Assert.That(seen.Initial.Velocity, Is.EqualTo(neutral.Velocity));
            AssertNeutralLaunch(references[Sequence[1]], config);
            Assert.That(app.Practice.LaunchOverride, Is.Null);
            Assert.That(built.Count, Is.EqualTo(builtBefore));
            // Control point 2 (§4 (f) step 5): the same bar when the neutral launch happens.
            flow.Refresh();
            AssertCutBar("at the neutral launch");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None), "no end card");
            yield return Settle();
            Assert.That(Find<Label>("drill-bar-name").text, Is.EqualTo("Tanda cortada"));
            Assert.That(Shown(Find("drill-bar-count")), Is.False);
            Assert.That(Shown(Find("drill-exit")), Is.True);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Assert.That(DrillLines().Count(line => line.drill == "serve"), Is.EqualTo(1));
            Assert.That(DrillLines().Single(line => line.drill == "serve").reason, Is.EqualTo("stopped"));
            Assert.That(DrillLines().Single(line => line.drill == "serve").played, Is.EqualTo(1), "one ball was played before the failure");
        }

        // P10 (a), the cases of the serve drill: «Empezar» and «Repetir», each with a host rejection and a BuildServe exception.
        [UnityTest]
        public IEnumerator StartFailure_OnTheFirstBallOfServe_GoesBackToTheChooser([Values("start", "repeat")] string entry, [Values(false, true)] bool buildThrows)
        {
            var config = PrepareConfig();
            var references = MakeReferences(config);
            app.DevTools = false;
            int serveIndex = ShotDrills.All.ToList().FindIndex(drill => drill.Id == "serve");
            Assert.That(serveIndex, Is.GreaterThanOrEqualTo(0), "the catalog has the serve drill");
            if (entry == "repeat")
            {
                StartBySelector();
                Assert.That(Mode.Active, Is.True);
                FinishWithoutSwing();
                Assert.That(Mode.Current.Finished, Is.True);
            }
            else
            {
                flow.OpenDrills();
                flow.SelectDrill(serveIndex);
            }
            Assert.That(flow.Screen, Is.EqualTo(entry == "repeat" ? FirstRunScreen.DrillEnd : FirstRunScreen.Drills));
            int lines = DrillLines().Count(line => line.drill == "serve");
            if (buildThrows)
                Mode.BuildServe = (context, index) => throw new InvalidOperationException("build rejected by the test");
            else
                Mode.HostLaunch = Reject;
            Exception thrown = buildThrows
                ? (Exception)Assert.Throws<InvalidOperationException>(() => flow.StartDrill())
                : Assert.Throws<ArgumentOutOfRangeException>(() => flow.StartDrill());
            Debug.Log($"[P10] throws-ok {thrown.GetType().Name} drill=serve entry={(entry == "repeat" ? "repeat" : "start")} profile=prod");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills), "P10 screen");
            Assert.That(app.Clock.Paused, Is.True);
            Assert.That(Mode.Active, Is.False);
            Assert.That(Mode.Current, Is.Null);
            Assert.That(Shown(Find("drills-error")), Is.True);
            Assert.That(Find<Label>("drills-error").text, Is.EqualTo(ErrorText));
            Assert.That(Shown(Find("drill-bar")), Is.False);
            foreach (string name in new[] { "drills-start", "drills-back" })
            {
                Assert.That(Shown(Find(name)), Is.True, name);
                Assert.That(Find<Button>(name).enabledInHierarchy, Is.True, name);
            }
            Assert.That(app.Practice.LaunchOverride, Is.Null);
            Assert.That(DrillLines().Count(line => line.drill == "serve"), Is.EqualTo(lines + 1), "one line of its own");
            Assert.That(DrillLines().Last().reason, Is.EqualTo("stopped"));

            // The three pending values are neutral: an explicit launch carries none of them.
            Mode.HostLaunch = originalHost;
            Mode.BuildServe = originalBuild;
            app.Clock.Paused = false;
            app.LaunchCurrent();
            AssertNeutralLaunch(references[Sequence[0]], config);
            app.Clock.Paused = true;

            Click("drills-back");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu), "Volver works");
            flow.OpenDrills();
            flow.SelectDrill(serveIndex);
            flow.StartDrill();
            yield return Settle();
            Assert.That(Mode.Active, Is.True, "and it can be retried");
            Assert.That(Shown(Find("drills-error")), Is.False);
        }

        // ---- transitions ----

        [Test]
        public void AfterAServeDrill_TheNeutralPracticeHasNoAllowance()
        {
            PrepareConfig();
            foreach (bool finished in new[] { true, false })
            {
                StartBySelector();
                Assert.That(Mode.Active, Is.True);
                if (finished)
                    FinishWithoutSwing();
                else
                    Click("drill-exit");
                if (finished)
                    Click("drill-end-menu");
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
                app.Clock.Paused = false;
                rally.SetParams(new RallyParams { HumanServeEarlyMs = 25 });
                rally.StartMode();
                Assert.That(controller.ServeReceptionEarlyMs, Is.Zero);
                Assert.That(controller.ServeReception, Is.False);
                var plan = controller.Plan;
                double release = Real(plan.KIn) - .0125;
                var record = Submit(release);
                Assert.That(record.Result, Is.EqualTo("Failed"));
                Assert.That(record.Reason, Is.EqualTo("before-k-in"));
                rally.StopMode();
                app.Clock.Paused = true;
                flow.OpenMenu();
            }
        }

        [Test]
        public void AfterAServeDrill_TheMatchKeepsItsOwnAllowances()
        {
            PrepareConfig();
            StartBySelector();
            FinishWithoutSwing();
            Click("drill-end-menu");
            app.Clock.Paused = false;
            rally.Autopilot = false;
            rally.RandomStyles = false;
            rally.Seed = 1;
            rally.Level = AiLevel.Medium;
            rally.StyleOverride = RivalStyleId.Definidor;
            rally.SetParams(new RallyParams { HumanServeEarlyMs = 25 });
            Assert.That(rally.StartMatch(), Is.True);
            Assert.That(controller.ServeReceptionEarlyMs, Is.Zero, "the human's own serve grants no allowance");
            Assert.That(Drive(() => rally.Phase == RallyPhase.HumanReception && rally.Rules.Serving), Is.True);
            Assert.That(rally.Rules.Striker, Is.EqualTo(PlayerId.Rival));
            Assert.That(controller.ServeReceptionEarlyMs, Is.EqualTo(25), "the rival's serve grants 25 ms");
        }

        // P9: the drill never reads the director's parameters.
        [Test]
        public void TheDrillAlwaysUsesTheTypedServes_EvenWithTheNewServeOff()
        {
            var config = PrepareConfig();
            var references = MakeReferences(config);
            AssertDiscriminant(references);
            app.Clock.Paused = false;
            rally.SetNewServe(false);
            Assert.That(rally.StartMatch(), Is.True);
            rally.StopMode();
            Assert.That(rally.Params.ServeKindOn, Is.Zero, "the director has the new serve off");
            for (int box = 0; box < 2; box++)
            {
                var autoContext = new RallyContext(config, rally.Params, new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
                var automatic = autoContext.Serve((ServiceBox)box, ServeType.Lob);
                Assert.That(automatic.Velocity, Is.Not.EqualTo(references[box].Ball.Velocity), "discriminant: the automatic serve differs");
            }
            flow.OpenMenu();
            launches.Clear();
            built.Clear();
            StartBySelector();
            Assert.That(Mode.Active, Is.True);
            for (int position = 0; position < 8; position++)
            {
                WaitForLaunch(position + 1);
                AssertServeLaunch(position, references, config);
                Play(Order.None);
            }
        }

        // ---- (g) inert without a serve drill ----

        [Test]
        public void WithoutAServeDrill_TheHookIsNeverSet()
        {
            Assert.That(app.Practice.LaunchOverride, Is.Null);
            long before = app.Host.LaunchId;
            app.Practice.Tick(Observe + Repeat + .1);
            app.LaunchCurrent();
            Assert.That(app.Practice.LaunchOverride, Is.Null);
            Assert.That(app.Host.LaunchId, Is.EqualTo(before + 1));
            foreach (string id in new[] { "drive", "volley" })
            {
                flow.OpenDrills();
                Click("drills-item-" + id);
                Click("drills-start");
                Assert.That(Mode.Active, Is.True, id);
                Assert.That(app.Practice.LaunchOverride, Is.Null, id);
                Assert.That(Mode.Current.Drill.Kind, Is.EqualTo(ShotDrillKind.Practice), id);
                Assert.That(app.Host.ActiveConfig.Source.GetInt(LaunchKey), Is.EqualTo(Mode.Current.Drill.Launches[0]), id);
                Click("drill-exit");
                Assert.That(app.Tuning.Applied.GetInt(LaunchKey), Is.EqualTo(PreviousRecipe), id);
            }
        }

        // ---- (i) the record ----

        private string RecordsRow()
        {
            Click("menu-records");
            Refresh();
            string text = Find<Label>("records-drills-value").text;
            Click("records-back");
            return text;
        }

        [Test]
        public void Records_RowShowsTheServeDrill()
        {
            Assert.That(RecordsRow(), Is.EqualTo("—"));
            PlayerPrefs.SetInt(PersonalRecords.DrillKey("drive"), 9);
            Assert.That(RecordsRow(), Does.EndWith(" · Recepción —"));
            PlayerPrefs.DeleteKey(PersonalRecords.DrillKey("drive"));
            PlayerPrefs.SetInt(PersonalRecords.DrillKey("volley"), 4);
            Assert.That(RecordsRow(), Does.EndWith(" · Recepción —"));
            PlayerPrefs.DeleteKey(PersonalRecords.DrillKey("volley"));
            PlayerPrefs.SetInt(PersonalRecords.DrillKey("serve"), 8);
            Assert.That(RecordsRow(), Does.EndWith(" · Recepción 8 de 8"));
            PlayerPrefs.SetInt(PersonalRecords.DrillKey("serve"), 5);
            Assert.That(RecordsRow(), Is.EqualTo("Drive — · Volea — · Recepción 5 de 8"));
        }

        // A whole run of the drill by the harness: balls 1..8 with the given order, then the end card, settled.
        private IEnumerator PlayWholeRun(Func<int, Order> order)
        {
            int baseline = launches.Count - 1; // the first ball of the run is launched when it begins
            for (int position = 0; position < 8; position++)
            {
                WaitForLaunch(baseline + position + 1);
                Play(order(position));
                Assert.That(Mode.Current.Played, Is.EqualTo(position + 1));
            }
            Assert.That(Mode.Current.Finished, Is.True);
            for (double elapsed = 0; elapsed < Observe + Repeat + .6 && flow.Screen != FirstRunScreen.DrillEnd; elapsed += .05)
            {
                Cycle(.05);
                yield return null;
            }
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
            yield return Settle();
        }

        [UnityTest]
        public IEnumerator Records_ARepeatWithFewerPerfectsKeepsTheRecord()
        {
            PrepareConfig();
            StartBySelector();
            yield return PlayWholeRun(position => position < 3 ? Order.Perfect : Order.None);
            int first = Mode.Current.Count(ShotDrillVerdict.Perfect);
            Assert.That(first, Is.GreaterThan(1));
            Assert.That(Find<Label>("drill-end-record").text, Is.EqualTo("¡Nuevo récord! " + PersonalRecords.PerfectsText(first)));
            Assert.That(PersonalRecords.DrillBest("serve"), Is.EqualTo(first));

            Click("drill-end-repeat");
            Assert.That(Mode.Active, Is.True);
            yield return PlayWholeRun(position => position < 1 ? Order.Perfect : Order.None);
            int second = Mode.Current.Count(ShotDrillVerdict.Perfect);
            Assert.That(second, Is.LessThan(first));
            Assert.That(Find<Label>("drill-end-record").text, Is.EqualTo("Tu récord: " + PersonalRecords.PerfectsText(first)));
            Assert.That(PersonalRecords.DrillBest("serve"), Is.EqualTo(first), "a worse run keeps the record");
        }

        [UnityTest]
        public IEnumerator Records_TheSwitchOffWritesNothing_InAServeRun()
        {
            PrepareConfig();
            PersonalRecords.Enabled = false;
            StartBySelector();
            yield return PlayWholeRun(position => position < 3 ? Order.Perfect : Order.None);
            Assert.That(Mode.Current.Count(ShotDrillVerdict.Perfect), Is.GreaterThan(0));
            Assert.That(Find("drill-end-record").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(PlayerPrefs.HasKey(PersonalRecords.DrillKey("serve")), Is.False, "the switch off writes no key");
            Assert.That(PersonalRecords.DrillBest("serve"), Is.Null);
        }

        [TestCase("exit")]
        [TestCase("rally")]
        [TestCase("foreign-launch")]
        public void Records_ACutServeRunCreatesNoKey(string how)
        {
            PrepareConfig();
            app.DevTools = true;
            StartBySelector();
            WaitForLaunch(1);
            Play(Order.Perfect);
            CloseBall();
            Assert.That(Mode.Current.Count(ShotDrillVerdict.Perfect), Is.EqualTo(1));
            if (how == "exit")
                Click("drill-exit");
            else if (how == "rally")
                Assert.That(rally.StartMatch(), Is.True);
            else
                app.Host.Launch(EffectiveConfig.From(app.Tuning.ApplyPending()));
            Assert.That(Mode.Active, Is.False);
            Assert.That(PlayerPrefs.HasKey(PersonalRecords.DrillKey("serve")), Is.False, "a cut run does not set a record");
            Assert.That(PersonalRecords.DrillBest("serve"), Is.Null);
        }

        [Test]
        public void Records_TheServeKeyIsOneOfTheStoredKeys()
        {
            Assert.That(PersonalRecords.DrillKey("serve"), Is.EqualTo("sc.records.drill.serve.perfect"));
            Assert.That(PersonalRecords.AllKeys(), Does.Contain("sc.records.drill.serve.perfect"));
            Assert.That(PersonalRecords.ApplyDrill("serve", 3), Is.EqualTo((true, 3)));
            Assert.That(PersonalRecords.ApplyDrill("serve", 3), Is.EqualTo((false, 3)));
            Assert.That(PersonalRecords.ApplyDrill("serve", 5), Is.EqualTo((true, 5)));
            Assert.That(PersonalRecords.ApplyDrill("serve", 0), Is.EqualTo((false, 5)));
        }
    }
}
