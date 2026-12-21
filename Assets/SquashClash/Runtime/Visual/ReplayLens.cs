using System;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using UnityEngine;
using Lens = UnityEngine.Camera;

namespace SquashClash.Runtime.Visual
{
    // The camera of the best-point replay. RAL-210: a ReplayDirector (Core) plans the shots from the recorded frames (back glass, glass corner, court level)
    // and Show applies its pose at the replay's head. The input camera keeps its tag, viewport, transform and projection.
    internal sealed class ReplayLens : IDisposable
    {
        private readonly Lens game;
        private readonly Lens replay;
        private readonly int layers;

        // With a target (RAL-212, the clip export) the camera draws there, over the whole texture, and the director uses its aspect.
        public ReplayLens(Lens game, CourtDimensions court, ReplayBuffer clip, RenderTexture target = null)
        {
            this.game = game;
            layers = game.cullingMask;
            replay = new GameObject("Replay camera").AddComponent<Lens>();
            replay.CopyFrom(game);
            replay.depth = game.depth + 1;
            replay.allowHDR = false;
            if (target != null)
            {
                replay.targetTexture = target;
                replay.rect = new Rect(0f, 0f, 1f, 1f);
                replay.ResetAspect();
                replay.allowMSAA = false;
            }
            Director = new ReplayDirector(clip, court, replay.aspect);
            Show(0f);
            game.cullingMask = 0; // Draw the scene once. UI Toolkit still draws on top.
        }

        public ReplayDirector Director { get; }
        internal Lens Camera => replay;

        // The camera of the shot on the air at head seconds from the oldest recorded frame.
        public void Show(float head)
        {
            var pose = Director.Pose(head);
            replay.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            replay.fieldOfView = pose.FieldOfView;
        }

        // The whole buffer as one BackGlass shot: today's single seat.
        internal static void Compose(Lens view, CourtDimensions court, ReplayBuffer clip)
        {
            var pose = ReplayDirector.BackGlass(clip, court, view.aspect, 0f, clip.Duration);
            view.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            view.fieldOfView = pose.FieldOfView;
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
