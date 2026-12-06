using System;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using UnityEngine;
namespace SquashClash.Runtime.Visual
{
    // Skeleton (RED, Repetición PR 4): compiles and draws nothing.
    public sealed class ReplayStage : IDisposable
    {
        public ReplayStage(BallView liveBall,PlaceholderPlayers players){}
        public Transform Root {get;private set;}
        public Transform Ball {get;private set;}
        public Transform Figure(int index)=>null;
        public Vector3 BallPosition=>default;
        public bool BallShown=>false;
        public void Apply(ReplayPose pose){}
        public void Dispose(){}
    }
}
