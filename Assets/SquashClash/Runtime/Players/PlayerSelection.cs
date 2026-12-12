using SquashClash.Core.Players;
using UnityEngine;

namespace SquashClash.Runtime.Players
{
    public sealed class PlayerSelection
    {
        public const string PreferenceKey = "sc.players.selection.v1";
        public const string PublicPreferenceKey = "sc.players.picker.v1";
        private readonly PlayerCatalog catalog;
        private readonly string key;
        public PlayerProfile Saved { get; private set; }
        public PlayerProfile Preview { get; private set; }

        public PlayerSelection(PlayerCatalog catalog, string key = PreferenceKey)
        {
            this.catalog = catalog;
            this.key = key;
            Saved = Preview = catalog.Resolve(PlayerPrefs.GetString(key, ""));
        }

        public void Browse(string id) => Preview = catalog.Resolve(id);

        public void Confirm()
        {
            PlayerPrefs.SetString(key, Preview.Id);
            PlayerPrefs.Save();
            Saved = Preview;
        }
    }
}
