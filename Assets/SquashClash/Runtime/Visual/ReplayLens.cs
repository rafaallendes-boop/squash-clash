using System;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using UnityEngine;
using Lens = UnityEngine.Camera;

namespace SquashClash.Runtime.Visual
{
    // A lower spectator seat for the best point. One fixed shot per replay, composed from the
    // recorded frames. The input camera keeps its tag, viewport, transform and projection.
    internal sealed class ReplayLens : IDisposable
    {
        private readonly Lens game;
        private readonly Lens replay;
        private readonly int layers;

        public ReplayLens(Lens game, CourtDimensions court, ReplayBuffer clip)
        {
            this.game = game;
            layers = game.cullingMask;
            replay = new GameObject("Replay camera").AddComponent<Lens>();
            replay.CopyFrom(game);
            replay.depth = game.depth + 1;
            replay.allowHDR = false;
            Compose(replay, court, clip);
            game.cullingMask = 0; // Draw the scene once. UI Toolkit still draws on top.
        }

        internal static void Compose(Lens view, CourtDimensions court, ReplayBuffer clip)
        {
            // Choose a seat once, on the flank of the last visible ball. Hidden tail
            // frames and the playback speed cannot swing the lens to the other side.
            float middle = court.Width * .5f;
            float offset = 0;
            for (int i = clip.Count - 1; i >= 0; --i)
            {
                clip.ReadPositions(i, out var ball, out _, out _);
                if (!ball.HasValue) continue;
                offset = (ball.Value.x - middle) * .45f;
                break;
            }
            offset = Mathf.Clamp(offset, -middle * .45f, middle * .45f);
            view.transform.position = new Vector3(middle + offset, 3.8f, court.Length + 6.4f);
            view.transform.LookAt(new Vector3(middle, 1.32f, court.Length * .52f));
            view.fieldOfView = Fit(view, clip, court.Width);
        }

        private static float Fit(Lens replay, ReplayBuffer clip, float width)
        {
            var worldToLens = replay.transform.worldToLocalMatrix;
            float tangent = .52f;
            float aspect = replay.aspect;
            void Include(Vector3 point, float margin)
            {
                var v = worldToLens.MultiplyPoint3x4(point);
                float depth = Mathf.Max(1, v.z);
                tangent = Mathf.Max(tangent, (Mathf.Abs(v.x) + margin) / (depth * aspect));
                tangent = Mathf.Max(tangent, (Mathf.Abs(v.y) + margin) / (depth * .68f));
            }
            Include(new Vector3(0, 4.57f, 0), .12f);
            Include(new Vector3(width, 4.57f, 0), .12f);
            for (int frame=0; frame<clip.Count; ++frame)
            {
                clip.ReadPositions(frame, out var ball, out var human, out var rival);
                if (ball.HasValue) Include(ball.Value, .24f);
                Include(human + Vector3.up, .69f);
                Include(rival + Vector3.up, .69f);
            }
            return 2 * Mathf.Rad2Deg * Mathf.Atan(tangent);
        }

        public void Dispose()
        {
            if (game != null) game.cullingMask = layers;
            if (replay == null) return;
            replay.enabled = false;
            replay.targetTexture = null;
            UnityEngine.Object.Destroy(replay.gameObject);
        }
    }
}
