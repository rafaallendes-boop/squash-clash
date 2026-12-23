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

        // From the easiest to the hardest, by the share of aims and powers that reach each zone. The lob leaves out the balls of the front: from there it never gets deep.
        public static IReadOnlyList<ShotDrill> Drills { get; } = Array.AsReadOnly(new[]
        {
            new ShotDrill("academy-drop", "Dejada", AcademyStroke.Drop, 4, 4, 5, 5, 0, 0, 1, 1),
            new ShotDrill("academy-lob", "Globo", AcademyStroke.Lob, 0, 0, 1, 1, 2, 2, 3, 3),
            new ShotDrill("academy-straight", "Paralela", AcademyStroke.Straight, 0, 0, 1, 1, 2, 2, 3, 3),
            new ShotDrill("academy-cross", "Cruzado", AcademyStroke.Cross, 0, 0, 1, 1, 2, 2, 3, 3),
        });

        // The six recipes come in mirrored pairs: the even ones on the low-x side, the odd ones on the other.
        private static bool LowSide(int launch) => launch % 2 == 0;

        public static AcademyZone Zone(AcademyStroke stroke, int launch, CourtDimensions court)
        {
            float shortLine = court.Length - court.ShortLineNearBackEdgeFromBack;
            switch (stroke)
            {
                case AcademyStroke.Drop:
                    return new AcademyZone(0, court.Width, 0, DropDepth, court.TinTop, court.ServiceLower);
                case AcademyStroke.Lob:
                    return new AcademyZone(0, court.Width, LobDepth, court.Length, LobGuard.MinAimHeight, court.FrontOutLower);
                default:
                    float width = stroke == AcademyStroke.Straight ? StraightWidth : CrossWidth;
                    return LowSide(launch) == (stroke == AcademyStroke.Straight)
                        ? new AcademyZone(0, width, shortLine, court.Length)
                        : new AcademyZone(court.Width - width, court.Width, shortLine, court.Length);
            }
        }

        // The stroke of a ball, from the contacts after the racket's: its front wall and its first bounce against the zone. A stroke that is
        // not good in a rally (tin, out, not up) is a fault wherever it goes. bounceStep: when that is known.
        public static AcademyLanding Judge(AcademyStroke stroke, int launch, CourtDimensions court, IReadOnlyList<ContactEvent> contacts, long afterStep, out long bounceStep)
        {
            bounceStep = -1;
            var landing = AcademyLanding.None;
            var zone = Zone(stroke, launch, court);
            var rules = new PointRules(court, ShotIntentSolver.DefaultFootprintRadius);
            rules.Begin(PlayerId.Human, PlayerId.Rival);
            float height = 0;
            long last = -1;
            foreach (var contact in contacts)
            {
                if (contact.Step <= afterStep)
                    continue;
                last = contact.Step;
                bool reached = rules.FrontWallReached;
                rules.OnBallContact(contact);
                if (rules.Closed)
                {
                    if (rules.Cause == PointEndCause.DoubleBounce)
                        return landing;
                    bounceStep = contact.Step;
                    return AcademyLanding.Fault;
                }
                if (!reached && rules.FrontWallReached)
                    height = contact.Point.y;
                if (landing != AcademyLanding.None || rules.FloorBounces != 1)
                    continue;
                landing = Against(zone, height, contact.Point.x, contact.Point.z);
                bounceStep = contact.Step;
            }
            if (landing != AcademyLanding.None || last < 0)
                return landing;
            // Over the top: it never came down on the court.
            bounceStep = last;
            return AcademyLanding.Fault;
        }

        private static AcademyLanding Against(AcademyZone zone, float height, float x, float z)
        {
            if (zone.HasWall && height > zone.WallMax)
                return AcademyLanding.High;
            if (zone.HasWall && height < zone.WallMin)
                return AcademyLanding.Low;
            if (z < zone.ZMin)
                return AcademyLanding.Short;
            if (z > zone.ZMax)
                return AcademyLanding.Long;
            return x < zone.XMin || x > zone.XMax ? AcademyLanding.Wide : AcademyLanding.Zone;
        }

        public static int Stars(int inTime, int inZone) =>
            inTime < InTimeForOne ? 0 : inZone < InZoneForTwo ? 1 : inZone < InZoneForThree ? 2 : 3;

        private static string Key(AcademyStroke stroke) => stroke.ToString().ToLowerInvariant();
        public static string Hint(AcademyStroke stroke) => Loc.Get("academy.hint." + Key(stroke));
        public static string Detail(AcademyStroke stroke) => Loc.Get("academy.detail." + Key(stroke));
        public static string LandingText(AcademyLanding landing) =>
            landing == AcademyLanding.None ? "" : Loc.Get("academy.landing." + landing.ToString().ToLowerInvariant());

        // What the next star asks for.
        public static string Goal(int stars) => stars == 0 ? Loc.Format("academy.goal.first", InTimeForOne)
            : stars == 1 ? Loc.Format("academy.goal.second", InZoneForTwo)
            : stars == 2 ? Loc.Format("academy.goal.third", InZoneForThree) : Loc.Get("academy.goal.done");

        // Until the timing star is won, the advice is about the most repeated timing miss; then, about where the ball goes.
        public static string Tip(ShotDrillRun run)
        {
            int stars = Stars(run.InTime, run.InZone);
            if (stars == 3 || !run.Drill.Stroke.HasValue)
                return "";
            int early = run.Count(ShotDrillVerdict.Early), late = run.Count(ShotDrillVerdict.Late), none = run.Count(ShotDrillVerdict.NoSwing);
            int most = Math.Max(early, Math.Max(late, none));
            if (stars == 0 && most > 0)
                return Loc.Count(most == early ? "academy.tip.early" : most == late ? "academy.tip.late" : "academy.tip.none", most);
            return Loc.Get("academy.tip." + Key(run.Drill.Stroke.Value));
        }
    }
}
