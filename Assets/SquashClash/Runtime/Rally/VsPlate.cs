using System;
using UnityEngine;
namespace SquashClash.Runtime.Rally
{
    // Vs plate clock (Front 4): real unscaled time, replaceable by tests. Age = Now() - shownAt; never a sum of the clamped HUD dt.
    // View only: reads and writes no game state. Wired into RallyHud.VsPlate.cs (ShowVsPlate / RefreshVsPlate).
    public static class VsPlate
    {
        public static Func<double> Now=()=>Time.unscaledTimeAsDouble;
    }
}
