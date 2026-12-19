using System;
using SquashClash.Core.Rally;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    internal sealed class CareerPresentation
    {
        internal VisualElement View { get; } = new VisualElement();
        internal void Show(CareerStage stage, bool award, Action done) { }
        internal void Skip() { }
        internal void Cancel() { }
        internal void Tick(float dt) { }
    }
}
