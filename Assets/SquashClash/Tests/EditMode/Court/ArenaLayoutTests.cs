using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Tests.Config;
using UnityEngine;

namespace SquashClash.Core.Tests.Court
{
    // Arena pass (12 dec): the stands around the court. Where they are is pure logic, checked here against the camera
    // CourtCameraRig places from the default preset, for every phone of the device layout tests.
    public sealed class ArenaLayoutTests
    {
        // ZDeviceFixture.Phones, portrait width / height.
        private static readonly float[] PhoneAspects = { 750f / 1334f, 1125f / 2436f, 1206f / 2622f, 1290f / 2796f, 1320f / 2868f, 1179f / 2556f };
        private static readonly CourtDimensions Court = CourtDimensions.Standard();

        private static ArenaCamera Placed(float aspect)
        {
            var p = ConfigFixtures.Default();
            return ArenaCamera.Placed(Court, (float)p.Get("camera.height"), (float)p.Get("camera.backOffset"),
                (float)p.Get("camera.lookAtHeight"), (float)p.Get("camera.fovDeg"), aspect);
        }
        private static ArenaLayout Build(int seed = 7) => ArenaLayout.Build(Court, new[] { Placed(ArenaLayout.WidestPhoneAspect) }, seed);
        private static bool Seen(ArenaCamera camera, Vector3 point) => camera.Contains(point, 0) && !ArenaLayout.HiddenByCourt(Court, camera.Position, point);
        private static Vector3 Head(ArenaSeat seat) => seat.Position + Vector3.up * ArenaLayout.HeadHeight;

        [Test]
        public void WidestPhone_IsTheSe()
        {
            Assert.That(ArenaLayout.WidestPhoneAspect, Is.EqualTo(PhoneAspects.Max()).Within(1e-6));
        }

        [Test]
        public void EveryPhone_SeesSpectators_BehindTheFrontWall_AndBeyondBothSideWalls()
        {
            var layout = Build();
            foreach (var aspect in PhoneAspects)
            {
                var camera = Placed(aspect);
                int Count(StandSide side) => layout.Seats.Count(s => s.Side == side && Seen(camera, Head(s)));
                Assert.That(Count(StandSide.Front), Is.GreaterThanOrEqualTo(60), "front stand, aspect " + aspect);
                Assert.That(Count(StandSide.Right), Is.GreaterThanOrEqualTo(4), "right-wall stand, aspect " + aspect);
                Assert.That(Count(StandSide.Left), Is.GreaterThanOrEqualTo(4), "left-wall stand, aspect " + aspect);
            }
        }

        [Test]
        public void EverySeatKept_IsInTheWidestPhonesView_AndNotHiddenByTheWalls()
        {
            var camera = Placed(ArenaLayout.WidestPhoneAspect);
            var layout = Build();
            Assert.That(layout.Seats.Count, Is.GreaterThan(0));
            foreach (var seat in layout.Seats)
            {
                Assert.That(camera.Contains(Head(seat), ArenaLayout.ViewMargin), Is.True, "in view: " + seat.Position);
                Assert.That(ArenaLayout.HiddenByCourt(Court, camera.Position, Head(seat)), Is.False, "not behind a wall: " + seat.Position);
            }
        }

        [Test]
        public void SpectatorCount_IsCapped_EvenForAVeryWideView()
        {
            var wide = ArenaCamera.Placed(Court, 8, 5, 0.4f, 150, 3f);
            var layout = ArenaLayout.Build(Court, new[] { wide }, 7);
            Assert.That(layout.Seats.Count, Is.EqualTo(ArenaLayout.MaxSpectators));
            Assert.That(Build().Seats.Count, Is.InRange(150, ArenaLayout.MaxSpectators));
        }

