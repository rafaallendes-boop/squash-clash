using SquashClash.Runtime.App;
using SquashClash.Core.Localization;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Shot;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Rally
{
    // «Golpe asistido», rhythm guide (spec 2026-12-20-assisted-rhythm-guide.md): the one-line diagnosis in the point banner (§6) and the
    // offer to play without help on the result card (§7), and on that same card, once taken, the line that confirms it. The rows are built
    // the first time they are needed and sit in the tree only while they show, so a card or a banner without them keeps main's tree.
    public sealed partial class RallyHud
    {
        private AssistedCoach assistCoach;
        private VisualElement bannerAssist,resultAssist,resultAssistDone;private readonly VisualElement[] bannerAssistDots=new VisualElement[3];
        private Label bannerAssistText,resultAssistText,resultAssistDoneText;private Button resultAssistOff;
        private AssistedCoach Coach=>assistCoach!=null?assistCoach:assistCoach=app.GetComponent<AssistedCoach>();
        // Under the cause and the server, above a first-match hint: what broke in the last stroke, with the dots of how far it got.
        private void ShowBannerAssist(bool pause)
        {
            var miss=pause&&Coach!=null&&AssistedShot.Enabled?Coach.PointMiss:RhythmMiss.None;
            if(miss==RhythmMiss.None){bannerAssist?.RemoveFromHierarchy();return;}
            if(bannerAssist==null)
            {
                bannerAssist=new VisualElement{name="rally-banner-assist",pickingMode=PickingMode.Ignore};bannerAssist.AddToClassList("sc-banner-assist");
                var row=new VisualElement{pickingMode=PickingMode.Ignore};row.AddToClassList("sc-rhythm-dots");bannerAssist.Add(row);
                for(int i=0;i<bannerAssistDots.Length;i++)
                {
                    bannerAssistDots[i]=new VisualElement{pickingMode=PickingMode.Ignore};
                    bannerAssistDots[i].AddToClassList("sc-rhythm-dot");bannerAssistDots[i].AddToClassList("sc-rhythm-dot--"+(i+1));row.Add(bannerAssistDots[i]);
                }
                bannerAssistText=Text("","sc-banner-assist-text");bannerAssistText.name="rally-banner-assist-text";bannerAssist.Add(bannerAssistText);
            }
            int lit=RhythmGuide.MissDots(miss);
            for(int i=0;i<bannerAssistDots.Length;i++)bannerAssistDots[i].EnableInClassList("sc-rhythm-dot--on",i<lit);
            bannerAssistText.text=Loc.Get(RhythmGuide.MissKey(miss));
            if(bannerAssist.parent!=bannerCard)bannerCard.Insert(bannerCard.IndexOf(bannerHint),bannerAssist);
        }
        // Switched off in the pause between points (spec 2026-12-21 §3.3): the row leaves the banner at once. Prefs are read only while it shows.
        private void SyncBannerAssist(){if(bannerAssist!=null&&bannerAssist.parent!=null&&!AssistedShot.Enabled)bannerAssist.RemoveFromHierarchy();}
        // Above the action row of a match the coach marked: one quiet line and one button. Every card change starts without either row.
        private void ShowGraduation(bool won)
        {
            resultAssistDone?.RemoveFromHierarchy();
            bool offer=won&&Coach!=null&&Coach.GraduationMatch!=null&&ReferenceEquals(Coach.GraduationMatch,rally.Match);
            if(!offer){resultAssist?.RemoveFromHierarchy();return;}
            if(resultAssist==null)
            {
                resultAssist=new VisualElement{name="match-result-assist",pickingMode=PickingMode.Ignore};resultAssist.AddToClassList("sc-result-assist");
                resultAssistText=Text("","sc-result-assist-text");resultAssistText.name="match-result-assist-text";resultAssist.Add(resultAssistText);
                resultAssistOff=Add(resultAssist,"match-result-assist-off","",TakeGraduation);
                resultAssistOff.AddToClassList("sc-result-assist-off");TouchTarget.Extend(resultAssistOff,true);
            }
            resultAssistText.text=Loc.Get("result.assistInvite");resultAssistOff.text=Loc.Get("result.assistOff");
            if(resultAssist.parent!=resultCard)resultCard.Insert(resultCard.IndexOf(resultActions),resultAssist);
        }
        // «Jugar sin ayuda»: the assist goes off, the offer leaves this card (C2) and in its place, on the same card, the line of the
        // Ajustes switch confirms it, «Golpe asistido: no» (§7). Same row style, without the button, so the card does not jump.
        private void TakeGraduation()
        {
            Coach.PlayWithoutAssist();
            if(resultAssist.parent!=resultCard)return;
            int at=resultCard.IndexOf(resultAssist);resultAssist.RemoveFromHierarchy();
            if(resultAssistDone==null)
            {
                resultAssistDone=new VisualElement{name="match-result-assist-done",pickingMode=PickingMode.Ignore};resultAssistDone.AddToClassList("sc-result-assist");
                resultAssistDoneText=Text("","sc-result-assist-text");resultAssistDoneText.name="match-result-assist-done-text";resultAssistDone.Add(resultAssistDoneText);
            }
            resultAssistDoneText.text=Loc.Get("settings.assistedOff");
            resultCard.Insert(at,resultAssistDone);
        }
    }
}
