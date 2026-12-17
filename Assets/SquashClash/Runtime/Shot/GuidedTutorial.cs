using System;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Input;
using UnityEngine;

namespace SquashClash.Runtime.Shot
{
    public sealed class GuidedTutorial : MonoBehaviour
    {
        public static Func<double> Now { get; set; }
        private static double ReadTime() => Now?.Invoke() ?? Time.realtimeSinceStartupAsDouble;

        private AppBootstrap app;
        private ShotController controller;
        private TouchInputAdapter input;
        private GuidedTutorialView view;
        private GuidedReceptionSequence sequence;
        private EffectiveConfig launchConfig, previousConfig;
        private BallState previousInitial;
        private PracticeLaunch recipe;
        private Action foreignLaunch, onComplete;
        private bool open;
        private Func<bool> practiceOverride;
        private object token;
        private long launchId;
        private bool launching, suspended, error, atFront, held, submitted;
        private string pendingFailure;
        private double lastTick, stepRate, frontSeconds, contactSeconds, observedResultAt;
        private Rect capturedSafeArea;
        private ParamSet capturedGestureSettings;
        private ShotRecord result;
        private GuidedShotDelivery delivery;
        private ClosedGesture originalTouch;
        private ContactPlan deliveryPlan;
        private double deliveryTarget;

        public int Reception => sequence?.Reception ?? 0;
        public GuidedStep Step => sequence == null ? GuidedStep.Flight :
            !atFront && sequence.Step == GuidedStep.Aim ? GuidedStep.Flight : sequence.Step;
        public double PresentationSeconds { get; private set; }
        public Vector3 PresentedBall => view?.Ball ?? default;
        public Vector2 AimTargetPx { get; private set; }
        public TimingRingView PresentationRing => view?.Ring;
        internal bool OwnsCourt => token != null;

        internal void Initialize(AppBootstrap app)
        {
            this.app = app;
            controller = app.GetComponent<ShotController>();
            input = app.GetComponent<TouchInputAdapter>();
            practiceOverride = () => OwnsCourt;
            app.Host.Launched += OnLaunched;
            controller.ShotResolved += OnResolved;
            input.SystemCanceled += OnSystemCancel;
        }

        internal void Begin(Action skip, Action leave, Action onForeignLaunch, Action complete,
            Action again, Action match, Action back)
        {
            End();
            foreignLaunch = onForeignLaunch;
            onComplete = complete;
            sequence = new GuidedReceptionSequence();
            view ??= new GuidedTutorialView(app, skip, leave, Retry, Resume, again, match, back);
            open = true;
            view.SetOpen(true);
            Prepare();
        }

        private void Prepare()
        {
            error = suspended = false;
            var applied = app.Tuning.Applied;
            launchConfig = EffectiveConfig.From(applied.With("practice.enabled", 1).With("practice.launch", 0)
                .With("debug.slowMotion", 1));
            if (launchConfig.Backend != "P2-Analytic" || applied.GetInt("gesture.control") != 2 ||
                app.Practice.LaunchOverride != null)
            {
                Fail("unsupported-guided-setup");
                return;
            }

            recipe = PracticeLaunchDefinitions.At(launchConfig, 0);
            launchConfig = EffectiveConfig.From(launchConfig.Source
                .With("human.x", recipe.Body.PositionXZ.x).With("human.z", recipe.Body.PositionXZ.y));
            previousConfig = app.Host.ActiveConfig;
            previousInitial = app.Host.Prediction.States[0];
            token = new object();
            launchId = -1;
            app.Practice.LaunchOverride = practiceOverride;
            StartReception();
        }

        private void Retry()
        {
            if (open && error && !suspended && app.DevHasInputFocus) Prepare();
        }

