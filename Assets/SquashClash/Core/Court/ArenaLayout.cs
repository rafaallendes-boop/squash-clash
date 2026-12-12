using System;
using System.Collections.Generic;
using UnityEngine;

namespace SquashClash.Core.Court
{
    // Arena pass (12 dec): the three stands around the court. Front: a raised stand behind the front wall, seen over it.
    // Right and Left: stands beyond the side walls (x < 0 and x > Width), seen over their tops near the front.
    public enum StandSide { Front, Right, Left }

    // A perspective camera as CourtCameraRig places it (vertical field of view, portrait aspect = width / height).
    public readonly struct ArenaCamera
    {
        public const float Near = 0.05f;
        public readonly Vector3 Position, Forward, Up;
        public readonly float VerticalFovDegrees, Aspect;
        public ArenaCamera(Vector3 position, Vector3 forward, Vector3 up, float verticalFovDegrees, float aspect)
        { Position = position; Forward = forward.normalized; Up = up.normalized; VerticalFovDegrees = verticalFovDegrees; Aspect = aspect; }

        // Like Transform.LookAt with the world up.
        public static ArenaCamera LookAt(Vector3 position, Vector3 target, float verticalFovDegrees, float aspect)
        {
            var forward = (target - position).normalized;
            var right = Vector3.Cross(Vector3.up, forward).normalized;
            return new ArenaCamera(position, forward, Vector3.Cross(forward, right), verticalFovDegrees, aspect);
        }
        // CourtCameraRig.Apply's placed pose with no follow offset, from its four preset values.
        public static ArenaCamera Placed(CourtDimensions d, float height, float backOffset, float lookAtHeight, float fovDegrees, float aspect) =>
            LookAt(new Vector3(d.Width / 2, height, d.Length + backOffset), new Vector3(d.Width / 2, lookAtHeight, 0), fovDegrees, aspect);

        // True when the point is inside the view grown by margin metres on each side (and in front of the near plane).
        public bool Contains(Vector3 point, float margin)
        {
            var v = point - Position;
            float depth = Vector3.Dot(v, Forward);
            if (depth <= Near) return false;
            float tan = Mathf.Tan(VerticalFovDegrees * 0.5f * Mathf.Deg2Rad);
            var right = Vector3.Cross(Up, Forward);
            return Mathf.Abs(Vector3.Dot(v, Up)) <= depth * tan + margin && Mathf.Abs(Vector3.Dot(v, right)) <= depth * tan * Aspect + margin;
        }
    }

    // One spectator: where it sits (on the top of its step), which way it faces (toward the court, horizontal), the axis of
    // its row (it sways along it), how it looks and how much of the hall's light reaches it (0..1, dimmer than the court).
    public readonly struct ArenaSeat
    {
        public readonly StandSide Side; public readonly int Row; public readonly Vector3 Position, Facing, Along; public readonly CrowdLook Look; public readonly float Light;
        public ArenaSeat(StandSide side, int row, Vector3 position, Vector3 facing, Vector3 along, CrowdLook look, float light)
        { Side = side; Row = row; Position = position; Facing = facing; Along = along; Look = look; Light = light; }
    }

    // An axis-aligned block of a stand: a tier step (Kind 0) or the parapet in front of the first row (Kind 1). The view draws
    // its top, the face toward Facing (the court) and the face toward +z (the camera's side).
    public readonly struct ArenaBox
    {
        public const int Step = 0, Parapet = 1;
        public readonly StandSide Side; public readonly Vector3 Min, Max, Facing; public readonly int Kind;
        public ArenaBox(StandSide side, Vector3 min, Vector3 max, Vector3 facing, int kind) { Side = side; Min = min; Max = max; Facing = facing; Kind = kind; }
    }

    // A flat board with the game's name; it faces Cross(Right, Up).
    public readonly struct ArenaBoard
    {
        public readonly StandSide Side; public readonly Vector3 Center, Right, Up; public readonly float Width, Height;
        public ArenaBoard(StandSide side, Vector3 center, Vector3 right, Vector3 up, float width, float height) { Side = side; Center = center; Right = right; Up = up; Width = width; Height = height; }
        // Bottom left, bottom right, top right, top left.
        public Vector3[] Corners
        {
            get
            {
                Vector3 r = Right * (Width / 2), u = Up * (Height / 2);
                return new[] { Center - r - u, Center + r - u, Center + r + u, Center - r + u };
            }
        }
    }

