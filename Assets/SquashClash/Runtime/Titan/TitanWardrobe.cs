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
    // The wardrobe (spec 2026-12-22-my-titan-vestuario, section 5). Tapping an owned piece wears it at once; tapping another only tries it
    // on, and buying it is a separate button. A piece being tried on lives here and on this portrait, nowhere else.
    public sealed class TitanWardrobe : IDisposable
    {
        private const string On = "titan-on", Try = "titan-try";
        private const int PerRow = 6, ShirtsPerRow = 4;
        private static readonly string[] Tabs = { "wear", "racket", "shoes", "extras" };

        private sealed class Piece
        {
            public TitanItem Item;
            public Button Button;
            public Label Price;
            // The name on a plate; null for a swatch.
            public Label Face;
        }

        private readonly AppBootstrap app;
        private readonly VisualElement layer, stage;
        private readonly Image portrait;
        private readonly Button back, buy;
        private readonly Label coins;
        private readonly Button[] tabs = new Button[Tabs.Length];
        private readonly VisualElement[] panes = new VisualElement[Tabs.Length];
        private readonly List<Piece> pieces = new List<Piece>();
        private readonly List<(TitanSlot slot, Label label)> rows = new List<(TitanSlot, Label)>();
        private PortraitStudio studio;
        private TitanSave save;
        private TitanItem? preview;

        public TitanWardrobe(AppBootstrap app, VisualElement root, Action closed)
        {
            this.app = app;
            layer = TitanUi.Layer(app, root, "titan-wardrobe-layer");
            var bar = TitanUi.Box(layer, "titan-wardrobe-bar");
            back = TitanUi.Button(bar, "titan-wardrobe-back", closed, "titan-quiet");
            coins = TitanUi.Label(bar, "titan-wardrobe-coins");
            stage = TitanUi.Box(layer, "titan-wardrobe-stage");
            portrait = new Image { name = "titan-wardrobe-portrait", scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            stage.Add(portrait);
            stage.RegisterCallback<GeometryChangedEvent>(_ => studio?.Stand(portrait, stage));

            var strip = TitanUi.Box(layer, "titan-wardrobe-tabs");
            var area = TitanUi.Box(layer, "titan-wardrobe-options");
            for (int i = 0; i < Tabs.Length; i++)
            {
                int tab = i;
                tabs[i] = TitanUi.Button(strip, "titan-wtab-" + Tabs[i], () => Select(tab), "titan-tab");
                panes[i] = TitanUi.Box(area, null, "titan-pane");
            }
            // A tab with two pieces names each; a tab with one is already named by the tab.
            Stock(panes[0], TitanSlot.Shirt, true, ShirtsPerRow);
            Stock(panes[0], TitanSlot.Shorts, true);
            Stock(panes[1], TitanSlot.Racket, false);
            Stock(panes[2], TitanSlot.Shoes, false);
            Stock(panes[3], TitanSlot.Bands, true);
            Stock(panes[3], TitanSlot.Eyewear, true);
            buy = TitanUi.Button(layer, "titan-wardrobe-buy", Buy, "titan-primary");
        }

        private static string Key(TitanSlot slot) => slot.ToString().ToLowerInvariant();

        private void Stock(VisualElement pane, TitanSlot slot, bool named, int perRow = PerRow)
        {
            var row = TitanUi.Box(pane, null, "titan-row");
            if (named) rows.Add((slot, TitanUi.Label(row, "titan-wrow-" + Key(slot), "titan-row-label")));
            var choices = TitanUi.Box(row, null, "titan-choices");
            var items = TitanShop.Items(slot);
            VisualElement line = null;
            for (int i = 0; i < items.Count; i++)
            {
                if (i % perRow == 0) line = TitanUi.Box(choices, null, "titan-choice-row");
                var item = items[i];
                // «Match kit» and «no eyewear» have no colour of their own: they are named instead.
                bool swatch = !(item.Id == "kit" || item.Id == "none");
                var button = TitanUi.Button(line, "titan-item-" + Key(slot) + "-" + item.Id, () => Choose(item), "titan-item");
                button.AddToClassList(swatch ? "titan-swatch" : "titan-named");
                var face = TitanUi.Box(button, null, swatch ? "titan-ring" : "titan-face");
                if (swatch) TitanUi.Box(face, null, "titan-dot").style.backgroundColor = Colour(slot, item.Id);
                var price = TitanUi.Label(button, "titan-price-" + Key(slot) + "-" + item.Id, "titan-price");
                pieces.Add(new Piece { Item = item, Button = button, Price = price, Face = swatch ? null : TitanUi.Label(face, null, "titan-face-text") });
            }
        }

        // The colour the figure is drawn with, so a swatch cannot disagree with it.
        private static Color Colour(TitanSlot slot, string id)
        {
            var look = AthleteLook.Of(TitanLook.Default.With(slot, id));
            switch (slot)
            {
                case TitanSlot.Shirt: return look.Kit.Shirt;
                case TitanSlot.Shorts: return look.Kit.Shorts;
                case TitanSlot.Racket: return look.Frame;
                case TitanSlot.Shoes: return look.Kit.Shoes;
                case TitanSlot.Bands: return look.Bands.GetValueOrDefault();
                default: return look.Lens.GetValueOrDefault();
            }
        }

        public void Show(TitanSave titan, string styleId)
        {
            save = titan;
            preview = null;
            layer.style.display = DisplayStyle.Flex;
            layer.BringToFront();
            if (studio == null)
            {
                studio = new PortraitStudio(app.transform, styleId, save.Look);
                portrait.image = studio.Texture;
            }
            Select(0);
            Write();
            studio.Stand(portrait, stage);
        }

        internal void Relabel()
        {
            if (studio != null) Write();
        }

        private void Write()
        {
            back.text = Loc.Get("common.back");
            coins.text = Loc.Count("titan.coins", save.Coins);
            for (int i = 0; i < Tabs.Length; i++) tabs[i].text = Loc.Get("titan.wtab." + Tabs[i]);
            foreach (var (slot, label) in rows) label.text = Loc.Get("titan.row." + Key(slot));
            foreach (var piece in pieces)
            {
                var item = piece.Item;
                string text = Loc.Get("titan." + Key(item.Slot) + "." + item.Id);
                piece.Button.tooltip = text;
                if (piece.Face != null) piece.Face.text = text;
            }
            Mark();
        }

        // What is worn, what is being tried on, what still has a price, and the button for it.
        private void Mark()
        {
            foreach (var piece in pieces)
            {
                var item = piece.Item;
                bool owned = TitanShop.Owns(save, item.Slot, item.Id);
                piece.Button.EnableInClassList(On, save.Look[item.Slot] == item.Id);
                piece.Button.EnableInClassList(Try, preview.HasValue && preview.Value.Slot == item.Slot && preview.Value.Id == item.Id);
                piece.Price.text = owned ? "" : item.Price.ToString();
                // Hidden keeps its line, so buying moves nothing.
                piece.Price.style.visibility = owned ? Visibility.Hidden : Visibility.Visible;
            }
            buy.style.visibility = preview.HasValue ? Visibility.Visible : Visibility.Hidden;
            int missing = preview.HasValue ? preview.Value.Price - save.Coins : 0;
            bool affordable = missing <= 0;
            buy.SetEnabled(preview.HasValue && affordable);
            buy.EnableInClassList("titan-primary", affordable);
            buy.EnableInClassList("titan-short", !affordable);
            buy.text = !preview.HasValue ? "" :
                affordable ? Loc.Format("titan.buy", preview.Value.Price) : Loc.Count("titan.need", missing);
        }

        private void Select(int tab)
        {
            for (int i = 0; i < Tabs.Length; i++)
            {
                tabs[i].EnableInClassList(On, i == tab);
                panes[i].style.display = i == tab ? DisplayStyle.Flex : DisplayStyle.None;
            }
            preview = null;
            Dress();
        }

        private void Dress()
        {
            studio.Athlete.SetTitan(preview.HasValue ? save.Look.With(preview.Value.Slot, preview.Value.Id) : save.Look);
            Mark();
        }

        private void Choose(TitanItem item)
        {
            if (!TitanShop.Owns(save, item.Slot, item.Id)) preview = item;
            else
            {
                var copy = TitanProfile.Load();
                if (copy == null) return;
                copy.Look = copy.Look.With(item.Slot, item.Id);
                if (!TitanProfile.Save(copy)) return;
                save = copy;
                preview = null;
            }
            Dress();
        }

        // Only what is being tried on. A second tap finds nothing tried on; a save that cannot be written charges nothing.
        private void Buy()
        {
            if (!preview.HasValue) return;
            var copy = TitanProfile.Load();
            if (copy == null || TitanShop.Buy(copy, preview.Value.Slot, preview.Value.Id) != TitanPurchase.Bought) return;
            if (!TitanProfile.Save(copy)) return;
            save = copy;
            preview = null;
            coins.text = Loc.Count("titan.coins", save.Coins);
            Dress();
        }

        public void Hide()
        {
            layer.style.display = DisplayStyle.None;
            portrait.image = null;
            preview = null;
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
