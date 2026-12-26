#if UNITY_IOS || UNITY_EDITOR
using System.Runtime.InteropServices;
using System.Text;
using SquashClash.Core.Rally;

namespace SquashClash.Runtime.App
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 6.3): the iOS encoder and share sheet behind IClipEncoder and IClipSharer. It compiles
    // in the editor so that a mistake shows there, and is only used on the iPhone (ClipExporter.Initialize): elsewhere there is no encoder and the
    // button does not show. An Android build leaves it out: «__Internal» is linked statically and these symbols exist only on iOS. The enums follow the numbers of Plugins/iOS/SquashClipWriter.mm and SquashChallengeShare.mm.
    internal sealed class IosClipEncoder : IClipEncoder
    {
        private readonly byte[] path = new byte[1024];
        private int stride;

        public bool Begin(ClipFormat format)
        {
            stride = format.FrameWidth * 4;
            return SquashClipBegin(format.FrameWidth, format.FrameHeight, format.FramesPerSecond, format.BitsPerSecond) != 0;
        }
        public int Free => SquashClipFree();
        public bool Append(byte[] bgra, int frame) => SquashClipAppend(bgra, stride, frame) != 0;
        public void Finish() => SquashClipFinish();
        public void Cancel() => SquashClipCancel();
        public void Purge() => SquashClipPurge();
        public ClipEncoderState State => (ClipEncoderState)SquashClipState();
        public ClipError Error => (ClipError)SquashClipError();
        public string Path
        {
            get
            {
                int length = SquashClipPath(path, path.Length);
                return length > 0 ? Encoding.UTF8.GetString(path, 0, length) : null;
            }
        }
        public void Dispose() { }

        [DllImport("__Internal")] private static extern int SquashClipBegin(int width, int height, int fps, int bitrate);
        [DllImport("__Internal")] private static extern int SquashClipFree();
        [DllImport("__Internal")] private static extern int SquashClipAppend(byte[] bgra, int bytesPerRow, int frame);
        [DllImport("__Internal")] private static extern void SquashClipFinish();
        [DllImport("__Internal")] private static extern void SquashClipCancel();
        [DllImport("__Internal")] private static extern int SquashClipState();
        [DllImport("__Internal")] private static extern int SquashClipError();
        [DllImport("__Internal")] private static extern int SquashClipPath(byte[] buffer, int length);
        [DllImport("__Internal")] private static extern void SquashClipPurge();
    }

    internal sealed class IosClipSharer : IClipSharer
    {
        public bool Show(string path) => !string.IsNullOrEmpty(path) && SquashClipShare(path) != 0;
        public ClipShareState State => (ClipShareState)SquashClipShareState();

        [DllImport("__Internal")] private static extern int SquashClipShare([MarshalAs(UnmanagedType.LPUTF8Str)] string path);
        [DllImport("__Internal")] private static extern int SquashClipShareState();
    }
}
#endif