    // Where the crowd sits, from the court's dimensions and the camera(s) that will look at it. Only seats a camera can see
    // are kept (the head inside the view and not behind an opaque wall), at most MaxSpectators, in a seeded order. Nothing
    // is placed in the court's column (the court box and the air above it, wall caps included) or between the camera and
    // the back glass. Pure: no scene, no meshes.
    public sealed class ArenaLayout
    {
        public const int MaxSpectators = 280;
        // A spectator, sitting: head centre and top above its step, and its half width (sway not included).
        public const float HeadHeight = 0.95f, FigureTop = 1.10f, FigureHalfWidth = 0.3f;
        // How far every block of the stands keeps from the playing walls' planes, and the margin of the visibility test.
        public const float Clearance = 0.9f, ViewMargin = 0.35f;
        // The widest phone of the device layout tests (SE, 750 x 1334): it sees the most of the hall.
        public const float WidestPhoneAspect = 750f / 1334f;
        private const float WallCap = 0.18f;
        private const float SeatPitch = 0.56f, RowDepth = 0.9f, RowRise = 0.55f, EmptyShare = 0.1f;
        private const int FrontRows = 6, SideRows = 3;
        private const float FrontGap = 1.2f, ParapetThickness = 0.05f, FrontReach = 8f, SideGap = 1.0f;
        private const float BoardWidth = 3.0f, BoardHeight = 0.5f, BoardSpacing = 3.2f;

        private readonly List<ArenaSeat> seats = new List<ArenaSeat>();
        private readonly List<ArenaBox> steps = new List<ArenaBox>();
        private readonly List<ArenaBoard> boards = new List<ArenaBoard>();
        private readonly Vector3[] lo = new Vector3[3], hi = new Vector3[3];
        private readonly bool[] any = new bool[3];
        public IReadOnlyList<ArenaSeat> Seats => seats;
        public IReadOnlyList<ArenaBox> Steps => steps;
        public IReadOnlyList<ArenaBoard> Boards => boards;

        private struct Candidate { public ArenaSeat Seat; public int Column; }

        public static ArenaLayout Build(CourtDimensions d, IReadOnlyList<ArenaCamera> views, int seed)
        {
            if (d == null) throw new ArgumentNullException(nameof(d));
            if (views == null || views.Count == 0) throw new ArgumentException("At least one camera is needed.", nameof(views));
            var layout = new ArenaLayout();
            var candidates = new List<Candidate>();
            float frontFloor = d.WallHeight, sideFloor = d.WallHeight - 1.3f;
            // Front: rows run along x, the first one behind the parapet, rising away from the court.
            for (int row = 0; row < FrontRows; row++)
            {
                float z = -(FrontGap + ParapetThickness + RowDepth * (row + 0.5f)), y = frontFloor + RowRise * row;
                int columns = Mathf.FloorToInt((d.Width + 2 * FrontReach) / SeatPitch);
                for (int c = 0; c < columns; c++)
                    Add(candidates, d, views, seed, StandSide.Front, row, c, new Vector3(-FrontReach + (c + 0.5f) * SeatPitch, y, z), Vector3.forward, Vector3.right, 0.74f - 0.04f * row);
            }
            // Sides: rows run along z, from just ahead of the front wall's plane toward the back, rising away from the court.
            foreach (var side in new[] { StandSide.Right, StandSide.Left })
            {
                bool right = side == StandSide.Right;
                var facing = right ? Vector3.right : Vector3.left;
                var along = right ? Vector3.back : Vector3.forward;
                for (int row = 0; row < SideRows; row++)
                {
                    float offset = SideGap + RowDepth * (row + 0.5f), x = right ? -offset : d.Width + offset, y = sideFloor + RowRise * row;
                    int columns = Mathf.FloorToInt((d.Length - 0.2f) / SeatPitch);
                    for (int c = 0; c < columns; c++)
                        Add(candidates, d, views, seed, side, row, c, new Vector3(x, y, -0.6f + (c + 0.5f) * SeatPitch), facing, along, 0.70f - 0.05f * row);
                }
            }
            // Nearest rows first, sides interleaved with the front, then the cap.
            candidates.Sort((a, b) => a.Seat.Row != b.Seat.Row ? a.Seat.Row.CompareTo(b.Seat.Row)
                : a.Seat.Side != b.Seat.Side ? a.Seat.Side.CompareTo(b.Seat.Side) : a.Column.CompareTo(b.Column));
            for (int i = 0; i < candidates.Count && layout.seats.Count < MaxSpectators; i++) layout.seats.Add(candidates[i].Seat);
            layout.BuildSteps(d, frontFloor, sideFloor);
            layout.BuildBoards(d, frontFloor);
            layout.Bound();
            return layout;
        }

