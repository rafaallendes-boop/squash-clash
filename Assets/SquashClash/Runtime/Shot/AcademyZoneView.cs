using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using UnityEngine;

namespace SquashClash.Runtime.Shot
{
    public sealed class AcademyZoneView : MonoBehaviour
    {
        public bool Shown => false;
        public AcademyZone Zone => default;
        public void Initialize(AppBootstrap app) { }
        public void Tick() { }
    }
}
