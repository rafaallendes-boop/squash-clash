using System;
using SquashClash.Core.Rally;

namespace SquashClash.Runtime.App
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 6.2): what the clip export needs from the platform. On iOS the native plugin implements
    // both; in the editor there is none and the tests give doubles.
    public enum ClipEncoderState { Idle, Writing, Finishing, Done, Failed, Cancelled }
    public enum ClipShareState { None, Open, Completed, Dismissed, Failed }

    public interface IClipEncoder : IDisposable
    {
        bool Begin(ClipFormat format);           // false: Error says why
        int Free { get; }                        // frames it can take now
        bool Append(byte[] bgra, int frame);     // row 0 is the top; frames 0,1,2... in order
        void Finish();                           // asynchronous: poll State
        void Cancel();                           // asynchronous: deletes the file
        void Purge();                            // deletes the temporary folder
        ClipEncoderState State { get; }
        ClipError Error { get; }
        string Path { get; }                     // valid in Done
    }

    public interface IClipSharer
    {
        bool Show(string path);                  // false: the sheet could not be presented
        ClipShareState State { get; }
    }
}