        private static void Add(List<Candidate> into, CourtDimensions d, IReadOnlyList<ArenaCamera> views, int seed, StandSide side, int row, int column,
            Vector3 position, Vector3 facing, Vector3 along, float light)
        {
            int key = ((int)side * 16 + row) * 1024 + column;
            if (CrowdPalette.Unit(seed, key, 11) < EmptyShare) return;
            // A little disorder: nobody sits exactly on the grid.
            position += along * ((CrowdPalette.Unit(seed, key, 12) - 0.5f) * 0.16f) - facing * ((CrowdPalette.Unit(seed, key, 13) - 0.5f) * 0.12f);
            var head = position + Vector3.up * HeadHeight;
            bool seen = false;
            foreach (var view in views)
                if (view.Contains(head, ViewMargin) && !HiddenByCourt(d, view.Position, head)) { seen = true; break; }
            if (!seen) return;
            into.Add(new Candidate { Seat = new ArenaSeat(side, row, position, facing, along, CrowdPalette.Look(seed, key), light), Column = column });
        }

        private void BuildSteps(CourtDimensions d, float frontFloor, float sideFloor)
        {
            // Front: the parapet that hides the first row's legs and carries the boards, then one step per row with seats.
            float parapetFront = -FrontGap, parapetBack = -(FrontGap + ParapetThickness), xMin = -FrontReach - 0.3f, xMax = d.Width + FrontReach + 0.3f;
            if (seats.Exists(s => s.Side == StandSide.Front))
                steps.Add(new ArenaBox(StandSide.Front, new Vector3(xMin, frontFloor - 0.6f, parapetBack), new Vector3(xMax, frontFloor + 0.62f, parapetFront), Vector3.forward, ArenaBox.Parapet));
            for (int row = 0; row < FrontRows; row++)
            {
                if (!seats.Exists(s => s.Side == StandSide.Front && s.Row == row)) continue;
                float top = frontFloor + RowRise * row, front = parapetBack - RowDepth * row;
                steps.Add(new ArenaBox(StandSide.Front, new Vector3(xMin, top - (row == 0 ? 0.6f : RowRise), front - RowDepth), new Vector3(xMax, top, front), Vector3.forward, ArenaBox.Step));
            }
            // Sides: the steps span the seats that are kept, plus a little, not the whole length of the court.
            foreach (var side in new[] { StandSide.Right, StandSide.Left })
            {
                bool right = side == StandSide.Right;
                float zMin = float.MaxValue, zMax = float.MinValue;
                foreach (var s in seats) if (s.Side == side) { zMin = Mathf.Min(zMin, s.Position.z); zMax = Mathf.Max(zMax, s.Position.z); }
                if (zMin > zMax) continue;
                zMin = Mathf.Max(-0.9f, zMin - 1.2f); zMax = Mathf.Min(d.Length - 0.3f, zMax + 1.2f);
                for (int row = 0; row < SideRows; row++)
                {
                    if (!seats.Exists(s => s.Side == side && s.Row == row)) continue;
                    float inner = SideGap + RowDepth * row, outer = inner + RowDepth, top = sideFloor + RowRise * row, bottom = top - (row == 0 ? 0.6f : RowRise);
                    var min = right ? new Vector3(-outer, bottom, zMin) : new Vector3(d.Width + inner, bottom, zMin);
                    var max = right ? new Vector3(-inner, top, zMax) : new Vector3(d.Width + outer, top, zMax);
                    steps.Add(new ArenaBox(side, min, max, right ? Vector3.right : Vector3.left, ArenaBox.Step));
                }
            }
        }

