using System.Collections.Generic;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Audio;
using SquashClash.Runtime.Feedback;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Menu
{
    public enum FirstRunScreen {None,Menu,Tutorial,Credits,Records,Drills,DrillEnd,Difficulty,Career,Player,Challenge,Settings,MatchSetup,GuidedRally,Daily,CareerPoster,MatchIntro,Titan,TitanEditor,TitanWardrobe,Academy}
    // First run: what a player with no context sees between launching the app and playing a match. A start menu
    // (title, Jugar, difficulty, how to play, build label) laid over the court with the game paused. It adds no
    // mechanic: Jugar asks for a player once, then calls RallyDirector.StartMatch at the chosen AiLevel.
    // The first public activity opens guided practice. How to Play opens the illustrated cards from the menu.
    // During a match the player's Pausa opens a card (Continuar / Salir al menú) and the result card's "Volver al inicio"
    // comes back here. A Créditos screen (font licence and audio provenance) opens from the menu and goes back to it.
    // Pauses made by the dev tools or by the system (ResumeOverlay) do not open the card.
    // The layers exist only while the game is paused (display none otherwise), so they never take a touch during play.
    // Batch mode keeps the previous boot (straight into practice), which is what the tests and AutoQA drive.
    public sealed partial class FirstRunFlow : MonoBehaviour
    {
        private static bool? openAtBoot;
        // A normal launch opens the menu. Tests set it to exercise that path under batch mode.
        public static bool OpenAtBoot {get=>openAtBoot??!Application.isBatchMode;set=>openAtBoot=value;}
        public static void ResetOpenAtBoot()=>openAtBoot=null;
#if UNITY_EDITOR
        // Captures: the raw override (null: none), so it goes back exactly as it was found.
        internal static bool? OpenAtBootOverride {get=>openAtBoot;set=>openAtBoot=value;}
#endif
        private static bool? showMenuVersion;
        // The technical version under the menu (v<build label>) is for DEV builds; the public build shows it only in Settings. Tests set it to check both ways.
        public static bool ShowMenuVersion {get=>showMenuVersion??DevBuild;set=>showMenuVersion=value;}
        public static void ResetShowMenuVersion()=>showMenuVersion=null;
#if SQUASH_DEV
        private const bool DevBuild=true;
#else
        private const bool DevBuild=false;
#endif
        private static readonly string[] LevelNames={"easy","medium","hard"};
        private AppBootstrap app;private RallyDirector rally;private RallyHud hud;
        private VisualElement root,menu,header,pause,credits,records,difficulty;private Button play,practice,menuSound,pauseSound,menuMusic,pauseMusic,menuHand;private readonly Button[] levels=new Button[3];
        private ShotDrillMode drillMode;
        private ShotController shotController;
        private VisualElement drills,drillEnd,drillBar,drillEndSummary;
        private Label drillDetail,drillError,drillBarName,drillBarCount,drillEndTitle,drillEndText,drillEndRecord;
        private Button menuDrill,settingsDifficulty;
        private PlayerPicker picker;
        private VisualElement playerSwatch;
        private System.Action afterSelection;
        // «Camino a Los Ángeles» (spec 2026-12-11): the stage list, its rows, and the stage whose match is on the court (-1: none).
        private VisualElement career;private Label careerLead;private Button menuCareer;private Button[] careerStages;private Label[] careerScouts;private Button careerBack,careerRestart,careerRestartYes,careerRestartNo;private Label careerAsk;
        private CareerPresentation careerPoster;
        private readonly Label[] chapterTitles = new Label[CareerLadder.Chapters];
        private readonly Label[] chapterVenues = new Label[CareerLadder.Chapters];
        private readonly Label[] chapterCounts = new Label[CareerLadder.Chapters];
        private readonly VisualElement[] chapterBands = new VisualElement[CareerLadder.Chapters];
        // RAL-209: the road's meter (one mark per stage, its count) and the list that scrolls to the stage to play when it opens.
        private VisualElement[] careerMarks;private Label careerProgress;private ScrollView careerScroll;private bool careerFocusPending;
        // A press on a plate that moves more than this many points is a drag: it scrolls and never starts the stage. In the middle of the list
        // the ScrollView takes the pointer from the plate and the click is cancelled; at an end the offset cannot move, the plate keeps the
        // pointer and would click on the lift (RAL-209 r1). Roughly iOS's own touch slop.
        internal const float CareerDragSlop=10f;
        private Vector2 careerPressAt;private bool careerPressed,careerDragged;
        private int careerStage=-1;
        public int CareerStagePlaying=>careerStage;
        // «Reto entre compañeros» (docs/reviews/2026-12-11-reto.md): the panel where a friend's code is typed, the challenge whose match is on
        // the court (null: none), and the menu match number of the match on the court (-1: not a menu match).
        private VisualElement challenge;private TextField challengeInput;private Label challengeError;private Button menuChallenge;
        private ChallengeCode? challengePlaying;private int matchNumber=-1;
        public ChallengeCode? ChallengePlaying=>challengePlaying;
        // Settings screen, switches and language choice.
        private Button settingsAssistedShot,pauseAssistedShot;private VisualElement pauseAssistedDots;
        private VisualElement settings;private Button menuSettings,settingsSound,settingsMusic,settingsVibration,settingsHand,settingsCourt;
        private readonly Button[] languages=new Button[3];
        public LanguageChoice ChosenLanguage {get;private set;}
        public int MatchNumber=>matchNumber;
        private Button[] drillItems;
        private int selectedDrill;
        private bool drillSession, drillStartFailed, drillWaiting;
        private double drillEndWait;
        private int shownKey=-1;
        // Reception practice after the first match (9 dec): the first match completed through Jugar is evaluated once (ReceivingPracticeSeenKey).
        // With two or more rival serves the player never returned, its result card offers «Practicar recepción» (the serve drill), and that
        // drill's end card offers «Volver a jugar» (a new match at the saved level, straight from the card).
        public const string ReceivingPracticeSeenKey="sc.firstRun.receivingPracticeSeen";
        public const int ReceivingPracticeMisses=2;
        public const string ReceptionDrillId="serve";
        internal const string VolleyDrillId = "volley";
        private MatchScore volleyPracticeMatch;
        private bool volleyPracticeShown;
        // The first match being watched (null: none), the misses counted in it, and what the current point started with.
        private SquashClash.Core.Rally.MatchScore firstMatch;private int firstMatchMisses;
        private PlayerId? pointServer;private int pointFaults;
        // A drill opened from a match result offers «Volver a jugar» on its end card.
        private bool practiceLinked;
        private Button drillEndPlay,drillEndRepeat,drillEndChoose;private VisualElement drillEndPair;
        private SafeAreaLayout safeArea;private Label build;
        // Space between the safe area and the menu's content (the header's top edge is the reference at the top).
        private const float MenuTop=10,MenuBottom=23,SettingsBottom=12,BuildBottom=6;
        private void PlaceBuild(){if(build!=null&&safeArea!=null)build.style.bottom=Mathf.Ceil(safeArea.Bottom+BuildBottom);}
        public const int TutorialSteps=5;
        // The step that lists Perfecto / Válido / Fallido: the timing ring's.
        private const int TimingStep=2;
        public const string TutorialSeenKey="sc.firstRun.tutorialSeen";
        public const string LevelKey="sc.firstRun.level";
        // Rival styles: how many menu matches this install has started; it seeds the next match's random style.
        public const string RivalMatchesKey="sc.firstRun.rivalMatches";
        // M2-4 (M24Model): the aim is fixed where the finger lands on the front wall; pulling down sets the power;
        // lifting the finger is the stroke, and lifting it back at the anchor height cancels. Timing (TimingRingView,
        // ImpactCue): a ring converges on the fixed triangle at the planned contact; one attempt per ball. Volley (19 nov, PO):
        // an amber ring before the bounce (ShotController.VolleyTint) can be struck in the air; v2 (20 nov): touching while it shows chooses it.
        // Texts in the player's language (spec 2026-12-11-ingles): tutorial.title.<step> and tutorial.body.<step>; the volley step's body is ReceptionRule.Full.
        private static readonly string[] StepKeys={"aim","pull","timing","volley","boast","serve"};
        private const int VolleyStep=3;
        private static string StepTitle(int step)=>Loc.Get("tutorial.title."+StepKeys[step]);
        private string StepBody(int step)
        {
            if(step==VolleyStep)return SquashClash.Runtime.Shot.ReceptionRule.Full;
            if(step!=StepKeys.Length-1)return Loc.Get("tutorial.body."+StepKeys[step]);

            var score=MatchScore.ForFormat(MatchSetup.Format,PlayerId.Human);
            string key=score.GamesToWin>1?"tutorial.body.serveBestOfThree":"tutorial.body.serve";
            return Loc.Format(key,score.Target,score.Margin);
        }
        private VisualElement tutorial,tutorialArt,tutorialResults;private Label tutorialStep,tutorialTitle,tutorialBody;private Button tutorialNext;
        private int tutorialStepCount = TutorialSteps;
        public int TutorialStep {get;private set;}
        public static bool TutorialSeen
        {
            get=>PlayerPrefs.GetInt(TutorialSeenKey,0)==1;
            private set{PlayerPrefs.SetInt(TutorialSeenKey,value?1:0);PlayerPrefs.Save();}
        }
        public FirstRunScreen Screen {get;private set;}
        public AiLevel Level {get;private set;}=AiLevel.Medium;
        public void Initialize(AppBootstrap app,RallyDirector rally,RallyHud hud)
        {
            if(this.app!=null)return;this.app=app;this.rally=rally;this.hud=hud;
            drillMode=app.ShotDrill;
            shotController=app.GetComponent<ShotController>();
            guided=gameObject.AddComponent<GuidedTutorial>();guided.Initialize(app);
            GuidedRallyProgress.Initialize();
            int savedLevel=PlayerPrefs.GetInt(LevelKey,(int)AiLevel.Medium);
            Level=savedLevel>=(int)AiLevel.Easy&&savedLevel<=(int)AiLevel.Hard?(AiLevel)savedLevel:AiLevel.Medium;
            root=app.GetComponent<UIDocument>().rootVisualElement;
            header=root.Q("boot-header");
            picker=new PlayerPicker(app,root,ClosePlayer,OpenTitanFromPicker);BuildTitan();
            BuildMenu();BuildTutorial();BuildCredits();BuildRecords();BuildPause();BuildDrills();BuildDifficulty();BuildCareer();BuildChallenge();BuildDaily();BuildSettings();BuildMatchSetup();BuildMatchIntro();gameObject.AddComponent<SquashClash.Runtime.Visual.MatchCelebrationPose>().Initialize(app,rally,this,hud);SelectLevel(Level);hud.MenuRequested+=OpenMenu;hud.NextStageRequested+=PlayNextStage;
            gameObject.AddComponent<SquashClash.Runtime.Visual.BossGesturePose>().Initialize(app,rally);
            rally.ModeChanged+=OnDrillRallyModeChanged;
            rally.RallyStarted+=OnFirstMatchRallyStarted;rally.PointEnded+=OnFirstMatchPointEnded;hud.PracticeRequested+=OpenOfferedPractice;
            // Device robustness: the layers cover the whole screen; what they show stays inside the safe area.
            safeArea=app.GetComponent<SafeAreaLayout>();
            if(safeArea!=null)
            {
                safeArea.Fit(menu,MenuTop,MenuBottom);safeArea.Fit(tutorial,MenuTop,MenuBottom);safeArea.Fit(credits,MenuTop,MenuBottom);safeArea.Fit(records,MenuTop,MenuBottom);safeArea.Fit(pause,float.NaN,0);
                safeArea.Fit(drills,MenuTop,MenuBottom);
                safeArea.Fit(drillEnd,MenuTop,MenuBottom);
                safeArea.Fit(difficulty,MenuTop,MenuBottom);
                safeArea.Fit(career,MenuTop,MenuBottom);
                safeArea.Fit(careerPoster.View,MenuTop,MenuBottom);
                safeArea.Fit(challenge,MenuTop,MenuBottom);
                safeArea.Fit(dailyLayer,MenuTop,MenuBottom);
                safeArea.Fit(settings,MenuTop,SettingsBottom);
                safeArea.Fit(matchSetup,MenuTop,MenuBottom);
                safeArea.Fit(intro.Content,IntroTop,IntroBottom);
                safeArea.Changed+=PlaceBuild;PlaceBuild();
            }
            Refresh();
            if(OpenAtBoot)OpenMenu();
        }
        // The poster takes the remaining height. Its illustration is decorative, leaving all hit targets below it.
        private void BuildMenu()
        {
            menu=new VisualElement{name="menu-layer"};menu.AddToClassList("sc-menu-layer");menu.AddToClassList("sc-menu-home");menu.AddToClassList("sc-wall");menu.style.display=DisplayStyle.None;root.Add(menu);
            BuildMenuTitan();
            var hero=Row(menu,"menu-hero","sc-menu-hero");
            CobrePoster.AddTo(hero,Loc.Get("menu.tagline"));
            var controls=Row(menu,"menu-controls","sc-menu-controls");
            play=Add(controls,"menu-play",Loc.Get("menu.play"),Play);play.AddToClassList("sc-button--primary");play.AddToClassList("sc-menu-play");
            CobrePoster.AddSymbol(play,CobrePoster.Play);
            // Start menu cleanup (spec 2026-12-20-start-menu-cleanup.md). Above the tin, what is in play: Jugar, then the four
            // ways to play as a 2×2 grid of plates. Below it, help and more as quiet text, then the switches.
            var modes=Row(controls,"menu-modes","sc-menu-modes");
            var modesTop=Row(modes,"menu-modes-top","sc-menu-pair");
            menuCareer=Add(modesTop,"menu-career",CareerLadder.Title,OpenCareer);
            menuCareer.AddToClassList("sc-menu-mode");menuCareer.AddToClassList("sc-menu-mode--left");
            CobrePoster.AddSymbol(menuCareer,CobrePoster.Peak);TouchTarget.Extend(menuCareer);
            menuDrill=Add(modesTop,"menu-drill",Loc.Get("menu.drills"),OpenDrills);
            menuDrill.AddToClassList("sc-menu-mode");
            CobrePoster.AddSymbol(menuDrill,CobrePoster.Target);TouchTarget.Extend(menuDrill);
            var modesBottom=Row(modes,"menu-modes-bottom","sc-menu-pair");
            menuDaily=Add(modesBottom,"menu-daily",Loc.Get("daily.title"),OpenDaily);
            menuDaily.AddToClassList("sc-menu-mode");menuDaily.AddToClassList("sc-menu-mode--left");
            CobrePoster.AddSymbol(menuDaily,CobrePoster.Calendar);TouchTarget.Extend(menuDaily);
            var player=Add(modesBottom,"menu-player",Loc.Get("menu.player"),OpenPlayer);
            player.AddToClassList("sc-menu-mode");
            playerSwatch=CobrePoster.AddSymbol(player,CobrePoster.Shirt);TouchTarget.Extend(player);
            modes.RegisterCallback<GeometryChangedEvent>(_=>FitModes(modes));
            controls.Add(Decor("menu-tin","sc-menu-tinline"));
            // Help: how to play, the guided practice and the records. The level is chosen in «Prepara el partido» (14 Dec);
            // Ajustes keeps an entry to its own screen for when that one is off.
            var links=Row(controls,"menu-links","sc-menu-links");
            TouchTarget.Extend(Add(links,"menu-howto",Loc.Get("menu.howTo"),OpenTutorial)).AddToClassList("sc-menu-link");
            menuGuided=Add(links,"menu-guided-rally","",OpenGuidedFromMenu);
            menuGuided.AddToClassList("sc-menu-link");TouchTarget.Extend(menuGuided);
            TouchTarget.Extend(Add(links,"menu-records",Loc.Get("menu.records"),OpenRecords)).AddToClassList("sc-menu-link");
            // More: «Aceptar reto» (paste a friend's code), Ajustes and the credits.
            var more=Row(controls,"menu-more","sc-menu-more");
            menuChallenge=Add(more,"menu-challenge",Loc.Get("menu.challenge"),OpenChallenge);
            menuChallenge.AddToClassList("sc-menu-link");TouchTarget.Extend(menuChallenge);
            menuSettings=Add(more,"menu-settings",Loc.Get("menu.settings"),OpenSettings);
            menuSettings.AddToClassList("sc-menu-link");TouchTarget.Extend(menuSettings);
            TouchTarget.Extend(Add(more,"menu-credits",Loc.Get("menu.credits"),OpenCredits)).AddToClassList("sc-menu-link");
            // Sound, music and the hand the drawn player holds the racket in (cosmetic): three switches in a row.
            var audio=Row(controls,"menu-audio","sc-menu-switches");
            menuSound=Add(audio,"menu-sound","",ToggleSound);menuSound.AddToClassList("sc-menu-switch");TouchTarget.Extend(menuSound);
            menuMusic=Add(audio,"menu-music","",ToggleMusic);menuMusic.AddToClassList("sc-menu-switch");TouchTarget.Extend(menuMusic);
            menuHand=Add(audio,"menu-hand","",ToggleHand);menuHand.AddToClassList("sc-menu-switch");menuHand.AddToClassList("sc-menu-switch--last");TouchTarget.Extend(menuHand);
            practice=Add(controls,"menu-practice","Práctica (dev)",ClosePractice);practice.AddToClassList("sc-menu-dev");
            if(ShowMenuVersion){build=Text("v"+app.Build.Label,"sc-menu-build");build.name="menu-build";menu.Add(build);}
        }
        // The four plates take a whole number of physical pixels, so Unity's snap to the pixel grid leaves them all the same
        // width (spec C2, ±0.5 u: one pixel is 0.57 u on the SE). The gap between the columns keeps its 6 u (the left plate's
        // margin in Hud.uss) and takes what is left, one to two pixels more, while the right plates end on Jugar's edge.
        private const float ModesGap=6;
        private static void FitModes(VisualElement modes)
        {
            float ppp=modes.scaledPixelsPerPoint,width=modes.contentRect.width;
            if(!(ppp>0)||!(width>ModesGap))return;
            // One pixel of slack: the grid's own width is already snapped and can be up to a pixel wider than the space it fills.
            float plate=Mathf.Max(0,Mathf.Floor(((width-ModesGap)*ppp-1)/2))/ppp;
            foreach(var row in modes.Children())
                foreach(var mode in row.Children())
                {
                    if(mode.style.flexBasis.value.value==plate&&mode.style.flexGrow.value==0)continue;
                    mode.style.flexGrow=0;mode.style.flexShrink=0;mode.style.flexBasis=new StyleLength(plate);
                }
        }
        // Credits (19 nov), owed before publishing: the font and its licence, as the font's own name table states them, and
        // where the sound comes from (Resources/Audio/PROVENANCE.md).
        private void BuildCredits()
        {
            credits=new VisualElement{name="credits-layer"};credits.AddToClassList("sc-menu-layer");credits.AddToClassList("sc-credits");credits.AddToClassList("sc-wall");credits.style.display=DisplayStyle.None;root.Add(credits);
            credits.Add(Decor("credits-outline","sc-menu-outline"));
            var title=Text(Loc.Get("menu.credits"),"sc-credits-title");title.name="credits-title";credits.Add(title);
            credits.Add(Decor("credits-rule","sc-menu-rule"));
            var body=Row(credits,"credits-body","sc-credits-body");
            body.Add(Text(Loc.Get("credits.typeface"),"sc-credits-section"));
            Named(body,"credits-display",Loc.Get("credits.display"),"sc-credits-lead");
            Named(body,"credits-display-copyright",Loc.Get("credits.displayCopyright"),"sc-credits-fine");
            Named(body,"credits-font",Loc.Get("credits.font"),"sc-credits-lead");
            Named(body,"credits-font-copyright",Loc.Get("credits.copyright"),"sc-credits-fine");
            Named(body,"credits-font-license",Loc.Get("credits.license"),"sc-credits-text");
            Named(body,"credits-license-included",Loc.Get("credits.licenseIncluded"),"sc-credits-fine");
            body.Add(Text(Loc.Get("credits.sound"),"sc-credits-section"));
            Named(body,"credits-audio",Loc.Get("credits.audio"),"sc-credits-text");
            AddStoreLinks(body, "credits", showDetails: true);
            var back=Add(credits,"credits-back",Loc.Get("common.back"),CloseCredits);back.AddToClassList("sc-button--primary");back.AddToClassList("sc-credits-back");
            credits.Add(Decor("credits-tin","sc-menu-tin"));
        }
        // The audio switches share the stored values used by the pause card.
        private void BuildSettings()
        {
            settings=new VisualElement{name="settings-layer"};settings.AddToClassList("sc-menu-layer");settings.AddToClassList("sc-credits");settings.AddToClassList("sc-wall");settings.style.display=DisplayStyle.None;root.Add(settings);
            settings.Add(Decor("settings-outline","sc-menu-outline"));
            var title=Text(Loc.Get("menu.settings"),"sc-credits-title");title.name="settings-title";settings.Add(title);
            settings.Add(Decor("settings-rule","sc-menu-rule"));
            var body=Row(settings,"settings-body","sc-credits-body");
            Named(body,"settings-switches-title",Loc.Get("settings.switches"),"sc-credits-section");
            var first=Row(body,"settings-switches-1","sc-menu-switches");
            settingsSound=Add(first,"settings-sound","",ToggleSound);settingsSound.AddToClassList("sc-menu-switch");settingsSound.AddToClassList("sc-settings-switch");
            settingsMusic=Add(first,"settings-music","",ToggleMusic);settingsMusic.AddToClassList("sc-menu-switch");settingsMusic.AddToClassList("sc-settings-switch");settingsMusic.AddToClassList("sc-menu-switch--last");
            var second=Row(body,"settings-switches-2","sc-menu-switches");
            settingsVibration=Add(second,"settings-vibration","",ToggleVibration);settingsVibration.AddToClassList("sc-menu-switch");settingsVibration.AddToClassList("sc-settings-switch");
            settingsHand=Add(second,"settings-hand","",ToggleHand);settingsHand.AddToClassList("sc-menu-switch");settingsHand.AddToClassList("sc-settings-switch");settingsHand.AddToClassList("sc-menu-switch--last");
            var third=Row(body,"settings-switches-3","sc-menu-switches");
            settingsCourt=Add(third,"settings-court","",ToggleCourt);
            settingsCourt.AddToClassList("sc-menu-switch");
            settingsCourt.AddToClassList("sc-settings-switch");
            settingsAssistedShot=Add(third,"settings-assisted-shot","",ToggleAssistedShot);
            settingsAssistedShot.AddToClassList("sc-menu-switch");
            settingsAssistedShot.AddToClassList("sc-settings-switch");
            settingsAssistedShot.AddToClassList("sc-menu-switch--last");
            // What the switch does, under its row, whatever its state (spec 2026-12-20-assisted-rhythm-guide.md §8).
            var assistedNote=Text(Loc.Get("settings.assistedNote"),"sc-credits-fine");assistedNote.name="settings-assisted-note";
            assistedNote.AddToClassList("sc-settings-assisted-note");body.Add(assistedNote);
            var fourth=Row(body,"settings-switches-4","sc-menu-switches");
            AddSettingsMatchSetup(fourth);
            settingsDifficulty=Add(fourth,"settings-difficulty","",OpenDifficulty);
            settingsDifficulty.AddToClassList("sc-menu-switch");
            settingsDifficulty.AddToClassList("sc-settings-switch");
            settingsDifficulty.AddToClassList("sc-menu-switch--last");
            Named(body,"settings-language-title",Loc.Get("settings.language"),"sc-credits-section");
            var row=Row(body,"settings-languages","sc-level-row");
            for(int i=0;i<languages.Length;i++)
            {
                var choice=LanguageSettings.Choices[i];
                languages[i]=Add(row,"settings-language-"+choice.ToString().ToLowerInvariant(),Loc.Get(LanguageSettings.LabelKey(choice)),()=>ChooseLanguage(choice));
                languages[i].AddToClassList("sc-level");languages[i].AddToClassList("sc-settings-language");
                if(i>0)languages[i].AddToClassList("sc-level--divided");else languages[i].AddToClassList("sc-settings-language--auto");
            }
            Named(body,"settings-language-note",Loc.Get("settings.language.note"),"sc-credits-fine");
            var footer = AddStoreLinks(body, "settings", showDetails: false);
            // The technical version lives here for the public build (the start menu shows it only in DEV); no Loc: it is the same in both languages.
            Named(footer,"settings-version","v"+app.Build.Label,"sc-credits-fine");
            var back=Add(settings,"settings-back",Loc.Get("common.back"),CloseSettings);back.AddToClassList("sc-button--primary");back.AddToClassList("sc-credits-back");
            settings.Add(Decor("settings-tin","sc-menu-tin"));
            // What the screen shows as chosen. In the Editor and batch the game starts in Spanish whatever is stored, so it shows Automático there.
            ChosenLanguage=AppBootstrap.EditorOrBatch?LanguageChoice.Automatic:LanguageSettings.FromStored(PlayerPrefs.GetInt(LanguageSettings.Key,0));
            ShowLanguage();
        }

        private VisualElement AddStoreLinks(VisualElement body, string screen, bool showDetails)
        {
            var links = Row(body, screen + "-store-links", "sc-store-links");
            var columns = Row(links, screen + "-store-link-columns", "sc-store-link-columns");
            Label notice = null;
            IVisualElementScheduledItem hideNotice = null;
            if (showDetails)
            {
                notice = Text(Loc.Get("store.openingInSafari"), "sc-store-link-notice");
                notice.name = screen + "-link-notice";
                notice.style.visibility = Visibility.Hidden;
                hideNotice = notice.schedule.Execute(() => notice.style.visibility = Visibility.Hidden);
                hideNotice.Pause();
            }

            void OpenUrl(string url)
            {
                if (!StoreLinks.TryOpen(url) || notice == null) return;
                notice.style.visibility = Visibility.Visible;
                hideNotice.ExecuteLater(3000);
            }

            VisualElement AddLink(string key, System.Func<string> url)
            {
                string name = screen + "-" + key;
                var column = Row(columns, name + "-column", "sc-store-link-column");
                Add(column, name, Loc.Get("store." + key), () => OpenUrl(url())).AddToClassList("sc-store-link");
                if (showDetails) Named(column, name + "-url", url(), "sc-store-link-url");
                return column;
            }

            var privacy = AddLink("privacy", () => StoreLinks.PrivacyUrl);
            privacy.AddToClassList("sc-store-link-column--first");
            var support = AddLink("support", () => StoreLinks.SupportUrl);
            if (!showDetails)
            {
                support.AddToClassList("sc-store-link-column--first");
                var column = Row(columns, "settings-feedback-column", "sc-store-link-column");
                var feedback = new Button(StoreLinks.OpenFeedbackDraft)
                {
                    name = "settings-feedback",
                    text = Loc.Get("settings.feedback")
                };
                feedback.AddToClassList("sc-button");
                feedback.AddToClassList("sc-store-link");
                column.Add(feedback);
            }
            var footer = Row(links, screen + "-store-footer", "sc-store-link-footer");
            if (notice != null) footer.Add(notice);
            return footer;
        }

        private static void RelabelStoreLinks(VisualElement layer, string screen)
        {
            layer.Q<Label>(screen + "-privacy-url").text = StoreLinks.PrivacyUrl;
            layer.Q<Label>(screen + "-support-url").text = StoreLinks.SupportUrl;
        }

        public void OpenSettings()
        {
            if(app==null||Screen!=FirstRunScreen.Menu)return;
            ShowSound();ShowCourt();ShowMatchSetupSwitch();ShowLanguage();Screen=FirstRunScreen.Settings;app.UserEvents?.Menu("settings","open");Refresh();
        }
        public void CloseSettings()
        {
            if(Screen!=FirstRunScreen.Settings)return;
            Screen=FirstRunScreen.Menu;app.UserEvents?.Menu("menu","open");Refresh();
        }
        // «Vibración»: the player's switch on top of feedback.haptics (Haptics.PlayerOn); it never writes the preset.
        // «Cancha»: each tap picks the next court reached so far (CourtThemes.Next). Saved at once; the court itself changes only when the next
        // match or drill starts, never under a match in progress.
        public void ToggleCourt()
        {
            if(app==null)return;
            var next=CourtThemes.Next(CourtChoice.Current,CareerProgress.Load());
            CourtChoice.Set(next);ShowCourt();
            app.UserEvents?.Menu("settings","court-"+CourtThemes.Key(next));
        }
        private void ShowCourt(){if(settingsCourt!=null)settingsCourt.text=Loc.Format("settings.court",CourtThemes.DisplayName(CourtChoice.Current));}
        public void ToggleVibration(){Haptics.PlayerOn=!Haptics.PlayerOn;ShowSound();}
        private void ToggleAssistedShot(){AssistedShot.Enabled=!AssistedShot.Enabled;ShowSound();}
        // Saved at once, and applied at once: everything already on screen is relabeled in the new language (Loc.TryTranslate), the texts
        // built from a template are built again, and every other screen builds its texts when it opens.
        public void ChooseLanguage(LanguageChoice choice)
        {
            if(app==null)return;
            ChosenLanguage=choice;PlayerPrefs.SetInt(LanguageSettings.Key,(int)choice);PlayerPrefs.Save();
            var before=Loc.Current;
            Loc.Current=LanguageSettings.OnChoose(choice,Application.systemLanguage.ToString(),AppBootstrap.EditorOrBatch);
            if(Loc.Current!=before)Relabel(before);
            ShowLanguage();
        }
        private void Relabel(Language before)
        {
            foreach(var text in root.Query<TextElement>().ToList())
            {
                if(text.GetFirstAncestorOfType<TextField>()!=null)continue;
                if(Loc.TryTranslate(text.text,before,Loc.Current,out var translated))text.text=translated;
            }
            // Two English texts belong to two entries each ("Next": tutorial.next and hud.next; "Resume": pause.continue and hud.resume), so
            // TryTranslate leaves them alone: the two built once are set again by name. The other two are set each time they show.
            Retext("pause-continue","pause.continue");Retext("rally-next","hud.next");
            RelabelStoreLinks(credits, "credits");
            picker.Relabel();titanScreen.Relabel();titanEditor.Relabel();titanWardrobe.Relabel();
            SelectLevel(Level);ShowSound();ShowCourt();ShowMatchSetupSwitch();shownKey=-1;Refresh();
        }
        private void Retext(string name,string key){var element=root.Q<TextElement>(name);if(element!=null)element.text=Loc.Get(key);}
        private void ShowLanguage()
        {
            for(int i=0;i<languages.Length;i++)if(languages[i]!=null)languages[i].EnableInClassList("sc-level--selected",LanguageSettings.Choices[i]==ChosenLanguage);
        }
        // Difficulty (7 Dec, SP-53): the rival's level. Since 14 Dec it is chosen in «Prepara el partido» and this screen is reached from Ajustes
        // (the only way in when the setup is off). Tapping a level marks and saves it; the screen stays open until Volver, which goes back to Ajustes.
        private void BuildDifficulty()
        {
            difficulty=new VisualElement{name="difficulty-layer"};difficulty.AddToClassList("sc-menu-layer");difficulty.AddToClassList("sc-credits");difficulty.AddToClassList("sc-wall");difficulty.style.display=DisplayStyle.None;root.Add(difficulty);
            difficulty.Add(Decor("difficulty-outline","sc-menu-outline"));
            var title=Text(Loc.Get("menu.difficulty"),"sc-credits-title");title.name="difficulty-title";difficulty.Add(title);
            difficulty.Add(Decor("difficulty-rule","sc-menu-rule"));
            var body=Row(difficulty,"difficulty-body","sc-credits-body");
            Named(body,"difficulty-lead",Loc.Get("difficulty.lead"),"sc-credits-lead");
            var row=Row(body,"difficulty-levels","sc-level-row");
            for(int i=0;i<levels.Length;i++)
            {
                var level=(AiLevel)i;levels[i]=Add(row,"difficulty-level-"+LevelNames[i],CareerLadder.LevelName(level),()=>SelectLevel(level));levels[i].AddToClassList("sc-level");TouchTarget.Extend(levels[i]);
                if(i>0)levels[i].AddToClassList("sc-level--divided");
            }
            var back=Add(difficulty,"difficulty-back",Loc.Get("common.back"),CloseDifficulty);back.AddToClassList("sc-button--primary");back.AddToClassList("sc-credits-back");
            difficulty.Add(Decor("difficulty-tin","sc-menu-tin"));
        }
        public void OpenDifficulty()
        {
            if(app==null||Screen!=FirstRunScreen.Settings)return;
            Screen=FirstRunScreen.Difficulty;app.UserEvents?.Menu("difficulty","open");Refresh();
        }
        public void CloseDifficulty()
        {
            if(Screen!=FirstRunScreen.Difficulty)return;
            Screen=FirstRunScreen.Settings;app.UserEvents?.Menu("settings","open");Refresh();
        }
        // «Camino a Los Ángeles» (spec 2026-12-11; sixteen stages and the scrolling list, spec 2026-12-21-camino-los-angeles-expansion): one plate per
        // stage, with a poster before each boss and mini-boss. Title, guide, meter and foot stay; the chapters and their plates scroll.
        private void BuildCareer()
        {
            career=new VisualElement{name="career-layer"};career.AddToClassList("sc-menu-layer");career.AddToClassList("sc-credits");career.AddToClassList("sc-wall");career.style.display=DisplayStyle.None;root.Add(career);
            career.Add(Decor("career-outline","sc-menu-outline"));
            var title=Text(CareerLadder.Title,"sc-credits-title");title.name="career-title";career.Add(title);
            career.Add(Decor("career-rule","sc-menu-rule"));
            var body=Row(career,"career-body","sc-credits-body");
            careerLead=Text("","sc-credits-lead");careerLead.name="career-lead";body.Add(careerLead);
            careerPoster = new CareerPresentation();
            root.Add(careerPoster.View);
            var meter=Row(body,"career-meter","sc-career-meter");
            var marks=Row(meter,"career-marks","sc-career-marks");
            careerMarks=new VisualElement[CareerLadder.Stages.Count];
            for(int c=0;c<CareerLadder.Chapters;c++)
            {
                var group=Row(marks,"career-marks-"+(c+1),"sc-career-mark-group");
                group.EnableInClassList("sc-career-mark-group--last",c==CareerLadder.Chapters-1);
                for(int i=c*CareerLadder.StagesPerChapter;i<(c+1)*CareerLadder.StagesPerChapter;i++)
                {
                    careerMarks[i]=Decor("career-mark-"+(i+1),"sc-career-mark");
                    careerMarks[i].EnableInClassList("sc-career-mark--last",i==(c+1)*CareerLadder.StagesPerChapter-1);
                    group.Add(careerMarks[i]);
                }
            }
            var progressStar=Decor("career-progress-star","sc-career-progress-star");
            progressStar.generateVisualContent+=CareerArt.ProgressStar;
            meter.Add(progressStar);
            careerProgress=Text("","sc-career-progress");careerProgress.name="career-progress";meter.Add(careerProgress);
            careerScroll=new ScrollView(ScrollViewMode.Vertical){name="career-scroll"};
            careerScroll.AddToClassList("sc-career-scroll");
            careerScroll.horizontalScrollerVisibility=ScrollerVisibility.Hidden;
            careerScroll.verticalScrollerVisibility=ScrollerVisibility.Hidden;
            careerScroll.touchScrollBehavior=ScrollView.TouchScrollBehavior.Clamped;
            body.Add(careerScroll);
            // Until the player touches the list, each new layout keeps the stage to play in view (the plates settle a frame after they are filled).
            careerScroll.RegisterCallback<GeometryChangedEvent>(_=>FocusCareer());
            careerScroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_=>FocusCareer());
            careerScroll.RegisterCallback<PointerDownEvent>(e=>{careerFocusPending=false;careerPressAt=e.position;careerPressed=true;careerDragged=false;},TrickleDown.TrickleDown);
            careerScroll.RegisterCallback<PointerUpEvent>(_=>careerPressed=false,TrickleDown.TrickleDown);
            careerScroll.RegisterCallback<PointerCancelEvent>(_=>careerPressed=careerDragged=false,TrickleDown.TrickleDown);
            careerScroll.RegisterCallback<WheelEvent>(_=>careerFocusPending=false,TrickleDown.TrickleDown);
            var list=Row(careerScroll,"career-stages","sc-career-stages");
            careerStages=new Button[CareerLadder.Stages.Count];careerScouts=new Label[careerStages.Length];
            for(int i=0;i<careerStages.Length;i++)
            {
                int index=i;
                var stage = CareerLadder.Stages[i];
                if (i == 0 || CareerLadder.Stages[i - 1].IsBoss)
                {
                    int slot = stage.Chapter - 1;
                    var band = chapterBands[slot] = Row(list, "career-chapter-" + stage.Chapter, "sc-career-band");
                    var heading = chapterTitles[slot] = Text("", "sc-career-region");
                    heading.style.color = CareerArt.Accent(stage.Chapter);
                    band.Add(heading);
                    var venue = chapterVenues[slot] = Text("", "sc-career-venue");
                    band.Add(venue);
                    var count = chapterCounts[slot] = Text("", "sc-career-count");
                    count.name = "career-chapter-" + stage.Chapter + "-count";
                    band.Add(count);
                }
                careerStages[i]=Add(list,"career-stage-"+(i+1),"",()=>{if(!careerDragged)PlayStage(index);});
                // The plate holds the pointer from the press on, so its moves and its lift reach only the plate: they are watched here, after the
                // button's own callbacks (the click is read on the lift, before the drag is forgotten).
                careerStages[i].RegisterCallback<PointerMoveEvent>(e=>{if(careerPressed&&((Vector2)e.position-careerPressAt).sqrMagnitude>CareerDragSlop*CareerDragSlop)careerDragged=true;});
                careerStages[i].RegisterCallback<PointerUpEvent>(_=>careerPressed=careerDragged=false);careerStages[i].AddToClassList("sc-career-stage");
                var plate = careerStages[i];
                plate.EnableInClassList("sc-career-boss", stage.IsBoss);
                plate.EnableInClassList("sc-career-miniboss", stage.IsMiniBoss);
                var stamp = Decor("career-stamp-" + stage.Number, "sc-career-stamp");
                stamp.generateVisualContent += ctx => CareerArt.Stamp(ctx, stage, plate.ClassListContains("sc-career-stage--won"));
                plate.Add(stamp);
                // The rival line, a third line inside the plate; it ignores picking, so a touch on it is a touch on the plate.
                careerScouts[i]=Text("","sc-career-scout");careerScouts[i].name="career-stage-"+(i+1)+"-scout";careerStages[i].Add(careerScouts[i]);
            }
            // The foot (13 dic): «Volver» and «Empezar de nuevo» side by side, so the stages keep their room on the SE. «Empezar de nuevo» asks
            // in this same screen: the question and «Sí, empezar de nuevo» / «Cancelar» take the row's place until one is tapped (no native dialog).
            var foot=Row(career,"career-foot","sc-career-foot");
            careerAsk=Text(CareerLadder.RestartConfirmText,"sc-career-ask");careerAsk.name="career-restart-confirm";foot.Add(careerAsk);
            var footRow=Row(foot,"career-foot-row","sc-career-foot-row");
            careerBack=Add(footRow,"career-back",Loc.Get("common.back"),CloseCareer);careerBack.AddToClassList("sc-button--primary");careerBack.AddToClassList("sc-credits-back");TouchTarget.Extend(careerBack);
            careerRestart=Add(footRow,"career-restart",CareerLadder.RestartText,()=>SetCareerAsking(true));careerRestart.AddToClassList("sc-credits-back");careerRestart.AddToClassList("sc-career-restart");TouchTarget.Extend(careerRestart);
            careerRestartYes=Add(footRow,"career-restart-yes",CareerLadder.RestartYesText,RestartCareer);careerRestartYes.AddToClassList("sc-credits-back");careerRestartYes.AddToClassList("sc-career-restart");careerRestartYes.AddToClassList("sc-career-restart--first");careerRestartYes.AddToClassList("sc-button--primary");TouchTarget.Extend(careerRestartYes);
            careerRestartNo=Add(footRow,"career-restart-no",CareerLadder.RestartNoText,()=>SetCareerAsking(false));careerRestartNo.AddToClassList("sc-credits-back");careerRestartNo.AddToClassList("sc-career-restart");TouchTarget.Extend(careerRestartNo);
            career.Add(Decor("career-tin","sc-menu-tin"));
        }
        // won: the saved ladder has a stage won (the only time «Empezar de nuevo» shows). asking: the question is up instead of «Volver» and it.
        private void SetCareerAsking(bool asking){careerAsking=asking;ShowCareerFoot(CareerProgress.Load());}
        private bool careerAsking;
        private void ShowCareerFoot(CareerLadder ladder)
        {
            bool anyWon=ladder.Won>0,ask=careerAsking&&anyWon;
            // The rival line gives its room to the question: while it is up the line is hidden and its plate is as tall as the others.
            int scouted=ask?-1:ladder.NextStage;
            for(int i=0;i<careerStages.Length;i++)
            {
                careerScouts[i].style.display=i==scouted?DisplayStyle.Flex:DisplayStyle.None;
                careerStages[i].EnableInClassList("sc-career-stage--scout",i==scouted);
            }
            careerAsk.style.display=ask?DisplayStyle.Flex:DisplayStyle.None;
            careerBack.style.display=ask?DisplayStyle.None:DisplayStyle.Flex;
            careerRestart.style.display=anyWon&&!ask?DisplayStyle.Flex:DisplayStyle.None;
            careerRestartYes.style.display=careerRestartNo.style.display=ask?DisplayStyle.Flex:DisplayStyle.None;
        }
        // «Sí, empezar de nuevo»: the ladder goes back to stage 1 and is saved; the records are not touched.
        private void RestartCareer()
        {
            var ladder=CareerProgress.Load();ladder.Restart();CareerProgress.Save(ladder);
            careerAsking=false;ShowCareer();
        }
        // Read from the device every time it opens, so it always shows what is saved.
        private void ShowCareer()
        {
            var ladder=CareerProgress.Load();
            careerLead.text=ladder.Lead;ShowCareerFoot(ladder);
            careerProgress.text=ladder.Won+"/"+CareerLadder.Stages.Count;
            for(int i=0;i<careerStages.Length;i++)
            {
                var stage = CareerLadder.Stages[i];
                if (i == 0 || CareerLadder.Stages[i - 1].IsBoss)
                {
                    int slot = stage.Chapter - 1;
                    chapterTitles[slot].text = CareerLadder.ChapterNumeral(stage.Chapter) + "   " + stage.ChapterName;
                    chapterVenues[slot].text = CourtThemes.DisplayName(stage.Court);
                    int first = slot * CareerLadder.StagesPerChapter;
                    chapterCounts[slot].text = Mathf.Clamp(ladder.Won - first, 0, CareerLadder.StagesPerChapter) + "/" + CareerLadder.StagesPerChapter;
                }
                bool won = i < ladder.Won, next = i == ladder.NextStage;
                careerMarks[i].EnableInClassList("sc-career-mark--won", won);
                careerMarks[i].EnableInClassList("sc-career-mark--next", next);
                careerMarks[i].style.backgroundColor = won ? (StyleColor)CareerArt.Accent(stage.Chapter) : new StyleColor(StyleKeyword.Null);
                var state=ladder.State(i);var row=careerStages[i];
                row.text=ladder.RowText(i);row.SetEnabled(state!=CareerStageState.Locked);
                row.EnableInClassList("sc-career-stage--won",state==CareerStageState.Won);
                row.EnableInClassList("sc-career-stage--next",i==ladder.NextStage);
                row.Q("career-stamp-" + stage.Number).MarkDirtyRepaint();
                careerScouts[i].text=stage.Scout;
            }
            careerPressed=careerDragged=false;careerFocusPending=true;FocusCareer();
        }
        // The chapter of the stage to play (the final's, once all is won) at the top of the list, as far as the list scrolls: its heading, the plate
        // and its rival line are then whole in view on every phone. Waits for a layout with sizes.
        private void FocusCareer()
        {
            if(!careerFocusPending||careerScroll==null)return;
            var list=careerScroll.contentContainer;float window=careerScroll.contentViewport.layout.height;
            if(float.IsNaN(window)||window<=0||float.IsNaN(list.layout.height)||list.layout.height<=0)return;
            var ladder=CareerProgress.Load();
            int focus=ladder.Complete?CareerLadder.Stages.Count-1:ladder.NextStage;
            var band=chapterBands[CareerLadder.Stages[focus].Chapter-1];
            float top=band.ChangeCoordinatesTo(list,Vector2.zero).y;
            float most=Mathf.Max(0,list.layout.height-window);
            careerScroll.scrollOffset=new Vector2(0,Mathf.Clamp(top,0,most));
        }
        public void OpenCareer()
        {
            if(app==null||Screen!=FirstRunScreen.Menu||!rally.CanStart)return;
            careerAsking=false;ShowCareer();Screen=FirstRunScreen.Career;app.UserEvents?.Menu("career","open");Refresh();
        }
        public void CloseCareer()
        {
            if(Screen!=FirstRunScreen.Career)return;
            careerFocusPending=false;
            Screen=FirstRunScreen.Menu;app.UserEvents?.Menu("menu","open");Refresh();
        }
        // A stage's match: its rival's level and style, through the same start as Jugar. The first one goes through the tutorial like Jugar.
        public void PlayStage(int index)
        {
            if(app==null||Screen!=FirstRunScreen.Career||!rally.CanStart||!CareerProgress.Load().IsUnlocked(index))return;
            if(TryOpenGuided(GuidedDestination.Stage,index))return;
            StartMatch(false,index);
        }
        // Called once by the result card of a finished match (RallyHud): counted is the card's own rule for records (a menu match never
        // played by the autopilot). A stage match writes its result and returns the card's line; any other match returns "".
        // CareerNextStageReady: that same result also leaves the stage after it open, so the card offers «Siguiente etapa».
        internal bool CareerNextStageReady {get;private set;}
        internal string CareerResult(bool humanWon,bool counted)
        {
            CareerNextStageReady=false;
            if(app==null||careerStage<0||!counted)return "";
            var stage=CareerLadder.Stages[careerStage];
            if(rally.Level!=stage.Level||rally.Style!=stage.Style)return "";
            var ladder=CareerProgress.Load();
            var outcome=ladder.Record(careerStage,humanWon);
            if(outcome==CareerOutcome.StageWon||outcome==CareerOutcome.Champion)CareerProgress.Save(ladder);
            app.UserEvents?.Menu("career","stage-"+(careerStage+1)+"-"+outcome.ToString().ToLowerInvariant());
            CareerNextStageReady=humanWon&&ladder.HasOpenStageAfter(careerStage);
            if (stage.BestOfThree && (outcome == CareerOutcome.Champion || outcome == CareerOutcome.WonAgain))
            {
                Screen = FirstRunScreen.CareerPoster;
                careerPoster.Show(stage, true, () => { Screen = FirstRunScreen.None; Refresh(); });
                Refresh();
            }
            return CareerLadder.ResultLine(careerStage,outcome);
        }
        // «Siguiente etapa» on the result card: the stage after the one just played, started at once through the same StartMatch as the list
        // (its level and style, the overrides put back). Only while the card's own CareerResult said it is open.
        public void PlayNextStage()
        {
            if(app==null||careerStage<0||!CareerNextStageReady||!rally.CanStart)return;
            int next=careerStage+1;
            if(!CareerProgress.Load().IsUnlocked(next)||next>=CareerLadder.Stages.Count)return;
            CareerNextStageReady=false;
            app.UserEvents?.Menu("career","career-next-stage-"+(next+1));
            StartMatch(false,next);
        }
        // «Reto entre compañeros»: a field for the friend's code (or the whole message it came in), «Jugar el reto» and «Volver».
        // A wrong code says so under the field and keeps the panel open; a good one starts the match at once, with that rival.
        private void BuildChallenge()
        {
            challenge=new VisualElement{name="challenge-layer"};challenge.AddToClassList("sc-menu-layer");challenge.AddToClassList("sc-credits");challenge.AddToClassList("sc-wall");challenge.style.display=DisplayStyle.None;root.Add(challenge);
            challenge.Add(Decor("challenge-outline","sc-menu-outline"));
            var title=Text(Loc.Get("challenge.title"),"sc-credits-title");title.name="challenge-title";challenge.Add(title);
            challenge.Add(Decor("challenge-rule","sc-menu-rule"));
            var body=Row(challenge,"challenge-body","sc-credits-body");
            Named(body,"challenge-lead",Loc.Get("challenge.lead"),"sc-credits-lead");
            challengeInput=new TextField{name="challenge-input",maxLength=500};challengeInput.AddToClassList("sc-challenge-input");body.Add(challengeInput);
            challengeInput.RegisterValueChangedCallback(_=>challengeError.style.display=DisplayStyle.None);
            challengeError=Text("","sc-drills-error");challengeError.name="challenge-error";challengeError.style.display=DisplayStyle.None;body.Add(challengeError);
            var start=Add(challenge,"challenge-play",Loc.Get("challenge.play"),AcceptChallenge);start.AddToClassList("sc-button--primary");start.AddToClassList("sc-drills-action");
            Add(challenge,"challenge-back",Loc.Get("common.back"),CloseChallenge).AddToClassList("sc-drills-action");
            challenge.Add(Decor("challenge-tin","sc-menu-tin"));
        }
        public void OpenChallenge()
        {
            if(app==null||Screen!=FirstRunScreen.Menu||!rally.CanStart)return;
            challengeInput.SetValueWithoutNotify("");challengeError.style.display=DisplayStyle.None;
            Screen=FirstRunScreen.Challenge;app.UserEvents?.Menu("challenge","open");Refresh();
        }
        public void CloseChallenge()
        {
            if(Screen!=FirstRunScreen.Challenge)return;
            Screen=FirstRunScreen.Menu;app.UserEvents?.Menu("menu","open");Refresh();
        }
        // The panel's text, also for tests. Like a stage, the first match goes through the tutorial.
        public void AcceptChallenge(string typed)
        {
            if(Screen!=FirstRunScreen.Challenge)return;
            challengeInput.SetValueWithoutNotify(typed??"");AcceptChallenge();
        }
        private void AcceptChallenge()
        {
            if(app==null||Screen!=FirstRunScreen.Challenge||!rally.CanStart)return;
            string typed=challengeInput.value;
            if(string.IsNullOrWhiteSpace(typed)){ShowChallengeError("challenge.empty");return;}
            if(!ChallengeCode.TryDecode(typed,out var code)){ShowChallengeError("challenge.invalid");app.UserEvents?.Menu("challenge","invalid");return;}
            if(TryOpenGuided(GuidedDestination.Challenge,challengeCode:code))return;
            StartMatch(false,-1,code);
        }
        private void ShowChallengeError(string key){challengeError.text=Loc.Get(key);challengeError.style.display=DisplayStyle.Flex;}
        // Called by the result card (RallyHud.Challenge.cs). The text «Retar a un amigo» sends: only for a counted menu match, with the rival
        // and the match number it was played with, so a rematch shares the same challenge. Null when there is nothing to share.
        internal string ChallengeToShare(bool counted,int human,int rival)
        {
            // The challenge code reproduces only a standard game without daily or boss modifiers.
            if(app==null||!counted||matchNumber<0||!rally.Active||DailyPlaying.HasValue||rally.Stage?.IsBossMatch==true||
                rally.Match?.IsStandardGame!=true)return null;
            return ChallengeCode.TryCreate(rally.Level,rally.Style,human,rival,matchNumber,out var code)?code.ShareText:null;
        }
        // On a match started from a friend's code: both scores and who won the challenge. "" on any other match.
        internal string ChallengeLine(bool counted,int human,int rival)
            =>TryComparedChallenge(counted,out var played)?played.ResultLine(human,rival):"";
        // The friend's challenge this card compares against, if it compares one: «Devolver el reto» shows exactly when the line does.
        private bool TryComparedChallenge(bool counted,out ChallengeCode played)
        {
            played=default;
            if(app==null||!counted||!challengePlaying.HasValue)return false;
            played=challengePlaying.Value;
            return rally.Level==played.Level&&rally.Style==played.Style;
        }
        // «Devolver el reto» (spec 2026-12-15-devolver-reto). Showing the button takes nothing; its first tap on a card calls
        // ReserveChallengeReturn, which takes the new match number from this install's counter whatever happens to the send, and gives the text.
        internal bool CanReturnChallenge(bool counted,int human,int rival)
            =>TryComparedChallenge(counted,out _)&&matchNumber>=0
                &&ChallengeCode.TryCreate(rally.Level,rally.Style,human,rival,ChallengeCode.NoMatchNumber,out _);
        internal string ReserveChallengeReturn(bool counted,int human,int rival)
        {
            if(!TryComparedChallenge(counted,out var received)||matchNumber<0)return null;
            var seed=ChallengeCode.ReturnSeed(PlayerPrefs.GetInt(RivalMatchesKey,0),matchNumber);
            if(!ChallengeCode.TryCreate(rally.Level,rally.Style,human,rival,seed.MatchNumber,out var returned))return null;
            PlayerPrefs.SetInt(RivalMatchesKey,seed.NextCounter);PlayerPrefs.Save();
            return received.ReturnText(returned);
        }
        // A stage or a friend's challenge set rally.Level to its own level; once that match ends, the court goes back to the level the
        // player chose, so a later DEV «Partido» (which starts at rally.Level) does not inherit it (review of #190, item 6).
        private void EndFixedLevelMatch()
        {
            if((careerStage>=0||challengePlaying.HasValue||DailyPlaying.HasValue)&&rally!=null)rally.Level=Level;
            careerStage=-1;challengePlaying=null;DailyPlaying=null;
        }
        // Personal records (20 nov): "Tus récords", a plain list of the player's own bests (PersonalRecords), one tap from the menu.
        private Label recordRally,recordStreak,recordWins,recordMargin,recordFastest;
        // Game Center: the records screen's entry to the system achievements screen, beside «Volver». Shown only while signed in, so
        // never in the Editor, the tests or an install build (GameCenterService).
        private Button recordAchievements;
        private Label recordPointStreak,recordDrills;
        private void BuildRecords()
        {
            records=new VisualElement{name="records-layer"};records.AddToClassList("sc-menu-layer");records.AddToClassList("sc-credits");records.AddToClassList("sc-wall");records.style.display=DisplayStyle.None;root.Add(records);
            records.Add(Decor("records-outline","sc-menu-outline"));
            var title=Text(Loc.Get("records.title"),"sc-credits-title");title.name="records-title";records.Add(title);
            records.Add(Decor("records-rule","sc-menu-rule"));
            var body=Row(records,"records-body","sc-credits-body");
            recordRally=Stat(body,"records-rally",Loc.Get("records.longestRally"));recordStreak=Stat(body,"records-streak",Loc.Get("records.winStreak"));
            recordPointStreak=Stat(body,"records-point-streak",Loc.Get("records.pointStreak"));
            recordWins=Stat(body,"records-wins",Loc.Get("records.winsByLevel"));recordMargin=Stat(body,"records-margin",Loc.Get("records.biggestMargin"));
            recordFastest=Stat(body,"records-fastest",Loc.Get("records.fastestWin"));
            recordDrills=Stat(body,"records-drills",Loc.Get("menu.drills"));
            // «Volver» and «Logros» side by side, as in the Camino's foot, so the records keep their room on the SE when «Logros» shows.
            var foot=Row(records,"records-foot","sc-career-foot-row");
            var back=Add(foot,"records-back",Loc.Get("common.back"),CloseRecords);back.AddToClassList("sc-button--primary");back.AddToClassList("sc-credits-back");
            recordAchievements=Add(foot,"records-achievements",Loc.Get("records.achievements"),GameCenterService.ShowAchievements);
            recordAchievements.AddToClassList("sc-credits-back");recordAchievements.AddToClassList("sc-career-restart");
            recordAchievements.style.display=DisplayStyle.None;
            records.Add(Decor("records-tin","sc-menu-tin"));
        }
        private void BuildDrills()
        {
            drills=new VisualElement {name="drills-layer"};
            drills.AddToClassList("sc-menu-layer");
            drills.AddToClassList("sc-credits");
            drills.AddToClassList("sc-wall");
            drills.style.display=DisplayStyle.None;
            root.Add(drills);
            drills.Add(Decor("drills-outline","sc-menu-outline"));
            var title=Text(Loc.Get("menu.drills"),"sc-credits-title");
            title.name="drills-title";
            title.AddToClassList("sc-drills-title");
            drills.Add(title);
            drills.Add(Decor("drills-rule","sc-menu-rule"));
            drills.Add(Text(Loc.Get("drills.lead"),"sc-credits-lead"));
            var items=Row(drills,"drills-items","sc-level-row");
            items.AddToClassList("sc-drills-items");
            drillItems=new Button[ShotDrills.All.Count];
            for(int i=0;i<drillItems.Length;i++)
            {
                int index=i;
                var drill=ShotDrills.All[i];
                var item=Add(items,"drills-item-"+drill.Id,drill.Name,()=>SelectDrill(index));
                item.AddToClassList("sc-level");TouchTarget.Extend(item);
                if(i>0)item.AddToClassList("sc-level--divided");
                drillItems[i]=item;
            }
            drillDetail=Text("","sc-credits-text");
            drillDetail.name="drills-detail";
            drills.Add(drillDetail);
            drillError=Text(Loc.Get("drills.error"),"sc-drills-error");
            drillError.name="drills-error";
            drills.Add(drillError);
            var start=Add(drills,"drills-start",Loc.Get("drills.start"),StartDrill);
            start.AddToClassList("sc-button--primary");
            start.AddToClassList("sc-drills-action");
            Add(drills,"drills-academy",Loc.Get("academy.title"),OpenAcademy).AddToClassList("sc-drills-action");
            Add(drills,"drills-back",Loc.Get("common.back"),CloseDrills).AddToClassList("sc-drills-action");
            drills.Add(Decor("drills-tin","sc-menu-tin"));
            BuildAcademy();

            drillBar=Row(header,"drill-bar","sc-drill-bar");
            drillBar.style.display=DisplayStyle.None;
            drillBarName=Text("","sc-drill-bar-name");
            drillBarName.name="drill-bar-name";
            drillBar.Add(drillBarName);
            drillBarCount=Text("","sc-drill-bar-count");
            drillBarCount.name="drill-bar-count";
            drillBarCount.style.display=DisplayStyle.None;
            drillBar.Add(drillBarCount);
            TouchTarget.Extend(Add(drillBar,"drill-exit",Loc.Get("drills.exit"),LeaveDrill),true).AddToClassList("sc-drill-exit");

            drillEnd=new VisualElement {name="drill-end-layer"};
            drillEnd.AddToClassList("sc-pause-layer");
            drillEnd.style.display=DisplayStyle.None;
            root.Add(drillEnd);
            var card=Row(drillEnd,"drill-end-card","sc-result-card");
            card.AddToClassList("sc-wall");
            Named(card,"drill-end-kicker",Loc.Get("drills.done"),"sc-result-kicker");
            drillEndTitle=Text("","sc-result-title");
            drillEndTitle.name="drill-end-title";
            card.Add(drillEndTitle);
            drillEndText=Text("","sc-result-note");
            drillEndText.name="drill-end-text";
            card.Add(drillEndText);
            drillEndRecord=Text("","sc-result-record");
            drillEndRecord.name="drill-end-record";
            card.Add(drillEndRecord);
            BuildDrillTitan(card);
            drillEndSummary=new VisualElement {name="drill-end-summary"};
            drillEndSummary.AddToClassList("sc-drill-summary");
            card.Add(drillEndSummary);
            var repeat=drillEndRepeat=Add(card,"drill-end-repeat",Loc.Get("drills.repeat"),StartDrill);
            repeat.AddToClassList("sc-button--primary");
            repeat.AddToClassList("sc-drills-action");
            drillEndChoose=Add(card,"drill-end-choose",Loc.Get("drills.choose"),OpenDrills);
            drillEndChoose.AddToClassList("sc-drills-action");
            // Only on the end card of a serve drill opened from the first match's result, «Volver a jugar» leads and shares one row with
            // Repetir, so the linked card adds no fourth stacked button on the SE. The row is built here but stays out of the card until
            // then (PlaceDrillEndActions); any other end card keeps main's tree, Repetir a direct child of the card.
            drillEndPair=new VisualElement {name="drill-end-pair"};
            drillEndPair.AddToClassList("sc-drill-end-pair");
            drillEndPlay=Add(drillEndPair,"drill-end-play",Loc.Get("drills.playAgain"),PlayAgainFromDrill);
            drillEndPlay.AddToClassList("sc-button--primary");
            drillEndPlay.AddToClassList("sc-drills-action");
            Add(card,"drill-end-menu",Loc.Get("drills.toMenu"),OpenMenu).AddToClassList("sc-drills-action");
        }
        private static Label Stat(VisualElement body,string name,string caption)
        {
            body.Add(Text(caption,"sc-credits-section"));
            var value=Text("—","sc-records-value");value.name=name+"-value";body.Add(value);return value;
        }
        private void ShowRecords()
        {
            int rallyBest=PersonalRecords.LongestRally,streakBest=PersonalRecords.BestStreak,margin=PersonalRecords.BestMargin;float fastest=PersonalRecords.FastestWin;
            recordRally.text=rallyBest>0?RallyHud.StrokesText(rallyBest):"—";
            recordStreak.text=streakBest>0?Loc.Format("records.bestCurrent",streakBest,PersonalRecords.Streak):"—";
            int pointStreakBest=PersonalRecords.BestPointStreak;
            recordPointStreak.text=pointStreakBest>0?Loc.Format("records.best",pointStreakBest):"—";
            int wins=PersonalRecords.Wins(AiLevel.Easy)+PersonalRecords.Wins(AiLevel.Medium)+PersonalRecords.Wins(AiLevel.Hard);
            recordWins.text=wins>0?CareerLadder.LevelName(AiLevel.Easy)+" "+PersonalRecords.Wins(AiLevel.Easy)+" · "+CareerLadder.LevelName(AiLevel.Medium)+" "+PersonalRecords.Wins(AiLevel.Medium)+" · "+CareerLadder.LevelName(AiLevel.Hard)+" "+PersonalRecords.Wins(AiLevel.Hard):"—";
            recordMargin.text=margin>0?PersonalRecords.PointsText(margin):"—";
            recordFastest.text=fastest>0?RallyHud.DurationText(fastest):"—";
            recordDrills.text=DrillRecordsText();
            ShowAchievementsEntry();
        }
        private void ShowAchievementsEntry()
        {
            var display=GameCenterService.Authenticated?DisplayStyle.Flex:DisplayStyle.None;
            if(recordAchievements!=null&&recordAchievements.style.display!=display)recordAchievements.style.display=display;
        }
        // «Drive 9 de 12 · Volea —», or a single dash when no drill was ever finished.
        private static string DrillRecordsText()
        {
            var parts=new List<string>();bool any=false;
            foreach(var drill in ShotDrills.All)
            {
                var best=PersonalRecords.DrillBest(drill.Id);any|=best.HasValue;
                parts.Add(drill.Name+" "+(best.HasValue?Loc.Format("records.drillBest",best.Value,drill.Launches.Count):"—"));
            }
            return any?string.Join(" · ",parts):"—";
        }
        public void OpenRecords()
        {
            if(app==null||Screen!=FirstRunScreen.Menu)return;
            ShowRecords();Screen=FirstRunScreen.Records;app.UserEvents?.Menu("records","open");Refresh();
        }
        public void CloseRecords()
        {
            if(Screen!=FirstRunScreen.Records)return;
            Screen=FirstRunScreen.Menu;app.UserEvents?.Menu("menu","open");Refresh();
        }
        private static void Named(VisualElement parent,string name,string text,string style){var label=Text(text,style);label.name=name;parent.Add(label);}
        public void OpenCredits()
        {
            if(app==null||Screen!=FirstRunScreen.Menu)return;
            Screen=FirstRunScreen.Credits;app.UserEvents?.Menu("credits","open");Refresh();
        }
        public void CloseCredits()
        {
            if(Screen!=FirstRunScreen.Credits)return;
            Screen=FirstRunScreen.Menu;app.UserEvents?.Menu("menu","open");Refresh();
        }
        private Button Add(VisualElement parent,string name,string text,System.Action action)
        {
            var button=new Button(()=>{app.UserEvents?.Menu(MetricsScreen,name);action();}){name=name,text=text};button.AddToClassList("sc-button");parent.Add(button);return button;
        }
        private static VisualElement Row(VisualElement parent,string name,string style)
        {
            var row=new VisualElement{name=name,pickingMode=PickingMode.Ignore};row.AddToClassList(style);parent.Add(row);return row;
        }
        private static VisualElement Decor(string name,string style){var e=new VisualElement{name=name,pickingMode=PickingMode.Ignore};e.AddToClassList(style);return e;}
        private static Label Text(string text,string style){var label=new Label(text){pickingMode=PickingMode.Ignore};label.AddToClassList(style);return label;}
        // The tutorial repeats the same chalk, graphite and copper as the match HUD.
        private static readonly Color Plaster=new Color32(255,243,220,255),Ink=new Color32(33,28,38,255),
            LineRed=new Color32(255,123,86,255),Dot=new Color32(234,250,82,255),Amber=new Color(1f,.72f,.16f);
        private void BuildTutorial()
        {
            tutorial=new VisualElement{name="tutorial-layer"};tutorial.AddToClassList("sc-menu-layer");tutorial.AddToClassList("sc-wall");tutorial.style.display=DisplayStyle.None;root.Add(tutorial);
            var card=new VisualElement{name="tutorial-card",pickingMode=PickingMode.Ignore};card.AddToClassList("sc-tutorial-card");tutorial.Add(card);
            tutorialStep=Text("","sc-menu-label");tutorialStep.name="tutorial-step";card.Add(tutorialStep);
            tutorialArt=new VisualElement{name="tutorial-art",pickingMode=PickingMode.Ignore};tutorialArt.AddToClassList("sc-tutorial-art");tutorialArt.generateVisualContent+=DrawStep;card.Add(tutorialArt);
            tutorialTitle=Text("","sc-tutorial-title");tutorialTitle.name="tutorial-title";card.Add(tutorialTitle);
            tutorialBody=Text("","sc-tutorial-body");tutorialBody.name="tutorial-body";card.Add(tutorialBody);
            tutorialResults=new VisualElement{name="tutorial-results",pickingMode=PickingMode.Ignore};tutorialResults.AddToClassList("sc-tutorial-results");card.Add(tutorialResults);
            Result("perfect",Loc.Get("tutorial.perfect"));
            Result("valid",Loc.Get("tutorial.valid"));
            Result("failed",Loc.Get("tutorial.failed"));
            var row=new VisualElement{pickingMode=PickingMode.Ignore};row.AddToClassList("sc-tutorial-buttons");card.Add(row);
            Add(row,"tutorial-skip",Loc.Get("tutorial.skip"),SkipTutorial).AddToClassList("sc-tutorial-skip");
            tutorialNext=Add(row,"tutorial-next",Loc.Get("tutorial.next"),NextStep);tutorialNext.AddToClassList("sc-button--primary");tutorialNext.AddToClassList("sc-tutorial-next");
        }
        private void Result(string kind,string text)
        {
            var row=new VisualElement{pickingMode=PickingMode.Ignore};row.AddToClassList("sc-tutorial-result");tutorialResults.Add(row);
            var chip=new VisualElement{pickingMode=PickingMode.Ignore};chip.AddToClassList("sc-tutorial-chip");chip.AddToClassList("sc-tutorial-chip--"+kind);row.Add(chip);
            var label=Text(text,"sc-tutorial-result-text");label.name="tutorial-result-"+kind;row.Add(label);
        }
        private static void Line(Painter2D p,Vector2 a,Vector2 b){p.BeginPath();p.MoveTo(a);p.LineTo(b);p.Stroke();}
        private static void Disc(Painter2D p,Vector2 c,float radius,bool fill){p.BeginPath();p.Arc(c,radius,0,360);if(fill)p.Fill();else p.Stroke();}
        // One drawing per step: where the finger lands, the pull, the ring fitting the triangle, and the volley in the air.
        private void DrawStep(MeshGenerationContext context)
        {
            var r=context.visualElement.contentRect;if(r.width<=0||r.height<=0)return;
            var p=context.painter2D;float w=r.width,h=r.height;p.lineCap=LineCap.Round;p.lineJoin=LineJoin.Round;
            Color gold=Dot,white=Color.white,red=LineRed,finger=new Color(.44f,.92f,.77f,.60f);
            if(TutorialStep==3){DrawVolley(p,w,h);return;}
            if(TutorialStep==4){DrawBoast(p,w,h);return;}
            if(TutorialStep==TutorialSteps){DrawServe(p,w,h);return;}
            if(TutorialStep<2)
            {
                // The front wall, as on the court: out line, service line and tin.
                float x0=TutorialStep==0?w*.12f:w*.08f,x1=TutorialStep==0?w*.88f:w*.62f,y0=h*.08f,y1=h*.92f;
                p.fillColor=Plaster;p.BeginPath();p.MoveTo(new Vector2(x0,y0));p.LineTo(new Vector2(x1,y0));p.LineTo(new Vector2(x1,y1));p.LineTo(new Vector2(x0,y1));p.ClosePath();p.Fill();
                p.strokeColor=red;p.lineWidth=2;
                foreach(float y in new[]{.16f,.50f,.82f})Line(p,new Vector2(x0,h*y),new Vector2(x1,h*y));
                var aim=new Vector2(TutorialStep==0?w*.62f:w*.35f,h*.32f);
                p.strokeColor=Ink;p.lineWidth=3;Disc(p,aim,9,false);
                Line(p,aim+new Vector2(-15,0),aim+new Vector2(15,0));Line(p,aim+new Vector2(0,-15),aim+new Vector2(0,15));
                if(TutorialStep==0){p.fillColor=finger;Disc(p,aim+new Vector2(4,10),20,true);return;}
                // The pull: straight down from where the finger landed; the bar is the power.
                var end=new Vector2(aim.x,h*.80f);
                p.strokeColor=new Color(.12f,.42f,.86f);p.lineWidth=4;Line(p,aim+new Vector2(0,16),end+new Vector2(0,-24));
                Line(p,end+new Vector2(-9,-34),end+new Vector2(0,-24));Line(p,end+new Vector2(9,-34),end+new Vector2(0,-24));
                p.fillColor=finger;Disc(p,end,20,true);
                float bx=w*.80f,top=h*.12f,bottom=h*.88f,level=bottom-(bottom-top)*.72f;
                p.strokeColor=new Color(1,1,1,.22f);p.lineWidth=18;Line(p,new Vector2(bx,top),new Vector2(bx,bottom));
                p.strokeColor=gold;p.lineWidth=18;Line(p,new Vector2(bx,level),new Vector2(bx,bottom));
                return;
            }
            // The timing cue: the fixed triangle, the ring arriving (faint) and the ring at the right instant (gold).
            var c=new Vector2(w*.5f,h*.55f);float radius=h*.34f,cos=radius*.8660254f;
            p.strokeColor=white;p.lineWidth=3;p.BeginPath();p.MoveTo(c+new Vector2(0,-radius));p.LineTo(c+new Vector2(cos,radius*.5f));p.LineTo(c+new Vector2(-cos,radius*.5f));p.ClosePath();p.Stroke();
            p.strokeColor=new Color(1,1,1,.18f);Disc(p,c,radius*1.18f,false);
            p.strokeColor=new Color(1,1,1,.38f);Disc(p,c,radius*.84f,false);
            p.strokeColor=gold;p.lineWidth=4;Disc(p,c,radius*.5f,false);
        }
        private void DrawServe(Painter2D painter, float width, float height)
        {
            var court = app.Config.Court;
            float left = width * .14f, right = width * .86f, top = height * .09f, bottom = height * .91f;
            float decision = Mathf.Lerp(bottom, top, (float)rally.Params.ServeKindLobMinAimY / court.WallHeight);
            float service = Mathf.Lerp(bottom, top, court.ServiceLower / court.WallHeight);
            painter.fillColor = Color.Lerp(Ink, Plaster, .3f);
            painter.BeginPath();
            painter.MoveTo(new Vector2(left, top));
            painter.LineTo(new Vector2(right, top));
            painter.LineTo(new Vector2(right, bottom));
            painter.LineTo(new Vector2(left, bottom));
            painter.ClosePath();
            painter.Fill();

            painter.strokeColor = LineRed;
            painter.lineWidth = 2;
            Line(painter, new Vector2(left, service), new Vector2(right, service));
            painter.strokeColor = new Color(1, 1, 1, .85f);
            painter.lineWidth = 3;
            Line(painter, new Vector2(left, decision), new Vector2(right, decision));

            var lob = new Vector2(width * .68f, Mathf.Lerp(top, decision, .52f));
            var drive = new Vector2(width * .68f, Mathf.Lerp(decision, service, .52f));
            painter.strokeColor = Plaster;
            painter.lineWidth = 2;
            painter.BeginPath();
            painter.MoveTo(new Vector2(width * .30f, decision - 8));
            painter.BezierCurveTo(new Vector2(width * .35f, top), new Vector2(width * .53f, top), lob);
            painter.Stroke();
            Line(painter, new Vector2(width * .30f, drive.y + 7), drive);
            painter.fillColor = Dot;
            Disc(painter, lob, 4, true);
            Disc(painter, drive, 4, true);
        }
        // The two-wall shot seen from above: the front wall on top, the side wall on the left, the ball going side wall then front wall.
        private static void DrawBoast(Painter2D p,float w,float h)
        {
            float x0=w*.14f,x1=w*.86f,y0=h*.12f,y1=h*.88f;
            p.strokeColor=Ink;p.lineWidth=5;Line(p,new Vector2(x0,y0),new Vector2(x1,y0));Line(p,new Vector2(x0,y0),new Vector2(x0,y1));
            p.strokeColor=new Color(1,1,1,.22f);p.lineWidth=2;Line(p,new Vector2(x1,y0),new Vector2(x1,y1));
            var start=new Vector2(w*.50f,h*.80f);var side=new Vector2(x0,h*.52f);var front=new Vector2(w*.62f,y0);
            p.strokeColor=Color.white;p.lineWidth=3;Line(p,start,side);Line(p,side,front);
            var dir=(front-side).normalized;var n=new Vector2(-dir.y,dir.x);Line(p,front,front-dir*10+n*6);Line(p,front,front-dir*10-n*6);
            p.fillColor=Dot;Disc(p,start,8,true);p.fillColor=new Color(.44f,.92f,.77f,.60f);Disc(p,side+new Vector2(6,0),18,true);
        }
        // The shot and the amber cue before the bounce.
        private static void DrawVolley(Painter2D p,float w,float h)
        {
            Vector2 a=new Vector2(w*.06f,h*.16f),c=new Vector2(w*.56f,h*.20f),b=new Vector2(w*.90f,h*.86f);
            Vector2 At(float t)=>(1-t)*(1-t)*a+2*t*(1-t)*c+t*t*b;
            p.strokeColor=new Color(1,1,1,.3f);p.lineWidth=2;Line(p,new Vector2(w*.04f,h*.86f),new Vector2(w*.96f,h*.86f));
            for(int i=0;i<=16;i++)
            {
                float t=i/16f;if(Mathf.Abs(t-.5f)<.1f)continue;
                p.fillColor=new Color(1,1,1,t<.5f?.55f:.16f);Disc(p,At(t),t<.5f?2.2f:1.8f,true);
            }
            // Where it would have bounced.
            p.strokeColor=new Color(1,1,1,.22f);p.lineWidth=2;Line(p,b+new Vector2(-7,0),b+new Vector2(7,0));Line(p,b+new Vector2(0,-6),b+new Vector2(0,-1));
            var ball=At(.5f);float radius=h*.2f,cos=radius*.8660254f;
            // The ball going back to the front wall.
            p.strokeColor=new Color(1,1,1,.7f);p.lineWidth=3;var back=new Vector2(w*.12f,h*.52f);var from=ball+new Vector2(-radius*.7f,radius*.25f);
            Line(p,from,back);var dir=(back-from).normalized;var side=new Vector2(-dir.y,dir.x);
            Line(p,back,back-dir*9+side*6);Line(p,back,back-dir*9-side*6);
            p.strokeColor=Amber;p.lineWidth=3;p.BeginPath();p.MoveTo(ball+new Vector2(0,-radius));p.LineTo(ball+new Vector2(cos,radius*.5f));p.LineTo(ball+new Vector2(-cos,radius*.5f));p.ClosePath();p.Stroke();
            p.lineWidth=4;Disc(p,ball,radius*.5f,false);
            // The burst of the contact: short rays around the ring.
            p.strokeColor=new Color(Amber.r,Amber.g,Amber.b,.85f);p.lineWidth=3;
            for(int i=0;i<8;i++)
            {
                float angle=(i*45+22.5f)*Mathf.Deg2Rad;var d=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                Line(p,ball+d*radius*1.1f,ball+d*radius*1.35f);
            }
            p.fillColor=Plaster;Disc(p,ball,6,true);
        }
        private string MetricsScreen=>Screen switch
        {
            FirstRunScreen.Menu=>"menu",
            FirstRunScreen.Tutorial=>"tutorial",
            FirstRunScreen.Credits=>"credits",
            FirstRunScreen.Records=>"records",
            FirstRunScreen.Drills=>"drills",
            FirstRunScreen.DrillEnd=>"drill-end",
            FirstRunScreen.Academy=>"academy",
            FirstRunScreen.Difficulty=>"difficulty",
            FirstRunScreen.Career=>"career",
            FirstRunScreen.Player=>"player",
            FirstRunScreen.Titan=>"titan",
            FirstRunScreen.TitanEditor=>"titan-editor",
            FirstRunScreen.TitanWardrobe=>"titan-wardrobe",
            FirstRunScreen.Challenge=>"challenge",
            FirstRunScreen.Daily=>"daily",
            FirstRunScreen.Settings=>"settings",
            FirstRunScreen.MatchSetup=>"match-setup",
            _=>drillSession?"drill":PauseVisible?"pause":"game"
        };
        private void ShowStep()
        {
            tutorialStep.text=Loc.Format("tutorial.step",TutorialStep+1,tutorialStepCount);tutorialTitle.text=StepTitle(TutorialStep);tutorialBody.text=StepBody(TutorialStep);
            bool last=TutorialStep==tutorialStepCount-1;
            tutorialResults.style.display=TutorialStep==TimingStep?DisplayStyle.Flex:DisplayStyle.None;
            tutorialNext.text=Loc.Get(last?"tutorial.done":"tutorial.next");
            tutorialArt.MarkDirtyRepaint();
        }
        public void OpenTutorial()
        {
            if(app==null||Screen!=FirstRunScreen.Menu)return;
            tutorialStepCount = rally.NewServeNextPoint ? StepKeys.Length : TutorialSteps;
            TutorialStep=0;Screen=FirstRunScreen.Tutorial;
            app.UserEvents?.Menu("tutorial","open");app.UserEvents?.BeginTutorialStep(1);ShowStep();Refresh();
        }
        public void NextStep()
        {
            if(Screen!=FirstRunScreen.Tutorial)return;
            app.UserEvents?.EndTutorialStep(true,false);
            if(TutorialStep<tutorialStepCount-1){TutorialStep++;app.UserEvents?.BeginTutorialStep(TutorialStep+1);ShowStep();}else FinishTutorial();
        }
        public void SkipTutorial(){if(Screen==FirstRunScreen.Tutorial){SkipTutorialMetrics();FinishTutorial();}}
        private void SkipTutorialMetrics()
        {
            app.UserEvents?.EndTutorialStep(false,true);
            for(int i=TutorialStep+1;i<tutorialStepCount;i++){app.UserEvents?.BeginTutorialStep(i+1);app.UserEvents?.EndTutorialStep(false,true);}
        }
        private void FinishTutorial()
        {
            TutorialSeen=true;
            Screen=FirstRunScreen.Menu;app.UserEvents?.Menu("menu","open");Refresh();
        }
        private void BuildPause()
        {
            pause=new VisualElement{name="pause-layer"};pause.AddToClassList("sc-pause-layer");pause.style.display=DisplayStyle.None;root.Add(pause);
            var card=new VisualElement{name="pause-card",pickingMode=PickingMode.Ignore};card.AddToClassList("sc-result-card");card.AddToClassList("sc-pause-card");card.AddToClassList("sc-wall");pause.Add(card);
            var title=Text(Loc.Get("pause.title"),"sc-pause-title");title.name="pause-title";card.Add(title);
            var resume=Add(card,"pause-continue",Loc.Get("pause.continue"),Continue);resume.AddToClassList("sc-button--primary");resume.AddToClassList("sc-pause-button");
            Add(card,"pause-menu",Loc.Get("pause.menu"),LeaveToMenu).AddToClassList("sc-pause-button");
            var audio=Row(card,"pause-audio","sc-pause-pair");
            pauseSound=Add(audio,"pause-sound","",ToggleSound);pauseSound.AddToClassList("sc-pause-half");
            pauseMusic=Add(audio,"pause-music","",ToggleMusic);pauseMusic.AddToClassList("sc-pause-half");
            // «Golpe asistido» (spec 2026-12-21-assisted-shot-default-pause-tutorial.md §3.2): the Ajustes switch, here too, led by the guide's
            // three dots (lit when on, rings when off) so the row reads as the switch of the guide on the court. Own classes, not the guide's
            // sc-rhythm-*: with the assist off no piece of the guide is in the tree (spec 2026-12-20-assisted-rhythm-guide.md §1, C2).
            pauseAssistedShot=Add(card,"pause-assisted-shot","",ToggleAssistedShot);
            pauseAssistedShot.AddToClassList("sc-pause-button");pauseAssistedShot.AddToClassList("sc-pause-assist");
            pauseAssistedDots=new VisualElement{name="pause-assisted-dots",pickingMode=PickingMode.Ignore};
            pauseAssistedDots.AddToClassList("sc-pause-assist-dots");
            for(int i=1;i<=3;i++)
            {
                var dot=new VisualElement{pickingMode=PickingMode.Ignore};
                dot.AddToClassList("sc-pause-assist-dot");dot.AddToClassList("sc-pause-assist-dot--"+i);pauseAssistedDots.Add(dot);
            }
            pauseAssistedShot.Add(pauseAssistedDots);
            ShowSound();
        }
        // "Sonido" (every sound effect of the game) and "Música" (the two loops): one switch each, in the menu and in the pause card.
        public void ToggleSound(){AudioScape.SoundOn=!AudioScape.SoundOn;ShowSound();}
        public void ToggleMusic(){MusicPlayer.MusicOn=!MusicPlayer.MusicOn;ShowSound();}
        // "Mano": only what the figure looks like (Handedness). Chosen in the menu.
        public void ToggleHand(){Handedness.Left=!Handedness.Left;ShowSound();}
        private void ShowSound()
        {
            bool sound=AudioScape.SoundOn,music=MusicPlayer.MusicOn;
            string soundOn=Loc.Get("menu.soundOn"),soundOff=Loc.Get("menu.soundOff"),musicOn=Loc.Get("menu.musicOn"),musicOff=Loc.Get("menu.musicOff");
            Switch(menuSound,sound,soundOn,soundOff);Switch(pauseSound,sound,soundOn,soundOff);
            Switch(menuMusic,music,musicOn,musicOff);Switch(pauseMusic,music,musicOn,musicOff);
            if(menuHand!=null)menuHand.text=Loc.Get(Handedness.Left?"menu.handLeft":"menu.handRight");
            Switch(settingsSound,sound,soundOn,soundOff);Switch(settingsMusic,music,musicOn,musicOff);
            Switch(settingsVibration,Haptics.PlayerOn,Loc.Get("settings.vibrationOn"),Loc.Get("settings.vibrationOff"));
            bool assisted=AssistedShot.Enabled;string assistedOn=Loc.Get("settings.assistedOn"),assistedOff=Loc.Get("settings.assistedOff");
            Switch(settingsAssistedShot,assisted,assistedOn,assistedOff);Switch(pauseAssistedShot,assisted,assistedOn,assistedOff);
            if(pauseAssistedDots!=null)foreach(var dot in pauseAssistedDots.Children())dot.EnableInClassList("sc-pause-assist-dot--on",assisted);
            if(settingsHand!=null)settingsHand.text=Loc.Get(Handedness.Left?"menu.handLeft":"menu.handRight");
        }
        // A switch says its state in words and in look: an off switch is marked (sc-toggle--off).
        private static void Switch(Button button,bool on,string onText,string offText)
        {
            if(button==null)return;button.text=on?onText:offText;button.EnableInClassList("sc-toggle--off",!on);
        }
        // The pause card: only while a match is paused by the player's own button.
        public bool PauseVisible=>app!=null&&Screen==FirstRunScreen.None&&rally.Active&&rally.Phase!=RallyPhase.MatchOver&&app.Clock.Paused&&hud.PausedByPlayer;
        public void Continue(){if(PauseVisible){hud.TogglePause();Refresh();}}
        public void LeaveToMenu(){if(PauseVisible)OpenMenu();}
        // Device robustness: an interruption (home, call, notification centre, screen lock). True when this flow keeps
        // the game paused behind a screen of its own, so the system's "Toca para continuar" layer is not added on top.
        // A match in play pauses itself into the player's pause card and waits there for Continuar.
        public bool HoldSystemPause()
        {
            if(app==null)return false;
            if(guided.OwnsCourt)
            {
                app.Clock.Paused=true;guided.Suspend();return true;
            }
            if(Screen!=FirstRunScreen.None||PauseVisible)return true;
            if(!rally.Active||rally.Phase==RallyPhase.MatchOver||app.Clock.Paused)return false;
            hud.TogglePause("interruption");Refresh();
            return true;
        }
        public void OpenMenu()
        {
            if(app==null)return;
            if(drillMode!=null)drillMode.Stop();
            drillSession=false;
            practiceLinked=false;hud.ReceptionPracticeMatch=null;volleyPracticeMatch=null;
            if(Screen==FirstRunScreen.GuidedRally)CloseGuided();
            careerPoster.Cancel();
            CancelMatchIntro();
            EndFixedLevelMatch();
            if(Screen==FirstRunScreen.Tutorial)SkipTutorialMetrics();
            if(Screen==FirstRunScreen.Player){afterSelection=null;picker.Hide();}
            HideTitan();pickerFromSheet=false;
            if(Screen!=FirstRunScreen.Menu)app.UserEvents?.Menu("menu","open");
            if(rally.Active)rally.StopMode();
            app.Clock.Paused=true;Screen=FirstRunScreen.Menu;Refresh();
            // Game Center: one sign-in per launch, asked on the menu rather than over the first match or the tutorial. Returns at once.
            GameCenterService.AuthenticateOnce();
        }
        public void SelectLevel(AiLevel level)
        {
            Level=level;
            PlayerPrefs.SetInt(LevelKey,(int)level);PlayerPrefs.Save();
            for(int i=0;i<levels.Length;i++)if(levels[i]!=null)levels[i].EnableInClassList("sc-level--selected",i==(int)level);
            if(settingsDifficulty!=null)settingsDifficulty.text=Loc.Format("menu.difficultyLevel",CareerLadder.LevelName(level));
        }
        // Choosing a player from the menu never launches a match. At first play (including a career
        // stage) resume the pending request only on confirmation, with no simulation running behind it.
        public void OpenPlayer()
        {
            if(app==null||Screen!=FirstRunScreen.Menu)return;
            // With the developer tools on, the laboratory profile rules and the Titan is not shown.
            if(!app.DevTools&&SquashClash.Runtime.Titan.TitanProfile.InUse!=null)ShowTitan();
            else ShowPlayer(null);
        }
        private void ShowPlayer(System.Action onConfirm)
        {
            afterSelection=onConfirm;
            Screen=FirstRunScreen.Player;
            app.Clock.Paused=true;
            app.UserEvents?.Menu("player","open");
            HideTitan();
            Refresh();
            picker.Show(OffersTitan);
        }
        private void ClosePlayer(bool confirmed)
        {
            if(Screen!=FirstRunScreen.Player)return;
            if(!confirmed&&pickerFromSheet){ShowTitan();return;}
            var resume=afterSelection;
            afterSelection=null;
            if(!confirmed||resume==null||!rally.CanStart){OpenMenu();return;}
            picker.Hide();
            resume();
        }
        // Jugar: a match against the chosen level, through the same call as the "Partido" button.
        public void Play()
        {
            if(app==null||Screen!=FirstRunScreen.Menu||!rally.CanStart)return;
            if(TryOpenGuided(GuidedDestination.Play))return;
            PlayWithSavedSettings();
        }
        private void PlayWithSavedSettings()
        {
            if(MatchSetup.Show){OpenMatchSetup();return;}
            StartMatch(true);
        }
        // fromPlay: started by Jugar (directly or at the end of its tutorial), so it may be the first match evaluated for reception practice.
        // stage: a «Camino a Los Ángeles» stage (-1: none). Its level and style are the stage's; the style goes through the DEV override for this
        // one start only (RallyDirector picks the style in StartMatch and keeps it for the rematch), then the override is put back.
        // challenge: a friend's code. Its level and style, like a stage's; with a seed, the friend's match number stands in for this install's
        // counter for this one start (RallyDirector derives MatchSeed from it), and the install's own counter is left as it was.
        private void StartMatch(bool fromPlay,int stage=-1,ChallengeCode? challengeCode=null,DailyChallenge? daily=null)
        {
            if(!picker.Confirmed)
            {
                if(daily.HasValue&&ReturnToCurrentDaily(daily.Value))return;
                ShowPlayer(()=>PresentMatch(fromPlay,stage,challengeCode,daily));
                return;
            }
            PresentMatch(fromPlay,stage,challengeCode,daily);
        }
        private void PresentMatch(bool fromPlay, int stage, ChallengeCode? challengeCode, DailyChallenge? daily)
        {
            if (PresentMatchIntro(fromPlay, stage, challengeCode, daily)) return;
            if (stage < 0 || !CareerLadder.Stages[stage].IsBossMatch)
            {
                LaunchMatch(fromPlay, stage, challengeCode, daily);
                return;
            }
            // P1: with the intro, a boss's poster gives part of its time to the «VS», and a tap on it skips both.
            bool thenIntro = MatchIntroView.On && CareerLadder.Stages[stage].IsBoss;
            // No serve, seed reservation or active match clock while the player reads the card.
            Screen = FirstRunScreen.CareerPoster;
            app.Clock.Paused = true;
            careerPoster.Show(CareerLadder.Stages[stage], false, () =>
            {
                if (!rally.CanStart || !CareerProgress.Load().IsUnlocked(stage)) { OpenMenu(); return; }
                if (thenIntro && !careerPoster.Tapped) ShowStageIntro(fromPlay, stage, challengeCode, daily);
                else LaunchMatch(fromPlay, stage, challengeCode, daily);
            }, thenIntro ? BossPosterSeconds : (float?)null);
            Refresh();
        }
        private void LaunchMatch(bool fromPlay,int stage,ChallengeCode? challengeCode,DailyChallenge? daily)
        {
            if(daily.HasValue&&ReturnToCurrentDaily(daily.Value))return;
            var careerMatch=stage>=0?CareerLadder.Stages[stage]:null;
            // The previous stage or challenge ends here, so the restart inside rally.StartMatch() leaves this start's level alone.
            careerStage=-1;challengePlaying=null;DailyPlaying=null;
            int ownCounter=PlayerPrefs.GetInt(RivalMatchesKey,0);bool seeded=challengeCode.HasValue&&challengeCode.Value.Seeded;
            int previousCounter=rally.StyleCounter;
            bool previousRandomStyles=rally.RandomStyles;
            Screen=FirstRunScreen.None;app.Clock.Paused=false;
            rally.Level=daily?.Level??challengeCode?.Level??careerMatch?.Level??Level;
            rally.RandomStyles=true;rally.StyleCounter=seeded?challengeCode.Value.MatchNumber:ownCounter;
            practiceLinked=false;hud.ReceptionPracticeMatch=null;volleyPracticeMatch=null;firstMatch=null;
            ReadPriorHistory();
            var styleOverride=rally.StyleOverride;
            if(careerMatch!=null)rally.StyleOverride=careerMatch.Style;
            if(challengeCode.HasValue)rally.StyleOverride=challengeCode.Value.Style;
            if(daily.HasValue)rally.StyleOverride=daily.Value.Style;
            // The court look is decided here, between matches: a stage's venue (its stretch, or the Show Court for the grand final), or the one chosen in Settings.
            app.SetCourtTheme(careerMatch?.Venue ?? CourtChoice.Current);
            MatchFormat? format=daily.HasValue?MatchFormat.Seven:stage<0&&!challengeCode.HasValue?MatchSetup.Format:(MatchFormat?)null;
            bool started=rally.StartMatch(format,daily?.Seed,careerMatch);
            rally.StyleOverride=styleOverride;
            int nextCounter=rally.StyleCounter;
            if(seeded||daily.HasValue||!started)
            {
                rally.StyleCounter=previousCounter;
                rally.RandomStyles=previousRandomStyles;
            }
            if(!started){OpenMenu();return;}
            careerStage=stage;challengePlaying=challengeCode;DailyPlaying=daily;
            // RallyDirector seeds the match from the counter, then counts it: the number this match was played with is one less.
            matchNumber=daily.HasValue?-1:nextCounter-1;
            if(fromPlay&&!FirstMatchEvaluated&&!OldServe){firstMatch=rally.Match;firstMatchMisses=0;}
            hud.MenuMatch=true;hud.Hints?.BeginMatch();
            hud.BeginStaminaMatch(fromPlay||stage>=0||challengeCode.HasValue||daily.HasValue?rally.Match:null);
            if(!seeded&&!daily.HasValue){PlayerPrefs.SetInt(RivalMatchesKey,nextCounter);PlayerPrefs.Save();}
            app.UserEvents?.Menu("game","open");
            // The small «vs» plate stays for the starts that showed no intro.
            if (careerMatch?.IsBossMatch != true && introTimeline.State != MatchIntroState.Opening) hud.ShowVsPlate();
            Refresh();hud.Refresh();
        }
        // Dev only: leave the menu for the practice court and the developer tools.
        public void ClosePractice()
        {
            if(app==null||Screen!=FirstRunScreen.Menu)return;
            Screen=FirstRunScreen.None;app.Clock.Paused=false;app.UserEvents?.Menu("practice","open");Refresh();
        }
        public void OpenDrills()
        {
            if(app==null)return;
            if(Screen==FirstRunScreen.DrillEnd)
            {
                if(drillMode!=null)drillMode.Stop();
                if(academyDrill!=null){ShowAcademy();return;}
            }
            else
            {
                if(Screen!=FirstRunScreen.Menu||!rally.CanStart)return;
                if(TryOpenGuided(GuidedDestination.Drills))return;
            }
            ShowDrillChooser();
        }
        private void ShowDrillChooser()
        {
            practiceLinked=false;academyDrill=null;
            Screen=FirstRunScreen.Drills;
            app.Clock.Paused=true;
            drillStartFailed=false;
            SelectDrill(0);
            app.UserEvents?.Menu("drills","open");
            Refresh();
        }
        public void CloseDrills()
        {
            if(Screen==FirstRunScreen.Drills)OpenMenu();
        }
        public void SelectDrill(int index)
        {
            if(Screen!=FirstRunScreen.Drills||index<0||index>=drillItems.Length)return;
            selectedDrill=index;
            for(int i=0;i<drillItems.Length;i++)
                drillItems[i].EnableInClassList("sc-level--selected",i==index);
            var drill=ShotDrills.All[index];
            drillDetail.text=drill.Id=="serve"
                ?Loc.Format("drills.detail.serve",drill.Launches.Count)
                :drill.Id=="volley"
                ?Loc.Format("drills.detail.volley",drill.Launches.Count)
                :Loc.Format("drills.detail.drive",drill.Launches.Count);
        }
        public void StartDrill()
        {
            bool repeating=Screen==FirstRunScreen.DrillEnd;
            if(Screen!=FirstRunScreen.Drills&&!repeating)return;
            LaunchDrill(repeating);
        }
        // The launch of the selected drill, shared by Empezar, Repetir and a practice offer. A refused or failed start goes back to the
        // chooser with its error, and the link to the match is dropped there.
        private void LaunchDrill(bool repeating)
        {
            // Opened from the result card, the chooser never marked the drill: a failed start marks it there (the menu path already did).
            bool linked=practiceLinked;
            Screen=FirstRunScreen.None;
            app.Clock.Paused=false;
            var drill=academyDrill??ShotDrills.All[selectedDrill];
            if(!rally.Active)app.SetCourtTheme(CourtChoice.Current);
            bool begun;
            try{begun=drillMode!=null&&drillMode.Begin(drill);}
            catch
            {
                // P10 (a): a failed first ball goes back to the chooser, like a refused one, and the error is not swallowed.
                drillSession=false;drillStartFailed=true;practiceLinked=false;
                if(repeating&&drillMode!=null)drillMode.Stop();
                app.Clock.Paused=true;Screen=ChooserScreen;if(linked)SelectDrill(selectedDrill);Refresh();
                throw;
            }
            drillSession=begun;
            drillStartFailed=!drillSession;
            if(drillSession)
            {
                DressForDrill();
                drillWaiting=false;
                drillEndWait=0;
                drillBarName.text=drill.Name;
                app.UserEvents?.Menu("drill","open");
            }
            else
            {
                if(repeating&&drillMode!=null)drillMode.Stop();
                practiceLinked=false;
                app.Clock.Paused=true;
                Screen=ChooserScreen;
                if(linked)SelectDrill(selectedDrill);
            }
            Refresh();
        }
        // Called by the result card after giving reception practice priority. The session offer is spent when it is shown.
        internal bool TryShowVolleyPractice()
        {
            if (Screen != FirstRunScreen.None || !rally.Active || rally.Phase != RallyPhase.MatchOver || rally.Match?.Finished != true)
                return false;
            if (ReferenceEquals(rally.Match, volleyPracticeMatch)) return true;
            if (volleyPracticeShown || !hud.CanOfferVolleyPractice) return false;
            volleyPracticeMatch = rally.Match;
            volleyPracticeShown = true;
            return true;
        }
        // The result card closes its match and starts the offered drill at once.
        private void OpenOfferedPractice(string id)
        {
            if(app==null||Screen!=FirstRunScreen.None||!rally.Active||rally.Phase!=RallyPhase.MatchOver)return;
            var offeredMatch = id == ReceptionDrillId ? hud.ReceptionPracticeMatch : volleyPracticeMatch;
            if (offeredMatch == null || !ReferenceEquals(rally.Match, offeredMatch)) return;
            int index=DrillIndex(id);
            if(index<0)return;
            hud.ReceptionPracticeMatch=null;volleyPracticeMatch=null;
            if(drillMode!=null)drillMode.Stop();
            rally.StopMode();
            selectedDrill=index;academyDrill=null;
            drillStartFailed=false;
            practiceLinked=true;
            LaunchDrill(false);
        }
        // «Volver a jugar» on the linked drill's end card: the finished drill lets the court go and a match starts at the saved level.
        private void PlayAgainFromDrill()
        {
            if(app==null||Screen!=FirstRunScreen.DrillEnd||!practiceLinked)return;
            practiceLinked=false;
            if(drillMode!=null)drillMode.Stop();
            drillSession=false;
            StartMatch(false);
        }
        private static int DrillIndex(string id)
        {
            for(int i=0;i<ShotDrills.All.Count;i++)if(ShotDrills.All[i].Id==id)return i;
            return -1;
        }
        // Already evaluated on this install (1), or an older install whose history ReadPriorHistory found (also 1). A 0 is pending.
        private static bool FirstMatchEvaluated=>PlayerPrefs.GetInt(ReceivingPracticeSeenKey,0)==1;
        // The install's history is read once, before the first match the feature starts: only a menu match writes records, and every menu
        // match starts here. A real finished result stored by then (PersonalRecords.Apply writes StreakKey on every win or loss, never for
        // practice or an abandoned match) marks an older install as evaluated; otherwise the key is pending (0), and records written later,
        // by a match the offer excludes (old serve, a rematch, ...), no longer count as that history. FirstMatchHints.WindowKey is not proof:
        // HintPicker.CheckClose can set it mid-match and the match may then be left.
        private static void ReadPriorHistory()
        {
            if(PlayerPrefs.HasKey(ReceivingPracticeSeenKey))return;
            PlayerPrefs.SetInt(ReceivingPracticeSeenKey,PlayerPrefs.HasKey(PersonalRecords.StreakKey)?1:0);PlayerPrefs.Save();
        }
        // Match.Server changes when a point is awarded, so the server is taken when the point starts, with the system faults so far.
        private void OnFirstMatchRallyStarted()
        {
            pointServer=rally.Match?.Server;pointFaults=rally.SystemFaults;
            WatchFirstMatch();
        }
        // A missed return: the rival served, won with a double bounce and the player never struck it; system faults do not count.
        private void OnFirstMatchPointEnded(PointResult point)
        {
            WatchFirstMatch();
            if(firstMatch==null)return;
            if(pointServer==PlayerId.Rival&&point.Winner==PlayerId.Rival&&point.Shots==0&&point.Cause==PointEndCause.DoubleBounce&&
                point.Reception!=ReceptionResult.SystemFault&&rally.SystemFaults==pointFaults)firstMatchMisses++;
            if(!firstMatch.Finished)return;
            PlayerPrefs.SetInt(ReceivingPracticeSeenKey,1);PlayerPrefs.Save();
            if(firstMatchMisses>=ReceivingPracticeMisses)hud.ReceptionPracticeMatch=firstMatch;
            firstMatch=null;
        }
        // The first match stops being watched, and is not consumed, when it is left, replaced, ever played by the autopilot (Demo),
        // or played with the old automatic serve (DEV «Saque nuevo» off, effective ServeKindOn 0): the serve drill trains the lob/drive serve.
        private void WatchFirstMatch()
        {
            if(firstMatch!=null&&(!rally.Active||rally.Autopilot||!ReferenceEquals(rally.Match,firstMatch)||OldServe))firstMatch=null;
        }
        private bool OldServe=>rally.Params.ServeKindOn==0;
        // The end card is built once and reused: each refresh puts Repetir where this opening needs it. Linked: the row goes in just
        // before «Elegir otra tanda», with «Volver a jugar» and then Repetir, which stays as a secondary action. Otherwise the row leaves
        // the card (it takes no space) and Repetir returns there as a primary action, in main's place.
        private void PlaceDrillEndActions(bool linked)
        {
            var card=drillEndChoose.parent;
            if(linked)
            {
                if(drillEndPair.parent!=card)
                {
                    drillEndPlay.text=Loc.Get("drills.playAgain");
                    card.Insert(card.IndexOf(drillEndChoose),drillEndPair);
                }
                if(drillEndRepeat.parent!=drillEndPair)drillEndPair.Add(drillEndRepeat);
            }
            else
            {
                if(drillEndRepeat.parent!=card)card.Insert(card.IndexOf(drillEndChoose),drillEndRepeat);
                drillEndPair.RemoveFromHierarchy();
            }
            drillEndRepeat.EnableInClassList("sc-button--primary",!linked);
        }
        public void LeaveDrill()
        {
            if(drillSession&&Screen==FirstRunScreen.None)OpenMenu();
        }
        private void OnDrillRallyModeChanged(bool active)
        {
            // Another mode took the court, so the drill is no longer linked to a match.
            if(active)practiceLinked=false;
            // The court left the match: no stage is being played any more (StartMatch sets the stage after its own restart).
            if(!active){EndFixedLevelMatch();matchNumber=-1;}
            if(!active||!drillSession)return;
            // The drill may already have finished its last reception. In that case the core
            // keeps Current for the end card, but the rally now owns the court and practice.
            if(drillMode!=null)drillMode.Stop();
            drillSession=false;
            Refresh();
        }
        public void TickDrillEnd(double realSeconds)
        {
            if(!drillSession||Screen!=FirstRunScreen.None||rally.Active||drillMode==null||
                drillMode.Current?.Finished!=true||app.Clock.Paused||!app.DevHasInputFocus)return;

            if(!drillWaiting)
            {
                var record=shotController.LastRecord;
                var host=app.Host;
                // Match practice's observation rule. The final feed no longer ticks PracticeMode.
                bool limit=record?.Applied==true&&(host.Current.Step-record.ContactStep)/(double)app.Clock.StepHz
                    >=host.ActiveConfig.Source.Get("practice.observeMaxSeconds");
                drillWaiting=!host.IsRunning||limit;
                return;
            }

            drillEndWait+=realSeconds;
            if(drillEndWait<app.Tuning.Applied.Get("practice.repeatSeconds"))return;
            var run=drillMode.Current;
            drillEndTitle.text=run.Drill.Name;
            drillEndText.text=Loc.Format("drills.played",run.Played);
            if(run.Drill.Stroke.HasValue)ShowAcademyEnd(run);
            else{BuildDrillSummary(run);ShowDrillRecord(run);}
            ShowDrillTitan(run);
            drillEndChoose.text=Loc.Get(run.Drill.Stroke.HasValue?"academy.choose":"drills.choose");
            drillSession=false;
            app.Clock.Paused=true;
            Screen=FirstRunScreen.DrillEnd;
            app.UserEvents?.Menu("drill-end","open");
            Refresh();
        }
        // Applied once, when the end card of a finished run opens; cut runs never get here.
        private void ShowDrillRecord(ShotDrillRun run)
        {
            // Game Center: a finished run's Perfects, whatever the records switch says. Not signed in, it waits on the device; off an
            // archive with Game Center, nothing.
            if(GameCenterService.Active)GameCenterService.Report(AchievementRules.ForDrill(run.Count(ShotDrillVerdict.Perfect)));
            drillEndRecord.style.display=PersonalRecords.Enabled?DisplayStyle.Flex:DisplayStyle.None;
            if(!PersonalRecords.Enabled)return;
            var (broken,best)=PersonalRecords.ApplyDrill(run.Drill.Id,run.Count(ShotDrillVerdict.Perfect));
            drillEndRecord.text=Loc.Format(broken?"drills.record.new":"drills.record.best",PersonalRecords.PerfectsText(best));
        }
        // Rebuilt once, when the end card opens: the rows come from the pure core summary.
        private void BuildDrillSummary(ShotDrillRun run)
        {
            drillEndSummary.Clear();
            foreach(var row in ShotDrillSummary.Rows(run))
            {
                string name="drill-end-row-"+row.Id;
                var line=new VisualElement {name=name,pickingMode=PickingMode.Ignore};
                line.AddToClassList("sc-drill-row");
                if(row.Id=="valid")line.AddToClassList("sc-drill-row--joined");
                var label=Text(row.Label,"sc-drill-row-label");label.name=name+"-label";line.Add(label);
                var count=Text(row.Count.ToString(),"sc-drill-row-count");count.name=name+"-count";line.Add(count);
                drillEndSummary.Add(line);
                if(row.Id!="valid")continue;
                var split=Text(ShotDrillSummary.ValidSplit(run),"sc-drill-row-split");split.name="drill-end-row-valid-split";
                drillEndSummary.Add(split);
            }
        }
        // Called every frame: it touches the UI only when what it shows changed.
        public void Refresh()
        {
            if(app==null||menu==null)return;
            WatchFirstMatch();
            // A pause or lost focus while the halves part: they go at once and the pause card is what is left.
            if(introTimeline.State==MatchIntroState.Opening&&(app.Clock.Paused||!app.DevHasInputFocus))CancelMatchIntro();
            bool dev=app.DevTools,can=rally.CanStart;
            bool paused=PauseVisible;
            bool showDrillBar=drillSession&&Screen==FirstRunScreen.None&&!rally.Active;
            bool cut=showDrillBar&&drillMode!=null&&(drillMode.EndReason=="foreign-launch"||drillMode.EndReason=="stopped");
            // The ball shown in the counter: 1..N while the run is on the court, 0 when it is cut or absent.
            var current=showDrillBar&&!cut&&drillMode!=null?drillMode.Current:null;
            int ball=current==null?0:System.Math.Min(current.Played+1,current.Drill.Launches.Count);
            bool linkedEnd=practiceLinked&&Screen==FirstRunScreen.DrillEnd;
            // Screen takes the low five bits.
            int key=(int)Screen|(dev?32:0)|(can?64:0)|(paused?128:0)|
                (showDrillBar?256:0)|(cut?512:0)|(drillStartFailed?1024:0)|(linkedEnd?2048:0)|(ball<<12);
            if(key==shownKey)return;shownKey=key;
            if(Screen==FirstRunScreen.Menu)
            {
                RelabelGuidedEntry();
                RefreshMenuTitan();
                playerSwatch.style.color=dev?PlayerPicker.Shirt(PlayerPicker.SavedId):SquashClash.Runtime.Titan.TitanProfile.Shirt(PlayerPicker.SavedId);
                playerSwatch.MarkDirtyRepaint();
            }
            menu.style.display=Screen==FirstRunScreen.Menu?DisplayStyle.Flex:DisplayStyle.None;
            tutorial.style.display=Screen==FirstRunScreen.Tutorial?DisplayStyle.Flex:DisplayStyle.None;
            credits.style.display=Screen==FirstRunScreen.Credits?DisplayStyle.Flex:DisplayStyle.None;
            records.style.display=Screen==FirstRunScreen.Records?DisplayStyle.Flex:DisplayStyle.None;
            drills.style.display=Screen==FirstRunScreen.Drills?DisplayStyle.Flex:DisplayStyle.None;
            academy.style.display=Screen==FirstRunScreen.Academy?DisplayStyle.Flex:DisplayStyle.None;
            academyError.style.display=drillStartFailed?DisplayStyle.Flex:DisplayStyle.None;
            drillEnd.style.display=Screen==FirstRunScreen.DrillEnd?DisplayStyle.Flex:DisplayStyle.None;
            difficulty.style.display=Screen==FirstRunScreen.Difficulty?DisplayStyle.Flex:DisplayStyle.None;
            career.style.display=Screen==FirstRunScreen.Career?DisplayStyle.Flex:DisplayStyle.None;
            challenge.style.display=Screen==FirstRunScreen.Challenge?DisplayStyle.Flex:DisplayStyle.None;
            dailyLayer.style.display=Screen==FirstRunScreen.Daily?DisplayStyle.Flex:DisplayStyle.None;
            settings.style.display=Screen==FirstRunScreen.Settings?DisplayStyle.Flex:DisplayStyle.None;
            matchSetup.style.display=Screen==FirstRunScreen.MatchSetup?DisplayStyle.Flex:DisplayStyle.None;
            drillError.style.display=drillStartFailed?DisplayStyle.Flex:DisplayStyle.None;
            PlaceDrillEndActions(linkedEnd);
            drillBar.style.display=showDrillBar?DisplayStyle.Flex:DisplayStyle.None;
            if(cut)drillBarName.text=Loc.Get("drills.cut");
            drillBarCount.style.display=ball>0?DisplayStyle.Flex:DisplayStyle.None;
            if(ball>0)drillBarCount.text=Loc.Format("drills.ball",ball,current.Drill.Launches.Count);
            // The card reads its switches as it opens: a choice made elsewhere (the result card's «Jugar sin ayuda») is what it shows and
            // what its first tap inverts (Codex r1, B1).
            if(paused&&pause.style.display.value!=DisplayStyle.Flex)ShowSound();
            pause.style.display=paused?DisplayStyle.Flex:DisplayStyle.None;
            // Like the result card, the pause card and its scrim start under the header, whose button stays usable.
            if(paused&&header!=null&&!float.IsNaN(header.worldBound.yMax))pause.style.top=header.worldBound.yMax-root.worldBound.yMin+8;
            practice.style.display=dev?DisplayStyle.Flex:DisplayStyle.None;
            play.SetEnabled(can);
            menuDrill.SetEnabled(can);
            menuCareer.SetEnabled(can);
            menuChallenge.SetEnabled(can);
            menuDaily.SetEnabled(can);
        }
        // One frame of the career poster. It waits without the input focus.
        internal void TickCareerPoster(float dt)
        {
            if (Screen == FirstRunScreen.CareerPoster && app.DevHasInputFocus) careerPoster.Tick(dt);
        }
        private void Update()
        {
            TickCareerPoster(Time.unscaledDeltaTime);
            TickDrillEnd(Time.unscaledDeltaTime);
            TickMatchIntro(Time.unscaledDeltaTime);
            if(Screen==FirstRunScreen.Daily)RefreshDaily(DailyLocalDate());
            if(Screen==FirstRunScreen.Records)ShowAchievementsEntry();
            Refresh();
        }
        private void OnDestroy()
        {
            if(hud!=null){hud.MenuRequested-=OpenMenu;hud.NextStageRequested-=PlayNextStage;hud.PracticeRequested-=OpenOfferedPractice;}
            if(rally!=null){rally.ModeChanged-=OnDrillRallyModeChanged;rally.RallyStarted-=OnFirstMatchRallyStarted;rally.PointEnded-=OnFirstMatchPointEnded;}
            if(safeArea!=null)safeArea.Changed-=PlaceBuild;
            careerPoster?.Cancel();
            careerPoster?.View.RemoveFromHierarchy();
            HideMatchIntro();
            intro?.View.RemoveFromHierarchy();
            picker?.Dispose();
            titanScreen?.Dispose();titanEditor?.Dispose();titanWardrobe?.Dispose();
            menu?.RemoveFromHierarchy();tutorial?.RemoveFromHierarchy();credits?.RemoveFromHierarchy();records?.RemoveFromHierarchy();pause?.RemoveFromHierarchy();
            drills?.RemoveFromHierarchy();drillEnd?.RemoveFromHierarchy();difficulty?.RemoveFromHierarchy();drillBar?.RemoveFromHierarchy();career?.RemoveFromHierarchy();challenge?.RemoveFromHierarchy();settings?.RemoveFromHierarchy();matchSetup?.RemoveFromHierarchy();
        }
    }
}
