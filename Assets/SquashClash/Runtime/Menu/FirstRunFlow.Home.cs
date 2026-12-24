using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Titan;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Titan;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    // The start menu with the Titan at the front (spec 2026-12-24-menu-titan-al-frente). From the top: the player's Titan, whose whole
    // drawing opens it; Jugar with the chosen player beside it; the next stage of the road; the other ways to play; and, under the tin,
    // help. What is set once (sound, music, hand, credits) lives in Ajustes and the guided practice in «Entrena tu golpe».
    public sealed partial class FirstRunFlow
    {
        // Clear of the settings button: from here down, all of the hero opens the Titan.
        private const float HeroTouchTop = 58;

        private VisualElement menuHero, menuDusk, menuFigure, menuTitanTouch, menuTitanXp, menuTitanPurse, menuRivalFace;
        private Label menuTitanDetail, menuTitanCoins, menuTitanUnit, menuNextRoad, menuNextRival;
        private Button menuTitan, menuNext;
        // What the drawings wear, read again each time the menu shows.
        private AthleteLook heroLook, playerLook, rivalLook;
        private bool heroUnknown;

        private void BuildMenu()
        {
            menu = new VisualElement { name = "menu-layer" };
            foreach (var style in new[] { "sc-menu-layer", "sc-menu-home", "sc-wall" }) menu.AddToClassList(style);
            menu.style.display = DisplayStyle.None;
            root.Add(menu);
            BuildHero();

            var controls = Row(menu, "menu-controls", "sc-menu-controls");
            var first = Row(controls, "menu-play-row", "sc-menu-pair");
            play = Add(first, "menu-play", Loc.Get("menu.play"), Play);
            play.AddToClassList("sc-button--primary");
            play.AddToClassList("sc-menu-play");
            var player = Add(first, "menu-player", Loc.Get("menu.player"), OpenPlayer);
            player.AddToClassList("sc-menu-player");
            TouchTarget.Extend(player);
            playerSwatch = Portrait(player, "menu-player-face", () => playerLook);

            menuNext = Add(controls, "menu-next", "", PlayNextFromMenu);
            menuNext.AddToClassList("sc-menu-next");
            CobrePoster.AddSymbol(menuNext, CobrePoster.Peak);
            menuNextRoad = MenuNote(menuNext, "menu-next-road", "sc-menu-next-road");
            menuNextRival = MenuNote(menuNext, "menu-next-rival", "sc-menu-next-rival");
            menuRivalFace = Portrait(menuNext, "menu-next-face", () => rivalLook);

            var modes = Row(controls, "menu-modes", "sc-menu-pair");
            menuCareer = Mode(modes, "menu-career", CareerLadder.Title, OpenCareer, CobrePoster.Peak);
            menuDrill = Mode(modes, "menu-drill", Loc.Get("menu.drills"), OpenDrills, CobrePoster.Target);
            menuDaily = Mode(modes, "menu-daily", Loc.Get("daily.title"), OpenDaily, CobrePoster.Calendar);
            modes.RegisterCallback<GeometryChangedEvent>(_ => FitModes(modes));

            controls.Add(Decor("menu-tin", "sc-menu-tinline"));
            var links = Row(controls, "menu-links", "sc-menu-links");
            Link(links, "menu-howto", Loc.Get("menu.howTo"), OpenTutorial);
            Link(links, "menu-records", Loc.Get("menu.records"), OpenRecords);
            menuChallenge = Link(links, "menu-challenge", Loc.Get("menu.challenge"), OpenChallenge);

            practice = Add(controls, "menu-practice", "Práctica (dev)", ClosePractice);
            practice.AddToClassList("sc-menu-dev");
            if (!ShowMenuVersion) return;
            build = Text("v" + app.Build.Label, "sc-menu-build");
            build.name = "menu-build";
            menu.Add(build);
        }

        private void BuildHero()
        {
            menuDusk = Decor("menu-dusk", "sc-menu-dusk");
            menuDusk.generateVisualContent += AthletePoster.Dusk;
            menu.Add(menuDusk);
            menuHero = Row(menu, "menu-hero", "sc-menu-hero");
            menuFigure = Decor("menu-figure", "sc-menu-figure");
            menuFigure.generateVisualContent += context => AthletePoster.Figure(context, heroLook, heroUnknown);
            menuHero.Add(menuFigure);

            // One word to a line, closer than the font sets its lines.
            string[] words = GameBrand.Wordmark.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                var word = MenuNote(menuHero, i == 0 ? "menu-title" : "menu-title-" + (i + 1), "sc-menu-title");
                word.text = words[i];
                word.EnableInClassList("sc-menu-title--under", i > 0);
            }
            MenuNote(menuHero, "menu-tagline", "sc-menu-tagline").text = Loc.Get("menu.tagline");

            menuTitan = Add(menuHero, "menu-titan", "", OpenTitanFromMenu);
            menuTitan.AddToClassList("sc-menu-titan");
            menuTitanDetail = MenuNote(menuTitan, "menu-titan-detail", "sc-menu-titan-detail");
            menuTitanPurse = Row(menuTitan, "menu-titan-purse", "sc-menu-titan-purse");
            menuTitanCoins = MenuNote(menuTitanPurse, "menu-titan-coins", "sc-menu-titan-coins");
            menuTitanUnit = MenuNote(menuTitanPurse, "menu-titan-unit", "sc-menu-titan-unit");
            var chevron = Decor("menu-titan-chevron", "sc-menu-titan-chevron");
            chevron.generateVisualContent += CobrePoster.Chevron;
            menuTitan.Add(chevron);
            menuTitanXp = Decor("menu-titan-xp", "sc-menu-titan-xp");
            menuTitan.Add(menuTitanXp);
            // The drawing over the plate is the same button.
            TouchTarget.Extend(menuTitan);
            menuTitanTouch = menuTitan.Q(className: "sc-touch-pad");

            menuSettings = Add(menuHero, "menu-settings", "", OpenSettings);
            menuSettings.AddToClassList("sc-menu-gear");
            CobrePoster.AddSymbol(menuSettings, CobrePoster.Sliders);
            TouchTarget.Extend(menuSettings);
            menuHero.RegisterCallback<GeometryChangedEvent>(_ => FitHero());
            menuTitan.RegisterCallback<GeometryChangedEvent>(_ => FitHero());
        }

        // The sky runs from the top of the screen, behind the inset, down to the plate. Both are absolute: nothing here moves the hero.
        private void FitHero()
        {
            float height = menuHero.layout.height, plate = menuTitan.layout.height;
            if (!(height > 0)) return;
            menuDusk.style.height = menuHero.layout.yMax;
            if (plate > 0) menuTitanTouch.style.top = -Mathf.Max(0, height - plate - HeroTouchTop);
        }

        private Button Mode(VisualElement parent, string name, string text, System.Action action, System.Action<MeshGenerationContext> symbol)
        {
            var button = Add(parent, name, text, action);
            button.AddToClassList("sc-menu-mode");
            CobrePoster.AddSymbol(button, symbol);
            return TouchTarget.Extend(button);
        }

        private Button Link(VisualElement parent, string name, string text, System.Action action)
        {
            var button = Add(parent, name, text, action);
            button.AddToClassList("sc-menu-link");
            return TouchTarget.Extend(button);
        }

        private static Label MenuNote(VisualElement parent, string name, string style)
        {
            var label = Text("", style);
            label.name = name;
            label.pickingMode = PickingMode.Ignore;
            parent.Add(label);
            return label;
        }

        // A face in a disc of its team's colour.
        private static VisualElement Portrait(VisualElement parent, string name, System.Func<AthleteLook> look)
        {
            var disc = Row(parent, name, "sc-menu-face");
            var face = Decor("", "sc-menu-face-drawing");
            face.generateVisualContent += context => AthletePoster.Face(context, look());
            disc.Add(face);
            return disc;
        }

        private static void Paint(VisualElement portrait, Color team)
        {
            portrait.style.backgroundColor = team;
            portrait[0].MarkDirtyRepaint();
        }

        private void RefreshMenu(bool dev)
        {
            string profile = PlayerPicker.SavedId;
            var inUse = dev ? null : TitanProfile.InUse;
            playerLook = inUse != null ? AthleteLook.Of(inUse.Look) : AthleteLook.Of(profile);
            Paint(playerSwatch, playerLook.Kit.Shirt);

            // Where the Titan is not offered (developer tools, a save from a newer build) the chosen player takes its place, without a plate.
            bool offered = OffersTitan;
            var titan = offered ? TitanProfile.Load() : null;
            heroUnknown = offered && titan == null;
            heroLook = titan != null ? AthleteLook.Of(titan.Look) : offered ? AthleteLook.Of(TitanLook.Default) : playerLook;
            menuFigure.MarkDirtyRepaint();
            menuFigure.EnableInClassList("sc-menu-figure--alone", !offered);
            menuTitan.style.display = offered ? DisplayStyle.Flex : DisplayStyle.None;
            menuTitan.EnableInClassList("sc-menu-titan--new", heroUnknown);
            menuTitan.text = Loc.Get(titan != null ? "titan.mine" : "titan.create");
            menuTitanDetail.text = titan != null ? Loc.Format("titan.menu.detail", titan.Name, titan.Level) : Loc.Get("titan.menu.new");
            menuTitanPurse.style.display = menuTitanXp.style.display = titan != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (titan != null)
            {
                menuTitanCoins.text = titan.Coins.ToString();
                menuTitanUnit.text = Loc.Count("titan.menu.coins", titan.Coins);
                menuTitanXp.style.width = Length.Percent(titan.Level >= TitanLevel.Max ? 100 :
                    100f * TitanLevel.Into(titan.Xp) / TitanLevel.Step(titan.Level));
            }

            var ladder = CareerProgress.Load();
            menuNextRoad.text = CareerLadder.Title;
            menuNext.text = ladder.HomeTitle;
            menuNextRival.text = ladder.HomeDetail;
            // The rival as he will stand on the court; once the road is done, the one who walked it.
            rivalLook = ladder.Complete ? playerLook :
                AthleteLook.Of(MatchIntroCard.RivalProfileId(CareerLadder.Stages[ladder.NextStage].Style), away: true);
            Paint(menuRivalFace, ladder.Complete ? playerLook.Kit.Shirt : rivalLook.Kit.Accent);
        }

        // The card of the road: straight into the stage to play. With the road done there is none left, so it opens the list.
        private void PlayNextFromMenu()
        {
            if (app == null || Screen != FirstRunScreen.Menu || !rally.CanStart) return;
            var ladder = CareerProgress.Load();
            if (ladder.Complete) OpenCareer();
            else StartStage(ladder.NextStage);
        }
    }
}
