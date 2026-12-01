using SquashClash.Core.Rally;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
namespace SquashClash.Runtime.App
{
    // Point-end reaction (spec 2026-12-01-reaccion-punto): VIEW ONLY. A mute pose in the pause between points: the winner lifts the racket a little,
    // the loser lowers racket and head. Runs after CharacterView and adds a deviation proportional to Weight; with Weight 0 the figure is exactly
    // what CharacterView drew. SKELETON (RED phase): the API compiles and does nothing.
    [DefaultExecutionOrder(50)]
    public sealed class PointReactionPose : MonoBehaviour
    {
        public enum Role { None, Winner, Loser }
        // Visual constants, not game thresholds (SC-Lead, 1 Dec): 0.8 s is the visual cap.
        public const double MaxSeconds=.8,NeutralBeforeServe=.1,MinSeconds=.3,RiseSeconds=.2,FallSeconds=.25;
        public const float WinnerArmDegrees=25,LoserArmDegrees=-35,LoserHeadDegrees=20;
        public static bool Enabled {get;set;}=true;
        public bool IsHuman {get;private set;}
        public float Weight=>0;
        public Role Current=>Role.None;
        public static Role RoleFor(PlayerId? winner,bool isHuman)=>Role.None;
        // Start of the reaction inside a pause of `pause` seconds: right after the point-end freeze.
        public static double Start(double pause)=>0;
        // End of the reaction: the earliest of the 0.8 s cap, the neutral margin before the serve and the rival ritual (`ritualStart`, infinity if none).
        public static double End(double pause,double ritualStart)=>0;
        // False when the window is shorter than MinSeconds: the reaction is skipped, nothing is stretched.
        public static bool Plays(double pause,double ritualStart)=>false;
        // 0 outside [start,end]; ramps up and down inside, 1 in between.
        public static float Envelope(double elapsed,double start,double end)=>0;
        public void Initialize(CharacterView figure,bool isHuman){IsHuman=isHuman;}
        public void OnPointEnded(PointResult result){}
        public void Apply(){}
        private void OnDestroy(){}
    }
}
