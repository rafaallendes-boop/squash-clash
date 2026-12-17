using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Input;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace SquashClash.Core.Tests.Shot
{
    public sealed class GuidedBoundaryRegressionTests : InputTestFixture
    {
        [Test]
        public void PerfectRingKeepsTheRadiiFromTheBase()
        {
            var fit = typeof(TimingRingView).GetField("FitRadius", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(fit, Is.Not.Null);
            Assert.That(fit.GetRawConstantValue(), Is.EqualTo(.1f));
            Assert.That(TimingRingView.OuterRadius, Is.EqualTo(.45f));
        }

        [Test]
        public void InactiveGuidePreservesTheOrdinaryOnInputTrace()
        {
            var go = new GameObject("ordinary touch trace");
            go.SetActive(false);
            var screen = InputSystem.AddDevice<Touchscreen>();
            Action<InputEventPtr, InputDevice> onInput = null;
            try
            {
                var input = go.AddComponent<TouchInputAdapter>();
                MethodInfo Private(string name) => typeof(TouchInputAdapter).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
                var onEvent = Private("OnInput");
                Assert.That(onEvent, Is.Not.Null);
                onInput = (Action<InputEventPtr, InputDevice>)Delegate.CreateDelegate(typeof(Action<InputEventPtr, InputDevice>), input, onEvent);
                InputSystem.onEvent += onInput;
                void Lifecycle(string name, bool value) => Private(name).Invoke(input, new object[] { value });
                input.InputAreaOverride = new Rect(10, 10, 100, 100);
                input.UiBlocker = pos => pos.x >= 80;
                var actual = new List<(long sequence, int id, TouchPhaseKind phase, Vector2 position, double timestamp, string reason)>();
                input.SampleReceived += s => actual.Add((s.Sequence, s.FingerId, s.Phase, s.PositionPx, s.TimeReal, null));
                input.SampleFiltered += (s, reason) => actual.Add((s.Sequence, s.FingerId, s.Phase, s.PositionPx, s.TimeReal, reason));
                const double start = 8;
                double now = start;
                input.ReadRealTime = () => now;
                void Send(int id, Phase phase, int x)
                {
                    now += .125;
                    InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, phase = phase, position = new Vector2(x, 40) }, now);
                    InputSystem.Update();
                }

                Send(1, Phase.Began, 20);
                Send(1, Phase.Moved, 21);
                Send(1, Phase.Ended, 22);
                Send(2, Phase.Began, 85);
                Send(2, Phase.Moved, 40);
                Send(2, Phase.Ended, 40);
                Send(3, Phase.Began, 5);
                Send(3, Phase.Ended, 5);
                Send(4, Phase.Began, 20);
                Lifecycle("OnApplicationFocus", false);
                Send(4, Phase.Moved, 21);
                Lifecycle("OnApplicationFocus", true);
                Send(4, Phase.Ended, 22);
                Send(5, Phase.Began, 20);
                Lifecycle("OnApplicationPause", true);
                Send(5, Phase.Canceled, 20);
                Lifecycle("OnApplicationPause", false);
                Send(6, Phase.Began, 20);
                Send(6, Phase.Ended, 20);

                (long, int, TouchPhaseKind, Vector2, double, string) Entry(
                    long i, int id, TouchPhaseKind phase, int x, string reason = null) =>
                    (i, id, phase, new Vector2(x, 40), start + i * .125, reason);
                // Emission order and payload from TouchInputAdapter.OnInput at 50f3c2e0.
                Assert.That(actual, Is.EqualTo(new[]
                {
                    Entry(1, 1, TouchPhaseKind.Began, 20),
                    Entry(2, 1, TouchPhaseKind.Moved, 21),
                    Entry(3, 1, TouchPhaseKind.Ended, 22),
                    Entry(4, 2, TouchPhaseKind.Began, 85, "suppressed-ui-or-contact"),
                    Entry(5, 2, TouchPhaseKind.Moved, 40, "suppressed-ui-or-contact"),
                    Entry(6, 2, TouchPhaseKind.Ended, 40, "suppressed-ui-or-contact"),
                    Entry(7, 3, TouchPhaseKind.Began, 5, "outside-safe-area"),
                    Entry(8, 3, TouchPhaseKind.Ended, 5, "outside-safe-area"),
                    Entry(9, 4, TouchPhaseKind.Began, 20),
                    Entry(10, 4, TouchPhaseKind.Moved, 21, "focus"),
                    Entry(11, 4, TouchPhaseKind.Ended, 22, "suppressed-ui-or-contact"),
                    Entry(12, 5, TouchPhaseKind.Began, 20),
                    Entry(13, 5, TouchPhaseKind.Canceled, 20, "pause"),
                    Entry(14, 6, TouchPhaseKind.Began, 20),
                    Entry(15, 6, TouchPhaseKind.Ended, 20)
                }));
            }
            finally
            {
                if (onInput != null) InputSystem.onEvent -= onInput;
                Object.DestroyImmediate(go);
                InputSystem.RemoveDevice(screen);
            }
        }
    }
}
