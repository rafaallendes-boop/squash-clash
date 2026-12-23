using SquashClash.Core.Titan;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Titan;

namespace SquashClash.Runtime.Menu
{
    // My Titan (spec 2026-12-22-my-titan, section 4): the ways in and out of its sheet and its creator. «Tu jugador» opens the sheet
    // when the Titan is the one in use, and the classic picker otherwise, which offers the Titan in its bar.
    public sealed partial class FirstRunFlow
    {
        private TitanScreen titanScreen;
        private TitanEditor titanEditor;
        // Where «back» and «cancel» return to.
        private bool pickerFromSheet, editorFromPicker;

        private void BuildTitan()
        {
            titanScreen = new TitanScreen(app, root, CloseTitan, UseTitan, EditTitan, OpenClassicPlayers);
            titanEditor = new TitanEditor(app, root, CancelTitanEditor, ConfirmTitan);
        }

        private bool OffersTitan => afterSelection == null && !app.DevTools && TitanProfile.CanWrite;

        private void ShowTitan()
        {
            var save = TitanProfile.Load();
            if (save == null) { OpenMenu(); return; }
            pickerFromSheet = false;
            picker.Hide();
            titanEditor.Hide();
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
        }

        private void OpenTitanFromPicker()
        {
            if (Screen != FirstRunScreen.Player || !OffersTitan) return;
            // An unreadable save loads as none: the creator, which backs its text up.
            if (TitanProfile.Load() != null) ShowTitan();
            else ShowTitanEditor(true);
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
