using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using UnityEngine;

namespace SquashClash.Core.Tests.Shot
{
    // «Academia de golpes» (spec 2026-12-23): the four drills, their zones, the stars and the advice.
    public sealed class AcademyTests
    {
        private static readonly CourtDimensions Court = CourtDimensions.Standard();

        private static ShotDrill Drill(AcademyStroke stroke)
        {
            var drill = Academy.Drills.FirstOrDefault(d => d.Stroke == stroke);
            Assert.That(drill, Is.Not.Null, stroke.ToString());
            return drill;
        }

        [Test]
        public void FourDrillsOfEightBalls_ApartFromTheThreeOfToday()
        {
            Assert.That(Academy.Drills.Select(d => d.Id), Is.EqualTo(new[] { "academy-drop", "academy-lob", "academy-straight", "academy-cross" }));
            Assert.That(Academy.Drills.Select(d => d.Name), Is.EqualTo(new[] { "Dejada", "Globo", "Paralela", "Cruzado" }));
            Assert.That(Academy.Drills.Select(d => d.Stroke), Is.EqualTo(new AcademyStroke?[] { AcademyStroke.Drop, AcademyStroke.Lob, AcademyStroke.Straight, AcademyStroke.Cross }));
            Assert.That(Drill(AcademyStroke.Drop).Launches, Is.EqualTo(new[] { 4, 4, 5, 5, 0, 0, 1, 1 }));
            foreach (var stroke in new[] { AcademyStroke.Lob, AcademyStroke.Straight, AcademyStroke.Cross })
                Assert.That(Drill(stroke).Launches, Is.EqualTo(new[] { 0, 0, 1, 1, 2, 2, 3, 3 }), stroke.ToString());
            Assert.That(ShotDrills.All.Select(d => d.Id), Is.EqualTo(new[] { "drive", "volley", "serve" }));
            Assert.That(ShotDrills.All.All(d => d.Stroke == null), Is.True);
        }

        [Test]
        public void TheZones_AreTheOnesOfTheSpec_AndFollowTheSideOfTheBall()
        {
            float shortLine = Court.Length - Court.ShortLineNearBackEdgeFromBack, w = Court.Width, l = Court.Length;
            void Same(AcademyZone zone, params float[] floorThenWall)
            {
                var got = zone.HasWall ? new[] { zone.XMin, zone.XMax, zone.ZMin, zone.ZMax, zone.WallMin, zone.WallMax } : new[] { zone.XMin, zone.XMax, zone.ZMin, zone.ZMax };
                Assert.That(got, Is.EqualTo(floorThenWall).Within(1e-4f));
            }
            foreach (int launch in new[] { 0, 1, 4, 5 }) Same(Academy.Zone(AcademyStroke.Drop, launch, Court), 0, w, 0, 2.5f, Court.TinTop, Court.ServiceLower);
            foreach (int launch in new[] { 0, 1, 2, 3 }) Same(Academy.Zone(AcademyStroke.Lob, launch, Court), 0, w, 6.5f, l, 3, Court.FrontOutLower);
            // SL1 and SL3 come on the low-x side; SL2 and SL4 on the other.
            foreach (int launch in new[] { 0, 2 })
            {
                Same(Academy.Zone(AcademyStroke.Straight, launch, Court), 0, 1.6f, shortLine, l);
                Same(Academy.Zone(AcademyStroke.Cross, launch, Court), w - 2.1f, w, shortLine, l);
            }
            foreach (int launch in new[] { 1, 3 })
            {
                Same(Academy.Zone(AcademyStroke.Straight, launch, Court), w - 1.6f, w, shortLine, l);
                Same(Academy.Zone(AcademyStroke.Cross, launch, Court), 0, 2.1f, shortLine, l);
            }
        }

        private static ContactEvent Hit(SurfaceId surface, float x, float y, float z, long step) =>
            new ContactEvent(surface, new Vector3(x, y, z), default, default, step, 0, default, default, false);

