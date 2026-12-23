using System;
using System.Collections.Generic;
using SquashClash.Core.Localization;

namespace SquashClash.Core.Shot
{
    public sealed class ShotDrill
    {
        public string Id { get; }
        // The drill's name in the player's language (drill.<id>); a drill with no such key keeps the name it was built with.
        public string Name => Loc.Has("drill." + Id) ? Loc.Get("drill." + Id) : name;
        private readonly string name;
        public ShotDrillKind Kind { get; }
        // Practice: indices of PracticeLaunchDefinitions. Serve: indices of ServeDrillBalls.
        public IReadOnlyList<int> Launches { get; }
        // Only the drills of «Academia de golpes» ask for a stroke.
        public AcademyStroke? Stroke { get; }

        public ShotDrill(string id, string name, AcademyStroke stroke, params int[] launches)
            : this(id, name, ShotDrillKind.Practice, launches)
        {
            Stroke = stroke;
        }

        public ShotDrill(string id, string name, params int[] launches)
            : this(id, name, ShotDrillKind.Practice, launches)
        {
        }

        public ShotDrill(string id, string name, ShotDrillKind kind, params int[] launches)
        {
            if (launches == null)
                throw new ArgumentNullException(nameof(launches));
            int limit = kind == ShotDrillKind.Serve ? ServeDrillBalls.Count - 1 : PracticeLaunchDefinitions.VolleyIndex;
            foreach (int launch in launches)
                if (launch < 0 || launch > limit)
                    throw new ArgumentOutOfRangeException(nameof(launches), launch, kind == ShotDrillKind.Serve ? "Unknown serve." : "Unknown practice recipe.");

            Id = id;
            Kind = kind;
            this.name = name;
            Launches = Array.AsReadOnly((int[])launches.Clone());
        }
    }

    public enum ShotDrillKind { Practice, Serve }

    public enum ShotDrillVerdict { Perfect, ValidEarly, ValidLate, Early, Late, NoSwing, AfterBounce, Other }

    public static class ShotDrills
    {
        public static IReadOnlyList<ShotDrill> All { get; } = Array.AsReadOnly(new[]
        {
            new ShotDrill("drive", "Drive", 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5),
            new ShotDrill("volley", "Volea", 6, 6, 6, 6, 6, 6, 6, 6),
            new ShotDrill("serve", "Recepción", ShotDrillKind.Serve, 0, 3, 2, 1, 0, 3, 2, 1),
        });

        public static ShotDrillVerdict Classify(ShotRecord record, bool afterBounce = false)
        {
            switch (record.Result)
            {
                case nameof(ShotResult.Perfect):
                    return afterBounce ? ShotDrillVerdict.AfterBounce : ShotDrillVerdict.Perfect;
                case nameof(ShotResult.Valid):
                    if (afterBounce)
                        return ShotDrillVerdict.AfterBounce;
                    return record.DeltaMs < 0 ? ShotDrillVerdict.ValidEarly : ShotDrillVerdict.ValidLate;
                case nameof(ShotResult.Failed):
                    return record.Fail == nameof(FailKind.Air) ? ShotDrillVerdict.Early : ShotDrillVerdict.Late;
                case nameof(ShotResult.NoOrder):
                    return ShotDrillVerdict.NoSwing;
                default:
                    return ShotDrillVerdict.Other;
            }
        }
    }

    public sealed class ShotDrillRun
    {
        private static readonly int VerdictCount = Enum.GetValues(typeof(ShotDrillVerdict)).Length;
        private readonly int[] counts = new int[VerdictCount];

        public ShotDrill Drill { get; }
        public int Played { get; private set; }
        public int Remaining => Drill.Launches.Count - Played;
        public int NextLaunch => Finished ? -1 : Drill.Launches[Played];
        public bool Finished => Remaining == 0;

        public ShotDrillRun(ShotDrill drill) => Drill = drill ?? throw new ArgumentNullException(nameof(drill));

        public int Count(ShotDrillVerdict verdict) => counts[(int)verdict];
        // Strokes in time: Perfect or Valid.
        public int InTime => Count(ShotDrillVerdict.Perfect) + Count(ShotDrillVerdict.ValidEarly) + Count(ShotDrillVerdict.ValidLate);
        // Of those, the ones that did what an Academy drill asks for.
        public int InZone { get; private set; }

        public bool Record(ShotDrillVerdict verdict, bool inZone = false)
        {
            if (Finished)
                return false;

            counts[(int)verdict]++;
            Played++;
            if (inZone)
                InZone++;
            return true;
        }
    }
}
