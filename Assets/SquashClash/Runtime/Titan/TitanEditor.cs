using System;
using System.Collections.Generic;
using SquashClash.Core.Localization;
using SquashClash.Core.Titan;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Titan
{
    // Creating and editing the Titan (spec 2026-12-22-my-titan, sections 4 and 7). Nothing is stored here: confirming hands the name,
    // the look and the style to the caller, and cancelling hands over nothing.
    public sealed class TitanEditor : IDisposable
    {
        private const string On = "titan-on";
        private const int ShirtsPerRow = 4;
        private static readonly string[] Tabs = { "body", "hair", "kit", "style" };

        private readonly AppBootstrap app;
        private readonly VisualElement layer, stage;
        private readonly Image portrait;
        private readonly Button cancel, confirm;
        private readonly TextField field;
        private readonly Button[] tabs = new Button[Tabs.Length];
        private readonly VisualElement[] panes = new VisualElement[Tabs.Length];
        private readonly List<(TitanSlot slot, string id, Button button)> options = new List<(TitanSlot, string, Button)>();
        private readonly List<(string slot, Label label)> rows = new List<(string, Label)>();
        private readonly List<(string id, Button button, Label name, Label line)> styles = new List<(string, Button, Label, Label)>();
        private PortraitStudio studio;
        private TitanLook look = TitanLook.Default;
        private string style, defaultName;
        private bool editing;

        public TitanEditor(AppBootstrap app, VisualElement root, Action cancelled, Action<string, TitanLook, string> confirmed)
        {
            this.app = app;
            layer = TitanUi.Layer(app, root, "titan-editor-layer");
            var bar = TitanUi.Box(layer, "titan-editor-bar");
            cancel = TitanUi.Button(bar, "titan-editor-cancel", cancelled, "titan-quiet");
            field = new TextField { name = "titan-editor-name" };
            field.RegisterValueChangedCallback(change => Filter(change.previousValue, change.newValue));
            layer.Add(field);
            stage = TitanUi.Box(layer, "titan-editor-stage");
            portrait = new Image { name = "titan-editor-portrait", scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            stage.Add(portrait);
            stage.RegisterCallback<GeometryChangedEvent>(_ => studio?.Stand(portrait, stage));

            var strip = TitanUi.Box(layer, "titan-editor-tabs");
            var area = TitanUi.Box(layer, "titan-editor-options");
            for (int i = 0; i < Tabs.Length; i++)
            {
                int tab = i;
                tabs[i] = TitanUi.Button(strip, "titan-tab-" + Tabs[i], () => Select(tab), "titan-tab");
                panes[i] = TitanUi.Box(area, null, "titan-pane");
            }
            Plates(Row(panes[0], "skin"), TitanSlot.Skin, "skin", true);
            Plates(Row(panes[0], "build"), TitanSlot.Build, "build", false);
            Plates(Row(panes[1], "hair"), TitanSlot.Hair, "hair", false);
            Plates(Row(panes[1], "hairColor"), TitanSlot.HairColor, "hairColor", true);
            Plates(Row(panes[1], "beard"), TitanSlot.Beard, "beard", false);
            Plates(Row(panes[2], "cut"), TitanSlot.Cut, "cut", false);
            Plates(Row(panes[2], "shirt"), TitanSlot.Shirt, "shirt", true, ShirtsPerRow);
            Plates(Row(panes[2], "shorts"), TitanSlot.Shorts, "shorts", true);
            foreach (var player in PlayerPicker.Catalog.Players)
            {
                string id = player.Id;
                var plate = TitanUi.Button(panes[3], "titan-style-" + id, () => Play(id), "titan-style-plate");
                styles.Add((id, plate, TitanUi.Label(plate, null, "titan-style-name"), TitanUi.Label(plate, null, "titan-style-line")));
            }
            confirm = TitanUi.Button(layer, "titan-editor-confirm",
                () => confirmed(TitanName.Clean(field.value, Loc.Get("titan.defaultName")), look, style), "titan-primary");
        }

        // The label of a row of options, and the space its choices go in.
        private VisualElement Row(VisualElement pane, string slot)
        {
            var row = TitanUi.Box(pane, null, "titan-row");
            rows.Add((slot, TitanUi.Label(row, "titan-row-" + slot, "titan-row-label")));
            return TitanUi.Box(row, null, "titan-choices");
        }

        // One button per option of the slot: a round swatch for a colour, a plate with its name otherwise.
        private void Plates(VisualElement choices, TitanSlot slot, string key, bool colour, int perRow = int.MaxValue)
        {
            var ids = new List<string>(TitanLookCatalog.Options(slot));
            // The catalog starts with the default; a build reads from slim to strong.
            if (slot == TitanSlot.Build) { ids.Remove("slim"); ids.Insert(0, "slim"); }
            VisualElement line = null;
            for (int i = 0; i < ids.Count; i++)
            {
                if (i % perRow == 0) line = TitanUi.Box(choices, null, "titan-choice-row");
                string id = ids[i];
                var button = TitanUi.Button(line, "titan-opt-" + key + "-" + id, () => Choose(slot, id), colour ? "titan-swatch" : "titan-plate");
                options.Add((slot, id, button));
                if (colour) TitanUi.Box(TitanUi.Box(button, null, "titan-ring"), null, "titan-dot").style.backgroundColor = Colour(slot, id);
            }
        }

        // The colour the figure is drawn with, so a swatch cannot disagree with it.
        private static Color Colour(TitanSlot slot, string id)
        {
            var kit = AthleteLook.Of(TitanLook.Default.With(slot, id)).Kit;
            switch (slot)
            {
                case TitanSlot.Skin: return kit.Skin;
                case TitanSlot.HairColor: return kit.Hair;
                case TitanSlot.Shirt: return kit.Shirt;
                default: return kit.Shorts;
            }
        }

        // titan is null for a new one.
        public void Show(TitanSave titan, string styleId)
        {
            editing = titan != null;
            look = titan?.Look ?? TitanLook.Default;
            style = styleId;
            defaultName = Loc.Get("titan.defaultName");
            field.SetValueWithoutNotify(titan?.Name ?? defaultName);
            layer.style.display = DisplayStyle.Flex;
            layer.BringToFront();
            if (studio == null)
            {
                studio = new PortraitStudio(app.transform, style, look);
                portrait.image = studio.Texture;
            }
            Select(0);
            Write();
            studio.Stand(portrait, stage);
        }

        internal void Relabel()
        {
            if (studio == null) return;
            // An untouched default follows the language; a typed name stays as it is.
            if (field.value == defaultName) field.SetValueWithoutNotify(Loc.Get("titan.defaultName"));
            defaultName = Loc.Get("titan.defaultName");
            Write();
        }

        private void Write()
        {
            cancel.text = Loc.Get("titan.cancel");
            confirm.text = Loc.Get(editing ? "titan.save" : "titan.create");
            for (int i = 0; i < Tabs.Length; i++) tabs[i].text = Loc.Get("titan.tab." + Tabs[i]);
            foreach (var (slot, label) in rows) label.text = Loc.Get("titan.row." + slot);
            foreach (var (slot, id, button) in options)
            {
                string key = slot == TitanSlot.HairColor ? "hairColor" : slot.ToString().ToLowerInvariant();
                string text = Loc.Get("titan." + key + "." + id);
                if (button.ClassListContains("titan-swatch")) button.tooltip = text;
                else button.text = text;
            }
            foreach (var (id, _, title, line) in styles)
            {
                title.text = Loc.Get("picker." + id + ".name");
                line.text = Loc.Get("picker." + id + ".style");
            }
            Mark();
        }

        private void Mark()
        {
            foreach (var (slot, id, button) in options) button.EnableInClassList(On, look[slot] == id);
            foreach (var (id, button, _, _) in styles) button.EnableInClassList(On, style == id);
        }

        private void Select(int tab)
        {
            for (int i = 0; i < Tabs.Length; i++)
            {
                tabs[i].EnableInClassList(On, i == tab);
                panes[i].style.display = i == tab ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private void Choose(TitanSlot slot, string id)
        {
            look = look.With(slot, id);
            studio.Athlete.SetTitan(look);
            Mark();
        }

        private void Play(string id)
        {
            style = id;
            studio.Athlete.SetProfile(id);
            Mark();
        }

        private void Filter(string before, string typed)
        {
            string kept = TitanName.Filter(typed);
            if (kept == typed) return;
            int caret = CaretAfterFilter(before, typed);
            field.SetValueWithoutNotify(kept);
            field.textSelection.SelectRange(caret, caret);
        }

        // Where the caret goes once the filter has taken characters out: just after what was typed, told apart from the text that was
        // already behind it.
        internal static int CaretAfterFilter(string before, string typed)
        {
            before = before ?? "";
            int behind = 0;
            while (behind < before.Length && behind < typed.Length && before[before.Length - 1 - behind] == typed[typed.Length - 1 - behind])
                behind++;
            return Mathf.Min(TitanName.Filter(typed.Substring(0, typed.Length - behind)).Length, TitanName.Filter(typed).Length);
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
