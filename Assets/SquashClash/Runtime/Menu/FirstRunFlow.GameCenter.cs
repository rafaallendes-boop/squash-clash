using SquashClash.Core.Localization;
using SquashClash.Runtime.App;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    // Game Center only with the player's yes (spec 2026-12-24-aviso-game-center.md): a card over the menu asks once, after the first match
    // or drill, and a switch in Ajustes changes the answer. In a build without Game Center neither shows.
    public sealed partial class FirstRunFlow
    {
        private VisualElement gameCenterCard;
        private Button settingsGameCenter;

        private void BuildGameCenterCard()
        {
            gameCenterCard = new VisualElement { name = "game-center-layer" };
            gameCenterCard.AddToClassList("sc-pause-layer");
            gameCenterCard.style.display = DisplayStyle.None;
            root.Add(gameCenterCard);
            var card = new VisualElement { name = "game-center-card", pickingMode = PickingMode.Ignore };
            foreach (var style in new[] { "sc-result-card", "sc-pause-card", "sc-wall" }) card.AddToClassList(style);
            gameCenterCard.Add(card);
            Named(card, "game-center-title", Loc.Get("gameCenter.title"), "sc-ask-title");
            Named(card, "game-center-text", Loc.Get("gameCenter.text"), "sc-ask-text");
            Named(card, "game-center-note", Loc.Get("gameCenter.note"), "sc-ask-note");
            var yes = Add(card, "game-center-yes", Loc.Get("gameCenter.yes"), () => AnswerGameCenter(true));
            yes.AddToClassList("sc-button--primary");
            yes.AddToClassList("sc-pause-button");
            Add(card, "game-center-no", Loc.Get("gameCenter.no"), () => AnswerGameCenter(false)).AddToClassList("sc-pause-button");
        }

        // On the way to the menu: the card opens over it when it is time to ask.
        private void AskGameCenter()
        {
            if (!GameCenterService.ShouldAsk(GuidedRallyProgress.Initialize() == 0)) return;
            Screen = FirstRunScreen.GameCenter;
            app.UserEvents?.Menu("game-center", "open");
        }

        public void AnswerGameCenter(bool allowed)
        {
            if (Screen != FirstRunScreen.GameCenter) return;
            Screen = FirstRunScreen.Menu;
            Refresh();
            // Last: iOS may put its own sheet over the menu.
            GameCenterService.SetAllowed(allowed);
        }

        private void AddSettingsGameCenter(VisualElement row)
        {
            settingsGameCenter = Add(row, "settings-game-center", "", ToggleGameCenter);
            settingsGameCenter.AddToClassList("sc-menu-switch");
            settingsGameCenter.AddToClassList("sc-settings-switch");
            ShowGameCenterSwitch();
        }

        public void ToggleGameCenter()
        {
            GameCenterService.SetAllowed(!GameCenterService.Allowed);
            ShowGameCenterSwitch();
        }

        private void ShowGameCenterSwitch()
        {
            if (settingsGameCenter == null) return;
            settingsGameCenter.style.display = GameCenterService.Active ? DisplayStyle.Flex : DisplayStyle.None;
            Switch(settingsGameCenter, GameCenterService.Allowed, Loc.Get("settings.gameCenterOn"), Loc.Get("settings.gameCenterOff"));
        }
    }
}
