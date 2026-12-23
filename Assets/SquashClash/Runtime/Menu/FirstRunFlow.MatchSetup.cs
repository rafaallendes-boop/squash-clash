using SquashClash.Runtime.App;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Titan;
using UnityEngine;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Menu
{
    // «Prepara el partido» (brief 2026-12-13-t, PO 13 Dec; the level joined it on 14 Dec, brief W): Jugar opens a screen with the player, the rival's level and the court before a free match. Jugar plays with
    // what is chosen and saves it; Saltar plays with what was saved and drops what was not confirmed; Volver goes back to the menu; «Mostrar antes
    // de jugar» turns the screen off (Settings has the same switch). Jugar opens it after any pending guided practice.
    // The player is chosen in a compact row, not the full picker: the picker's 3D studio (its own camera and render texture) does not fit under a
    // court selector on the SE. The row uses the picker's own PlayerSelection, the same saved key (PlayerPicker.Commit) and the same catalog.
    public sealed partial class FirstRunFlow
    {
        private static readonly CourtThemeId[] SetupCourts={CourtThemeId.Barrio,CourtThemeId.Cobre,CourtThemeId.Noche,CourtThemeId.Show};
        private VisualElement matchSetup;
        private Label setupTitle,setupPlayerHeading,setupLevelHeading,setupCourtHeading,setupPlayerName;
        private VisualElement setupSwatch;
        private TraitRadar setupRadar;
        private Button setupPrev,setupNext,setupShow,setupPlay,setupSkip,setupBack,settingsMatchSetup;
        private readonly Button[] setupCards=new Button[SetupCourts.Length],setupLevels=new Button[3];
        private AiLevel setupLevel;
        private readonly Label[] setupCardNames=new Label[SetupCourts.Length];
        private PlayerSelection setupSelection;
        private int setupPlayer;
        private CourtThemeId setupCourt;
        // The buttons of this screen report the brief's own actions (open, play, skip, back, player-<id>, court-<key>, show-on|off) and not the
        // generic button-name line that Add writes.
        private Button SetupButton(VisualElement parent,string name,System.Action action)
        {
            var button=new Button(action){name=name};button.AddToClassList("sc-button");parent.Add(button);return button;
        }
        private void BuildMatchSetup()
        {
            matchSetup=new VisualElement{name="match-setup-layer"};matchSetup.AddToClassList("sc-menu-layer");matchSetup.AddToClassList("sc-credits");matchSetup.AddToClassList("sc-wall");matchSetup.style.display=DisplayStyle.None;root.Add(matchSetup);
            matchSetup.Add(Decor("match-setup-outline","sc-menu-outline"));
            setupTitle=Text("","sc-credits-title");setupTitle.name="match-setup-title";matchSetup.Add(setupTitle);
            matchSetup.Add(Decor("match-setup-rule","sc-menu-rule"));
            var body=Row(matchSetup,"match-setup-body","sc-credits-body");
            setupPlayerHeading=Text("","sc-credits-section");setupPlayerHeading.name="match-setup-player-title";body.Add(setupPlayerHeading);
            var player=Row(body,"match-setup-player","sc-match-player");
            setupPrev=SetupButton(player,"match-setup-prev",()=>BrowseSetupPlayer(-1));setupPrev.AddToClassList("sc-match-arrow");
            setupPrev.generateVisualContent+=c=>PlayerPicker.Arrow(c,-1,new Color32(33,28,38,255));
            var who=Row(player,"match-setup-who","sc-match-who");
            setupSwatch=Row(who,"match-setup-swatch","sc-match-swatch");
            setupPlayerName=Text("","sc-match-name");setupPlayerName.name="match-setup-player-name";who.Add(setupPlayerName);
            TextFit.FirstWord(setupPlayerName);
            // The player's six ratings as a small shape, no names or numbers (the full radar is in «Tu jugador»).
            setupRadar=new TraitRadar(false,false){name="match-setup-radar"};setupRadar.AddToClassList("sc-match-radar");who.Add(setupRadar);
            setupNext=SetupButton(player,"match-setup-next",()=>BrowseSetupPlayer(1));setupNext.AddToClassList("sc-match-arrow");setupNext.AddToClassList("sc-match-arrow--last");
            setupNext.generateVisualContent+=c=>PlayerPicker.Arrow(c,1,new Color32(33,28,38,255));
            // The rival's level (14 Dec), between the player and the court: the same segmented control as the difficulty screen's.
            setupLevelHeading=Text("","sc-credits-section");setupLevelHeading.name="match-setup-level-title";body.Add(setupLevelHeading);
            var levelRow=Row(body,"match-setup-levels","sc-level-row");levelRow.AddToClassList("sc-match-levels");
            for(int i=0;i<setupLevels.Length;i++)
            {
                var level=(AiLevel)i;
                setupLevels[i]=SetupButton(levelRow,"match-setup-level-"+LevelNames[i],()=>ChooseSetupLevel(level));
                setupLevels[i].AddToClassList("sc-level");TouchTarget.Extend(setupLevels[i]);if(i>0)setupLevels[i].AddToClassList("sc-level--divided");
            }
            Named(body,"match-setup-format-title",Loc.Get("matchSetup.format"),"sc-credits-section");
            var formats=Row(body,"match-setup-formats","sc-level-row");formats.AddToClassList("sc-match-levels");
            for(int i=0;i<setupFormats.Length;i++)
            {
                var format=(MatchFormat)i;
                var button=SetupButton(formats,"match-setup-format-"+i,()=>ChooseSetupFormat(format));
                button.AddToClassList("sc-level");button.AddToClassList("sc-match-format");TouchTarget.Extend(button);
                if(i>0)button.AddToClassList("sc-level--divided");
                setupFormats[i]=button;
            }
            setupCourtHeading=Text("","sc-credits-section");setupCourtHeading.name="match-setup-court-title";body.Add(setupCourtHeading);
            var courts=Row(body,"match-setup-courts","sc-match-courts");
            for(int i=0;i<SetupCourts.Length;i++)
            {
                var id=SetupCourts[i];
                var card=SetupButton(courts,"match-setup-court-"+CourtThemes.Key(id),()=>ChooseSetupCourt(id));
                card.AddToClassList("sc-level");card.AddToClassList("sc-match-court");if(i>0)card.AddToClassList("sc-level--divided");
                // A sample of the court's own palette: its accent, its lamp and its darkest tone.
                var palette=CourtPalette.For(id);
                var sample=Row(card,card.name+"-sample","sc-match-sample");
                foreach(Color32 tone in new[]{palette.Brass,palette.Lamp,palette.Charcoal})
                {
                    var block=Row(sample,card.name+"-tone","sc-match-tone");block.style.backgroundColor=(Color)tone;
                }
                setupCardNames[i]=Text("","sc-match-court-name");setupCardNames[i].name=card.name+"-name";card.Add(setupCardNames[i]);
                setupCards[i]=card;
            }
            setupShow=SetupButton(body,"match-setup-show",ToggleSetupShow);setupShow.AddToClassList("sc-settings-switch");setupShow.AddToClassList("sc-menu-switch--last");setupShow.AddToClassList("sc-match-show");TouchTarget.Extend(setupShow);
            setupPlay=SetupButton(matchSetup,"match-setup-play",SetupPlay);setupPlay.AddToClassList("sc-button--primary");setupPlay.AddToClassList("sc-credits-back");
            var foot=Row(matchSetup,"match-setup-foot","sc-match-foot");
            setupSkip=SetupButton(foot,"match-setup-skip",SetupSkip);setupSkip.AddToClassList("sc-credits-back");setupSkip.AddToClassList("sc-match-secondary");TouchTarget.Extend(setupSkip);
            setupBack=SetupButton(foot,"match-setup-back",SetupBack);setupBack.AddToClassList("sc-credits-back");setupBack.AddToClassList("sc-match-secondary");setupBack.AddToClassList("sc-match-secondary--last");TouchTarget.Extend(setupBack);
            matchSetup.Add(Decor("match-setup-tin","sc-menu-tin"));
        }

        private readonly Button[] setupFormats=new Button[3];
        private MatchFormat setupFormat;

        private void ChooseSetupFormat(MatchFormat format)
        {
            if(Screen!=FirstRunScreen.MatchSetup)return;
            setupFormat=format;
            ShowSetupFormat();
        }

        private void ShowSetupFormat()
        {
            for(int i=0;i<setupFormats.Length;i++)
            {
                var button=setupFormats[i];
                button.text=Loc.Get(i==0?"matchSetup.seven":i==1?"matchSetup.eleven":"matchSetup.bestOfThree");
                button.EnableInClassList("sc-level--selected",i==(int)setupFormat);
            }
        }
        // Settings' copy of the switch: the same key, so either one turns the screen back on.
        private void AddSettingsMatchSetup(VisualElement row)
        {
            settingsMatchSetup=Add(row,"settings-match-setup","",ToggleMatchSetupSetting);
            settingsMatchSetup.AddToClassList("sc-menu-switch");
            settingsMatchSetup.AddToClassList("sc-settings-switch");
        }
        public void ToggleMatchSetupSetting()
        {
            if(app==null)return;
            MatchSetup.Show=!MatchSetup.Show;ShowMatchSetupSwitch();
            app.UserEvents?.Menu("match-setup",MatchSetup.Show?"show-on":"show-off");
        }
        private void ShowMatchSetupSwitch()
        {
            string text=Loc.Get(MatchSetup.Show?"matchSetup.showOn":"matchSetup.showOff");
            if(settingsMatchSetup!=null)settingsMatchSetup.text=text;
            if(setupShow!=null)setupShow.text=text;
            if(setupShow!=null)setupShow.EnableInClassList("sc-toggle--off",!MatchSetup.Show);
            if(settingsMatchSetup!=null)settingsMatchSetup.EnableInClassList("sc-toggle--off",!MatchSetup.Show);
        }
        // Opened by Jugar: the saved player and court are the starting point, whatever an earlier opening left unconfirmed.
        public void OpenMatchSetup()
        {
            if(app==null||Screen!=FirstRunScreen.Menu||!rally.CanStart)return;
            setupSelection=new PlayerSelection(PlayerPicker.Catalog,PlayerSelection.PublicPreferenceKey);
            var players=PlayerPicker.Catalog.Players;
            setupPlayer=0;while(setupPlayer<players.Count-1&&players[setupPlayer].Id!=setupSelection.Saved.Id)setupPlayer++;
            setupCourt=CourtChoice.Current;setupLevel=Level;setupFormat=MatchSetup.Format;
            setupTitle.text=Loc.Get("matchSetup.title");
            setupPlayerHeading.text=Loc.Get("menu.player");
            setupLevelHeading.text=Loc.Get("menu.difficulty");
            for(int i=0;i<setupLevels.Length;i++)setupLevels[i].text=CareerLadder.LevelName((AiLevel)i);
            setupCourtHeading.text=Loc.Get("matchSetup.court");
            setupPlay.text=Loc.Get("menu.play");setupSkip.text=Loc.Get("matchSetup.skip");setupBack.text=Loc.Get("common.back");
            for(int i=0;i<SetupCourts.Length;i++)setupCardNames[i].text=CourtThemes.DisplayName(SetupCourts[i]);
            ShowSetupPlayer();ShowSetupLevel();ShowSetupFormat();ShowSetupCourt();ShowMatchSetupSwitch();
            Screen=FirstRunScreen.MatchSetup;app.UserEvents?.Menu("match-setup","open");Refresh();
        }
        private void BrowseSetupPlayer(int delta)
        {
            if(Screen!=FirstRunScreen.MatchSetup)return;
            var players=PlayerPicker.Catalog.Players;
            setupPlayer=(setupPlayer+delta+players.Count)%players.Count;
            setupSelection.Browse(players[setupPlayer].Id);ShowSetupPlayer();
        }
        private void ShowSetupPlayer()
        {
            var id=setupSelection.Preview.Id;
            // With a Titan in use the arrows change its style of play: the row keeps its name and shirt.
            var titan=app.DevTools?null:TitanProfile.InUse;
            string style=Loc.Get("picker."+id+".name");
            setupPlayerName.text=titan!=null?titan.Name+", "+style:style;
            setupSwatch.style.backgroundColor=titan!=null?TitanProfile.Shirt(id):PlayerPicker.Shirt(id);
            setupRadar.Show(setupSelection.Preview);
        }
        private void ChooseSetupLevel(AiLevel level)
        {
            if(Screen!=FirstRunScreen.MatchSetup)return;
            setupLevel=level;ShowSetupLevel();
        }
        private void ShowSetupLevel()
        {
            for(int i=0;i<setupLevels.Length;i++)setupLevels[i].EnableInClassList("sc-level--selected",i==(int)setupLevel);
        }
        private void ChooseSetupCourt(CourtThemeId id)
        {
            if(Screen!=FirstRunScreen.MatchSetup)return;
            setupCourt=id;ShowSetupCourt();
        }
        private void ShowSetupCourt()
        {
            for(int i=0;i<SetupCourts.Length;i++)setupCards[i].EnableInClassList("sc-level--selected",SetupCourts[i]==setupCourt);
        }
        private void ToggleSetupShow(){if(Screen==FirstRunScreen.MatchSetup)ToggleMatchSetupSetting();}
        // Jugar: save what is chosen (the same keys as «Tu jugador» and Settings), then the match starts.
        private void SetupPlay()
        {
            if(Screen!=FirstRunScreen.MatchSetup||!rally.CanStart)return;
            PlayerPicker.Commit(app,setupSelection);
            CourtChoice.Set(setupCourt);SelectLevel(setupLevel);MatchSetup.Format=setupFormat;
            app.UserEvents?.Menu("match-setup","player-"+setupSelection.Saved.Id);
            app.UserEvents?.Menu("match-setup","level-"+LevelNames[(int)setupLevel]);
            app.UserEvents?.Menu("match-setup","court-"+CourtThemes.Key(setupCourt));
            app.UserEvents?.Menu("match-setup","play");
            StartMatch(true);
        }
        // Saltar: the match with the last saved choice; nothing browsed or tapped here is kept.
        private void SetupSkip()
        {
            if(Screen!=FirstRunScreen.MatchSetup||!rally.CanStart)return;
            app.UserEvents?.Menu("match-setup","skip");
            StartMatch(true);
        }
        private void SetupBack()
        {
            if(Screen!=FirstRunScreen.MatchSetup)return;
            app.UserEvents?.Menu("match-setup","back");
            Screen=FirstRunScreen.Menu;app.UserEvents?.Menu("menu","open");Refresh();
        }
    }
}
