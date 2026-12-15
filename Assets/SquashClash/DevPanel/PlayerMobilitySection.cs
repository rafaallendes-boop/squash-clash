using System.Linq;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Players;
using UnityEngine.UIElements;

namespace SquashClash.DevPanel
{
    internal sealed class PlayerMobilitySection
    {
        public VisualElement Root { get; } = new VisualElement { name = "player-mobility-section" };

        private readonly Toggle toggle;
        private readonly DropdownField profiles;

        // The player can confirm a new choice while the lab is closed.
        public void SyncSelection()
        {
            toggle.SetValueWithoutNotify(MatchPlayerMobility.Enabled);
            profiles.SetValueWithoutNotify(MatchPlayerMobility.Selected.Id);
        }

        public PlayerMobilitySection(AppBootstrap app)
        {
            Root.style.flexShrink = 0;
            var catalog = MatchPlayerMobility.Catalog;
            var selection = new PlayerSelection(catalog);
            toggle = new Toggle("Movilidad humana (próximo partido)") { name = "player-mobility-enabled" };
            toggle.style.minHeight = 44;
            toggle.SetValueWithoutNotify(MatchPlayerMobility.Enabled);
            toggle.RegisterValueChangedCallback(evt => DevControlLog.Run(app, toggle.name,
                () => MatchPlayerMobility.Enabled = evt.newValue));
            Root.Add(toggle);

            profiles = new DropdownField("Perfil humano")
            {
                name = "player-mobility-profile",
                choices = catalog.Players.Select(player => player.Id).ToList(),
                formatSelectedValueCallback = id => catalog.Resolve(id).Name,
                formatListItemCallback = id => catalog.Resolve(id).Name,
            };
            profiles.style.minHeight = 44;
            profiles.SetValueWithoutNotify(selection.Saved.Id);
            profiles.RegisterValueChangedCallback(evt => DevControlLog.Run(app, profiles.name, () =>
            {
                selection.Browse(evt.newValue);
                selection.Confirm();
            }));
            Root.Add(profiles);
        }
    }
}