        private void BuildBoards(CourtDimensions d, float frontFloor)
        {
            if (!seats.Exists(s => s.Side == StandSide.Front)) return;
            // On the parapet's face, and a ribbon on the hall's back wall above the last row (in front of CourtView's backdrop).
            float parapetY = frontFloor + 0.30f, ribbonY = frontFloor + RowRise * (FrontRows - 1) + FigureTop + 0.55f;
            float ribbonZ = -(FrontGap + ParapetThickness + RowDepth * FrontRows) - 0.2f;
            int count = Mathf.FloorToInt((d.Width + 2 * FrontReach) / BoardSpacing);
            float start = d.Width / 2 - (count - 1) * BoardSpacing / 2;
            for (int i = 0; i < count; i++)
            {
                float x = start + i * BoardSpacing;
                boards.Add(new ArenaBoard(StandSide.Front, new Vector3(x, parapetY, -FrontGap + 0.01f), Vector3.right, Vector3.up, BoardWidth, BoardHeight));
                boards.Add(new ArenaBoard(StandSide.Front, new Vector3(x, ribbonY, ribbonZ), Vector3.right, Vector3.up, BoardWidth, BoardHeight));
            }
        }

        private void Grow(StandSide side, Vector3 a, Vector3 b)
        {
            int i = (int)side;
            if (!any[i]) { lo[i] = Vector3.Min(a, b); hi[i] = Vector3.Max(a, b); any[i] = true; return; }
            lo[i] = Vector3.Min(lo[i], Vector3.Min(a, b)); hi[i] = Vector3.Max(hi[i], Vector3.Max(a, b));
        }

        private void Bound()
        {
            float reach = FigureHalfWidth + CrowdMotion.SwayAmplitude, top = FigureTop + CrowdMotion.CheerLift + CrowdMotion.ArmRaise;
            foreach (var s in seats)
                Grow(s.Side, s.Position - new Vector3(reach, 0, reach), s.Position + new Vector3(reach, top, reach));
            foreach (var box in steps) Grow(box.Side, box.Min, box.Max);
            foreach (var board in boards) foreach (var corner in board.Corners) Grow(board.Side, corner, corner);
        }

        // The box that holds everything of a stand, the cheer and the sway included (what a renderer's bounds must hold).
        // False, and zero, for a stand that keeps nothing.
        public bool SectionBounds(StandSide side, out Vector3 min, out Vector3 max)
        {
            int i = (int)side;
            min = any[i] ? lo[i] : Vector3.zero; max = any[i] ? hi[i] : Vector3.zero;
            return any[i];
        }

        // True when an opaque wall (front, left or right, up to the wall height) stands between the eye and the point. The back
        // wall is glass and does not hide.
        public static bool HiddenByCourt(CourtDimensions d, Vector3 eye, Vector3 point)
        {
            var v = point - eye;
            return Crosses(eye, v, eye.z, v.z, 0, out var q) && Within(q.x, 0, d.Width) && Within(q.y, 0, d.WallHeight)
                || Crosses(eye, v, eye.x, v.x, 0, out q) && Within(q.z, 0, d.Length) && Within(q.y, 0, d.WallHeight)
                || Crosses(eye, v, eye.x, v.x, d.Width, out q) && Within(q.z, 0, d.Length) && Within(q.y, 0, d.WallHeight);
        }
        private static bool Crosses(Vector3 eye, Vector3 v, float from, float delta, float plane, out Vector3 q)
        {
            q = default;
            if (Mathf.Abs(delta) < 1e-6f) return false;
            float t = (plane - from) / delta;
            if (t <= 0 || t >= 1) return false;
            q = eye + v * t;
            return true;
        }
        private static bool Within(float value, float min, float max) => value >= min && value <= max;

        // True when the box overlaps the court's column: the court and the air above it, with the wall caps (x and z from the
        // caps' outer edges, z up to the back glass, any height).
        public static bool IntersectsCourt(CourtDimensions d, Vector3 min, Vector3 max) =>
            min.x < d.Width + WallCap && max.x > -WallCap && min.z < d.Length && max.z > -WallCap;
    }
}
