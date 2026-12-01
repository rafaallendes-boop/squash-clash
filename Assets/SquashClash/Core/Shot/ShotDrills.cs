using System;
using System.Collections.Generic;

namespace SquashClash.Core.Shot
{
    public sealed class ShotDrill
    {
        public string Id { get; }
        public string Name { get; }
        public IReadOnlyList<int> Launches { get; }

        public ShotDrill(string id, string name, params int[] launches)
        {
            Id = id;
            Name = name;
            Launches = Array.AsReadOnly((int[])launches.Clone());
        }
    }

    public enum ShotDrillVerdict { Perfect, ValidEarly, ValidLate, Early, Late, NoSwing, AfterBounce, Other }

    public static class ShotDrills
    {
        public static IReadOnlyList<ShotDrill> All { get; } = Array.Empty<ShotDrill>();

        public static ShotDrillVerdict Classify(ShotRecord record, bool afterBounce = false) => ShotDrillVerdict.Other;
    }

    public sealed class ShotDrillRun
    {
        public ShotDrill Drill { get; }
        public int Played => 0;
        public int Remaining => Drill.Launches.Count;
        public int NextLaunch => -1;
        public bool Finished => false;

        public ShotDrillRun(ShotDrill drill) => Drill = drill;

        public int Count(ShotDrillVerdict verdict) => 0;
        public bool Record(ShotDrillVerdict verdict) => false;
    }
}
