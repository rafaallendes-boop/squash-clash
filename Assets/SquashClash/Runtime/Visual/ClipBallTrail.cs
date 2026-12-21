using System;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Ball;
using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 4.2): the ball's trail of the clip, with the live trail's colours and widths
    // (BallTrailLook). Only drawn in the clip: the replay on screen has none. Over the label (queue 3005) and under the ball's marker (3008); no
    // sortingOrder, which would sort before the queue and put the edge under the label.
    internal sealed class ClipBallTrail : IDisposable
    {
        public const int EdgeQueue = 3006, LineQueue = 3007;
        private readonly Vector3[] points = new Vector3[32];
        private readonly LineRenderer edge, line;
        private readonly Material edgeMaterial, lineMaterial;

        public ClipBallTrail(float ballDiameter)
        {
            float width = ballDiameter * BallTrailLook.WidthInDiameters;
            edge = Make("Clip ball trail edge", EdgeQueue, width * BallTrailLook.EdgeWidthFactor, BallTrailLook.EdgeTail, BallTrailLook.Edge, out edgeMaterial);
            line = Make("Clip ball trail", LineQueue, width, BallTrailLook.Tail, BallTrailLook.Head, out lineMaterial);
        }

        private static LineRenderer Make(string name, int queue, float width, Color tail, Color head, out Material material)
        {
            material = new Material(Resources.Load<Shader>("Legibility")) { name = name, renderQueue = queue };
            material.SetColor("_BaseColor", Color.white);
            var renderer = new GameObject(name).AddComponent<LineRenderer>();
            renderer.sharedMaterial = material;
            renderer.useWorldSpace = true;
            renderer.numCapVertices = 2;
            renderer.startWidth = 0f; renderer.endWidth = width;
            renderer.startColor = tail; renderer.endColor = head;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows = false;
            renderer.positionCount = 0;
            return renderer;
        }

        public void Show(ReplayBuffer clip, float at)
        {
            int n = ClipTrail.Points(clip, at, ClipTrail.Seconds, points);
            if (n < 2) n = 0;
            edge.positionCount = line.positionCount = n;
            for (int i = 0; i < n; i++) { edge.SetPosition(i, points[i]); line.SetPosition(i, points[i]); }
        }

        public void Dispose()
        {
            foreach (var renderer in new[] { edge, line })
                if (renderer != null) UnityEngine.Object.Destroy(renderer.gameObject);
            UnityEngine.Object.Destroy(edgeMaterial);
            UnityEngine.Object.Destroy(lineMaterial);
        }
    }
}
