using System;
using System.Collections.Generic;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using UnityEngine;

namespace SquashClash.Runtime.Tests
{
    // RAL-212: the platform doubles of the clip tests. The encoder keeps the order and size of every frame and the bytes of the frames a test asks for.
    internal sealed class FakeClipEncoder : IClipEncoder
    {
        public const string Fake = "/fake/SquashClip/squash-titans.mp4";
        public readonly List<int> Frames = new List<int>();
        public readonly List<int> Sizes = new List<int>();
        public readonly Dictionary<int, byte[]> Kept = new Dictionary<int, byte[]>();
        public Predicate<int> Keep = k => false;
        public Func<int> FreeSlots = () => 4;
        public bool FailBegin, Stuck;
        public ClipError BeginError = ClipError.Other, FrameError = ClipError.DiskFull;
        public int FailAtFrame = -1;
        public int Begins, Finishes, Cancels, Purges, Disposes;
        public ClipFormat Format;

        public bool Begin(ClipFormat format)
        {
            Begins++; Format = format; Frames.Clear(); Sizes.Clear(); Kept.Clear();
            if (FailBegin) { State = ClipEncoderState.Failed; Error = BeginError; return false; }
            State = ClipEncoderState.Writing; Error = ClipError.None;
            return true;
        }
        public int Free => FreeSlots();
        public bool Append(byte[] bgra, int frame)
        {
            if (frame != Frames.Count) return false;
            if (frame == FailAtFrame) { State = ClipEncoderState.Failed; Error = FrameError; return false; }
            Frames.Add(frame); Sizes.Add(bgra.Length);
            if (Keep(frame)) Kept[frame] = (byte[])bgra.Clone();
            return true;
        }
        public void Finish() { Finishes++; State = Stuck ? ClipEncoderState.Finishing : ClipEncoderState.Done; }
        public void Cancel() { Cancels++; State = ClipEncoderState.Cancelled; }
        public void Purge() => Purges++;
        public ClipEncoderState State { get; private set; } = ClipEncoderState.Idle;
        public ClipError Error { get; private set; }
        public string Path => State == ClipEncoderState.Done ? Fake : null;
        public void Dispose() => Disposes++;
    }

    internal sealed class FakeClipSharer : IClipSharer
    {
        public bool Works = true;
        public readonly List<string> Shown = new List<string>();
        public ClipShareState State { get; set; } = ClipShareState.None;
        public bool Show(string path)
        {
            if (!Works) return false;
            Shown.Add(path); State = ClipShareState.Open;
            return true;
        }
    }
}
