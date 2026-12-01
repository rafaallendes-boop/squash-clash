using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Shot
{
    public sealed class ShotDrillMode : MonoBehaviour
    {
        public ShotDrillRun Current => null;
        public bool Active => false;
        public string EndReason => "";

        public void Initialize(AppBootstrap app, ShotController controller, PracticeMode practice, RallyDirector rally) { }
        public bool Begin(ShotDrill drill) => false;
        public void Stop() { }
    }
}
