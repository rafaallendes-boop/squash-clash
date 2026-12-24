using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace SquashClash.Runtime.Tests
{
    internal sealed class ZGuidedRallyDriver : IDisposable
    {
        internal const string Key = "sc.firstRun.guidedRally";
        internal const string Layer = "guided-rally-layer";
        internal const string Entry = "drills-guided-rally";
        internal const string Skip = "guided-rally-skip";
        internal const string Summary = "guided-rally-summary";
        internal const string GoToMatch = "guided-rally-go-to-match";
        internal const string Instruction = "guided-rally-instruction";

        private readonly AppBootstrap app;
        private readonly ShotController controller;
        private readonly Touchscreen touch;
        private readonly Func<double> previousTime;
        private readonly Action refresh;
        private double now;
        private int finger = 40;
        internal readonly List<ShotRecord> Results = new List<ShotRecord>();

        internal ZGuidedRallyDriver(AppBootstrap app, Action refresh)
        {
            this.app = app;
            this.refresh = refresh;
            controller = app.GetComponent<ShotController>();
            previousTime = GuidedTutorial.Now;
            now = Math.Max(Time.realtimeSinceStartupAsDouble, app.Host.ObservedRealTime);
            GuidedTutorial.Now = () => now;
            touch = InputSystem.AddDevice<Touchscreen>();
            controller.ShotResolved += Record;
        }

        internal GuidedTutorial Guide
        {
            get
            {
                var guide = app.GetComponent<GuidedTutorial>();
                Assert.That(guide, Is.Not.Null, "guided tutorial owns the court");
                return guide;
            }
        }

        internal double StepReal => 1d / app.Clock.StepHz / app.Clock.Tempo;

        public void Dispose()
        {
            controller.ShotResolved -= Record;
            if (touch.added) InputSystem.RemoveDevice(touch);
            GuidedTutorial.Now = previousTime;
        }

        private void Record(ShotRecord record) => Results.Add(record);

        internal void Frame(double delta)
        {
            now += delta;
            app.Host.Advance(delta);
            controller.ProcessPending();
            app.GetComponent<GuidedTutorial>()?.Tick();
            refresh();
        }

        internal void Until(Func<bool> condition, string step, double? budget = null)
        {
            int frames = (int)Math.Ceiling((budget ?? app.Host.Prediction.States.Count * StepReal * 3) / StepReal);
            for (int i = 0; i < frames && !condition(); i++) Frame(StepReal);
            Assert.That(condition(), Is.True, step);
        }

        internal void Send(Phase phase, Vector2 pos, int? id = null)
        {
            now = Math.Max(now, Time.realtimeSinceStartupAsDouble) + StepReal;
            InputSystem.QueueStateEvent(touch, new TouchState { touchId = id ?? finger, phase = phase, position = pos }, now);
            InputSystem.Update();
            refresh();
        }

        internal Vector2 PullPoint(Vector2 anchor)
        {
            var settings = SlingSettings.From(app.Host.ActiveConfig.Source);
            float scale = SquashClash.Runtime.Input.ScreenMetrics.MmPerPx(Screen.dpi,
                (float)app.Host.ActiveConfig.Source.Get("input.fallbackDpi"), out _);
            return anchor - Vector2.up * (settings.DeadMm + (settings.FullMm - settings.DeadMm) / 2) / scale;
        }

        internal Vector2 BeginAndPull()
        {
            Until(() => Guide.Step == GuidedStep.Aim, "the paused first reception reaches the frontis");
            Vector2 aim = Guide.AimTargetPx;
            Send(Phase.Began, aim);
            Assert.That(Guide.Step, Is.EqualTo(GuidedStep.Pull));
            Vector2 pulled = PullPoint(aim);
            Send(Phase.Moved, pulled);
            Assert.That(Guide.Step, Is.EqualTo(GuidedStep.Approach));
            return pulled;
        }

        internal void FirstStroke()
        {
            var pulled = BeginAndPull();
            Until(() => Guide.Step == GuidedStep.Release, "the ring fits before the first release");
            Send(Phase.Ended, pulled);
            Frame(0);
            Assert.That(Guide.Step, Is.EqualTo(GuidedStep.Watch));
            Until(() => Guide.Reception == 2, "the applied first stroke advances to reception two");
        }

        internal double Target()
        {
            controller.ProcessPending();
            Assert.That(app.Host.ClockMap.TrySimToReal(controller.Plan.TStarStep, 0, out var target),
                Is.True, "the live reception has a mapped contact");
            double publishedAt = Math.Max(target, app.Host.ObservedRealTime);
            Assert.That(controller.Presented.TryVisibleAt(publishedAt, out var plan, out var published), Is.True);
            Assert.That(plan.Version, Is.EqualTo(controller.Plan.Version));
            Assert.That(published, Is.EqualTo(target));
            return published;
        }

        internal ClosedGesture Close(double release, string attempt, GestureOutcome outcome = GestureOutcome.Swing)
        {
            double began = app.Host.LaunchRealTime;
            return new ClosedGesture(app.Host.LaunchId, attempt, ++finger, began, release, true, outcome,
                new Vector2(3.2f, 2f), .5f, controller.Snapshot.Reception, "test-swing", release);
        }

        internal void Deliver(ClosedGesture gesture)
        {
            var host = app.Host;
            while (host.ObservedRealTime + StepReal < gesture.ReleaseAt) Frame(StepReal);
            Frame(Math.Max(0, gesture.ReleaseAt - host.ObservedRealTime));
            controller.Enqueue(gesture);
            controller.ProcessPending();
            refresh();
        }

        internal double LateRelease()
        {
            double steps = controller.Plan.KOut.Steps;
            long whole = (long)Math.Floor(steps);
            Assert.That(app.Host.ClockMap.TrySimToReal(whole + 1, 0, out double release), Is.True);
            return release + controller.Snapshot.Timing.LatencyCompMs / 1000d;
        }

        internal void CompleteWithFourFailedSwings()
        {
            FirstStroke();
            for (int i = 2; i <= 6; i++)
            {
                int current = i;
                Deliver(Close(LateRelease(), "late-" + i));
                Until(() => Guide.Reception > current || Guide.Step == GuidedStep.Summary, "evaluated swing " + i);
            }
            Assert.That(Guide.Step, Is.EqualTo(GuidedStep.Summary));
        }

        [Serializable]
        internal sealed class MetricLine
        {
            public string kind, payload;
            public ShotRecord Shot => JsonUtility.FromJson<ShotRecord>(payload);
        }

        // Compare the token on disk to the exact token emitted for the expected in-memory double.
        // JsonUtility.FromJson can give a neighboring double for a timestamp.
        internal static string MetricNumber(string payload, string field)
        {
            var match = Regex.Match(payload, $@"[{{,]\s*""{Regex.Escape(field)}""\s*:\s*(-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)\s*(?=[,}}])");
            Assert.That(match.Success, Is.True, "missing numeric metric " + field);
            return match.Groups[1].Value;
        }

        internal static MetricLine[] Metrics(AppBootstrap app) => File.ReadLines(app.Metrics.CurrentFilePath)
            .Select(JsonUtility.FromJson<MetricLine>).ToArray();

        internal static void AssertGuidedLayer(VisualElement root)
        {
            var layer = root.Q(Layer);
            Assert.That(layer, Is.Not.Null, "the requested activity opens guided practice");
            Assert.That(layer.style.display.value, Is.Not.EqualTo(DisplayStyle.None));
        }
    }
}
