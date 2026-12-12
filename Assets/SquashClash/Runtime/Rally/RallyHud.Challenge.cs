using SquashClash.Core.Localization;
using SquashClash.Runtime.App;
using UnityEngine;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Rally
{
    // «Reto entre compañeros» (docs/reviews/2026-12-11-reto.md) on the result card: the «Retar a un amigo» button and, on a match started from
    // a friend's code, the line that compares both scores. The menu flow decides both (FirstRunFlow.ChallengeToShare / ChallengeLine): only a
    // counted menu match against the rival, never the autopilot, the Demo or a drill. Pressing the button sends the text (ChallengeShare) and
    // shows «Copiado» over the card for a moment. The button is a row of its own under the card's buttons, so the other buttons keep their row.
    // Like the stage line (ShowCareerLine), the line, the row and «Copiado» sit in the card only while they show: any other card keeps main's tree.
    public sealed partial class RallyHud
    {
        public const float ChallengeCopiedSeconds=2.5f;
        private VisualElement resultChallengeCard,resultChallengeRow;private Button resultChallenge;private Label resultChallengeLine,resultCopied;
        private float copiedUntil=-1;
        // Read-outs for the tests: the text the button sends ("" when it does not show) and whether «Copiado» shows.
        public string ChallengeShareText {get;private set;}="";
        public bool ChallengeCopiedShown=>resultCopied!=null&&resultCopied.style.display.value==DisplayStyle.Flex;
        // The comparison line sits with the card's other result lines; the button row and the toast go after the buttons.
        private void BuildChallengeLine(VisualElement card)
        {
            resultChallengeCard=card;
            resultChallengeLine=Text("","sc-result-record");resultChallengeLine.name="match-result-challenge-line";
        }
        private void BuildChallengeRow(VisualElement card)
        {
            resultChallengeRow=new VisualElement{name="match-result-challenge-row",pickingMode=PickingMode.Ignore};resultChallengeRow.AddToClassList("sc-result-buttons");resultChallengeRow.AddToClassList("sc-challenge-row");
            resultChallenge=Add(resultChallengeRow,"match-result-challenge",Loc.Get("result.challenge"),ShareChallenge);
            resultCopied=Text(Loc.Get("challenge.copied"),"sc-challenge-toast");resultCopied.name="match-result-copied";resultCopied.style.display=DisplayStyle.None;
        }
        // Once per finished match, when the card fills in.
        private void ShowChallenge(bool counted,int human,int rival)
        {
            var flow=app.FirstRun;
            ChallengeShareText=flow!=null?flow.ChallengeToShare(counted,human,rival)??"":"";
            if(ChallengeShareText.Length==0){resultChallengeRow.RemoveFromHierarchy();resultCopied.RemoveFromHierarchy();}
            else if(resultChallengeRow.parent==null)
            {
                resultChallenge.text=Loc.Get("result.challenge");
                resultCopied.text=Loc.Get("challenge.copied");
                resultChallengeCard.Add(resultChallengeRow);
                resultChallengeCard.Add(resultCopied);
            }
            string line=flow!=null?flow.ChallengeLine(counted,human,rival):"";
            resultChallengeLine.text=line;
            if(line.Length==0)resultChallengeLine.RemoveFromHierarchy();
            else if(resultChallengeLine.parent==null)
            {
                // Under the card's other result lines: after the stage line when it shows, else after the record.
                var after=resultCareer!=null&&resultCareer.parent==resultChallengeCard?(VisualElement)resultCareer:resultRecord;
                resultChallengeCard.Insert(resultChallengeCard.IndexOf(after)+1,resultChallengeLine);
            }
            copiedUntil=-1;resultCopied.style.display=DisplayStyle.None;
        }
        private void ShareChallenge()
        {
            if(ChallengeShareText.Length==0)return;
            copiedUntil=Time.unscaledTime+ChallengeCopiedSeconds;resultCopied.style.display=DisplayStyle.Flex;
            ChallengeShare.Send(ChallengeShareText);
        }
        private void TickChallenge()
        {
            if(copiedUntil<0||Time.unscaledTime<copiedUntil)return;
            copiedUntil=-1;resultCopied.style.display=DisplayStyle.None;
        }
    }
}
