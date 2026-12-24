using SquashClash.Core.Localization;
using SquashClash.Core.Shot;
using SquashClash.Core.Titan;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Titan;
using SquashClash.Runtime.Visual;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    // My Titan (spec 2026-12-22-my-titan, section 4): the ways in and out of its sheet and its creator. «Tu jugador» opens the sheet
    // when the Titan is the one in use, and the classic picker otherwise, which offers the Titan in its bar.
    public sealed partial class FirstRunFlow
    {
        private TitanScreen titanScreen;
        private TitanEditor titanEditor;
        private TitanWardrobe titanWardrobe;
        // Where «back» and «cancel» return to.
        private bool pickerFromSheet, editorFromPicker;

        private void BuildTitan()
        {
            titanScreen = new TitanScreen(app, root, CloseTitan, UseTitan, EditTitan, OpenClassicPlayers, ShowTitanWardrobe);
            titanEditor = new TitanEditor(app, root, CancelTitanEditor, ConfirmTitan);
            titanWardrobe = new TitanWardrobe(app, root, CloseTitanWardrobe);
        }

        private VisualElement menuTitanBar;
        private Button menuTitan;

        // Its own way in from the start menu (spec 2026-12-20-start-menu-cleanup, section 7): a plate as wide as Jugar over the poster.
        private void BuildMenuTitan()
        {
            menuTitanBar = Row(menu, "menu-titan-bar", "sc-menu-controls");
            menuTitanBar.AddToClassList("sc-menu-pair");
            menuTitan = Add(menuTitanBar, "menu-titan", "", OpenTitanFromMenu);
            menuTitan.AddToClassList("sc-menu-mode");
            CobrePoster.AddSymbol(menuTitan, CobrePoster.Titan);
            TouchTarget.Extend(menuTitan);
        }

        private void RefreshMenuTitan()
        {
            menuTitanBar.style.display = OffersTitan ? DisplayStyle.Flex : DisplayStyle.None;
            menuTitan.text = Loc.Get(TitanProfile.Load() != null ? "titan.mine" : "titan.create");
        }

        private void OpenTitanFromMenu()
        {
            if (Screen == FirstRunScreen.Menu && OffersTitan) OpenTitan(false);
        }

        private Label drillEndTitan;

        private void BuildDrillTitan(VisualElement card)
        {
            drillEndTitan = Text("", "sc-result-note");
            drillEndTitan.name = "drill-end-titan";
            card.Add(drillEndTitan);
        }

        // A drill wears the Titan in use. Without one, this takes off a Titan still worn from before and otherwise changes nothing.
        private void DressForDrill() => app.Players.Human.GetComponentInChildren<CharacterView>(true)
            .SetTitan(app.DevTools ? null : TitanProfile.InUse?.Look);

        // Applied once, when the end card of a finished run opens, as the drill record is.
        private void ShowDrillTitan(ShotDrillRun run)
        {
            string line = "";
            if (!app.DevTools && TitanProfile.InUse != null)
            {
                var save = TitanProfile.Load();
                var reward = TitanRewards.ApplyDrill(save, run.Drill.Id, run.Played, run.Count(ShotDrillVerdict.Perfect));
                if (TitanProfile.Save(save)) line = TitanRewardText.Line(save.Name, reward);
            }
            drillEndTitan.text = line;
            drillEndTitan.style.display = line.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private bool OffersTitan => afterSelection == null && !app.DevTools && TitanProfile.CanWrite;

        private void ShowTitan()
        {
            var save = TitanProfile.Load();
            if (save == null) { OpenMenu(); return; }
            pickerFromSheet = false;
            picker.Hide();
            titanEditor.Hide();
            titanWardrobe.Hide();
            Screen = FirstRunScreen.Titan;
            app.Clock.Paused = true;
            app.UserEvents?.Menu("titan", "open");
            Refresh();
            titanScreen.Show(save, PlayerPicker.SavedId);
        }

        private void ShowTitanEditor(bool fromPicker)
        {
            editorFromPicker = fromPicker;
            picker.Hide();
            titanScreen.Hide();
            Screen = FirstRunScreen.TitanEditor;
            app.Clock.Paused = true;
            app.UserEvents?.Menu("titan-editor", "open");
            Refresh();
            titanEditor.Show(TitanProfile.Load(), PlayerPicker.SavedId);
        }

        private void HideTitan()
        {
            titanScreen.Hide();
            titanEditor.Hide();
            titanWardrobe.Hide();
        }

        private void ShowTitanWardrobe()
        {
            if (Screen != FirstRunScreen.Titan) return;
            var save = TitanProfile.Load();
            if (save == null) return;
            titanScreen.Hide();
            Screen = FirstRunScreen.TitanWardrobe;
            app.Clock.Paused = true;
            app.UserEvents?.Menu("titan-wardrobe", "open");
            Refresh();
            titanWardrobe.Show(save, PlayerPicker.SavedId);
        }

        private void CloseTitanWardrobe()
        {
            if (Screen == FirstRunScreen.TitanWardrobe) ShowTitan();
        }

        private void OpenTitanFromPicker()
        {
            if (Screen == FirstRunScreen.Player && OffersTitan) OpenTitan(true);
        }

        // An unreadable save loads as none: the creator, which backs its text up.
        private void OpenTitan(bool fromPicker)
        {
            if (TitanProfile.Load() != null) ShowTitan();
            else ShowTitanEditor(fromPicker);
        }

        private void CloseTitan()
        {
            if (Screen == FirstRunScreen.Titan) OpenMenu();
        }

        private void UseTitan()
        {
            if (Screen != FirstRunScreen.Titan) return;
            TitanProfile.SetActive(true);
            ShowTitan();
        }

        private void EditTitan()
        {
            if (Screen == FirstRunScreen.Titan) ShowTitanEditor(false);
        }

        private void OpenClassicPlayers()
        {
            if (Screen != FirstRunScreen.Titan) return;
            ShowPlayer(null);
            pickerFromSheet = true;
        }

        private void CancelTitanEditor()
        {
            if (Screen != FirstRunScreen.TitanEditor) return;
            titanEditor.Hide();
            if (editorFromPicker) ShowPlayer(null);
            else ShowTitan();
        }

        private void ConfirmTitan(string name, TitanLook look, string styleId)
        {
            if (Screen != FirstRunScreen.TitanEditor) return;
            // A change to the stored copy, so the progress stays.
            var save = TitanProfile.Load();
            bool stored;
            if (save == null) stored = TitanProfile.Create(name, look) != null;
            else
            {
                save.Name = name;
                save.Look = look;
                save.Active = true;
                stored = TitanProfile.Save(save);
            }
            if (!stored) { OpenMenu(); return; }
            var selection = new PlayerSelection(PlayerPicker.Catalog, PlayerSelection.PublicPreferenceKey);
            selection.Browse(styleId);
            PlayerPicker.Commit(app, selection);
            ShowTitan();
        }
    }
}
