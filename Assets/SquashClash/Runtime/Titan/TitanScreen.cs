using System;
using SquashClash.Core.Localization;
using SquashClash.Core.Titan;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Titan
{
    // The Titan's sheet (spec 2026-12-22-my-titan, section 7). The Titan stands on the tin of the front wall, and the tin is its XP bar.
    public sealed class TitanScreen : IDisposable
    {
        private readonly AppBootstrap app;
        private readonly VisualElement layer, stage, tinFill;
        private readonly Image portrait;
        private readonly Button back, use, wardrobe, edit, classics;
        private readonly Label coins, name, level, playStyle, xp, note;
        private readonly Label[] attributes = new Label[TitanSave.Attributes.Length], ratings = new Label[TitanSave.Attributes.Length];
        private readonly VisualElement[] bars = new VisualElement[TitanSave.Attributes.Length];
        private PortraitStudio studio;
        private TitanSave save;
        private string style;
        // #titan-name in Titan.uss.
        private const float NameSize = 46f;

        public TitanScreen(AppBootstrap app, VisualElement root, Action closed, Action putInUse, Action editor, Action classicPlayers,
            Action dress)
        {
            this.app = app;
            layer = TitanUi.Layer(app, root, "titan-layer");
            var bar = TitanUi.Box(layer, "titan-bar");
            back = TitanUi.Button(bar, "titan-back", closed, "titan-quiet");
            coins = TitanUi.Label(bar, "titan-coins");

            stage = TitanUi.Box(layer, "titan-stage");
            portrait = new Image { name = "titan-portrait", scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            stage.Add(portrait);
            stage.RegisterCallback<GeometryChangedEvent>(_ => studio?.Stand(portrait, stage));
            var tin = TitanUi.Box(layer, "titan-tin");
            tinFill = TitanUi.Box(tin, "titan-tin-fill");

            var heading = TitanUi.Box(layer, "titan-heading");
            name = TitanUi.Label(heading, "titan-name");
            level = TitanUi.Label(heading, "titan-level");
            name.RegisterCallback<GeometryChangedEvent>(_ => FitName());
            var line = TitanUi.Box(layer, "titan-line");
            playStyle = TitanUi.Label(line, "titan-style");
            xp = TitanUi.Label(line, "titan-xp");

            var columns = TitanUi.Box(layer, "titan-attributes");
            VisualElement column = null;
            for (int i = 0; i < attributes.Length; i++)
            {
                if (i % (attributes.Length / 2) == 0) column = TitanUi.Box(columns, null, "titan-column");
                if (i == 0) column.AddToClassList("titan-column--first");
                string id = "titan-attr-" + TitanSave.Attributes[i];
                var cell = TitanUi.Box(column, id, "titan-attr");
                var head = TitanUi.Box(cell, null, "titan-attr-head");
                attributes[i] = TitanUi.Label(head, id + "-name", "titan-attr-name");
                ratings[i] = TitanUi.Label(head, id + "-value", "titan-attr-value");
                bars[i] = TitanUi.Box(TitanUi.Box(cell, id + "-bar", "titan-attr-bar"), null, "titan-attr-fill");
            }
            note = TitanUi.Label(layer, "titan-note");
            use = TitanUi.Button(layer, "titan-use", putInUse, "titan-primary");
            var actions = TitanUi.Box(layer, "titan-actions");
            wardrobe = TitanUi.Button(actions, "titan-wardrobe", dress, "titan-action");
            edit = TitanUi.Button(actions, "titan-edit", editor, "titan-action");
            classics = TitanUi.Button(actions, "titan-classics", classicPlayers, "titan-action");
        }

        public void Show(TitanSave titan, string styleId)
        {
            save = titan;
            style = styleId;
            layer.style.display = DisplayStyle.Flex;
            layer.BringToFront();
            if (studio == null)
            {
                studio = new PortraitStudio(app.transform, style, save.Look);
                portrait.image = studio.Texture;
            }
            else
            {
                studio.Athlete.SetProfile(style);
                studio.Athlete.SetTitan(save.Look);
            }
            Write();
            studio.Stand(portrait, stage);
        }

        internal void Relabel()
        {
            if (save != null) Write();
        }

        private void Write()
        {
            back.text = Loc.Get("common.back");
            coins.text = Loc.Count("titan.coins", save.Coins);
            name.text = save.Name;
            level.text = Loc.Format("titan.level", save.Level);
            playStyle.text = Loc.Get("picker." + style + ".name");
            bool top = save.Level >= TitanLevel.Max;
            int into = TitanLevel.Into(save.Xp), step = TitanLevel.Step(save.Level);
            xp.text = top ? Loc.Get("titan.levelMax") : Loc.Format("titan.xp", into, step);
            tinFill.style.width = Length.Percent(top ? 100 : 100f * into / step);
            for (int i = 0; i < attributes.Length; i++)
            {
                var axis = TitanSave.Attributes[i];
                attributes[i].text = Loc.Get("trait." + axis.ToString().ToLowerInvariant());
                ratings[i].text = save.Rating(axis).ToString();
                bars[i].style.width = Length.Percent(100f * save.Rating(axis) / 99f);
            }
            note.text = Loc.Get("titan.note");
            use.text = Loc.Get("titan.use");
            use.style.display = save.Active ? DisplayStyle.None : DisplayStyle.Flex;
            wardrobe.text = Loc.Get("titan.wardrobe");
            edit.text = Loc.Get("titan.edit");
            classics.text = Loc.Get("titan.classics");
            FitName();
        }

        // A long name comes down to fit beside the level, and goes back up for a shorter one.
        private void FitName()
        {
            float room = name.contentRect.width, size = name.resolvedStyle.fontSize;
            if (!(room > 0 && size > 0) || string.IsNullOrEmpty(name.text)) return;
            float need = name.MeasureTextSize(name.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
            name.style.fontSize = Mathf.Min(NameSize, Mathf.Floor(size * room / need));
        }

        public void Hide()
        {
            layer.style.display = DisplayStyle.None;
            portrait.image = null;
            studio?.Dispose();
            studio = null;
        }

        public void Dispose()
        {
            Hide();
            layer.RemoveFromHierarchy();
        }
    }
}
