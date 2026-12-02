using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Input;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using InputPhase = UnityEngine.InputSystem.TouchPhase;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZBeganRejectionLogTests
    {
        private const string Prefix = "[SquashClash] Began rechazado ";
        private const int TouchId = 7;
        private static readonly Vector2 TouchPosition = new Vector2(100, 200);
        private static readonly MethodInfo OnSample = typeof(GesturePreview).GetMethod("OnSample", BindingFlags.NonPublic | BindingFlags.Instance);
        private readonly List<(string Message, LogType Type)> lines = new List<(string, LogType)>();
        private AppBootstrap app;
        private GesturePreview preview;
        private ShotController controller;
        private TouchInputAdapter input;
        private Touchscreen screen;
        private double now;
        private long sequence;

        [UnitySetUp]
        public IEnumerator Boot()
        {
            lines.Clear();
            sequence = 0;
            yield return PlayModeTestWorld.ClearApp();
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            yield return null;
            app = AppBootstrap.Instance;
            app.GetComponent<ResumeOverlay>().Continue();
            app.Clock.Paused = false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults, "Began log fixture", app.Build.Label), new List<string>());
            app.Tuning.Set("launcher.repeatSeconds", 0);
            app.Tuning.Set("gesture.control", 2);
            app.LaunchCurrent();
            controller = app.GetComponent<ShotController>();
            preview = app.GetComponent<GesturePreview>();
            input = app.GetComponent<TouchInputAdapter>();
            app.Host.enabled = app.enabled = controller.enabled = app.Rally.enabled = false;
            input.InputAreaOverride = new Rect(0, 0, 5000, 5000);
            input.UiBlocker = _ => false;
            now = app.Host.LaunchRealTime;
            input.ReadRealTime = () => now;
            Assert.That(controller.Available, Is.True);
            Application.logMessageReceived += OnLog;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Application.logMessageReceived -= OnLog;
            if (screen != null)
            {
                InputSystem.RemoveDevice(screen);
                screen = null;
            }
            yield return PlayModeTestWorld.ClearApp();
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (message.StartsWith(Prefix, StringComparison.Ordinal))
                lines.Add((message, type));
        }

        private void Sample(TouchPhaseKind phase, double time)
        {
            // Keep the event timestamp exact. Input System may round it when it translates the time offset.
            OnSample.Invoke(preview, new object[] { new TouchSample(TouchId, phase, TouchPosition, time, ++sequence) });
        }

        private void QueueSample(InputPhase phase, double time)
        {
            if (screen == null)
                screen = InputSystem.AddDevice<Touchscreen>();
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = TouchId, phase = phase, position = TouchPosition }, time);
            InputSystem.Update();
        }

        private Dictionary<string, string> OnlyLog(string reason)
        {
            Assert.That(lines, Has.Count.EqualTo(1));
            var line = lines[0];
            Assert.That(line.Type, Is.EqualTo(LogType.Log));
            Assert.That(line.Message, Does.Not.Contain("\n").And.Not.Contain("\r"));
            var fields = line.Message.Substring(Prefix.Length).Split(' ')
                .Select(part => part.Split('=')).ToDictionary(pair => pair[0], pair => pair[1]);
            Assert.That(fields.Keys, Is.EqualTo(new[]
            {
                "motivo", "evento", "lanzamiento", "ulps", "observado", "canceladoAntes",
                "foco", "pausaApp", "relojEnPausa", "reanudar", "touchId"
            }));
            Assert.That(fields["motivo"], Is.EqualTo(reason));
            Assert.That(Number(fields, "lanzamiento"), Is.EqualTo(app.Host.LaunchRealTime));
            Assert.That(Number(fields, "observado"), Is.EqualTo(app.Host.ObservedRealTime));
            Assert.That(Number(fields, "touchId"), Is.EqualTo(TouchId));
            return fields;
        }

        private static double Number(Dictionary<string, string> fields, string name) =>
            double.Parse(fields[name], CultureInfo.InvariantCulture);

        private string[] Metrics()
        {
            preview.FlushRecords();
            return File.ReadAllLines(app.Metrics.CurrentFilePath);
        }

        private void AssertFilteredMetric(string[] before, string reason, TouchPhaseKind phase, double? time = null)
        {
            var after = Metrics();
            Assert.That(after.Take(before.Length), Is.EqualTo(before), "Existing metric lines are byte-identical");
            var added = after.Skip(before.Length).ToArray();
            Assert.That(added, Has.Length.EqualTo(1));
            string line = added[0];
            Assert.That(line, Does.Contain("\"kind\":\"m24-input-filtered\""));
            Assert.That(line, Does.Contain("\\\"control\\\":\\\"M2-4\\\""));
            Assert.That(line, Does.Contain($"\\\"reason\\\":\\\"{reason}\\\""));
            Assert.That(line, Does.Contain($"\\\"phase\\\":\\\"{phase}\\\""));
            Assert.That(line, Does.Contain($"\\\"id\\\":{TouchId},"));
            if (time.HasValue)
                Assert.That(line, Does.Contain(FormattableString.Invariant($"\\\"timeReal\\\":{time.Value:R},")));
        }

        [Test]
        public void Began_OneUlpBeforeLaunch_ReportsMinusOne()
        {
            double launch = app.Host.LaunchRealTime;
            double time = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(launch) - 1);
            var before = Metrics();
            Sample(TouchPhaseKind.Began, time);
            AssertFilteredMetric(before, "outside-reception", TouchPhaseKind.Began, time);
            var fields = OnlyLog("outside-reception");
            Assert.That(Number(fields, "evento"), Is.EqualTo(time));
            Assert.That(Number(fields, "ulps"), Is.EqualTo(-1));
        }

        [Test]
        public void Began_FiveMillisecondsBeforeLaunch_ReportsLargeNegativeUlps()
        {
            double time = app.Host.LaunchRealTime - .005;
            var before = Metrics();
            Sample(TouchPhaseKind.Began, time);
            AssertFilteredMetric(before, "outside-reception", TouchPhaseKind.Began, time);
            var fields = OnlyLog("outside-reception");
            Assert.That(Number(fields, "evento"), Is.EqualTo(time));
            Assert.That(Number(fields, "ulps"), Is.LessThan(-1));
        }

        [Test]
        public void Began_AfterReceptionClosed_ReportsNonnegativeUlps()
        {
            controller.CloseReception();
            double time = app.Host.ObservedRealTime + .005;
            var before = Metrics();
            Sample(TouchPhaseKind.Began, time);
            AssertFilteredMetric(before, "outside-reception", TouchPhaseKind.Began, time);
            var fields = OnlyLog("outside-reception");
            Assert.That(Number(fields, "evento"), Is.EqualTo(time));
            Assert.That(Number(fields, "ulps"), Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void Began_BeforeSystemCancellation_ReportsAdapterRejection()
        {
            now += .010;
            input.CancelSystem();
            var before = Metrics();
            QueueSample(InputPhase.Began, now - .005);
            AssertFilteredMetric(before, "suppressed-ui-or-contact", TouchPhaseKind.Began);
            var fields = OnlyLog("suppressed-ui-or-contact");
            Assert.That(Number(fields, "canceladoAntes"), Is.EqualTo(now));
            Assert.That(Number(fields, "evento"), Is.LessThan(now));
        }

        [Test]
        public void Began_WithPausedClock_ReportsContextChangeWithoutAMetric()
        {
            app.Clock.Paused = true;
            var before = Metrics();
            Sample(TouchPhaseKind.Began, now);
            Assert.That(Metrics(), Is.EqualTo(before));
            var fields = OnlyLog("context-changed");
            Assert.That(fields["relojEnPausa"], Is.EqualTo("true").IgnoreCase);
            Assert.That(fields["reanudar"], Is.EqualTo("false").IgnoreCase);
        }

        [Test]
        public void AcceptedBeganMovedAndEnded_AreSilent()
        {
            Sample(TouchPhaseKind.Began, now);
            Assert.That(preview.Active, Is.True, "The touch was accepted");
            Sample(TouchPhaseKind.Moved, now + .01);
            Sample(TouchPhaseKind.Ended, now + .02);
            Assert.That(lines, Is.Empty);
        }

        [Test]
        public void FilteredMovedAndEnded_KeepTheirMetricsAndStaySilent()
        {
            now += .01;
            input.CancelSystem();
            var before = Metrics();
            QueueSample(InputPhase.Moved, now - .005);
            AssertFilteredMetric(before, "suppressed-ui-or-contact", TouchPhaseKind.Moved);
            before = Metrics();
            QueueSample(InputPhase.Ended, now - .004);
            AssertFilteredMetric(before, "suppressed-ui-or-contact", TouchPhaseKind.Ended);
            Assert.That(lines, Is.Empty);
        }
    }
}