        private void StartReception(bool pausedForResume = false)
        {
            ResetDelivery();
            if (Reception == 1) sequence.RestartFirst(false);
            atFront = false;
            AimTargetPx = default;
            PresentationSeconds = 0;
            view.SetPresentation(false);

            if (!Launch(Reception == 1 || pausedForResume)) return;
            if (Reception == 1)
            {
                var flight = app.Host.Prediction;
                stepRate = app.Clock.StepHz * app.Clock.Tempo;
                contactSeconds = (controller.Plan.TStarStep - flight.States[0].Step) / stepRate;
                frontSeconds = double.PositiveInfinity;
                foreach (var contact in flight.Contacts)
                {
                    if (contact.Surface != SurfaceId.FrontWall) continue;
                    frontSeconds = (contact.Step - flight.States[0].Step) / stepRate;
                    break;
                }
                if (!(frontSeconds < contactSeconds))
                {
                    Fail("guided-feed-has-no-front-wall-before-contact");
                    return;
                }
                if (!pausedForResume) ShowFirstReception();
            }
            else if (!pausedForResume) ArmLiveReception();

            lastTick = ReadTime();
            RefreshView();
        }

        private bool Launch(bool paused)
        {
            app.Clock.Paused = paused;
            long before = app.Host.LaunchId;
            try
            {
                launching = true;
                app.Host.Launch(launchConfig, recipe.Initial, launchConfig.Physics.StepHz * 10, StopCondition.SecondFloorBounce);
                launchId = app.Host.LaunchId;
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
            {
                if (app.Host.LaunchId != before) launchId = app.Host.LaunchId;
                Fail(e.Message);
                return false;
            }
            finally { launching = false; }
            if (controller.Plan.Exists && controller.Plan.TStarStep >= 0) return true;
            Fail(controller.Plan.Reason ?? "guided-contact-plan-unavailable");
            return false;
        }

        private void ShowFirstReception()
        {
            view.SetPresentation(true, launchConfig.Physics.BallRadius);
            view.MoveBall(app.Host.Prediction, PresentationSeconds * stepRate);
            input.SetGuidedReceiver(ReceiveTouch, view.OverControl);
        }

        private void ArmLiveReception()
        {
            input.SetGuidedReceiver(null);
            if (Reception == 2) controller.ArmGuided(token, launchId, HoldEarlySwing);
        }

        private void ResetDelivery()
        {
            controller.DisarmGuided(token);
            delivery = null;
            submitted = held = false;
            result = null;
            pendingFailure = null;
        }

        private void OnLaunched(EffectiveConfig config)
        {
            if (!OwnsCourt || launching) return;
            ReleaseCourt(false);
            foreignLaunch?.Invoke();
        }

        private void OnResolved(ShotRecord record)
        {
            if (!OwnsCourt || suspended || record.LaunchId != launchId) return;
            if (result != null && result.Result != nameof(ShotResult.NoOrder)) return;
            result = record;
            observedResultAt = ReadTime();
        }

        private void OnSystemCancel()
        {
            if (OwnsCourt && sequence.Gesture != null && !suspended) ResetFirstGesture();
        }

        private void ResetFirstGesture()
        {
            sequence.RestartFirst(true);
            PresentationSeconds = frontSeconds;
            view.MoveBall(app.Host.Prediction, frontSeconds * stepRate);
            view.HideRing();
            RefreshView();
        }

        private FrontisProjection Projection()
        {
            var camera = UnityEngine.Camera.main;
            if (camera == null) return null;
            return new FrontisProjection(camera.cameraToWorldMatrix, camera.projectionMatrix, camera.pixelRect,
                view.GestureArea(input.InputAreaOverride), launchConfig.Court, input.ReadRealTime(), Time.frameCount);
        }

        private bool GestureContextChanged()
        {
            var projection = sequence.Gesture?.Projection;
            if (projection == null) return false;
            var camera = UnityEngine.Camera.main;
            return camera == null || projection.Viewport != camera.pixelRect || capturedSafeArea != Screen.safeArea ||
                projection.AdmissionArea != view.GestureArea(input.InputAreaOverride) || projection.Projection != camera.projectionMatrix ||
                projection.CameraToWorld != camera.cameraToWorldMatrix || capturedGestureSettings != app.Tuning.Applied;
        }

        private void ReceiveTouch(TouchSample sample)
        {
            if (!OwnsCourt || !app.DevHasInputFocus || suspended || !atFront || Step == GuidedStep.Watch) return;
            if (GestureContextChanged()) ResetFirstGesture();
            var before = Step;
            var projection = sequence.Gesture?.Projection;
            if (projection == null)
            {
                if (sample.Phase != TouchPhaseKind.Began) return;
                capturedGestureSettings = app.Tuning.Applied;
                capturedSafeArea = Screen.safeArea;
                projection = Projection();
            }
            var dpi = app.GetComponent<GesturePreview>().ReportedDpiOverride ?? Screen.dpi;
            float scale = ScreenMetrics.MmPerPx(dpi, (float)capturedGestureSettings.Get("input.fallbackDpi"), out _);
            sequence.Push(sample, projection, SlingSettings.From(capturedGestureSettings), scale);

            if (Step == GuidedStep.Watch) StartDemo(sequence.ConfirmedGesture.Value, input.ReadRealTime());
            else if (before != Step)
            {
                lastTick = ReadTime();
                if (Step == GuidedStep.Approach)
                    view.StartRing(controller.Plan, controller.Snapshot.Timing, contactSeconds, PresentationSeconds);
                else if (Step == GuidedStep.Aim) ResetFirstGesture();
            }
            RefreshView();
        }

        private void StartDemo(ClosedGesture touch, double receivedAt)
        {
            input.CancelSystem();
            view.SetPresentation(false);
            if (!Launch(false)) return;
            // The input event can relaunch before the host's Update. Its frame delta
            // includes time before this flight and would advance the ball ahead of the new clock map.
            app.Host.ResumeAfterSystemPause();
            controller.ArmGuided(token, launchId, _ => true);
            var order = new ClosedGesture(launchId, Guid.NewGuid().ToString("N"), touch.FingerId,
                app.Host.LaunchRealTime, touch.ReleaseAt, true, GestureOutcome.Swing, touch.Aim, touch.P,
                capturedGestureSettings, "guided-scheduled", app.Host.LaunchRealTime);
            originalTouch = new ClosedGesture(launchId, order.AttemptId, touch.FingerId, touch.BeganAt, touch.ReleaseAt,
                true, GestureOutcome.Swing, touch.Aim, touch.P, touch.Source, touch.Reason, Math.Max(receivedAt, touch.ReleaseAt));
            if (!controller.Presented.TryVisibleAt(double.MaxValue, out var plan, out double target) ||
                !PrepareDelivery(order, plan, target, false))
                Fail("guided-demo-could-not-schedule");
        }

        private bool HoldEarlySwing(ClosedGesture gesture)
        {
            if (delivery != null || submitted || suspended || pendingFailure != null) return true;
            if (!app.DevHasInputFocus || app.Clock.Paused || controller.AttemptConsumed ||
                controller.HasPendingSwing(launchId) || !gesture.HasRelease || gesture.Outcome != GestureOutcome.Swing ||
                !controller.CanBegin(gesture.BeganAt, out _) || gesture.ReleaseAt < gesture.BeganAt ||
                !controller.Presented.TryVisibleAt(gesture.ReleaseAt, out var plan, out double target) || !plan.Exists ||
                plan.Version != controller.Plan.Version ||
                !GuidedShotTiming.ShouldHold(Reception, gesture.ReleaseAt, target, controller.Snapshot.Timing))
                return false;

            originalTouch = gesture;
            if (!PrepareDelivery(gesture, plan, target, true)) pendingFailure = "guided-hold-could-not-schedule";
            return true;
        }

        private bool PrepareDelivery(ClosedGesture order, ContactPlan plan, double target, bool hold)
        {
            var host = app.Host;
            if (!GuidedShotTiming.TrySchedule(order, hold, plan, target, controller.Presented,
                host.ClockMap, host.Prediction, controller.Snapshot.Timing, out var scheduled))
                return false;
            if (!controller.Presented.TryVisibleAt(scheduled.ReleaseAt, out _, out _, out double publishedAt))
                return false;
            delivery = new GuidedShotDelivery(scheduled, token, plan.Version, Math.Max(scheduled.BeganAt, publishedAt));
            deliveryPlan = plan;
            deliveryTarget = target;
            held = hold;
            return true;
        }

        private void TickDelivery()
        {
            if (delivery == null) return;
            var host = app.Host;
            if (deliveryPlan.Version != controller.Plan.Version || delivery.InvalidClock(host.ClockMap))
            {
                Fail("guided-delivery-context-changed");
                return;
            }
            if (!delivery.TryTake(token, launchId, controller.Plan.Version, host.ClockMap, host.ObservedRealTime, out var order))
                return;

            delivery = null;
            submitted = true;
            if (!controller.EnqueueGuided(token, order, originalTouch, deliveryPlan, deliveryTarget, held))
                Fail("guided-delivery-rejected");
            else controller.ProcessPending();
        }

        internal void Suspend()
        {
            if (!OwnsCourt || suspended) return;
            suspended = true;
            // StartReception discards the interrupted flight and keeps the receptions already credited by the sequence.
            input.SetGuidedReceiver(ReceiveTouch, view.OverControl);
            input.CancelSystem();
            StartReception(true);
        }

        private void Resume()
        {
            if (!open || !suspended || !app.DevHasInputFocus) return;
            suspended = false;
            if (error) { RefreshView(); return; }
            if (Reception == 1)
            {
                PresentationSeconds = frontSeconds;
                atFront = true;
                ShowFirstReception();
            }
            else
            {
                if (app.Host.LaunchId != launchId || !app.Host.IsRunning || !controller.Plan.Exists)
                {
                    Fail("guided-resume-reception-unavailable");
                    return;
                }
                app.Host.ResumeAfterSystemPause();
                ArmLiveReception();
            }
            lastTick = ReadTime();
            RefreshView();
        }

        public void Tick()
        {
            if (!open) return;
            double now = ReadTime(), delta = Math.Max(0, now - lastTick);
            lastTick = now;
            if (OwnsCourt && !suspended && app.DevHasInputFocus)
            {
                if (GestureContextChanged()) ResetFirstGesture();
                if (Step == GuidedStep.Flight || Step == GuidedStep.Approach) AdvancePresentation(delta);
                if (Step == GuidedStep.Aim) AimTargetPx = ChooseAimTarget();
                if (pendingFailure != null) Fail(pendingFailure);
                else TickDelivery();
                if (result != null && !error) ObserveResult(now);
            }
            RefreshView();
        }

        private void AdvancePresentation(double delta)
        {
            if (Step == GuidedStep.Flight)
            {
                PresentationSeconds = Math.Min(frontSeconds, PresentationSeconds + delta);
                atFront = PresentationSeconds >= frontSeconds;
            }
            else
            {
                double slowFrom = Math.Max(frontSeconds, contactSeconds - ImpactCue.ApproachMs / 1000d);
                double fast = Math.Min(delta, Math.Max(0, slowFrom - PresentationSeconds));
                PresentationSeconds = Math.Min(contactSeconds, PresentationSeconds + fast + (delta - fast) * .5d);
                view.TickRing(PresentationSeconds);
                sequence.ObserveRing(PresentationSeconds >= contactSeconds);
            }
            view.MoveBall(app.Host.Prediction, PresentationSeconds * stepRate);
        }

        private static readonly float[] AimHeights = { .55f, .68f, .42f };

        private Vector2 ChooseAimTarget()
        {
            var projection = Projection();
            if (projection == null) return default;
            var camera = UnityEngine.Camera.main;
            var court = launchConfig.Court;
            var ball = view.Ball;
            // Pick the opposite side of the front wall with a clear downward pull.
            float side = ball.x < court.Width * .5f ? .70f : .30f;
            Vector2 ballPx = camera.WorldToScreenPoint(ball);
            Vector2 edgePx = camera.WorldToScreenPoint(ball + camera.transform.right * launchConfig.Physics.BallRadius);
            var gestureSettings = app.Tuning.Applied;
            var sling = SlingSettings.From(gestureSettings);
            float scale = ScreenMetrics.MmPerPx(Screen.dpi, (float)gestureSettings.Get("input.fallbackDpi"), out _);
            float pullPx = (sling.DeadMm + sling.FullMm) / (2f * scale);
            for (int i = 0; i < AimHeights.Length; i++)
            {
                var point = new Vector3(court.Width * side, Mathf.Lerp(court.TinTop, court.FrontOutLower, AimHeights[i]), 0);
                Vector2 position = camera.WorldToScreenPoint(point);
                if (Vector2.Distance(position, ballPx) > Vector2.Distance(ballPx, edgePx) + 10 &&
                    projection.TryMap(position, out var wall, out _) && !projection.IsInvalid(wall) &&
                    view.AllowsAim(position, pullPx))
                    return position;
            }
            return default;
        }

        private void ObserveResult(double now)
        {
            if (!Enum.TryParse<ShotResult>(result.Result, out var grade) ||
                (grade != ShotResult.NoOrder && grade != ShotResult.Failed && !result.Applied) ||
                (Reception == 1 && (!result.Applied || grade != ShotResult.Perfect)))
            {
                Fail(result.Reason ?? "guided-contact-not-applied");
                return;
            }

            double minimum = held ? .65 : .35;
            bool observingFlight = result.Applied && app.Host.IsRunning &&
                (app.Host.Current.Step - result.ContactStep) / (double)app.Clock.StepHz <
                launchConfig.Source.Get("practice.observeMaxSeconds");
            if (now - observedResultAt < minimum || observingFlight) return;
            if (AcceptResult(result) && OwnsCourt) StartReception();
        }

        private bool AcceptResult(ShotRecord record)
        {
            if (Enum.TryParse<ShotResult>(record.Result, out var grade))
                sequence.ObserveShot(grade, record.Applied);
            if (Step != GuidedStep.Summary) return true;
            ReleaseCourt(true);
            onComplete?.Invoke();
            RefreshView();
            return false;
        }

        private void Fail(string reason)
        {
            app.Metrics?.Write("guided-error", app.Host.ActiveConfig, app.ActivePresetName, app.ActivePresetFileHash,
                app.Tuning.PendingKeys.Count, app.MetricsSeed, false, app.Clock.DroppedSinceRestart,
                JsonUtility.ToJson(new ErrorTrace { LaunchId = app.Host.LaunchId, Reception = Reception, Reason = reason }));
            error = true;
            ReleaseCourt(true);
            RefreshView();
        }

        [Serializable] private sealed class ErrorTrace
        {
            public long LaunchId;
            public int Reception;
            public string Reason;
        }

        private void RefreshView()
        {
            string key = error ? "guidedRally.unavailable" : Step switch
            {
                GuidedStep.Flight => "guidedRally.aim",
                GuidedStep.Aim => sequence.NeedsRetry ? "guidedRally.tryAgain" : "guidedRally.aim",
                GuidedStep.Pull => "guidedRally.pull",
                GuidedStep.Approach => "guidedRally.waitForRing",
                GuidedStep.Release => "guidedRally.releaseNow",
                GuidedStep.Watch => "guidedRally.watchShot",
                GuidedStep.Live when held && result?.Applied == true => "guidedRally.held",
                GuidedStep.Live when result?.Result == nameof(ShotResult.NoOrder) => "guidedRally.nextBall",
                GuidedStep.Live when Reception == 2 => "guidedRally.releaseLive",
                _ => null
            };
            view?.Refresh(Step, key, Reception, sequence.NormalPerfects, error, suspended, app.DevHasInputFocus,
                AimTargetPx, sequence.Gesture, launchConfig.Court);
        }

        private void ReleaseCourt(bool restore)
        {
            if (!OwnsCourt)
            {
                if (restore) app.Clock.Paused = true;
                return;
            }
            long outgoing = launchId;
            if (restore) app.Clock.Paused = true;
            // Replace our flight while paused, including when the effective config is already identical.
            // The next activity must never inherit a guided ball or a scheduled contact.
            bool replacement = restore && outgoing == app.Host.LaunchId;
            ResetDelivery();
            token = null;
            if (app.Practice.LaunchOverride == practiceOverride) app.Practice.LaunchOverride = null;
            input.SetGuidedReceiver(null);
            input.CancelSystem();
            sequence.RestartFirst(false);
            view.SetPresentation(false);
            if (replacement)
                app.Host.Launch(previousConfig, previousInitial, previousConfig.Physics.StepHz * 10, StopCondition.SecondFloorBounce);
        }

        internal void End()
        {
            if (!open) return;
            open = false;
            if (OwnsCourt) ReleaseCourt(true);
            view.SetOpen(false);
            foreignLaunch = onComplete = null;
        }

        private void Update() => Tick();

        private void OnDestroy()
        {
            if (app != null && app.Host != null) app.Host.Launched -= OnLaunched;
            if (controller != null) controller.ShotResolved -= OnResolved;
            if (input != null) input.SystemCanceled -= OnSystemCancel;
            view?.Dispose();
        }
    }
}
