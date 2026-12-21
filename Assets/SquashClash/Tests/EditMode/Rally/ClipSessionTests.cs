using System;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 6.1, A5): the export's state machine.
    // Idle -> Preparing -> Rendering -> Finishing -> Ready <-> Sharing; Preparing, Rendering and Finishing may end in Cancelled or Failed, and those in Idle.
    public sealed class ClipSessionTests
    {
        private static ClipSession In(ClipState state)
        {
            var s = new ClipSession();
            switch (state)
            {
                case ClipState.Idle: break;
                case ClipState.Preparing: s.Prepare(); break;
                case ClipState.Rendering: s.Prepare(); s.Render(10); break;
                case ClipState.Finishing: s.Prepare(); s.Render(10); s.Finish(); break;
                case ClipState.Ready: s.Prepare(); s.Render(10); s.Finish(); s.Complete(); break;
                case ClipState.Sharing: s.Prepare(); s.Render(10); s.Finish(); s.Complete(); s.Share(); break;
                case ClipState.Cancelled: s.Prepare(); s.Cancel(); break;
                case ClipState.Failed: s.Prepare(); s.Fail(ClipError.Other); break;
            }
            Assert.That(s.State, Is.EqualTo(state), "fixture: the session reaches " + state);
            return s;
        }

        private static readonly (string name, Func<ClipSession, bool> call, ClipState[] from, ClipState to)[] Moves =
        {
            ("Prepare", s => s.Prepare(), new[] { ClipState.Idle }, ClipState.Preparing),
            ("Render", s => s.Render(10), new[] { ClipState.Preparing }, ClipState.Rendering),
            ("Finish", s => s.Finish(), new[] { ClipState.Rendering }, ClipState.Finishing),
            ("Complete", s => s.Complete(), new[] { ClipState.Finishing }, ClipState.Ready),
            ("Share", s => s.Share(), new[] { ClipState.Ready }, ClipState.Sharing),
            ("ShareClosed", s => s.ShareClosed(), new[] { ClipState.Sharing }, ClipState.Ready),
            ("Cancel", s => s.Cancel(), new[] { ClipState.Preparing, ClipState.Rendering, ClipState.Finishing }, ClipState.Cancelled),
            ("Fail", s => s.Fail(ClipError.DiskFull), new[] { ClipState.Preparing, ClipState.Rendering, ClipState.Finishing }, ClipState.Failed),
            ("Reset", s => s.Reset(), new[] { ClipState.Cancelled, ClipState.Failed }, ClipState.Idle)
        };

        [Test]
        public void EveryListedMove_Works_AndEveryOtherIsIgnored()
        {
            int valid = 0, invalid = 0;
            foreach (ClipState start in Enum.GetValues(typeof(ClipState)))
                foreach (var move in Moves)
                {
                    var s = In(start);
                    bool allowed = Array.IndexOf(move.from, start) >= 0;
                    var error = s.Error;
                    Assert.That(move.call(s), Is.EqualTo(allowed), move.name + " from " + start);
                    Assert.That(s.State, Is.EqualTo(allowed ? move.to : start), move.name + " from " + start + ": state");
                    if (allowed) valid++;
                    else { invalid++; Assert.That(s.Error, Is.EqualTo(error), move.name + " from " + start + ": error untouched"); }
                }
            Assert.That(valid, Is.EqualTo(14), "not vacuous");
            Assert.That(invalid, Is.EqualTo(Moves.Length * 8 - 14));
        }

        [Test]
        public void Fail_KeepsItsReason_AndResetForgetsIt()
        {
            var s = In(ClipState.Rendering);
            Assert.That(s.Fail(ClipError.Interrupted), Is.True);
            Assert.That(s.Error, Is.EqualTo(ClipError.Interrupted));
            Assert.That(s.Reset(), Is.True);
            Assert.That(s.Error, Is.EqualTo(ClipError.None));
        }

        [Test]
        public void CancellingTwice_IsHarmless()
        {
            var s = In(ClipState.Rendering);
            Assert.That(s.Cancel(), Is.True);
            Assert.That(s.Cancel(), Is.False);
            Assert.That(s.State, Is.EqualTo(ClipState.Cancelled));
        }

        [Test]
        public void Progress_NeverGoesDown_AndReaches1OnlyWhenReady()
        {
            var s = In(ClipState.Preparing);
            var seen = new List<float> { s.Progress };
            s.Render(200); seen.Add(s.Progress);
            foreach (int accepted in new[] { 1, 50, 120, 90, 200, 500 }) { s.Accepted(accepted); seen.Add(s.Progress); }
            s.Finish(); seen.Add(s.Progress);
            Assert.That(seen, Is.Ordered.Ascending);
            Assert.That(seen[2], Is.GreaterThan(0f).And.LessThan(.05f), "one frame of 200");
            Assert.That(seen[4], Is.EqualTo(.6f).Within(1e-4f), "90 after 120 does not take it back");
            foreach (float value in seen) Assert.That(value, Is.LessThan(1f), "not Ready yet");
            Assert.That(s.Progress, Is.EqualTo(.99f).Within(1e-4f), "all accepted: 99 % until the file is closed");
            s.Complete();
            Assert.That(s.Progress, Is.EqualTo(1f));
        }

        [Test]
        public void Accepted_CountsOnlyWhileRendering()
        {
            var s = In(ClipState.Preparing);
            Assert.That(s.Accepted(5), Is.False);
            Assert.That(s.Progress, Is.EqualTo(0f));
        }
    }
}
