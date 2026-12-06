using System;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Rally;
using UnityEngine;
namespace SquashClash.Runtime.Visual
{
    // Skeleton (RED, Repetición PR 4): compiles and plays nothing.
    public sealed class ReplayPlayer : MonoBehaviour
    {
        public const float NormalSpeed=1f,SlowSpeed=.5f;
        public bool Playing {get;private set;}
        public float Speed {get;private set;}=NormalSpeed;
        public float Head {get;private set;}
        public float Duration {get;private set;}
        public ReplayStage Stage {get;private set;}
        public event Action<bool> Ended;
        public void Initialize(AppBootstrap app,RallyDirector rally,ReplayRecorder recorder,BallView ball,PlaceholderPlayers players,LegibilityAids aids){}
        public bool Play(ReplayBuffer buffer,float speed=NormalSpeed)=>false;
        public bool PlayBest(float speed=NormalSpeed)=>false;
        public bool SetSpeed(float speed)=>false;
        public void Cut(){}
        public void Tick(float unscaledDeltaTime){}
    }
}
