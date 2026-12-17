using System;
using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Rally
{
    public sealed class StaminaHint
    {
        private const string Key = "sc.hints.stamina";
        public static Func<double> Now { get; set; }

        private MatchScore match;
        private FatiguePoint point;
        private double lastEnergy, lastTime, exposure;
        private bool invalidated;

        public bool Armed { get; private set; }
        public bool Visible { get; private set; }
        public bool Eligible => PlayerPrefs.GetInt(Key) != 2;

        public void Observe(MatchScore match, FatigueSettings settings, FatigueState human, RallyPhase phase,
            bool eligibleMatch, bool hasLastPoint, bool unobstructed, bool foreground, bool paused, bool systemPaused)
        {
            double now = Now?.Invoke() ?? Time.realtimeSinceStartupAsDouble;
            if (this.match != match)
            {
                this.match = match;
                point = null;
                exposure = 0;
                invalidated = Armed = Visible = false;
            }

            if (match == null || !eligibleMatch || match.Finished || settings?.Enabled != true || human == null)
            {
                invalidated = true;
                Armed = Visible = false;
                exposure = 0;
                return;
            }
            if (invalidated) return;

            var currentPoint = human.Point;
            if (Eligible && !Armed &&
                ((currentPoint.Start >= settings.Onset && currentPoint.Minimum < settings.Onset) ||
                 (point == currentPoint && lastEnergy >= settings.Onset && human.Energy < settings.Onset)))
                Armed = true;
            point = currentPoint;
            lastEnergy = human.Energy;

            bool show = Armed && phase == RallyPhase.PointOver && hasLastPoint && unobstructed &&
                foreground && !paused && !systemPaused && exposure < 4;
            if (Visible && show) exposure += Math.Max(0, now - lastTime);
            if (exposure >= 1 && Eligible)
            {
                PlayerPrefs.SetInt(Key, 2);
                PlayerPrefs.Save();
            }
            lastTime = now;
            Visible = show && exposure < 4;
        }
    }
}
