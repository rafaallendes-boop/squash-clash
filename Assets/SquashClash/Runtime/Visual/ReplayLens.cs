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

        public ReplayLens(Lens game, CourtDimensions court, ReplayBuffer clip, ReplayPose scratch)
        {
            this.game = game;
            layers = game.cullingMask;
            replay = new GameObject("Replay camera").AddComponent<Lens>();
            replay.CopyFrom(game);
            replay.depth = game.depth + 1;
            replay.allowHDR = false;
            replay.transform.position = new Vector3(court.Width * .5f, 3.8f, court.Length + 6.4f);
            replay.transform.LookAt(new Vector3(court.Width * .5f, 1.32f, court.Length * .52f));
            replay.fieldOfView = Fit(clip, scratch, court.Width);
            game.cullingMask = 0; // Draw the scene once. UI Toolkit still draws on top.
        }

        private float Fit(ReplayBuffer clip, ReplayPose scratch, float width)
        {
            var worldToLens = replay.transform.worldToLocalMatrix;
            float tangent = .52f;
            void Include(Vector3 point, float margin)
            {
                var v = worldToLens.MultiplyPoint3x4(point);
                float depth = Mathf.Max(1, v.z);
                tangent = Mathf.Max(tangent, (Mathf.Abs(v.x) + margin) / (depth * replay.aspect));
                tangent = Mathf.Max(tangent, (Mathf.Abs(v.y) + margin) / (depth * .68f));
            }
            Include(new Vector3(0, 4.57f, 0), .12f);
            Include(new Vector3(width, 4.57f, 0), .12f);
            // At most 401 samples for a full 40 s clip. The live game is never sampled.
            int steps = Mathf.CeilToInt(clip.Duration * 10);
            for (int i=0; i<=steps; i++)
            {
                clip.Sample(.1f * i, scratch);
                if (!scratch.BallHidden) Include(scratch.Ball, .24f);
                foreach (var feet in scratch.RootPos) Include(feet + Vector3.up, .69f);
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