        private static AcademyLanding Judge(AcademyStroke stroke, int launch, float wallY, float x, float z)
        {
            var contacts = new List<ContactEvent>
            {
                // The feed itself, before the stroke at step 100: never judged.
                Hit(SurfaceId.FrontWall, 3, 2, 0, 40), Hit(SurfaceId.Floor, 3, 0, 8, 90),
                Hit(SurfaceId.FrontWall, 3, wallY, 0, 150), Hit(SurfaceId.Floor, x, 0, z, 260), Hit(SurfaceId.Floor, x, 0, z, 300)
            };
            var landing = Academy.Judge(stroke, launch, Court, contacts, 100, out long step);
            Assert.That(step, Is.EqualTo(landing == AcademyLanding.Fault ? 150 : 260), "when it is known");
            return landing;
        }

        [TestCase(AcademyStroke.Drop, 0, 1f, 3f, 2.4f, AcademyLanding.Zone)]
        [TestCase(AcademyStroke.Drop, 0, 1f, 3f, 2.6f, AcademyLanding.Long)]
        [TestCase(AcademyStroke.Drop, 0, 2f, 3f, 2.4f, AcademyLanding.High)]
        [TestCase(AcademyStroke.Drop, 0, .3f, 3f, 1f, AcademyLanding.Fault)]
        [TestCase(AcademyStroke.Lob, 0, 3.5f, 3f, 6.6f, AcademyLanding.Zone)]
        [TestCase(AcademyStroke.Lob, 0, 3.5f, 3f, 6.4f, AcademyLanding.Short)]
        [TestCase(AcademyStroke.Lob, 0, 2.9f, 3f, 7f, AcademyLanding.Low)]
        [TestCase(AcademyStroke.Lob, 0, 4.8f, 3f, 7f, AcademyLanding.Fault)]
        [TestCase(AcademyStroke.Straight, 0, 2f, 1.5f, 6f, AcademyLanding.Zone)]
        [TestCase(AcademyStroke.Straight, 0, 2f, 1.7f, 6f, AcademyLanding.Wide)]
        [TestCase(AcademyStroke.Straight, 0, 2f, 1.5f, 5.4f, AcademyLanding.Short)]
        [TestCase(AcademyStroke.Straight, 1, 2f, 1.5f, 6f, AcademyLanding.Wide)]
        [TestCase(AcademyStroke.Straight, 1, 2f, 4.9f, 6f, AcademyLanding.Zone)]
        [TestCase(AcademyStroke.Cross, 0, 2f, 4.4f, 6f, AcademyLanding.Zone)]
        [TestCase(AcademyStroke.Cross, 0, 2f, 4.2f, 6f, AcademyLanding.Wide)]
        [TestCase(AcademyStroke.Cross, 3, 2f, 2f, 6f, AcademyLanding.Zone)]
        public void AStrokeIsJudgedByItsOwnFrontWallAndFirstBounce(AcademyStroke stroke, int launch, float wallY, float x, float z, AcademyLanding expected) =>
            Assert.That(Judge(stroke, launch, wallY, x, z), Is.EqualTo(expected));

        [Test]
        public void ABallThatNeverReachesTheFrontWall_IsAFault_AndNoContactsIsNothing()
        {
            var contacts = new[] { Hit(SurfaceId.Floor, 3, 0, 2, 150) };
            Assert.That(Academy.Judge(AcademyStroke.Drop, 0, Court, contacts, 100, out long step), Is.EqualTo(AcademyLanding.Fault));
            Assert.That(step, Is.EqualTo(150));
            // Through the side wall over its out line, after a good front wall.
            contacts = new[] { Hit(SurfaceId.FrontWall, 3, 3.5f, 0, 150), Hit(SurfaceId.RightWall, 0, 4.4f, 5, 200), Hit(SurfaceId.Floor, 1, 0, 8, 260) };
            Assert.That(Academy.Judge(AcademyStroke.Lob, 0, Court, contacts, 100, out step), Is.EqualTo(AcademyLanding.Fault));
            Assert.That(Academy.Judge(AcademyStroke.Drop, 0, Court, new ContactEvent[0], 100, out step), Is.EqualTo(AcademyLanding.None));
            Assert.That(step, Is.EqualTo(-1));
        }

