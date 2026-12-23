using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Rally
{
    // Best-point replay, PR 5 (spec 2026-12-04-repeticion-mejor-punto, 4 and 8): the «Ver repetición» line of the result card and the layer shown while the
    // replay plays. VIEW ONLY: it asks ReplayPlayer to play the best point the recorder kept, and listens to its Ended; it calls no game state.
    // The card is never rebuilt: while the replay plays the card's layer is hidden, and when it ends (seen, skipped or cut) the same elements come back.
    // The entry is a pill OUTSIDE the card (layout decision of 6 dec, spec 2026-12-02-tarjeta-compacta-saludo 3.4): the card keeps the size it has in main,
    // so it never covers a body. It is a child of the result layer, hung under the header (the free strip between the header and the bodies, 203 u or more
    // on every phone and card state: measure2/) and it goes where the replay's tag appears, so pressing it turns it into that tag.
    // It shows only with a best point, never for the autopilot or the Demo (8.6), and it is enabled only after the racket greeting (8.7).
    // The buttons of the replay write no «menu» line: the only line the replay adds is «replay» (8.8), when it ends.
    public sealed partial class RallyHud
    {
        public static string ReplayBestLabel=>Loc.Get("replay.best");
        public static string ReplayLongestLabel=>Loc.Get("replay.longest");
        public static string ReplayOpenText=>Loc.Get("replay.open");
        public static string ReplaySlowText=>Loc.Get("replay.slow");
        public static string ReplaySkipText=>Loc.Get("replay.skip");
        // RAL-210: the name of the camera on the air, under the replay's title.
        public static string ReplayCameraText(ReplayAngle angle)=>Loc.Get(angle==ReplayAngle.GlassCorner?"replay.camera.glassCorner":angle==ReplayAngle.CourtLevel?"replay.camera.courtLevel":"replay.camera.backGlass");
        private VisualElement replayRow,replayLayer,replayDot;
        private Button replayButton,replaySlowButton,replaySkipButton;
        private Label replayKind,replayPoint,replayTitle,replayCamera;private VisualElement replayCameraRow;
        private ReplayPlayer replayPlayer;private ReplayRecorder replayRecorder;private RacketGreetingPose replayGreeting;
        private bool replayOpen,replaySlow;private int replayKey=-1;private ReplayAngle? replayAngleShown;private float replayFade=1f;private string replayKindShown,replayPointShown;
        // Read-out for the tests: the replay layer is up.
        public bool ReplayOpen=>replayOpen;

        // The pill of the result layer: what replay it is (best point or longest rally, point and strokes) and the button that opens it.
        private void BuildReplayRow(VisualElement layer)
        {
            replayRow=new VisualElement{name="match-result-replay-row",pickingMode=PickingMode.Position};replayRow.AddToClassList("sc-replay-row");replayRow.style.display=DisplayStyle.None;layer.Add(replayRow);
            // The gesture filter (GesturePreview.OverUi) lets no touch through that lands on a Button, so a finger on the pill's background or labels would start a
            // gesture. A transparent Button behind the content, as big as the pill, takes those touches (the labels ignore picking and fall through to it).
            // It does nothing: no click handler, not focusable.
            var hit=new Button{name="match-result-replay-hit",focusable=false,clickable=null};hit.RemoveFromClassList("unity-button");hit.AddToClassList("sc-replay-hit");replayRow.Add(hit);
            var text=new VisualElement{pickingMode=PickingMode.Ignore};text.AddToClassList("sc-replay-text");replayRow.Add(text);
            replayKind=Text("","sc-replay-kind");replayKind.name="match-result-replay-kind";text.Add(replayKind);
            replayPoint=Text("","sc-replay-point");replayPoint.name="match-result-replay-point";text.Add(replayPoint);
            // Like the buttons of the card, but with no «menu» line: the metric of the replay is its own line, written when it ends.
            var buttons=new VisualElement{name="match-result-replay-buttons",pickingMode=PickingMode.Ignore};buttons.AddToClassList("sc-replay-buttons");replayRow.Add(buttons);
            replayButton=PlainButton(buttons,"match-result-replay",ReplayOpenText,OpenReplay);replayButton.AddToClassList("sc-replay-open");TouchTarget.Extend(replayButton,true);
            BuildClipButton(replayRow,buttons); // «Compartir video», beside it (RallyHud.Clip.cs)
        }
        // The layer shown while it plays: a tag under the header and the two controls at the bottom (the thumb zone), over the court.
        private void BuildReplayLayer(VisualElement top)
        {
            replayLayer=new VisualElement{name="match-replay",pickingMode=PickingMode.Ignore};replayLayer.AddToClassList("sc-replay-layer");replayLayer.style.display=DisplayStyle.None;top.Add(replayLayer);
            app.GetComponent<SafeAreaLayout>()?.Fit(replayLayer,float.NaN,0);
            var tag=new VisualElement{name="match-replay-tag",pickingMode=PickingMode.Ignore};tag.AddToClassList("sc-replay-tag");replayLayer.Add(tag);
            replayDot=new VisualElement{name="match-replay-dot",pickingMode=PickingMode.Ignore};replayDot.AddToClassList("sc-replay-dot");tag.Add(replayDot);
            // The title and, under it, the camera on the air: a red tally bar and its name (RAL-210), as a broadcast marks the live camera.
            var column=new VisualElement{pickingMode=PickingMode.Ignore};column.AddToClassList("sc-replay-tag-text");tag.Add(column);
            replayTitle=Text("","sc-replay-title");replayTitle.name="match-replay-title";column.Add(replayTitle);
            var cameraRow=new VisualElement{name="match-replay-camera",pickingMode=PickingMode.Ignore};cameraRow.AddToClassList("sc-replay-camera");column.Add(cameraRow);replayCameraRow=cameraRow;
            var tally=new VisualElement{name="match-replay-tally",pickingMode=PickingMode.Ignore};tally.AddToClassList("sc-replay-tally");cameraRow.Add(tally);
            replayCamera=Text("","sc-replay-camera-name");replayCamera.name="match-replay-camera-name";cameraRow.Add(replayCamera);
            var bar=new VisualElement{name="match-replay-card",pickingMode=PickingMode.Ignore};bar.AddToClassList("sc-replay-card");replayLayer.Add(bar);
            replaySlowButton=TouchTarget.Extend(PlainButton(bar,"match-replay-slow",ReplaySlowText,ToggleReplaySlow));
            replaySkipButton=PlainButton(bar,"match-replay-skip",ReplaySkipText,SkipReplay);replaySkipButton.AddToClassList("sc-button--primary");TouchTarget.Extend(replaySkipButton);
        }
        private static Button PlainButton(VisualElement parent,string name,string text,System.Action action)
        {
            var button=new Button(action){name=name,text=text};button.AddToClassList("sc-button");parent.Add(button);return button;
        }

        private void ResolveReplay()
        {
            if(replayPlayer==null){replayPlayer=app.GetComponent<ReplayPlayer>();if(replayPlayer!=null)replayPlayer.Ended+=OnReplayEnded;}
            if(replayRecorder==null)replayRecorder=app.GetComponent<ReplayRecorder>();
        }
        private void UnhookReplay(){if(replayPlayer!=null)replayPlayer.Ended-=OnReplayEnded;}
        // The greeting is what the button waits for; with the greeting switched off (DEV) there is nothing to wait for.
        private bool GreetingOver()
        {
            if(!RacketGreetingPose.Enabled)return true;
            if(replayGreeting==null&&app.Players!=null&&app.Players.Human!=null)replayGreeting=app.Players.Human.GetComponentInChildren<RacketGreetingPose>(true);
            return replayGreeting!=null&&replayGreeting.Finished;
        }
        // eligible: the line shows (a best point of a match the human played, on the result card). ready: the button works too.
        private void ReplayState(out bool eligible,out bool ready)
        {
            ResolveReplay();
            eligible=resultShown>0&&replayPlayer!=null&&replayRecorder!=null&&!autopilotSeen&&!rally.Autopilot
                &&replayRecorder.Tally.HasSelection&&!replayRecorder.Recording&&replayRecorder.Best!=null&&replayRecorder.Best.Count>=2;
            ready=eligible&&!replayOpen&&!clipOpen&&GreetingOver();
        }
        // Called every frame from Refresh: touches the UI only when what it shows changed.
        private void RefreshReplay()
        {
            if(replayRow==null)return;
            // The Demo switched on under an open replay (DEV button, spec 8.6): the autopilot has no replay, so it is cut and the card comes back.
            if(replayOpen&&replayPlayer!=null&&(rally.Autopilot||autopilotSeen))replayPlayer.Cut();
            ReplayState(out bool eligible,out bool ready);
            int key=(eligible?1:0)|(ready?2:0);
            if(key!=replayKey){replayKey=key;replayRow.style.display=eligible?DisplayStyle.Flex:DisplayStyle.None;replayButton.SetEnabled(ready);}
            if(eligible)
            {
                var tally=replayRecorder.Tally;
                string kind=tally.Kind==BestPointKind.LongestRally?ReplayLongestLabel:ReplayBestLabel,point=Loc.Format("replay.point",tally.PointNumber,StrokesText(tally.Shots));
                if(kind!=replayKindShown){replayKindShown=kind;replayKind.text=kind;}
                if(point!=replayPointShown){replayPointShown=point;replayPoint.text=point;}
            }
            if(replayOpen){PlaceFloor(replayLayer);RefreshReplayCamera();}
            RefreshClip(eligible,ready);
        }
        // The name of the camera on the air changes only at a cut; the new name fades in (TickReplay).
        private void RefreshReplayCamera()
        {
            if(replayPlayer==null)return;
            var angle=replayPlayer.Angle;
            if(replayAngleShown==angle)return;
            replayAngleShown=angle;replayCamera.text=ReplayCameraText(angle);replayFade=0f;replayCameraRow.style.opacity=0f;
        }

        private void OpenReplay()
        {
            ReplayState(out _,out bool ready);
            if(!ready)return;
            var tally=replayRecorder.Tally;
            string kind=tally.Kind==BestPointKind.LongestRally?"longest":"best";int point=tally.PointNumber,shots=tally.Shots;
            if(!replayPlayer.PlayBest(ReplayPlayer.NormalSpeed,autoSlow:true))return;
            replayOpen=true;replaySlow=false;replaySlowButton.RemoveFromClassList("sc-replay-slow--on");
            // The metrics keep the match this replay was opened on, whatever the match id becomes before it ends.
            app.UserEvents?.BeginReplay(kind,point,shots);
            replayTitle.text=Loc.Format("replay.title",point,StrokesText(shots));
            replayAngleShown=null;RefreshReplayCamera();
            // Like the result layer: it starts under the header, whose buttons stay usable.
            var head=replayLayer.parent.Q("boot-header");
            if(head!=null&&!float.IsNaN(head.worldBound.yMax))replayLayer.style.top=head.worldBound.yMax-replayLayer.parent.worldBound.yMin+8;
            result.style.display=DisplayStyle.None;replayLayer.style.display=DisplayStyle.Flex;
            replayKey=-1;
        }
        private void ToggleReplaySlow()
        {
            if(!replayOpen||replayPlayer==null)return;
            bool next=!replaySlow;
            if(!replayPlayer.SetSpeed(next?ReplayPlayer.SlowSpeed:ReplayPlayer.NormalSpeed))return;
            replaySlow=next;if(next)app.UserEvents?.ReplaySlowUsed();replaySlowButton.EnableInClassList("sc-replay-slow--on",next);
        }
        private void SkipReplay(){if(replayOpen&&replayPlayer!=null)replayPlayer.Cut();}
        // Seen to the end, skipped, or cut by a new point, a mode change or the Demo: the card comes back as it was (if the match is still over) and the line is written.
        private void OnReplayEnded(bool completed)
        {
            if(!replayOpen)return;
            replayOpen=false;replayKey=-1;
            replayLayer.style.display=DisplayStyle.None;
            result.style.display=resultShown>0&&rally.Active&&rally.Phase==RallyPhase.MatchOver?DisplayStyle.Flex:DisplayStyle.None;
            app.UserEvents?.EndReplay(!completed);
        }
        // The recording mark beats slowly while the replay plays (the one thing in the layer that moves by itself).
        private void TickReplay(float dt)
        {
            if(!replayOpen)return;
            replayPulse+=dt;replayDot.style.opacity=.55f+.45f*(.5f+.5f*Mathf.Sin(replayPulse*Mathf.PI*1.6f));
            if(replayFade<1f){replayFade=Mathf.Min(1f,replayFade+dt/ReplayCameraFadeSeconds);replayCameraRow.style.opacity=replayFade;}
        }
        private float replayPulse;
        private const float ReplayCameraFadeSeconds=.18f;
    }
}
