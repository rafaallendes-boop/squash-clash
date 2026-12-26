using System;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Visual;
using UnityEngine.UIElements;

namespace SquashClash.DevPanel
{
    // DEV only. The new drawing of the players against the previous one, on the phone and in the middle of a rally. Drawing only: the match does
    // not change, and nothing is saved, so the app always starts with what it ships.
    internal sealed class TitanMotionDevSection
    {
        public VisualElement Root { get; } = new Foldout { name = "titan-motion-section", text = "Titan Motion (solo dibujo)", value = true };

        public TitanMotionDevSection(AppBootstrap app)
        {
            Root.style.flexShrink = 0;
            Add(app, "titan-motion-new", "Movimiento nuevo", AthleteMotion.Enabled, on => AthleteMotion.Enabled = on);
            Add(app, "titan-motion-silhouettes", "Siluetas en el suelo", AthleteLight.Silhouettes, AthleteLight.ShowSilhouettes);
            Add(app, "titan-motion-racket", "Propuesta E1: tu raqueta llega a tiempo", AthleteMotion.RacketMeetsTheBall, on => AthleteMotion.RacketMeetsTheBall = on);
        }

        private void Add(AppBootstrap app, string name, string text, bool now, Action<bool> set)
        {
            var toggle = new Toggle(text) { name = name };
            toggle.style.minHeight = 44; toggle.style.whiteSpace = WhiteSpace.Normal;
            toggle.SetValueWithoutNotify(now);
            toggle.RegisterValueChangedCallback(change => DevControlLog.Run(app, name, () => set(change.newValue)));
            Root.Add(toggle);
        }
    }
}