        [TestCase(0, 0, 0)] [TestCase(4, 4, 0)] [TestCase(5, 0, 1)] [TestCase(8, 2, 1)] [TestCase(5, 3, 2)] [TestCase(8, 5, 2)] [TestCase(6, 6, 3)] [TestCase(8, 8, 3)]
        public void TheFirstStarIsForTiming_TheOthersForTheZone(int inTime, int inZone, int stars) =>
            Assert.That(Academy.Stars(inTime, inZone), Is.EqualTo(stars));

        private static ShotDrillRun Run(AcademyStroke stroke, int perfect = 0, int zone = 0, int early = 0, int late = 0, int none = 0)
        {
            var run = new ShotDrillRun(Drill(stroke));
            for (int i = 0; i < perfect; i++) run.Record(ShotDrillVerdict.Perfect, i < zone);
            for (int i = 0; i < early; i++) run.Record(ShotDrillVerdict.Early);
            for (int i = 0; i < late; i++) run.Record(ShotDrillVerdict.Late);
            for (int i = 0; i < none; i++) run.Record(ShotDrillVerdict.NoSwing);
            return run;
        }

        [Test]
        public void ARunCountsWhatWasInTimeAndInTheZone()
        {
            var run = new ShotDrillRun(Drill(AcademyStroke.Lob));
            run.Record(ShotDrillVerdict.Perfect, true); run.Record(ShotDrillVerdict.ValidEarly); run.Record(ShotDrillVerdict.ValidLate, true);
            run.Record(ShotDrillVerdict.Early); run.Record(ShotDrillVerdict.NoSwing);
            Assert.That(run.InTime, Is.EqualTo(3)); Assert.That(run.InZone, Is.EqualTo(2)); Assert.That(run.Played, Is.EqualTo(5));
        }

        [Test]
        public void TheAdviceIsAboutTheMostRepeatedTimingMiss_ThenAboutTheStroke()
        {
            Assert.That(Academy.Tip(Run(AcademyStroke.Lob, 3, 1, early: 4, late: 1)), Is.EqualTo("Soltaste antes de tiempo 4 veces. Espera a que el anillo calce dentro del triángulo."));
            Assert.That(Academy.Tip(Run(AcademyStroke.Lob, 3, 1, early: 1, late: 3, none: 1)), Is.EqualTo("Soltaste tarde 3 veces. Estira antes y suelta apenas calce el anillo."));
            Assert.That(Academy.Tip(Run(AcademyStroke.Lob, 3, 1, none: 5)), Is.EqualTo("No alcanzaste a pegarle 5 veces. Apoya el dedo apenas salga la pelota."));
            // With the timing star won, the advice is about where the ball goes; with the three stars there is none.
            Assert.That(Academy.Tip(Run(AcademyStroke.Lob, 5, 1, early: 3)), Is.EqualTo("Para el globo: apunta a la franja alta del frontis y estira bastante."));
            Assert.That(Academy.Tip(Run(AcademyStroke.Drop, 8, 5)), Is.EqualTo("Para la dejada: apunta a la franja baja del frontis y estira poco."));
            Assert.That(Academy.Tip(Run(AcademyStroke.Straight, 8, 0)), Is.EqualTo("Para la paralela: apunta cerca de la pared por donde viene la pelota y estira fuerte."));
            Assert.That(Academy.Tip(Run(AcademyStroke.Cross, 8, 0)), Is.EqualTo("Para el cruzado: apunta al lado contrario del frontis y estira fuerte."));
            Assert.That(Academy.Tip(Run(AcademyStroke.Lob, 8, 6)), Is.EqualTo(""));
        }
    }
}
