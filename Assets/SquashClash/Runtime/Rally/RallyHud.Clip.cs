using UnityEngine;

namespace SquashClash.Runtime.Rally
{
    // RAL-212. Stub.
    public sealed partial class RallyHud
    {
        // Where «Copiar texto» writes (tests replace it, so a test run does not touch the clipboard).
        public System.Action<string> ClipCopy { get; set; } = text => GUIUtility.systemCopyBuffer = text;
    }
}
