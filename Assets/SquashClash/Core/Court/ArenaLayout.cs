using System;
using System.Collections.Generic;
using UnityEngine;

namespace SquashClash.Core.Court
{
    public enum StandSide { Front, Right, Left }

    public readonly struct ArenaCamera
    {
        public readonly Vector3 Position, Forward, Up;
        public readonly float VerticalFovDegrees, Aspect;
        public ArenaCamera(Vector3 position, Vector3 forward, Vector3 up, float verticalFovDegrees, float aspect)
        { Position = position; Forward = forward; Up = up; VerticalFovDegrees = verticalFovDegrees; Aspect = aspect; }
        public static ArenaCamera LookAt(Vector3 position, Vector3 target, float verticalFovDegrees, float aspect) => default;
        public static ArenaCamera Placed(CourtDimensions d, float height, float backOffset, float lookAtHeight, float fovDegrees, float aspect) => default;
        public bool Contains(Vector3 point, float margin) => false;
    }

    public readonly struct ArenaSeat
    {
        public readonly StandSide Side; public readonly int Row; public readonly Vector3 Position, Facing, Along; public readonly CrowdLook Look; public readonly float Light;
        public ArenaSeat(StandSide side, int row, Vector3 position, Vector3 facing, Vector3 along, CrowdLook look, float light)
        { Side = side; Row = row; Position = position; Facing = facing; Along = along; Look = look; Light = light; }
    }

    public readonly struct ArenaBox
    {
        public readonly StandSide Side; public readonly Vector3 Min, Max, Facing; public readonly int Kind;
        public ArenaBox(StandSide side, Vector3 min, Vector3 max, Vector3 facing, int kind) { Side = side; Min = min; Max = max; Facing = facing; Kind = kind; }
    }

    public readonly struct ArenaBoard
    {
        public readonly StandSide Side; public readonly Vector3 Center, Right, Up; public readonly float Width, Height;
        public ArenaBoard(StandSide side, Vector3 center, Vector3 right, Vector3 up, float width, float height) { Side = side; Center = center; Right = right; Up = up; Width = width; Height = height; }
        public Vector3[] Corners => new Vector3[0];
    }

    public sealed class ArenaLayout
    {
        public const int MaxSpectators = 320;
        public const float HeadHeight = 0.95f, FigureTop = 1.10f, FigureHalfWidth = 0.3f, Clearance = 0.9f, ViewMargin = 0.35f;
        public const float WidestPhoneAspect = 0;
        public IReadOnlyList<ArenaSeat> Seats { get; } = new List<ArenaSeat>();
        public IReadOnlyList<ArenaBox> Steps { get; } = new List<ArenaBox>();
        public IReadOnlyList<ArenaBoard> Boards { get; } = new List<ArenaBoard>();
        public static ArenaLayout Build(CourtDimensions d, IReadOnlyList<ArenaCamera> views, int seed) => new ArenaLayout();
        public void SectionBounds(StandSide side, out Vector3 min, out Vector3 max) { min = Vector3.zero; max = Vector3.one * 100; }
        public static bool HiddenByCourt(CourtDimensions d, Vector3 eye, Vector3 point) => false;
        public static bool IntersectsCourt(CourtDimensions d, Vector3 min, Vector3 max) => true;
    }
}