        [Test]
        public void NothingOfTheStands_EntersTheCourtBox_OrStandsBetweenTheCameraAndTheGlass()
        {
            var layout = Build();
            // The court box with the wall caps (0.18 m) and the whole height the camera sees.
            var min = new Vector3(-0.18f, -1, -0.18f);
            var max = new Vector3(Court.Width + 0.18f, 50, Court.Length);
            bool Inside(Vector3 a, Vector3 b) => a.x < max.x && b.x > min.x && a.y < max.y && b.y > min.y && a.z < max.z && b.z > min.z;
            float lift = CrowdMotion.CheerLift + CrowdMotion.ArmRaise + CrowdMotion.SwayAmplitude;
            foreach (var seat in layout.Seats)
            {
                var half = new Vector3(ArenaLayout.FigureHalfWidth, 0, ArenaLayout.FigureHalfWidth);
                var a = seat.Position - half;
                var b = seat.Position + half + Vector3.up * (ArenaLayout.FigureTop + lift);
                Assert.That(Inside(a, b), Is.False, "figure at " + seat.Position);
            }
            foreach (var box in layout.Steps) Assert.That(Inside(box.Min, box.Max), Is.False, "step " + box.Min + " " + box.Max);
            foreach (var board in layout.Boards)
                foreach (var corner in board.Corners) Assert.That(Inside(corner, corner), Is.False, "board corner " + corner);
            foreach (StandSide side in System.Enum.GetValues(typeof(StandSide)))
            {
                layout.SectionBounds(side, out var lo, out var hi);
                Assert.That(Inside(lo, hi), Is.False, side + " bounds " + lo + " " + hi);
                Assert.That(ArenaLayout.IntersectsCourt(Court, lo, hi), Is.False, side + " bounds against the court");
                Assert.That(hi.z, Is.LessThan(Court.Length), side + " is in front of the back glass");
            }
        }

        [Test]
        public void SectionBounds_HoldEveryFigureStepAndBoard_WithTheCheerAndTheSway()
        {
            var layout = Build();
            Assert.That(layout.Seats.Count, Is.GreaterThan(0));
            float lift = CrowdMotion.CheerLift + CrowdMotion.ArmRaise;
            foreach (var seat in layout.Seats)
            {
                layout.SectionBounds(seat.Side, out var lo, out var hi);
                Assert.That(seat.Position.y, Is.GreaterThanOrEqualTo(lo.y));
                Assert.That(seat.Position.y + ArenaLayout.FigureTop + lift, Is.LessThanOrEqualTo(hi.y + 1e-4f), "cheer headroom");
                Assert.That(seat.Position.x - ArenaLayout.FigureHalfWidth - CrowdMotion.SwayAmplitude, Is.GreaterThanOrEqualTo(lo.x - 1e-4f));
                Assert.That(seat.Position.x + ArenaLayout.FigureHalfWidth + CrowdMotion.SwayAmplitude, Is.LessThanOrEqualTo(hi.x + 1e-4f));
                Assert.That(seat.Position.z - ArenaLayout.FigureHalfWidth - CrowdMotion.SwayAmplitude, Is.GreaterThanOrEqualTo(lo.z - 1e-4f));
                Assert.That(seat.Position.z + ArenaLayout.FigureHalfWidth + CrowdMotion.SwayAmplitude, Is.LessThanOrEqualTo(hi.z + 1e-4f));
            }
            foreach (var box in layout.Steps)
            {
                layout.SectionBounds(box.Side, out var lo, out var hi);
                Assert.That(box.Min.x >= lo.x - 1e-4f && box.Min.y >= lo.y - 1e-4f && box.Min.z >= lo.z - 1e-4f, Is.True, "step min");
                Assert.That(box.Max.x <= hi.x + 1e-4f && box.Max.y <= hi.y + 1e-4f && box.Max.z <= hi.z + 1e-4f, Is.True, "step max");
            }
        }

        [Test]
        public void Seats_FaceTheCourt_AndSwayAlongTheirRow()
        {
            var centre = new Vector3(Court.Width / 2, 0, Court.Length / 2);
            Assert.That(Build().Seats.Count, Is.GreaterThan(0));
            foreach (var seat in Build().Seats)
            {
                Assert.That(seat.Facing.y, Is.EqualTo(0).Within(1e-6));
                Assert.That(seat.Facing.magnitude, Is.EqualTo(1).Within(1e-5));
                Assert.That(Vector3.Dot(seat.Facing, centre - seat.Position), Is.GreaterThan(0), "faces the court: " + seat.Position);
                Assert.That(Vector3.Dot(seat.Facing, seat.Along), Is.EqualTo(0).Within(1e-5));
                Assert.That(seat.Along.y, Is.EqualTo(0).Within(1e-6));
                Assert.That(seat.Light, Is.InRange(0.35f, 0.9f), "the hall is dimmer than the lit court");
            }
        }

