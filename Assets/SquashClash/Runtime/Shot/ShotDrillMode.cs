using System;
using SquashClash.Core.Config;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Shot
{
    public sealed class ShotDrillMode : MonoBehaviour
    {
        private const string LaunchKey = "practice.launch";
        private const string AnalyticBackend = "P2-Analytic";

        private AppBootstrap app;
        private BallSimulationHost host;
        private ShotController controller;
        private PracticeMode practice;
        private RallyDirector rally;
        private int previousRecipe;
        private long? pendingLaunchId;
        private bool disabledPractice;
        private bool launchingServe;

        // Test seams, like PointEndFreeze.Now: production never replaces them.
        public Action<EffectiveConfig, BallState, int, StopCondition> HostLaunch { get; set; }
        public Func<RallyContext, int, ServeDrillBall> BuildServe { get; set; } = ServeDrillBalls.Build;
        public Action LaunchPractice { get; set; }

        public ShotDrillRun Current { get; private set; }
        public bool Active => Current != null && !Current.Finished;
        public string EndReason { get; private set; } = "";
        // «Academia de golpes»: the recipe of the ball in play, where its stroke went and the step of the bounce that decides it (-1: unknown yet).
        public int BallLaunch { get; private set; } = -1;
        public AcademyLanding LastLanding { get; private set; }
        public long LastLandingStep { get; private set; } = -1;

        public void Initialize(AppBootstrap app, ShotController controller, PracticeMode practice, RallyDirector rally)
        {
            if (this.app != null)
                return;

            this.app = app;
            host = app.Host;
            this.controller = controller;
            this.practice = practice;
            this.rally = rally;
            HostLaunch = host.Launch;
            LaunchPractice = app.LaunchCurrent;
            host.Launched += OnLaunched;
            controller.ShotResolved += OnShotResolved;
            rally.ModeChanged += OnRallyModeChanged;
        }

        public bool Begin(ShotDrill drill)
        {
            if (app == null || drill == null || drill.Launches.Count == 0 || Active || rally.Active)
                return false;

            var tuning = app.Tuning;
            if (!tuning.Visible.GetBool("practice.enabled") || host.ActiveConfig?.Backend != AnalyticBackend ||
                EffectiveConfig.From(tuning.Visible).Backend != AnalyticBackend)
                return false;

            Stop();
            previousRecipe = tuning.Applied.GetInt(LaunchKey);
            Current = new ShotDrillRun(drill);
            EndReason = "";
            app.UserEvents?.BeginDrill(drill.Id, drill.Launches.Count);
            try
            {
                if (drill.Kind == ShotDrillKind.Serve)
                {
                    practice.LaunchOverride = AdvanceServe;
                    LaunchServe();
                }
                else
                {
                    tuning.Set(LaunchKey, Current.NextLaunch);
                    LaunchPractice();
                }
            }
            catch
            {
                Stop();
                throw;
            }
            return Active;
        }

        // The automatic advance of PracticeMode: the drill launches its own next serve.
        private bool AdvanceServe() => Active && Current.Drill.Kind == ShotDrillKind.Serve && LaunchServe();

        // The serve of the rival, launched as the director launches it (same plan, caption and margin). Any failure leaves nothing pending.
        private bool LaunchServe()
        {
            try
            {
                var config = EffectiveConfig.From(app.Tuning.ApplyPending());
                if (!config.Source.GetBool("practice.enabled") || config.Backend != AnalyticBackend)
                {
                    CutRun("foreign-launch");
                    return false;
                }

                var context = new RallyContext(config, new RallyParams(), new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
                var serve = BuildServe(context, Current.NextLaunch);
                var launchConfig = EffectiveConfig.From(config.Source
                    .With("human.x", serve.BodyAtContact.x).With("human.z", serve.BodyAtContact.y)
                    .With("rival.x", serve.RivalPosition.x).With("rival.z", serve.RivalPosition.y));
                var path = serve.BodyPath;
                long first = serve.Ball.Step;
                controller.SetNextReceptionBody(step => context.FrameAt(path[(int)(step - first)]));
                controller.SetNextReceptionServe(true);
                controller.SetNextServeReceptionEarlyMs(serve.EarlyMs);
                launchingServe = true;
                try
                {
                    HostLaunch(launchConfig, serve.Ball, context.StepHz * 10, StopCondition.SecondFloorBounce);
                }
                finally
                {
                    launchingServe = false;
                }
                return true;
            }
            catch
            {
                controller.SetNextReceptionBody(null);
                controller.SetNextReceptionServe(false);
                controller.SetNextServeReceptionEarlyMs(0);
                Stop();
                throw;
            }
        }

        public void Stop()
        {
            if (practice != null)
                practice.LaunchOverride = null;
            if (Active)
                CutRun("stopped");
            else
                Current = null;

            if (disabledPractice && !rally.Active)
                practice.enabled = true;
            disabledPractice = false;
        }

        private void OnLaunched(EffectiveConfig config)
        {
            if (!Active)
                return;

            if (Current.Drill.Kind == ShotDrillKind.Serve)
            {
                if (!launchingServe || !config.Source.GetBool("practice.enabled") || config.Backend != AnalyticBackend)
                {
                    CutRun("foreign-launch");
                    return;
                }
                pendingLaunchId = host.LaunchId;
                return;
            }

            if (config.Source.GetInt(LaunchKey) != Current.NextLaunch ||
                !config.Source.GetBool("practice.enabled") || config.Backend != AnalyticBackend)
            {
                CutRun("foreign-launch");
                return;
            }

            pendingLaunchId = host.LaunchId;
            BallLaunch = Current.NextLaunch;
            LastLanding = AcademyLanding.None;
            LastLandingStep = -1;
        }

        private void OnShotResolved(ShotRecord record)
        {
            if (!Active || record.LaunchId != pendingLaunchId)
                return;

            pendingLaunchId = null;
            bool afterBounce = Current.Drill.Kind == ShotDrillKind.Practice && Current.NextLaunch == PracticeLaunchDefinitions.VolleyIndex &&
                controller.LastOpportunity == Opportunity.Bounce;
            var verdict = ShotDrills.Classify(record, afterBounce);
            Current.Record(verdict, JudgeLanding(record, verdict));
            Report(Current, null);

            bool serve = Current.Drill.Kind == ShotDrillKind.Serve;
            if (!Current.Finished)
            {
                if (!serve)
                    app.Tuning.Set(LaunchKey, Current.NextLaunch);
                return;
            }

            EndReason = "finished";
            WriteMetric("finished");
            disabledPractice = practice.enabled;
            practice.enabled = false;
            practice.LaunchOverride = null;
            if (!serve)
                app.Tuning.Set(LaunchKey, previousRecipe);
        }

        // Only for a drill that asks for a stroke. The shot is applied by now, so the host's prediction is its whole flight.
        private bool JudgeLanding(ShotRecord record, ShotDrillVerdict verdict)
        {
            bool inTime = verdict == ShotDrillVerdict.Perfect || verdict == ShotDrillVerdict.ValidEarly || verdict == ShotDrillVerdict.ValidLate;
            if (!Current.Drill.Stroke.HasValue || !inTime || !record.Applied || host.Prediction == null)
                return false;
            LastLanding = Academy.Judge(Current.Drill.Stroke.Value, BallLaunch, host.ActiveConfig.Court, host.Prediction.Contacts, record.ContactStep, out long step);
            LastLandingStep = step;
            return LastLanding == AcademyLanding.Zone;
        }

        private void OnRallyModeChanged(bool active)
        {
            if (active && Active)
                CutRun("rally");
        }

        private void CutRun(string reason)
        {
            WriteMetric(reason);
            bool serve = Current.Drill.Kind == ShotDrillKind.Serve;
            Current = null;
            pendingLaunchId = null;
            EndReason = reason;
            if (practice != null)
                practice.LaunchOverride = null;
            if (!serve)
                app.Tuning.Set(LaunchKey, previousRecipe);
        }

        // Totals are read here, before CutRun drops Current.
        private void WriteMetric(string reason) => Report(Current, reason);

        // reason null: update the running totals (kept for a quit line); otherwise close the run's line.
        private void Report(ShotDrillRun run, string reason)
        {
            var metrics = app.UserEvents;
            if (metrics == null)
                return;
            int perfect = run.Count(ShotDrillVerdict.Perfect), validEarly = run.Count(ShotDrillVerdict.ValidEarly),
                validLate = run.Count(ShotDrillVerdict.ValidLate), early = run.Count(ShotDrillVerdict.Early),
                late = run.Count(ShotDrillVerdict.Late), noSwing = run.Count(ShotDrillVerdict.NoSwing),
                afterBounce = run.Count(ShotDrillVerdict.AfterBounce), other = run.Count(ShotDrillVerdict.Other);
            if (reason == null)
                metrics.UpdateDrill(run.Played, perfect, validEarly, validLate, early, late, noSwing, afterBounce, other);
            else
                metrics.EndDrill(reason, run.Played, perfect, validEarly, validLate, early, late, noSwing, afterBounce, other);
        }

        private void OnDestroy()
        {
            if (practice != null)
                practice.LaunchOverride = null;
            if (host != null)
                host.Launched -= OnLaunched;
            if (controller != null)
                controller.ShotResolved -= OnShotResolved;
            if (rally != null)
                rally.ModeChanged -= OnRallyModeChanged;
        }
    }
}
