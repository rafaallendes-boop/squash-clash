using SquashClash.Core.Court;
using UnityEngine;
namespace SquashClash.Core.Rally
{
    // Pure mapping from the closed point to the strings of the «point-end» metric line (spec 2026-12-01-point-end-metric, 3.1-3.3). Observation only.
    public static class PointEndFields
    {
        public static string Player(PlayerId? who)=>!who.HasValue?"none":who.Value==PlayerId.Human?"human":"rival";
        // Order of the spec: tin, then the striker's errors, then unreachable, then any other double bounce is a winner.
        public static string Cause(PointEndCause cause,bool tinTouched,ReceptionResult? reception)
        {
            if(tinTouched)return "tin";
            switch(cause)
            {
                case PointEndCause.Out:case PointEndCause.NotUp:case PointEndCause.ServiceFault:return "error";
                case PointEndCause.DoubleBounce:return reception==ReceptionResult.Unreachable?"unreachable":"winner";
                default:return "none";
            }
        }
        // Raw reason of a double bounce (same ToString as «rally-point»); empty for any other cause.
        public static string Reception(PointEndCause cause,ReceptionResult? reception)=>cause==PointEndCause.DoubleBounce&&reception.HasValue?reception.Value.ToString():"";
        // Long = the bounce lands behind the short line (z > its back edge); on the line or in front is short; no bounce is none.
        public static string Bounce(Vector3? bounce,CourtDimensions court)=>!bounce.HasValue?"none":bounce.Value.z>court.Length-court.ShortLineNearBackEdgeFromBack?"long":"short";
    }
}
