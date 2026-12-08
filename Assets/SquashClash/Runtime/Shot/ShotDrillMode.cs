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

        // Test seams, like PointEndFreeze.Now: production never replaces them.
        public Action<EffectiveConfig, BallState, int, StopCondition> HostLaunch { get; set; }
        public Func<RallyContext, int, ServeDrillBall> BuildServe { get; set; } = ServeDrillBalls.Build;
        public Action LaunchPractice { get; set; }

        public ShotDrillRun Current { get; private set; }
        public bool Active => Current != null && !Current.Finished;
        public string EndReason { get; private set; } = "";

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
                tuning.Set(LaunchKey, Current.NextLaunch);
                LaunchPractice();
            }
            catch
            {
                Stop();
                throw;
            }
            return Active;
        }

        public void Stop()
        {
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

            if (config.Source.GetInt(LaunchKey) != Current.NextLaunch ||
                !config.Source.GetBool("practice.enabled") || config.Backend != AnalyticBackend)
            {
                CutRun("foreign-launch");
                return;
            }

            pendingLaunchId = host.LaunchId;
        }

        private void OnShotResolved(ShotRecord record)
        {
            if (!Active || record.LaunchId != pendingLaunchId)
                return;

            pendingLaunchId = null;
            bool afterBounce = Current.NextLaunch == PracticeLaunchDefinitions.VolleyIndex &&
                controller.LastOpportunity == Opportunity.Bounce;
            Current.Record(ShotDrills.Classify(record, afterBounce));
            Report(Current, null);

            if (!Current.Finished)
            {
                app.Tuning.Set(LaunchKey, Current.NextLaunch);
                return;
            }

            EndReason = "finished";
            WriteMetric("finished");
            disabledPractice = practice.enabled;
            practice.enabled = false;
            app.Tuning.Set(LaunchKey, previousRecipe);
        }

        private void OnRallyModeChanged(bool active)
        {
            if (active && Active)
                CutRun("rally");
        }

        private void CutRun(string reason)
        {
            WriteMetric(reason);
            Current = null;
            pendingLaunchId = null;
            EndReason = reason;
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
            if (host != null)
                host.Launched -= OnLaunched;
            if (controller != null)
                controller.ShotResolved -= OnShotResolved;
            if (rally != null)
                rally.ModeChanged -= OnRallyModeChanged;
        }
    }
}
