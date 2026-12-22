using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    [DefaultExecutionOrder(40)]
    public sealed class MatchIntroPose : MonoBehaviour
    {
        public float Time { get; set; }
        public void Initialize(CharacterView figure, MatchIntroStance stance, bool leftHanded) { }
        public void Apply(float time) { }
    }
}
