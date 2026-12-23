using System;
using System.Collections.Generic;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;

namespace SquashClash.Core.Shot
{
    public enum AcademyStroke { Drop, Lob, Straight, Cross }

    // Where a well-timed stroke went, against what its drill asks for.
    public enum AcademyLanding { None, Zone, Short, Long, Low, High, Wide, Fault }

    // Where the ball has to bounce (metres on the floor) and, for some strokes, the band it has to meet on the front wall.
    public readonly struct AcademyZone
    {
        public readonly float XMin, XMax, ZMin, ZMax, WallMin, WallMax;
        public readonly bool HasWall;

        public AcademyZone(float xMin, float xMax, float zMin, float zMax)
            : this(xMin, xMax, zMin, zMax, 0, 0, false) { }

        public AcademyZone(float xMin, float xMax, float zMin, float zMax, float wallMin, float wallMax, bool hasWall = true)
        {
            XMin = xMin; XMax = xMax; ZMin = zMin; ZMax = zMax;
            WallMin = wallMin; WallMax = wallMax; HasWall = hasWall;
        }
    }

    // «Academia de golpes» (spec 2026-12-23): four drills with stars. It reads what the judge and the ball already said; nothing in the game reads it.
    public static class Academy
    {
        public const float DropDepth = 2.5f, LobDepth = 6.5f, StraightWidth = 1.6f, CrossWidth = 2.1f;
        public const int InTimeForOne = 5, InZoneForTwo = 3, InZoneForThree = 6;

        public static IReadOnlyList<ShotDrill> Drills { get; } = Array.AsReadOnly(new ShotDrill[0]);
        public static AcademyZone Zone(AcademyStroke stroke, int launch, CourtDimensions court) => default;
        public static AcademyLanding Judge(AcademyStroke stroke, int launch, CourtDimensions court, IReadOnlyList<ContactEvent> contacts, long afterStep, out long bounceStep)
        {
            bounceStep = -1;
            return AcademyLanding.None;
        }
        public static int Stars(int inTime, int inZone) => -1;
        public static string Tip(ShotDrillRun run) => null;
    }
}