        [Test]
        public void Layout_IsSeeded()
        {
            var a = Build(7).Seats;
            var b = Build(7).Seats;
            var c = Build(8).Seats;
            Assert.That(a.Count, Is.EqualTo(b.Count));
            for (int i = 0; i < a.Count; i++)
            {
                Assert.That(a[i].Position, Is.EqualTo(b[i].Position));
                Assert.That(a[i].Look.Shirt, Is.EqualTo(b[i].Look.Shirt));
                Assert.That(a[i].Look.Phase, Is.EqualTo(b[i].Look.Phase));
            }
            int n = Mathf.Min(a.Count, c.Count), differ = 0;
            for (int i = 0; i < n; i++) if (a[i].Look.Shirt != c[i].Look.Shirt || a[i].Position != c[i].Position) differ++;
            Assert.That(differ, Is.GreaterThan(n / 2), "another seed is another crowd");
        }

        [Test]
        public void Boards_LineTheFrontStand_FaceTheCamera_AndEveryPhoneSeesSome()
        {
            var layout = Build();
            Assert.That(layout.Boards.Count, Is.GreaterThanOrEqualTo(6));
            foreach (var board in layout.Boards)
            {
                Assert.That(board.Side, Is.EqualTo(StandSide.Front));
                Assert.That(board.Width / board.Height, Is.InRange(4f, 8f), "a wide board");
                Assert.That(board.Corners.Length, Is.EqualTo(4));
                var normal = Vector3.Cross(board.Right, board.Up);
                Assert.That(Vector3.Dot(normal, Placed(ArenaLayout.WidestPhoneAspect).Position - board.Center), Is.GreaterThan(0), "faces the camera");
            }
            foreach (var aspect in PhoneAspects)
            {
                var camera = Placed(aspect);
                Assert.That(layout.Boards.Count(b => Seen(camera, b.Center)), Is.GreaterThanOrEqualTo(3), "boards seen, aspect " + aspect);
            }
        }

        [Test]
        public void Steps_AreBehindThePlayingWalls()
        {
            var layout = Build();
            Assert.That(layout.Steps.Count, Is.GreaterThanOrEqualTo(8));
            foreach (var box in layout.Steps)
            {
                switch (box.Side)
                {
                    case StandSide.Front: Assert.That(box.Max.z, Is.LessThanOrEqualTo(-ArenaLayout.Clearance + 1e-4f)); break;
                    case StandSide.Right: Assert.That(box.Max.x, Is.LessThanOrEqualTo(-ArenaLayout.Clearance + 1e-4f)); break;
                    case StandSide.Left: Assert.That(box.Min.x, Is.GreaterThanOrEqualTo(Court.Width + ArenaLayout.Clearance - 1e-4f)); break;
                }
            }
        }

        [Test]
        public void HiddenByCourt_FollowsTheOpaqueWalls()
        {
            var eye = Placed(ArenaLayout.WidestPhoneAspect).Position;
            Assert.That(ArenaLayout.HiddenByCourt(Court, eye, new Vector3(3.2f, 2, -2)), Is.True, "low, behind the front wall");
            Assert.That(ArenaLayout.HiddenByCourt(Court, eye, new Vector3(3.2f, 9, -2)), Is.False, "high above the front wall");
            Assert.That(ArenaLayout.HiddenByCourt(Court, eye, new Vector3(-2, 1, 3)), Is.True, "low, beyond the right wall");
            Assert.That(ArenaLayout.HiddenByCourt(Court, eye, new Vector3(-2, 9, 3)), Is.False, "high, beyond the right wall");
            Assert.That(ArenaLayout.HiddenByCourt(Court, eye, new Vector3(9, 1, 3)), Is.True, "low, beyond the left wall");
            Assert.That(ArenaLayout.HiddenByCourt(Court, eye, new Vector3(3.2f, 1, 5)), Is.False, "inside the court, seen through the glass");
        }

        [Test]
        public void Contains_IsThePortraitFrustum()
        {
            var camera = Placed(1206f / 2622f);
            Assert.That(camera.Contains(new Vector3(3.2f, 0.4f, 0), 0), Is.True, "the look-at point");
            Assert.That(camera.Contains(new Vector3(3.2f, 8, 30), 0), Is.False, "behind the camera");
            Assert.That(camera.Contains(new Vector3(-12, 3, 0), 0), Is.False, "far to the right, outside a portrait view");
            Assert.That(camera.Contains(new Vector3(-12, 3, 0), 20), Is.True, "with a wide margin");
            Assert.That(camera.Forward.magnitude, Is.EqualTo(1).Within(1e-5));
            Assert.That(Vector3.Dot(camera.Forward, camera.Up), Is.EqualTo(0).Within(1e-5));
        }
    }
}
