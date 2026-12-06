using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using UnityEngine;
namespace SquashClash.Runtime.Visual
{
    // SKELETON (RED): compiles, records nothing. The behaviour comes after the failing tests are saved.
    [DefaultExecutionOrder(1000)]
    public sealed class ReplayRecorder : MonoBehaviour
    {
        public static bool Enabled {get;set;}=true;
        public static bool IncludeAutopilot {get;set;}
        public static void Reset(){Enabled=true;IncludeAutopilot=false;}
        public bool Recording {get;private set;}
        public BestPoint Tally {get;}=new BestPoint();
        public ReplayBuffer Current {get;private set;}
        public ReplayBuffer Best {get;private set;}
        public void Initialize(AppBootstrap app,RallyDirector rally,ShotController controller,BallView ball,PlaceholderPlayers players){}
        public void Capture(float dt){}
        private void LateUpdate()=>Capture(Time.unscaledDeltaTime);
    }
}
