using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Rally
{
    // Playable HUD (R5): one status line, mode, pause/resume, rematch and demo, inside the boot header, which sits above
    // the projected front wall. The art pass added the style sheet, the score row and the match result card. Dev and prod.
    // Feel pass: between points the winner's digit pulses and a short banner over the front wall says who won, why, and
    // who serves next; the result card names the outcome and the last point. All of it is driven by Tick, which waits
    // while the game is paused, and none of it changes the pause between points (that is Core's).
    public sealed partial class RallyHud : MonoBehaviour
    {
        // Result card extras (view only). DEV switch, default on; off is the card as it was. Not remembered.
        public static bool ExtendedCardOn=true;
        // Referee call between points (spec 2026-11-26). DEV switch, default on. Not remembered.
        public static bool RefereeOn=true;
        // Front 4 «vs» plate: DEV switch, default on. Not remembered. Off, the match starts as it does today.
        public static bool VsPlateOn=true;
        // The call on screen (RefereeCall.Call), "" when the card is hidden.
        public string RefereeShown {get;private set;}="";
        private VisualElement referee;private Label refereeTin,refereeMatchBall,refereeScore;
        // Real play time of the current match (unscaled, not counted while paused or after match point) and its longest rally in strokes,
        // both read from what the HUD already sees; nothing is added to Core.
        public float MatchSeconds {get;private set;}
        public int LongestRally {get;private set;}
        // Game Center: strokes of the longest point the player won in this match (the long rally achievement).
        public int LongestRallyWon {get;private set;}
        private int countedPoints;
        // Stroke of the match (spec 2026-11-25): the player's tally for the match on screen, read from ShotResolved and PointEnded.
        public StrokeOfTheMatch Strokes {get;}=new StrokeOfTheMatch();
        // How the player's points were won (spec 2026-12-02, 5), tallied with the strokes.
        private readonly PointSummary pointSummary=new PointSummary();
        private readonly MissedStrokeTally missedStrokes = new MissedStrokeTally();
        private bool volleyPracticeEligible;
        internal bool CanOfferVolleyPractice => MenuMatch && volleyPracticeEligible && missedStrokes.Qualifies;
        private Label resultSummary;
        private MatchScore strokesMatch;private SquashClash.Runtime.Shot.ShotController strokesController;
        // Personal records: set by the start menu when it begins a match, cleared when no match is active. A match that
        // ever ran on autopilot never counts. Nothing here reaches Core: it only reads what the HUD already sees.
        public bool MenuMatch {get;set;}
        // First-match hints (spec front 2): the adapter that decides which hint the pause shows and remembers the ones already seen.
        public FirstMatchHints Hints {get;private set;}
        private bool autopilotSeen;
        public static string DurationText(float seconds){int s=Mathf.Max(0,(int)seconds);return (s/60)+":"+(s%60).ToString("D2");}
        public static string RematchText(bool humanWon,int human,int rival)=>humanWon?Loc.Get("result.rematch"):Loc.Format("result.rematchScore",human,rival);
        public static string StrokesText(int strokes)=>Loc.Count("unit.strokes",strokes);
        private AppBootstrap app;
        private RallyDirector rally;
        private ReviewPrompt reviewPrompt;
        private Label rivalName;private string rivalNameShown;
        private Label status,humanPoints,rivalPoints,resultTitle,resultScore,resultKicker,bootTitle,fps,buildLabel,resultDuration,resultLongest,resultHighlight,resultRecord,resultCareer;
        private Button resultRematch, resultShare;
        private Label seriesScore, careerSeriesScore, resultFormat, resultShareNotice;
        private (int Human, int Rival, bool Career)? shownGames;
        public const string DevTitle=GameBrand.Title+" — First Ball",PlayerTitle=GameBrand.Title;
        private VisualElement score,humanChip,humanServe,rivalServe,result,scoreTie;
        private Button toggle,match,pause,next,rematch,demo,leave;
        // First run: true only while the game is paused by the player's own Pausa button (not by the dev tools or the system).
        public bool PausedByPlayer {get;private set;}
        // First run: the result card's "Volver al inicio".
        public event System.Action MenuRequested;
        // «Camino a Los Ángeles»: the result card's «Siguiente etapa» (the menu flow starts the next stage).
        public event System.Action NextStageRequested;
        private Button resultNext;
        // First run: the start menu sets the first match whose result card offers «Practicar recepción»; the button shows only on that match's
        // result (a rematch or any other match is a new MatchScore) and raises the request, the menu flow does the rest.
        public MatchScore ReceptionPracticeMatch {get;set;}
        public event System.Action<string> PracticeRequested;
        private enum PracticeOffer { None, Reception, Volley }
        private Button resultPracticeReception, resultPracticeVolley;
        private PracticeOffer practiceShown;
        private VisualElement resultActions;private Button resultMenu;private string resultRematchText=Loc.Get("result.rematch");
        public const string PracticeOfferClass="sc-result-buttons--practice";
        // Short labels leave room for the practice offer and the share button on the same row.
        private void ShowPracticeOffer(PracticeOffer offer)
        {
            resultPracticeReception.RemoveFromHierarchy();
            resultPracticeVolley.RemoveFromHierarchy();
            bool on = offer != PracticeOffer.None;
            if (on)
            {
                bool reception = offer == PracticeOffer.Reception;
                var button = reception ? resultPracticeReception : resultPracticeVolley;
                button.text = Loc.Get(reception ? "result.practiceReception" : "result.practiceVolley");
                resultActions.Insert(resultActions.IndexOf(resultRematch) + 1, button);
            }
            resultActions.EnableInClassList(PracticeOfferClass,on);
            resultRematch.text=on?Loc.Get("result.rematch"):resultRematchText;
            resultMenu.text=Loc.Get(on?"result.menuShort":"result.menu");
        }
        private int scoreHuman=-1,scoreRival=-1,serveShown=-1,resultShown=-1,tieShown=-1;
        private string shown;
        private int human=-1,rival=-1,shots=-1,played=-1,buttons=-1;
        private PlayerId toHit;
        public const float PulseSeconds=.45f,BannerInSeconds=.18f,ServePulseSeconds=.6f,ResultInSeconds=.28f;
        private static readonly Color Gold=new Color32(234,250,82,255);
        private VisualElement banner,bannerCard,resultCard;private Label bannerTitle,bannerCause,bannerNext,resultLast;
        private const float ServeGuideLineHeight = 3, ServeGuideLabelGap = 6;
        private VisualElement serveGuide, serveGuideLine;
        private Label serveGuideLob, serveGuideDrive;
        private SafeAreaLayout serveGuideSafeArea;
        // First-match hints: the row inside the banner and the pill in the serve guide. What each shows is kept to touch the UI only on a change.
        private VisualElement bannerHint,bannerHintIcon,guideHint,guideHintIcon;private Label bannerHintText,guideHintText;
        private HintId? bannerHintShown,guideHintShown;
        private SquashClash.Runtime.Shot.ShotNoteView noteView;
        private const float GuideHintMaxWidth=280,GuideHintGap=8,GuideHintMargin=8;
        private EffectiveConfig serveGuideConfig;
        private CourtDimensions serveGuideCourt;
        private float bannerAge=-1,pulseHuman,pulseRival,servePulse,resultAge=-1;private int bannerPoint=-1,bannerTone=-1,resultTone=-1;
        // Read-outs for the tests: how far the banner has faded in, and how much of a score pulse is left.
        public float BannerOpacity=>bannerAge<0?0:Mathf.Clamp01(bannerAge/BannerInSeconds);
        public float PulseRemaining=>Mathf.Max(pulseHuman,pulseRival);
        // Energy bars (F2, spec 6): how full each one is drawn right now, 0..1. They ease towards the energy and wait in pause.
        public float HumanEnergyShown=>humanBar.Shown;
        public float RivalEnergyShown=>rivalBar.Shown;
        public const float EnergyEaseRate=6f;
        private sealed class EnergyBar
        {
            public VisualElement Track,Fill;public float Shown=1,Target=1,Painted=-1;public int Tone=-1;
        }
        private readonly EnergyBar humanBar=new EnergyBar(),rivalBar=new EnergyBar();
        private bool energyOn;
        private RallyPhase phase=(RallyPhase)(-1);
        public void Initialize(AppBootstrap app,RallyDirector rally,VisualElement parent)
        {
            this.app=app;this.rally=rally;Hints=new FirstMatchHints(app,rally,app.GetComponent<SquashClash.Runtime.Shot.ShotController>());
            reviewPrompt=ReviewPrompt.Create(app.UserEvents);
            strokesController=app.GetComponent<SquashClash.Runtime.Shot.ShotController>();if(strokesController!=null)strokesController.ShotResolved+=OnStrokeResolved;rally.PointEnded+=OnStrokePointEnded;
            rally.RallyStarted += OnStrokePointStarted;
            rally.PointEnded+=OnVsPointEnded;if(app.Host!=null)app.Host.Launched+=OnVsHostLaunched;
            // Art pass: palette and type scale live in one style sheet; the elements and their names are the same.
            var sheet=Resources.Load<StyleSheet>("Visual/Hud");
            var top=parent.parent??parent;if(sheet!=null)top.styleSheets.Add(sheet);
            parent.AddToClassList("sc-header");parent.style.backgroundColor=StyleKeyword.Null;
            var title=bootTitle=parent.Q<Label>("boot-title");fps=parent.Q<Label>("fps-label");buildLabel=parent.Q<Label>("build-label");if(title!=null){title.style.fontSize=StyleKeyword.Null;title.style.color=StyleKeyword.Null;title.AddToClassList("sc-title");}
            foreach(var name in new[]{"build-label","fps-label"})
            {var label=parent.Q<Label>(name);if(label!=null){label.style.fontSize=StyleKeyword.Null;label.style.color=StyleKeyword.Null;label.AddToClassList("sc-meta");}}
            var box=new VisualElement{name="rally-hud",pickingMode=PickingMode.Ignore};
            box.style.alignItems=Align.Center;box.style.marginTop=6;box.style.maxWidth=Length.Percent(100);box.style.flexShrink=1;parent.Add(box);
            // Score: big digits between the two shirt colours; the yellow dot marks the server during a match.
            score=new VisualElement{name="rally-score",pickingMode=PickingMode.Ignore};score.AddToClassList("sc-score");score.style.display=DisplayStyle.None;box.Add(score);
            humanChip=Chip("sc-chip--human");score.Add(humanChip);
            var humanColumn=NameColumn(Loc.Get("hud.you"),"human",humanBar);score.Add(humanColumn);
            careerSeriesScore=Text("","sc-score-name");careerSeriesScore.name="career-series-score";careerSeriesScore.AddToClassList("sc-score-style");
            careerSeriesScore.style.display=DisplayStyle.None;humanColumn.Add(careerSeriesScore);
            humanServe=Chip("sc-serve");score.Add(humanServe);
            humanPoints=Text("0","sc-score-points");humanPoints.name="rally-score-human";score.Add(humanPoints);var dash=Text("–","sc-score-dash");score.Add(dash);
            rivalPoints=Text("0","sc-score-points");rivalPoints.name="rally-score-rival";score.Add(rivalPoints);
            rivalServe=Chip("sc-serve");score.Add(rivalServe);var rivalColumn=NameColumn(Loc.Get("hud.rival"),"rival",rivalBar);score.Add(rivalColumn);
            // The condensed display face keeps "All-rounder" in the 60 px column without squeezing.
            rivalName=Text("","sc-score-name");rivalName.name="rally-rival-style";rivalName.AddToClassList("sc-score-style");rivalName.style.display=DisplayStyle.None;rivalColumn.Add(rivalName);score.Add(Chip("sc-chip--rival"));
            // Spec 2026-11-30: a silent diamond centred above the dash while the game is tied and played by margin (6-6, 7-7, ...).
            // Absolute, out of the flow, so no sibling moves. It is not a child of the dash: a child would stop the label from measuring its text.
            scoreTie=new VisualElement{name="rally-score-tie",pickingMode=PickingMode.Ignore};scoreTie.AddToClassList("sc-score-tie");scoreTie.style.display=DisplayStyle.None;score.Add(scoreTie);
            dash.RegisterCallback<GeometryChangedEvent>(_=>PlaceTie(dash));
            seriesScore=Text("","sc-series-score");seriesScore.name="rally-series-score";
            seriesScore.style.display=DisplayStyle.None;box.Add(seriesScore);
            status=new Label{name="rally-status",pickingMode=PickingMode.Ignore};
            status.AddToClassList("sc-status");status.style.whiteSpace=WhiteSpace.NoWrap;status.style.height=22;status.style.display=DisplayStyle.None;
            // One line always: a text longer than the screen is cut with an ellipsis, never wrapped or spilled.
            status.style.maxWidth=Length.Percent(100);status.style.overflow=Overflow.Hidden;status.style.textOverflow=TextOverflow.Ellipsis;
            box.Add(status);
            var row=new VisualElement{name="rally-buttons",pickingMode=PickingMode.Ignore};row.style.flexDirection=FlexDirection.Row;row.style.flexWrap=Wrap.Wrap;row.style.justifyContent=Justify.Center;row.style.maxWidth=Length.Percent(100);row.style.marginTop=4;box.Add(row);
            toggle=Add(row,"rally-toggle","Rally",ToggleMode);
            match=Add(row,"rally-match","Partido",StartMatch);
            pause=TouchTarget.Extend(Add(row,"rally-pause",Loc.Get("hud.pause"),TogglePause),true);
            rematch=Add(row,"rally-rematch","Revancha",()=>rally.Rematch());
            demo=Add(row,"rally-demo","Demo: no",ToggleDemo);
            toggle.AddToClassList("sc-button--primary");match.AddToClassList("sc-button--primary");
            // Match result: a card over the court, shown only when the match is over.
            result=new VisualElement{name="match-result",pickingMode=PickingMode.Ignore};result.AddToClassList("sc-result-layer");result.AddToClassList("sc-result-layer--compact");result.style.display=DisplayStyle.None;result.SetEnabled(false);top.Add(result);
            var card=new VisualElement{name="match-result-card"};card.AddToClassList("sc-result-card");card.AddToClassList("sc-result-card--compact");card.AddToClassList("sc-wall");result.Add(card);resultCard=card;
            app.GetComponent<SafeAreaLayout>()?.Fit(result,float.NaN,0);
            BuildSidesRow(result,card);
            BuildReplayRow(result); // outside the card: a pill hung under the header (RallyHud.Replay.cs)
            // Compact card (spec 2026-12-02): kicker over title on the left, the score on the right, in one row.
            var head=new VisualElement{name="match-result-head",pickingMode=PickingMode.Ignore};head.AddToClassList("sc-result-head");card.Add(head);
            var headText=new VisualElement{pickingMode=PickingMode.Ignore};headText.AddToClassList("sc-result-head-text");head.Add(headText);
            resultKicker=Text(Loc.Get("result.kicker"),"sc-result-kicker");resultKicker.name="match-result-kicker";headText.Add(resultKicker);
            resultTitle=Text("","sc-result-title");resultTitle.name="match-result-title";headText.Add(resultTitle);
            resultScore=Text("","sc-result-score");resultScore.name="match-result-score";head.Add(resultScore);
            resultFormat=Text("","sc-result-last");resultFormat.name="match-result-format";
            resultLast=Text("","sc-result-last");resultLast.name="match-result-last";card.Add(resultLast);
            resultSummary=Text("","sc-result-last");resultSummary.name="match-result-summary";card.Add(resultSummary);
            resultDuration=Text("","sc-result-last");resultDuration.name="match-result-duration";card.Add(resultDuration);
            resultLongest=Text("","sc-result-last");resultLongest.name="match-result-longest";card.Add(resultLongest);
            resultHighlight=Text("","sc-result-highlight");resultHighlight.name="match-result-highlight";resultHighlight.style.display=DisplayStyle.None;card.Add(resultHighlight);
            resultRecord=Text("","sc-result-record");resultRecord.name="match-result-record";card.Add(resultRecord);
            // «Camino a Los Ángeles»: the stage line (FirstRunFlow.CareerResult) is built when a stage match ends and sits in the card only then (ShowCareerLine);
            // any other card keeps main's tree.
            BuildChallengeLine(card); // «Reto entre compañeros» (RallyHud.Challenge.cs)
            var actions=new VisualElement{pickingMode=PickingMode.Ignore};actions.AddToClassList("sc-result-buttons");card.Add(actions);
            resultRematch=Add(actions,"match-result-rematch",Loc.Get("result.rematch"),()=>{rally.Rematch();Refresh();});resultRematch.AddToClassList("sc-button--primary");TouchTarget.Extend(resultRematch,true);
            // Built once, in the row only while a counted stage win leaves the next stage open (ShowNextStage): any other card keeps main's tree.
            resultNext=Add(actions,"match-result-next-stage",CareerLadder.NextStageText,()=>{NextStageRequested?.Invoke();Refresh();});resultNext.AddToClassList("sc-button--primary");resultNext.RemoveFromHierarchy();TouchTarget.Extend(resultNext,true);
            // Built once, but only in the row while it is offered (ShowPracticeOffer): any other card keeps main's tree.
            resultPracticeReception = AddPracticeOffer(actions, FirstRunFlow.ReceptionDrillId, "match-result-practice-reception", Loc.Get("result.practiceReception"));
            resultPracticeVolley = AddPracticeOffer(actions, FirstRunFlow.VolleyDrillId, "match-result-practice-volley", Loc.Get("result.practiceVolley"));
            resultActions=actions;
            resultMenu=TouchTarget.Extend(Add(actions,"match-result-menu",Loc.Get("result.menu"),()=>{MenuRequested?.Invoke();Refresh();}),true);
            leave=Add(actions,"match-result-leave","Práctica",()=>{rally.StopMode();Refresh();});
            resultShare=new Button(ShareResult){name="match-result-share"};
            resultShare.AddToClassList("sc-button");TouchTarget.Extend(resultShare,true);
            resultShareNotice=Text("","sc-result-note");resultShareNotice.name="match-result-share-notice";
            BuildChallengeRow(card);
            // Point banner: over the front wall, only during the pause between points (the ball is dead then).
            banner=new VisualElement{name="rally-banner",pickingMode=PickingMode.Ignore};banner.AddToClassList("sc-banner-layer");banner.style.display=DisplayStyle.None;top.Add(banner);
            bannerCard=new VisualElement{name="rally-banner-card",pickingMode=PickingMode.Ignore};bannerCard.AddToClassList("sc-banner");banner.Add(bannerCard);
            bannerTitle=Text("","sc-banner-title");bannerTitle.name="rally-banner-title";bannerCard.Add(bannerTitle);
            bannerCause=Text("","sc-banner-cause");bannerCause.name="rally-banner-cause";bannerCard.Add(bannerCause);
            bannerNext=Text("","sc-banner-next");bannerNext.name="rally-banner-next";bannerCard.Add(bannerNext);
            var serveHint=Text(RallyText.ServeHint,"sc-banner-next");serveHint.name="rally-banner-serve-hint";serveHint.style.display=DisplayStyle.None;bannerCard.Add(serveHint);
            bannerHint=new VisualElement{name="rally-banner-hint",pickingMode=PickingMode.Ignore};bannerHint.AddToClassList("sc-banner-hint");bannerHint.style.display=DisplayStyle.None;
            bannerHintIcon=new VisualElement{name="rally-banner-hint-icon",pickingMode=PickingMode.Ignore};bannerHintIcon.AddToClassList("sc-hint-icon");bannerHint.Add(bannerHintIcon);
            bannerHintText=Text("","sc-hint-text");bannerHintText.name="rally-banner-hint-text";bannerHint.Add(bannerHintText);bannerCard.Add(bannerHint);
            BuildStaminaNote(top);
            BuildPersonaNote(top);
            referee=new VisualElement{name="rally-referee",pickingMode=PickingMode.Ignore};referee.AddToClassList("sc-referee-layer");referee.style.display=DisplayStyle.None;top.Add(referee);
            var refereeCard=new VisualElement{name="rally-referee-card",pickingMode=PickingMode.Ignore};refereeCard.AddToClassList("sc-referee");referee.Add(refereeCard);
            refereeTin=Text(RefereeCall.Tin,"sc-referee-tin");refereeTin.name="rally-referee-tin";refereeCard.Add(refereeTin);
            refereeMatchBall=Text(RefereeCall.MatchBall,"sc-referee-matchball");refereeMatchBall.name="rally-referee-matchball";refereeCard.Add(refereeMatchBall);
            refereeScore=Text("","sc-referee-score");refereeScore.name="rally-referee-score";refereeCard.Add(refereeScore);
            // Spec 2026-12-01: "Seguir" lives in its own layer at the bottom centre of the safe area (the thumb zone), not in the header.
            // The layer ignores touches; the Button is the touch area, so GesturePreview.OverUi already filters it.
            nextLayer=new VisualElement{name="rally-next-layer",pickingMode=PickingMode.Ignore};nextLayer.AddToClassList("sc-next-layer");top.Add(nextLayer);
            next=Add(nextLayer,"rally-next",Loc.Get("hud.next"),()=>rally.SkipWait());
            BuildServeGuide(top);
            BuildVsPlate(top);
            BuildReplayLayer(top);
            BuildClipLayer(top);
            // The header grows and shrinks with its buttons ("Seguir" is not one of them, it has its own bottom layer): follow it.
            header=parent;parent.RegisterCallback<GeometryChangedEvent>(_=>PlaceBanner());
            Refresh();
        }
        private void BuildServeGuide(VisualElement root)
        {
            serveGuideSafeArea = app.GetComponent<SafeAreaLayout>();
            serveGuide = new VisualElement { name = "serve-guide", pickingMode = PickingMode.Ignore };
            serveGuide.AddToClassList("sc-serve-guide");
            serveGuide.style.display = DisplayStyle.None;
            root.Add(serveGuide);
            serveGuideLine = new VisualElement { name = "serve-guide-line", pickingMode = PickingMode.Ignore };
            serveGuideLine.style.position = Position.Absolute;
            serveGuideLine.style.height = ServeGuideLineHeight;
            serveGuideLine.generateVisualContent += DrawServeGuideLine;
            serveGuide.Add(serveGuideLine);
            serveGuideLob = Text(Loc.Get("hud.serveLob"), "sc-shot-note");
            serveGuideLob.name = "serve-guide-lob";
            serveGuideLob.AddToClassList("sc-serve-guide-caption");
            serveGuide.Add(serveGuideLob);
            serveGuideDrive = Text(Loc.Get("hud.serveDrive"), "sc-shot-note");
            serveGuideDrive.name = "serve-guide-drive";
            serveGuideDrive.AddToClassList("sc-serve-guide-caption");
            serveGuide.Add(serveGuideDrive);
            guideHint = new VisualElement { name = "serve-guide-hint", pickingMode = PickingMode.Ignore };
            guideHint.AddToClassList("sc-serve-guide-hint");
            guideHint.style.display = DisplayStyle.None;
            guideHintIcon = new VisualElement { name = "serve-guide-hint-icon", pickingMode = PickingMode.Ignore };
            guideHintIcon.AddToClassList("sc-hint-icon");
            guideHint.Add(guideHintIcon);
            guideHintText = Text("", "sc-hint-text");
            guideHintText.name = "serve-guide-hint-text";
            guideHint.Add(guideHintText);
            serveGuide.Add(guideHint);
            rally.RallyStarted += () => serveGuide.style.display = DisplayStyle.None;
        }
        private static void DrawServeGuideLine(MeshGenerationContext context)
        {
            float width = context.visualElement.contentRect.width;
            if (width <= 0) return;
            var painter = context.painter2D;
            void Stroke(float y, float thickness, Color color)
            {
                painter.strokeColor = color;
                painter.lineWidth = thickness;
                painter.BeginPath();
                painter.MoveTo(new Vector2(0, y));
                painter.LineTo(new Vector2(width, y));
                painter.Stroke();
            }
            const float center = ServeGuideLineHeight / 2;
            Stroke(center + 2, 7, new Color32(4, 14, 18, 64));
            Stroke(center + 2, 5, new Color32(4, 14, 18, 140));
            Stroke(center, ServeGuideLineHeight, new Color32(255, 255, 255, 217));
        }
        private void RefreshServeGuide(bool show)
        {
            if (!show)
            {
                serveGuide.style.display = DisplayStyle.None;
                return;
            }
            var camera = UnityEngine.Camera.main;
            var config = app.Host.ActiveConfig;
            var panel = serveGuide.parent.layout;
            if (camera == null || config == null || !(panel.width > 0 && panel.height > 0)) return;
            if (!ReferenceEquals(serveGuideConfig, config))
            {
                serveGuideConfig = config;
                serveGuideCourt = config.Court;
            }
            var viewport = camera.rect;
            Vector2 ToPanel(float x, float y)
            {
                var point = camera.WorldToViewportPoint(new Vector3(x, y, 0));
                return new Vector2((viewport.x + point.x * viewport.width) * panel.width,
                    (1 - viewport.y - point.y * viewport.height) * panel.height);
            }
            float threshold = (float)rally.Params.ServeKindLobMinAimY;
            float courtWidth = serveGuideCourt.Width;
            var topAtZero = ToPanel(0, serveGuideCourt.WallHeight);
            var topAtWidth = ToPanel(courtWidth, serveGuideCourt.WallHeight);
            var bottomAtZero = ToPanel(0, 0);
            var bottomAtWidth = ToPanel(courtWidth, 0);
            var lineAtZero = ToPanel(0, threshold);
            var lineAtWidth = ToPanel(courtWidth, threshold);
            float center = (lineAtZero.x + lineAtWidth.x) / 2;
            float lineY = (lineAtZero.y + lineAtWidth.y) / 2;
            float elapsed = (float)rally.HumanServePauseElapsed;
            float duration = (float)rally.WaitBetweenPoints;
            float remaining = duration > 0 ? Mathf.Clamp01((duration - elapsed) / duration) : 0;
            float width = Mathf.Abs(lineAtWidth.x - lineAtZero.x) * remaining;
            serveGuideLine.style.left = center - width / 2;
            serveGuideLine.style.width = width;
            serveGuideLine.style.top = lineY - ServeGuideLineHeight / 2;
            // AX-1: world x=0 is on the right. Use the projected order for each edge.
            float wallLeft = Mathf.Max(Mathf.Min(topAtZero.x, topAtWidth.x), Mathf.Min(bottomAtZero.x, bottomAtWidth.x));
            float wallRight = Mathf.Min(Mathf.Max(topAtZero.x, topAtWidth.x), Mathf.Max(bottomAtZero.x, bottomAtWidth.x));
            float captionLeft = Mathf.Max(serveGuideSafeArea.Left, wallLeft);
            float captionRight = Mathf.Min(panel.width - serveGuideSafeArea.Right, wallRight);
            serveGuideLob.style.left = serveGuideDrive.style.left = captionLeft;
            serveGuideLob.style.width = serveGuideDrive.style.width = Mathf.Max(0, captionRight - captionLeft);
            const float offset = ServeGuideLineHeight / 2 + ServeGuideLabelGap;
            float captionTop = Mathf.Max(serveGuideSafeArea.Top, Mathf.Max(topAtZero.y, topAtWidth.y));
            float captionBottom = Mathf.Min(panel.height - serveGuideSafeArea.Bottom, Mathf.Min(bottomAtZero.y, bottomAtWidth.y));
            serveGuideLob.style.bottom = panel.height - (lineY - offset);
            serveGuideLob.style.maxHeight = Mathf.Max(0, lineY - offset - captionTop);
            serveGuideDrive.style.top = lineY + offset;
            serveGuideDrive.style.maxHeight = Mathf.Max(0, captionBottom - lineY - offset);
            serveGuide.style.opacity = Mathf.Clamp01(elapsed / BannerInSeconds);
            serveGuide.style.display = DisplayStyle.Flex;
            if (guideHintShown.HasValue) PlaceGuideHint(panel.width, panel.height, Mathf.Max(bottomAtZero.y, bottomAtWidth.y));
        }
        // The serve hint sits in the band under the court. With the previous stroke's note visible it stacks on it, 8 px above, and the note
        // does not move; otherwise it is centred in the band like the note. If the band is too short it may rise over the near floor, never
        // over the front wall and never out of the safe area.
        private void PlaceGuideHint(float panelWidth, float panelHeight, float wallBottomY)
        {
            float available = panelWidth - serveGuideSafeArea.Left - serveGuideSafeArea.Right - 2 * GuideHintMargin;
            float width = Mathf.Max(0, Mathf.Min(GuideHintMaxWidth, available));
            guideHint.style.width = width;
            guideHint.style.left = serveGuideSafeArea.Left + GuideHintMargin + (available - width) / 2;
            float height = guideHint.layout.height;
            if (float.IsNaN(height) || height <= 0) height = 72;
            if (noteView == null) noteView = app.GetComponent<SquashClash.Runtime.Shot.ShotController>()?.GetComponent<SquashClash.Runtime.Shot.ShotNoteView>();
            float floor = noteView != null && noteView.Floor > 0 ? noteView.Floor : serveGuideSafeArea.Bottom;
            float bottom;
            if (noteView != null && noteView.Occupied) bottom = noteView.NoteBottom + noteView.NoteHeight + GuideHintGap;
            else
            {
                float edge = noteView != null ? noteView.CourtBottomEdge() : float.NaN;
                bottom = float.IsNaN(edge) || edge - floor < height + 12 ? floor + 6 : floor + (edge - floor - height) / 2;
            }
            bottom = Mathf.Max(floor, Mathf.Min(bottom, panelHeight - wallBottomY - height));
            guideHint.style.bottom = bottom;
        }
        private static void SetHintRow(VisualElement row, VisualElement icon, Label text, HintId? id, HintWhere where, ref HintId? shown)
        {
            if (id == shown) return;
            shown = id;
            row.style.display = id.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (!id.HasValue) return;
            text.text = SquashClash.Runtime.Menu.FirstMatchHints.Text(id.Value, where);
            icon.EnableInClassList("sc-hint-icon--bar", id.Value == HintId.Serve);
            icon.EnableInClassList("sc-hint-icon--ring", id.Value == HintId.Volley);
            icon.EnableInClassList("sc-hint-icon--corner", id.Value == HintId.Boast || id.Value == HintId.BoastCross);
        }
        // What the pause shows, drawn in the row of the container that is visible (only ever in a pause between points).
        private void RefreshHints(bool bannerOn, bool guideOn)
        {
            var id = Hints.Shown;
            var where = Hints.ShownWhere;
            SetHintRow(bannerHint, bannerHintIcon, bannerHintText, bannerOn && id.HasValue && where == HintWhere.Banner ? id : null, HintWhere.Banner, ref bannerHintShown);
            SetHintRow(guideHint, guideHintIcon, guideHintText, guideOn && id.HasValue && where == HintWhere.Guide ? id : null, HintWhere.Guide, ref guideHintShown);
        }
        // The two oracles of «seen»: tells the adapter what was really on screen this frame.
        private void ReportHints()
        {
            if (Hints == null || !Hints.Shown.HasValue) return;
            if (Hints.ShownWhere == HintWhere.Banner)
                Hints.ReportBanner(banner.style.display.value == DisplayStyle.Flex, bannerHint.style.display.value == DisplayStyle.Flex, bannerHint.layout.height, BannerOpacity);
            else
            {
                float h = guideHint.layout.height;
                bool visible = serveGuide.style.display.value == DisplayStyle.Flex && serveGuide.style.opacity.value > 0 && guideHint.style.display.value == DisplayStyle.Flex && !float.IsNaN(h) && h > 0;
                Hints.ReportGuide(visible);
            }
        }
        private void OnDestroy(){UnhookReplay();UnhookClip();Hints?.Dispose();if(strokesController!=null)strokesController.ShotResolved-=OnStrokeResolved;if(rally!=null){rally.RallyStarted-=OnStrokePointStarted;rally.PointEnded-=OnStrokePointEnded;rally.PointEnded-=OnVsPointEnded;}if(app!=null&&app.Host!=null)app.Host.Launched-=OnVsHostLaunched;}
        // The tally belongs to one MatchScore of an active mode: a new match, a rematch or leaving the mode starts it over (StopMode keeps Match, so Active counts).
        private void SyncStrokes()
        {
            var current = rally.Active ? rally.Match : null;
            if (ReferenceEquals(strokesMatch, current)) return;
            strokesMatch = current;
            Strokes.Reset();
            pointSummary.Reset();
            missedStrokes.Reset();
            ResetPersona();
            volleyPracticeEligible = current != null;
        }
        private void OnStrokePointStarted()
        {
            // The director has already frozen this match's kit. A DEV choice mid-point waits for
            // the rematch, and a standalone rally always wears the reference shirt.
            humanChip.style.backgroundColor = rally.Match == null ? PlayerPicker.Shirt(PlayerCatalog.ReferenceId) :
                app.DevTools ? PlayerPicker.Shirt(rally.MatchProfileId) : SquashClash.Runtime.Titan.TitanProfile.Shirt(rally.MatchProfileId);
            SyncStrokes();
            if (strokesMatch == null) return;
            missedStrokes.BeginPoint(strokesMatch.Server, rally.SystemFaults);
            volleyPracticeEligible &= !rally.Autopilot && rally.Params.VolleyEnabled != 0 && rally.Params.HumanVolleyMode >= 2;
        }
        // Same gate as RallyDirector.OnResolved (the player's reception in a match). Controller state is read inside the callback.
        private void OnStrokeResolved(ShotRecord record)
        {
            SyncStrokes();
            if(!(rally.Active&&rally.Match!=null&&rally.Phase==RallyPhase.HumanReception))return;
            bool perfect=record.Applied&&record.Result==nameof(ShotResult.Perfect),applied=perfect||(record.Applied&&record.Result==nameof(ShotResult.Valid));
            Strokes.OnStroke(applied,perfect,applied&&strokesController.LastOpportunity==Opportunity.Volley,strokesController.LastStrokeBoast);
            missedStrokes.Record(record, strokesController.LastOpportunity, strokesController.VolleyCommitted, strokesController.LastStrokeBoast);
        }
        private void OnStrokePointEnded(PointResult result)
        {
            SyncStrokes();if(rally.Match==null)return;
            Strokes.OnPointEnded(result.Winner==PlayerId.Human);
            // The same classification as the «point-end» line, from the same state (AppBootstrap.OnUserPointEnded).
            string cause=PointEndFields.Cause(result.Cause,result.TinTouched,result.Reception);
            string bounce=PointEndFields.Bounce(rally.Rules?.ShotBounce,(app.Host.ActiveConfig??app.Config).Court);
            pointSummary.OnPoint(result.Winner,cause,bounce);
            OnPersonaPointEnded(result.Winner,cause,bounce);
            if (strokesMatch != null)
            {
                volleyPracticeEligible &= !rally.Autopilot;
                missedStrokes.EndPoint(result.Winner, result.Cause, result.Shots, result.Reception, app.Host.LaunchId, rally.SystemFaults);
            }
        }
        private Button AddPracticeOffer(VisualElement row, string drill, string name, string text)
        {
            var button = Add(row, name, text, () => { PracticeRequested?.Invoke(drill); Refresh(); });
            button.RemoveFromHierarchy();
            return TouchTarget.Extend(button,true);
        }
        private Button Add(VisualElement row,string name,string text,System.Action action)
        {
            var button=new Button(()=>{app.UserEvents?.Menu(rally.Phase==RallyPhase.MatchOver?"result":"game",name);action();}){name=name,text=text};
            button.AddToClassList("sc-button");
            row.Add(button);return button;
        }
        // The name with the energy line under it. The bar is a pure drawing: it ignores touches, has no label and no button.
        private static VisualElement NameColumn(string text,string who,EnergyBar bar)
        {
            var column=new VisualElement{name="rally-score-name-"+who,pickingMode=PickingMode.Ignore};column.AddToClassList("sc-energy-col");
            column.Add(Text(text,"sc-score-name"));
            bar.Track=new VisualElement{name="rally-energy-"+who,pickingMode=PickingMode.Ignore};bar.Track.AddToClassList("sc-energy");bar.Track.AddToClassList("sc-energy--neutral");
            bar.Track.style.display=DisplayStyle.None;
            bar.Fill=new VisualElement{name="rally-energy-"+who+"-fill",pickingMode=PickingMode.Ignore};bar.Fill.AddToClassList("sc-energy-fill");bar.Track.Add(bar.Fill);
            column.Add(bar.Track);return column;
        }
        private static void Paint(EnergyBar bar)
        {
            if(Mathf.Approximately(bar.Painted,bar.Shown))return;
            bar.Painted=bar.Shown;bar.Fill.style.width=Length.Percent(bar.Shown*100);
        }
        // Shown only in a rally or a match with fatigue on. Tone and target follow the energy; the drawn width eases in Tick.
        private void RefreshEnergy(bool active)
        {
            var fatigue=rally.FatigueSettings;
            bool on=active&&fatigue!=null&&fatigue.Enabled&&rally.HumanEnergy!=null&&rally.RivalEnergy!=null;
            if(on!=energyOn)
            {
                energyOn=on;var display=on?DisplayStyle.Flex:DisplayStyle.None;humanBar.Track.style.display=rivalBar.Track.style.display=display;
                humanBar.Tone=rivalBar.Tone=-1;if(on){humanBar.Painted=rivalBar.Painted=-1;humanBar.Shown=Mathf.Clamp01((float)(rally.HumanEnergy.Energy/100));rivalBar.Shown=Mathf.Clamp01((float)(rally.RivalEnergy.Energy/100));}
            }
            if(!on)return;
            Follow(humanBar,rally.HumanEnergy.Energy,fatigue);Follow(rivalBar,rally.RivalEnergy.Energy,fatigue);
        }
        private static void Follow(EnergyBar bar,double energy,FatigueSettings fatigue)
        {
            bar.Target=Mathf.Clamp01((float)(energy/100));int tone=fatigue.Tone(energy);
            if(tone!=bar.Tone)
            {
                bar.Tone=tone;bar.Track.EnableInClassList("sc-energy--neutral",tone==0);bar.Track.EnableInClassList("sc-energy--amber",tone==1);bar.Track.EnableInClassList("sc-energy--red",tone==2);
            }
            Paint(bar);
        }
        private static void Ease(EnergyBar bar,float dt)
        {
            if(bar.Shown==bar.Target)return;
            bar.Shown=Mathf.Abs(bar.Target-bar.Shown)<.0005f?bar.Target:bar.Shown+(bar.Target-bar.Shown)*(1-Mathf.Exp(-EnergyEaseRate*dt));
            Paint(bar);
        }
        // The diamond is 8 px turned 45 degrees: its box is 8*sqrt(2) = 11.31 px (up to 11.41 after pixel snapping), so its centre sits 5.66 px above the dash box
        // plus 0.25 px of air, which keeps the lowest tip off the dash box on every screen.
        private const float TieSize=8f,TieLift=TieSize/2+TieSize*1.4142135f/2+.25f;
        private void PlaceTie(VisualElement dash)
        {
            var box=dash.layout;if(float.IsNaN(box.x)||float.IsNaN(box.y)||box.width<=0)return;
            scoreTie.style.left=box.center.x-TieSize/2;scoreTie.style.top=box.yMin-TieLift;
        }
        private static Label Text(string text,string style){var label=new Label(text){pickingMode=PickingMode.Ignore};label.AddToClassList(style);return label;}
        private static VisualElement Chip(string style){var chip=new VisualElement{pickingMode=PickingMode.Ignore};chip.AddToClassList("sc-chip");chip.AddToClassList(style);return chip;}
        public void ToggleMode(){if(rally.Active)rally.StopMode();else rally.StartMode();Refresh();}
        public void StartMatch(){rally.StartMatch();Refresh();}
        // «Siguiente etapa» takes the primary place in front of «Revancha», which turns secondary; off, the card is main's again.
        private void ShowNextStage(bool on)
        {
            resultNext.RemoveFromHierarchy();
            resultRematch.EnableInClassList("sc-button--primary",!on);
            if(!on)return;
            resultNext.text=CareerLadder.NextStageText;
            resultActions.Insert(resultActions.IndexOf(resultRematch),resultNext);
        }
        private void ShowCareerLine(string line)
        {
            if(line.Length==0){resultCareer?.RemoveFromHierarchy();return;}
            if(resultCareer==null){resultCareer=Text("","sc-result-record");resultCareer.name="match-result-career";}
            resultCareer.text=line;
            if(resultCareer.parent==null)resultRecord.parent.Insert(resultRecord.parent.IndexOf(resultRecord)+1,resultCareer);
        }
        public void TogglePause()=>TogglePause("player");
        public void TogglePause(string reason)
        {
            app.Clock.Paused=!app.Clock.Paused;PausedByPlayer=app.Clock.Paused;
            if(PausedByPlayer){app.UserEvents?.Pause(reason);app.UserEvents?.Menu("pause","open");}Refresh();
        }
        public void ToggleDemo(){rally.Autopilot=!rally.Autopilot;Refresh();}
        private void Update(){Refresh();Tick(Mathf.Min(Time.unscaledDeltaTime,.05f));}
        private VisualElement header,nextLayer,devBar;
        private float nextBottom=float.NaN,nextSize=float.NaN,nextLeft=float.NaN,nextRight=float.NaN;
        // The button is at least 44 pt on every phone (44 u falls short on the 2x ones): panel units per point = panel height / screen pixels * pixels per point.
        // Its bottom edge is the safe bottom, plus the DEV bar when visible (the floor of the shot note), plus 2 u.
        private void PlaceNext()
        {
            var safe=serveGuideSafeArea;var root=nextLayer?.parent;
            if(safe==null||root==null)return;
            float panelHeight=root.layout.height;var screen=safe.ScreenPixels;
            if(float.IsNaN(panelHeight)||panelHeight<=0||screen.y<=0)return;
            float pixelsPerPoint=Mathf.Min(screen.x,screen.y)<1000?2:3;
            float size=Mathf.Max(44,Mathf.Ceil(44*panelHeight/screen.y*pixelsPerPoint));
            if(devBar==null)devBar=root.Q("dev-bar");
            float bar=0;
            if(devBar!=null&&devBar.resolvedStyle.display!=DisplayStyle.None&&devBar.resolvedStyle.visibility==Visibility.Visible){bar=devBar.resolvedStyle.height;if(float.IsNaN(bar))bar=0;}
            float bottom=safe.Bottom+bar+2;
            if(!Mathf.Approximately(size,nextSize)){nextSize=size;next.style.height=size;next.style.minWidth=size;}
            if(!Mathf.Approximately(bottom,nextBottom)){nextBottom=bottom;nextLayer.style.bottom=bottom;}
            if(!Mathf.Approximately(safe.Left,nextLeft)){nextLeft=safe.Left;nextLayer.style.left=safe.Left;}
            if(!Mathf.Approximately(safe.Right,nextRight)){nextRight=safe.Right;nextLayer.style.right=safe.Right;}
        }
        // The compact result card sits 8 u over the safe floor; with the DEV toggle showing it rises to 4 u over the toggle (spec 2026-12-02, 3.1).
        private VisualElement devToggle;
        private void PlaceResultFloor()=>PlaceFloor(result);
        // The same floor for the result layer and the replay layer (the replay's controls take the card's place).
        private void PlaceFloor(VisualElement layer)
        {
            if(layer==null||float.IsNaN(layer.worldBound.yMax))return;
            if(devToggle==null)devToggle=layer.parent?.Q("dev-toggle");
            // Fit() keeps the safe inset in this padding, so the 8 u go on top of it.
            float pad=Mathf.Ceil(serveGuideSafeArea.Bottom-.05f)+8;
            // Only the toggle at the foot counts: with the DEV panel open it moves to the top right, and taking it for the floor would lift the layer's content to the top.
            if(devToggle!=null&&devToggle.resolvedStyle.display!=DisplayStyle.None&&devToggle.resolvedStyle.visibility==Visibility.Visible&&!float.IsNaN(devToggle.worldBound.yMin)
                &&devToggle.worldBound.yMin>layer.worldBound.center.y)
                pad=Mathf.Max(pad,layer.worldBound.yMax-devToggle.worldBound.yMin+4);
            // The DEV bar (visible with the DEV panel open or while an experiment runs) is a floor too, as it is for «Seguir» (PlaceNext).
            if(devBar==null)devBar=layer.parent?.Q("dev-bar");
            if(devBar!=null&&devBar.resolvedStyle.display!=DisplayStyle.None&&devBar.resolvedStyle.visibility==Visibility.Visible&&!float.IsNaN(devBar.worldBound.yMin)
                &&devBar.worldBound.yMin>layer.worldBound.center.y)
                pad=Mathf.Max(pad,layer.worldBound.yMax-devBar.worldBound.yMin+4);
            if(!Mathf.Approximately(pad,layer.style.paddingBottom.value.value)){layer.style.paddingBottom=pad;}
        }
        private void PlaceBanner()
        {
            if(banner==null||header==null||banner.parent==null||float.IsNaN(header.worldBound.yMax))return;
            banner.style.top=header.worldBound.yMax-banner.parent.worldBound.yMin+28;
            PlaceReferee();
        }
        private static float Ease(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}
        private static string Capital(string text)=>string.IsNullOrEmpty(text)?text:char.ToUpperInvariant(text[0])+text.Substring(1);
        // Who made the error and what it was, from the texts Core already has.
        private static string CauseLine(PointResult point)
        {
            string cause=RallyText.Cause(point.Cause,point.Reception);
            return point.Winner.HasValue?RallyText.Player(point.Winner.Value.Other())+": "+cause:Capital(cause);
        }
        private static void Tone(VisualElement element,string prefix,int tone)
        {
            element.EnableInClassList(prefix+"--human",tone==1);element.EnableInClassList(prefix+"--rival",tone==2);element.EnableInClassList(prefix+"--none",tone==0);
        }
        private static void Pulse(Label label,float remaining)
        {
            float k=remaining>0?Mathf.Sin(Mathf.PI*(1-remaining/PulseSeconds)):0,scale=1+.5f*k;
            label.style.scale=new Scale(new Vector3(scale,scale,1));
            if(remaining>0)label.style.color=Color.Lerp(Color.white,Gold,k);else label.style.color=StyleKeyword.Null;
        }
        // Advances the HUD's own animations. It waits while the game is paused, like everything else that moves.
        public void Tick(float dt)
        {
            if(rally==null||banner==null||dt<=0||app.Clock==null||app.Clock.Paused)return;
            if(bannerAge>=0&&bannerAge<BannerInSeconds)
            {
                bannerAge=Mathf.Min(BannerInSeconds,bannerAge+dt);float k=Ease(bannerAge/BannerInSeconds);
                bannerCard.style.opacity=k;bannerCard.style.translate=new Translate(0,(1-k)*-12);
            }
            ReportHints();
            if(rally.Active&&rally.Match!=null&&rally.Phase!=RallyPhase.MatchOver)MatchSeconds+=dt;
            if(energyOn){Ease(humanBar,dt);Ease(rivalBar,dt);}
            if(pulseHuman>0){pulseHuman=Mathf.Max(0,pulseHuman-dt);Pulse(humanPoints,pulseHuman);}
            if(pulseRival>0){pulseRival=Mathf.Max(0,pulseRival-dt);Pulse(rivalPoints,pulseRival);}
            if(servePulse>0)
            {
                servePulse=Mathf.Max(0,servePulse-dt);float scale=1+1.4f*Mathf.Sin(Mathf.PI*(1-servePulse/ServePulseSeconds));
                var dot=serveShown==1?humanServe:rivalServe;dot.style.scale=new Scale(new Vector3(scale,scale,1));
            }
            TickReplay(dt);
            TickClip(dt);
            if(resultAge>=0&&resultAge<ResultInSeconds)
            {
                resultAge=Mathf.Min(ResultInSeconds,resultAge+dt);float k=Ease(resultAge/ResultInSeconds),scale=.88f+.12f*k;
                resultCard.style.opacity=k;resultCard.style.scale=new Scale(new Vector3(scale,scale,1));
                if(resultAge>=ResultInSeconds)result.SetEnabled(true);
            }
            TickReviewPrompt(dt);
        }
        private void TickReviewPrompt(float dt)
        {
            if (reviewPrompt?.Pending != true) return;
            if (!rally.Active || rally.Phase != RallyPhase.MatchOver || replayOpen || clipOpen || rally.Autopilot ||
                app.FirstRun?.Screen != FirstRunScreen.None || !app.DevHasInputFocus)
            {
                reviewPrompt.Cancel();
                return;
            }

            // Wait for the rendered card after its entrance, and leave its controls available during the wait.
            if (resultAge >= ResultInSeconds && result.style.display.value == DisplayStyle.Flex &&
                resultCard.panel != null && resultCard.resolvedStyle.visibility == Visibility.Visible &&
                resultCard.resolvedStyle.opacity >= 1f && resultCard.worldBound.width > 0 && resultCard.worldBound.height > 0)
                reviewPrompt.TickVisibleResult(rally.Match, dt);
        }

        private void ShareResult()
        {
            if (resultAge < ResultInSeconds || replayOpen || clipOpen || !rally.Active ||
                rally.Phase != RallyPhase.MatchOver || resultShare.parent == null) return;

            var game = rally.Match;
            string context = Loc.Format("result.shareRival", RivalStyle.DisplayName(rally.Style), CareerLadder.LevelName(rally.Level));
            string detail = resultFormat.text;
            int careerStage = app.FirstRun?.CareerStagePlaying ?? -1;
            if (careerStage >= 0)
            {
                var stage = CareerLadder.Stages[careerStage];
                detail = stage.Event + " · " + stage.Rival;
            }
            bool shown = ChallengeShare.ShowResult(resultTitle.text, resultScore.text, context, detail, game.Winner == PlayerId.Human);
            if (shown)
            {
                resultShareNotice.RemoveFromHierarchy();
                return;
            }
            resultShareNotice.text = Loc.Get("result.shareUnavailable");
            if (resultShareNotice.parent == null)
                resultCard.Insert(resultCard.IndexOf(resultActions) + 1, resultShareNotice);
        }

        private static string GameScores(MatchScore match)
        {
            var scores = new System.Collections.Generic.List<string>(match.CompletedGames.Count);
            foreach (var game in match.CompletedGames) scores.Add(RefereeCall.Score(game.Human, game.Rival));
            return string.Join(" · ", scores);
        }
        public PointStreak PointStreak { get; } = new PointStreak();
        // Game Center (docs/release/2026-12-22-game-center.md): once per result card of a counted match, after the records and the Camino
        // are written. A daily won first grows the run of days on the phone, signed in or not. Off an iPhone archive that carries Game
        // Center nothing is reported; not signed in, the achievements wait on the device (GameCenterService).
        private void ReportGameCenter(bool counted,bool humanWon,DailyChallenge? daily)
        {
            if(!counted)return;
            var streak=daily.HasValue&&humanWon?DailyStreakStore.RecordWin(daily.Value.Date):DailyStreakStore.Load();
            if(!GameCenterService.Active)return;
            GameCenterService.Report(AchievementRules.ForMatch(new MatchAchievementFacts(humanWon,rally.Level,rally.Match.BestOfThree,
                rally.RivalPoints,LongestRallyWon,PersonalRecords.BestStreak,CareerProgress.Load().Won,daily.HasValue,streak.Best)));
        }
        // Tally each completed point for records. A rematch or leaving clears the match totals.
        private void TrackMatch(bool active)
        {
            SyncStrokes();
            if(!active||rally.Match==null||rally.PointsPlayed<countedPoints)
            {
                MatchSeconds=0;
                LongestRally=0;LongestRallyWon=0;
                PointStreak.Reset();
                countedPoints=0;
                autopilotSeen=false;
                if(!active||rally.Match==null)
                {
                    if(!active)MenuMatch=false;
                    return;
                }
            }
            if(rally.Autopilot){autopilotSeen=true;volleyPracticeEligible=false;}
            if(rally.PointsPlayed!=countedPoints)
            {
                countedPoints=rally.PointsPlayed;
                if(rally.LastPoint.HasValue)
                {
                    var point=rally.LastPoint.Value;
                    LongestRally=Mathf.Max(LongestRally,point.Shots);
                    if(point.Winner==PlayerId.Human)LongestRallyWon=Mathf.Max(LongestRallyWon,point.Shots);
                    PointStreak.OnPoint(point.Winner);
                }
            }
        }
        // The call between points of an unfinished match, also in the human serve pause. Touches the UI only when the text changes.
        private void RefreshReferee(bool active)
        {
            bool on=RefereeOn&&active&&rally.Phase==RallyPhase.PointOver&&rally.Match!=null&&!rally.Match.Finished&&rally.LastPoint.HasValue;
            string call=on?RefereeCall.Call(rally.Match,rally.LastPoint.Value.TinTouched):"";
            if(call!=RefereeShown)
            {
                RefereeShown=call;
                referee.style.display=on?DisplayStyle.Flex:DisplayStyle.None;
                if(on)
                {
                    refereeTin.style.display=rally.LastPoint.Value.TinTouched?DisplayStyle.Flex:DisplayStyle.None;
                    refereeMatchBall.style.display=rally.Match.MatchBall?DisplayStyle.Flex:DisplayStyle.None;
                    refereeScore.text=RefereeCall.Score(rally.Match);
                }
            }
            if(on)PlaceReferee();
        }
        // Under the header, or 6 px under the serve guide's lower caption in the human serve pause. The caption's layout can be NaN on the
        // first frame the guide shows, so this runs every Refresh while shown, writes only on a change, and keeps the card invisible until valid.
        private float refereeTop=float.NaN;
        private void PlaceReferee()
        {
            if(referee==null||header==null||referee.parent==null||RefereeShown.Length==0)return;
            float top=rally.HumanServePause?serveGuideDrive.worldBound.yMax-referee.parent.worldBound.yMin+6:header.worldBound.yMax-referee.parent.worldBound.yMin+3;
            bool valid=!float.IsNaN(top)&&!float.IsInfinity(top)&&(!rally.HumanServePause||serveGuideDrive.worldBound.height>0);
            referee.style.visibility=valid?Visibility.Visible:Visibility.Hidden;
            if(valid&&!Mathf.Approximately(top,refereeTop)){refereeTop=top;referee.style.top=top;}
        }
        // Called every frame: it touches the UI only when what it shows changed, so an idle HUD costs nothing.
        public void Refresh()
        {
            if(rally==null||toggle==null)return;
            bool active=rally.Active,canStart=active||rally.CanStart,paused=app.Clock!=null&&app.Clock.Paused,auto=rally.Autopilot,dev=app.DevTools;
            if(!paused)PausedByPlayer=false;
            int key=(active?1:0)|(canStart?2:0)|(paused?4:0)|(auto?8:0)|((int)rally.Phase<<4)|(dev?1<<10:0);
            if(key!=buttons)
            {
                header.EnableInClassList("sc-header--match",active&&!dev);
                buttons=key;
                toggle.text=active?"Práctica":"Rally";toggle.SetEnabled(canStart);
                var visible=active?DisplayStyle.Flex:DisplayStyle.None;
                pause.style.display=score.style.display=visible;
                // 2026-12-04: the strokes-and-turn line is a developer line, like the title, the FPS and the build version.
                status.style.display=active&&dev?DisplayStyle.Flex:DisplayStyle.None;
                // First run: mode switch, demo, mid-match rematch and the dev title are developer controls; a prod
                // player reaches the match from the start menu and sees only score, pause and "Seguir".
                toggle.style.display=dev?DisplayStyle.Flex:DisplayStyle.None;
                rematch.style.display=demo.style.display=active&&dev?DisplayStyle.Flex:DisplayStyle.None;
                match.style.display=active||!dev?DisplayStyle.None:DisplayStyle.Flex;match.SetEnabled(canStart);
                if(bootTitle!=null)bootTitle.text=dev?DevTitle:PlayerTitle;
                if(fps!=null)fps.style.display=dev?DisplayStyle.Flex:DisplayStyle.None;
                if(buildLabel!=null)buildLabel.style.display=dev?DisplayStyle.Flex:DisplayStyle.None;
                leave.style.display=dev?DisplayStyle.Flex:DisplayStyle.None;
                // "Seguir" skips the pause between points (spec 5.2: the pause can be skipped); it hides while the player's pause card is open (spec 2026-12-01, P2).
                next.style.display=active&&rally.Phase==RallyPhase.PointOver&&!PausedByPlayer?DisplayStyle.Flex:DisplayStyle.None;
                pause.text=Loc.Get(paused?"hud.resume":"hud.pause");demo.text=auto?"Demo: sí":"Demo: no";
            }
            if(next.style.display.value==DisplayStyle.Flex)PlaceNext();
            if(resultShown>0)PlaceResultFloor();
            TrackMatch(active);
            var series=rally.Match?.IsSeries==true?rally.Match:null;
            (int Human,int Rival,bool Career)? games=active&&series!=null
                ?(series.HumanGames,series.RivalGames,rally.Stage!=null):null;
            if(shownGames!=games)
            {
                shownGames=games;
                seriesScore.style.display=games?.Career==false?DisplayStyle.Flex:DisplayStyle.None;
                careerSeriesScore.style.display=games?.Career==true?DisplayStyle.Flex:DisplayStyle.None;
                if(games.HasValue)
                {
                    var (humanGames,rivalGames,career)=games.Value;
                    var label=career?careerSeriesScore:seriesScore;
                    label.text=Loc.Format(career?"career.series":"hud.games",humanGames,rivalGames);
                }
            }
            // Score, server dot and result card: touched only when their value changes.
            int over=active&&rally.Phase==RallyPhase.MatchOver&&rally.Match!=null&&rally.Match.Winner.HasValue?(rally.Match.Winner.Value==PlayerId.Human?1:2):0;
            if(over!=resultShown)
            {
                result.SetEnabled(false);
                resultFormat.RemoveFromHierarchy();
                resultFormat.text="";
                resultShare.RemoveFromHierarchy();
                resultShareNotice.RemoveFromHierarchy();
                resultAge=-1;
                ShowGraduation(false);
                LeaveClip();
                resultShown=over;result.style.display=over!=0&&!replayOpen?DisplayStyle.Flex:DisplayStyle.None;
                if(over!=0)
                {
                    // The card and its scrim start under the header, whose buttons stay usable.
                    var header=result.parent.Q("boot-header");
                    if(header!=null&&!float.IsNaN(header.worldBound.yMax))result.style.top=header.worldBound.yMax-result.parent.worldBound.yMin+8;
                    resultTitle.text=Loc.Get(over==1?"result.won":"result.lost");
                    int resultHuman=series?.HumanGames??rally.Match.Human;
                    int resultRival=series?.RivalGames??rally.Match.Rival;
                    resultScore.text=resultHuman+" – "+resultRival;
                    var daily=app.FirstRun?.DailyPlaying;
                    resultFormat.text=series!=null?Loc.Format("result.games",GameScores(series)):
                        daily.HasValue?Loc.Format("daily.result",daily.Value.DateLabel):"";
                    if(resultFormat.text.Length>0)resultCard.Insert(resultCard.IndexOf(resultLast),resultFormat);
                    resultKicker.text=Loc.Get(over==1?"result.victory":"result.defeat");
                    resultCard.EnableInClassList("sc-result-card--won",over==1);resultCard.EnableInClassList("sc-result-card--lost",over==2);
                    bool hasLast=rally.LastPoint.HasValue;resultLast.style.display=hasLast?DisplayStyle.Flex:DisplayStyle.None;
                    if(hasLast)resultLast.text=Loc.Format("result.lastPoint",CauseLine(rally.LastPoint.Value));
                    bool extended=ExtendedCardOn;
                    string pointLine=extended?pointSummary.Line:"";resultSummary.text=pointLine;resultSummary.style.display=pointLine.Length>0?DisplayStyle.Flex:DisplayStyle.None;
                    resultDuration.style.display=resultLongest.style.display=extended?DisplayStyle.Flex:DisplayStyle.None;
                    resultDuration.text=Loc.Format("result.duration",DurationText(MatchSeconds));resultLongest.text=Loc.Format("result.longestRally",StrokesText(LongestRally));
                    resultRematch.text=resultRematchText=extended?RematchText(over==1,resultHuman,resultRival):Loc.Get("result.rematch");
                    var summary=new MatchSummary(over==1,rally.Level,rally.Match.Human,rally.Match.Rival,LongestRally,MatchSeconds,Strokes.Perfects,Strokes.BoastWinners,Strokes.Volleys,pointStreak:PointStreak.Best);
                    bool counted=MenuMatch&&!autopilotSeen&&!rally.Autopilot;
                    if(counted)
                    {
                        resultShare.text=Loc.Get("result.shareCard");
                        resultActions.Insert(resultActions.IndexOf(resultMenu),resultShare);
                    }
                    reviewPrompt?.ObserveResult(rally.Match,counted);
                    var broken=counted?PersonalRecords.Apply(summary,rally.Match.IsStandardGame):null;
                    string careerLine=app.FirstRun?.CareerResult(over==1,counted)??"";ShowCareerLine(careerLine);ShowPersonaLine(over==1);ShowTitanReward(summary,counted);ShowNextStage(over==1&&app.FirstRun?.CareerNextStageReady==true);
                    ShowChallenge(counted,rally.Match.Human,rally.Match.Rival);
                    ReportGameCenter(counted,over==1,daily);
                    string highlight=extended?summary.StrokeOfTheMatchLine:"";resultHighlight.text=highlight;resultHighlight.style.display=highlight.Length>0?DisplayStyle.Flex:DisplayStyle.None;
                    string recordLine=PersonalRecords.CardLine(broken);resultRecord.text=recordLine;resultRecord.style.display=recordLine.Length>0?DisplayStyle.Flex:DisplayStyle.None;
                    ShowGraduation(over==1);
                    ShowSides(extended);
                    resultAge=0;resultCard.style.opacity=0;
                    resultCard.style.scale=new Scale(new Vector3(.88f,.88f,1));
                }
            }
            PracticeOffer practiceOffer = PracticeOffer.None;
            if (over != 0)
            {
                if (ReferenceEquals(rally.Match, ReceptionPracticeMatch)) practiceOffer = PracticeOffer.Reception;
                else if (app.FirstRun?.TryShowVolleyPractice() == true) practiceOffer = PracticeOffer.Volley;
            }
            if (practiceOffer != practiceShown)
            {
                practiceShown = practiceOffer;
                ShowPracticeOffer(practiceOffer);
            }
            // Banner: built once per finished point, hidden the moment play resumes or the match ends.
            int point=active&&rally.Phase==RallyPhase.PointOver&&rally.LastPoint.HasValue?rally.PointsPlayed:-1;
            if(point!=bannerPoint)
            {
                bannerPoint=point;
                if(point<0){bannerAge=-1;ShowBannerAssist(false);}
                else
                {
                    var ended=rally.LastPoint.Value;int tone=!ended.Winner.HasValue?0:ended.Winner.Value==PlayerId.Human?1:2;
                    bool gameEnded=rally.Match?.BetweenGames==true;
                    bannerTitle.text=Loc.Get(gameEnded?(tone==1?"banner.yourGame":"banner.rivalGame"):
                        tone==1?"banner.yourPoint":tone==2?"banner.rivalPoint":"banner.noPoint");
                    bannerCause.text=CauseLine(ended)+" · "+StrokesText(ended.Shots);
                    bool serves=rally.Match!=null&&!rally.Match.Finished;bannerNext.style.display=serves?DisplayStyle.Flex:DisplayStyle.None;
                    if(serves)bannerNext.text=Loc.Format("banner.serves",RallyText.Player(rally.Match.Server),RallyText.Box(rally.Match.Box));
                    if(tone!=bannerTone){bannerTone=tone;Tone(bannerCard,"sc-banner",tone);}
                    ShowBannerAssist(true);
                    PlaceBanner();
                    bannerAge=0;bannerCard.style.opacity=0;bannerCard.style.translate=new Translate(0,-12);
                }
            }
            SyncBannerAssist();
            bool showServeGuide = rally.HumanServePause;
            banner.style.display = point >= 0 && !showServeGuide ? DisplayStyle.Flex : DisplayStyle.None;
            RefreshReferee(active);
            RefreshVsPlate();
            Hints.Observe();
            RefreshHints(point >= 0 && !showServeGuide, showServeGuide);
            RefreshServeGuide(showServeGuide);
            ReportHints();
            RefreshEnergy(active);
            RefreshReplay();
            RefreshStaminaNote(showServeGuide,paused);
            RefreshPersonaNote(paused);
            PlaceSides();
            TickChallenge();
            if(!active)
            {
                shown=null;phase=(RallyPhase)(-1);scoreHuman=scoreRival=-1;
                if(pulseHuman>0||pulseRival>0){pulseHuman=pulseRival=0;Pulse(humanPoints,0);Pulse(rivalPoints,0);}
                return;
            }
            // A point just won makes its digit pulse; a reset to zero (rematch) does not.
            int liveHuman=series?.Human??rally.HumanPoints,liveRival=series?.Rival??rally.RivalPoints;
            if(scoreHuman!=liveHuman){if(scoreHuman>=0&&liveHuman>scoreHuman)pulseHuman=PulseSeconds;scoreHuman=liveHuman;humanPoints.text=scoreHuman.ToString();}
            if(scoreRival!=liveRival){if(scoreRival>=0&&liveRival>scoreRival)pulseRival=PulseSeconds;scoreRival=liveRival;rivalPoints.text=scoreRival.ToString();}
            int tie=rally.Match!=null&&rally.Match.TiedAtTarget?1:0;
            if(tie!=tieShown){tieShown=tie;scoreTie.style.display=tie==1?DisplayStyle.Flex:DisplayStyle.None;}
            // The rival's style in a match (design 2026-11-19), under «RIVAL» on the scoreboard.
            string name=rally.Match!=null?RivalStyle.DisplayName(rally.Style):"";
            if(name!=rivalNameShown){rivalNameShown=name;rivalName.text=name;rivalName.style.display=name.Length>0?DisplayStyle.Flex:DisplayStyle.None;}
            int serve=rally.Match==null?0:rally.Match.Server==PlayerId.Human?1:2;
            if(serve!=serveShown)
            {
                serveShown=serve;
                humanServe.style.visibility=serve==1?Visibility.Visible:Visibility.Hidden;rivalServe.style.visibility=serve==2?Visibility.Visible:Visibility.Hidden;
            }
            var rules=rally.Rules;
            // Rebuild the line only when something it shows changed.
            if(shown!=null&&phase==rally.Phase&&human==liveHuman&&rival==liveRival&&shots==rules.Shots&&toHit==rules.ToHit&&played==rally.PointsPlayed)return;
            // A new point in a match: the server's dot pulses once.
            if(phase==RallyPhase.PointOver&&rally.Phase!=RallyPhase.PointOver&&rally.Phase!=RallyPhase.MatchOver&&rally.Match!=null)servePulse=ServePulseSeconds;
            phase=rally.Phase;human=liveHuman;rival=liveRival;shots=rules.Shots;toHit=rules.ToHit;played=rally.PointsPlayed;
            var last=rally.LastPoint;var game=rally.Match;
            shown=phase==RallyPhase.MatchOver&&game!=null&&game.Winner.HasValue?RallyText.MatchOver(game.Winner.Value,series?.HumanGames??game.Human,series?.RivalGames??game.Rival)
                :phase==RallyPhase.PointOver&&last.HasValue?RallyText.Point(last.Value.Winner,last.Value.Cause,last.Value.Reception,last.Value.Shots,human,rival)
                :game!=null?(played==0?RallyText.RivalIntro(rally.Style)+" · ":"")+RallyText.LiveMatch(human,rival,shots,toHit,game.Server,game.Box)
                :RallyText.Live(human,rival,shots,toHit);
            status.text=shown;
        }
    }
}
