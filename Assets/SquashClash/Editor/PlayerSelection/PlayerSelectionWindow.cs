using UnityEditor;

namespace SquashClash.EditorTools
{
    public sealed class PlayerSelectionWindow : EditorWindow
    {
        [MenuItem("Squash Clash/Player Selection Lab")]
        public static void Open() => GetWindow<PlayerSelectionWindow>("Selector de jugadores");
    }
}
