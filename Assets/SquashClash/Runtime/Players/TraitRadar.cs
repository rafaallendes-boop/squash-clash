using SquashClash.Core.Players;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Players
{
    // Stub for the RED commit: the real radar comes next.
    public sealed class TraitRadar : VisualElement
    {
        public TraitRadar(bool labels, bool onDark = true) { }
        public int Rating(PlayerAttribute axis) => PlayerCatalog.Neutral;
        public void Show(PlayerProfile profile) { }
        public void Relabel() { }
    }
}
