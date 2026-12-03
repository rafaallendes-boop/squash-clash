using SquashClash.Runtime.Visual;
using UnityEngine;
namespace SquashClash.Runtime.App
{
    // Racket greeting (spec 2026-12-02-tarjeta-compacta-saludo, PR 2). Neutral skeleton for the RED run: it greets nobody.
    [DefaultExecutionOrder(60)]
    public sealed class RacketGreetingPose : MonoBehaviour
    {
        public const double Seconds=1.2;
        public static bool Enabled {get;set;}=true;
        public bool IsHuman {get;private set;}
        public bool Greeting {get;private set;}
        public float TurnWeight {get;private set;}
        public float RacketWeight {get;private set;}
        public void Initialize(CharacterView view,bool isHuman){IsHuman=isHuman;}
        public void Apply(float dt){}
    }
}
