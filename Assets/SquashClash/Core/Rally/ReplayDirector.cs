using SquashClash.Core.Court;
using UnityEngine;

namespace SquashClash.Core.Rally
{
    // RAL-210 stub (RED): compiles, gives the wrong answers.
    public struct ReplayCameraPose
    {
        public Vector3 Position;public Quaternion Rotation;public float FieldOfView;
    }

    public sealed class ReplayDirector
    {
        private readonly ReplayPlan plan;
        public ReplayDirector(ReplayBuffer clip,CourtDimensions court,float aspect){plan=ReplayPlan.For(clip);}
        public ReplayPlan Plan=>plan;
        public ReplayCameraPose Pose(float t)=>new ReplayCameraPose{Rotation=Quaternion.identity};
        public ReplayAngle AngleAt(float t)=>ReplayAngle.BackGlass;
    }
}
