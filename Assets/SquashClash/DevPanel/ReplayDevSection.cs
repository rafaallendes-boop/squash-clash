using SquashClash.Runtime.App;
using SquashClash.Runtime.Visual;
using UnityEngine.UIElements;
namespace SquashClash.DevPanel
{
    // DEV only (asmdef SQUASH_DEV || UNITY_EDITOR): the only way to start the best-point replay in this PR (Repetición PR 4). It plays the best point the
    // recorder kept, at 1x or 0.5x, and cuts it. The shipping entry (the «Ver repetición» button) is PR 5. Not persisted; no new text for the player.
    public sealed class ReplayDevSection
    {
        public VisualElement Root {get;}=new Foldout{name="replay-dev-section",text="Repetición del mejor punto (DEV)",value=true};
        public ReplayDevSection(AppBootstrap app)
        {
            Root.style.flexShrink=0;
            var help=new Label("Reproduce el mejor punto del partido en curso (o del último). Sin mejor punto o con un punto grabándose, no hace nada.");
            help.style.whiteSpace=WhiteSpace.Normal;Root.Add(help);
            var row=new VisualElement();row.style.flexDirection=FlexDirection.Row;row.style.flexShrink=0;Root.Add(row);
            Add(row,"replay-dev-play","Repetición 1×",()=>DevControlLog.Try(app,"replay-dev-play",()=>Player(app)?.PlayBest(ReplayPlayer.NormalSpeed)??false));
            Add(row,"replay-dev-slow","Repetición 0,5×",()=>DevControlLog.Try(app,"replay-dev-slow",()=>Player(app)?.PlayBest(ReplayPlayer.SlowSpeed)??false));
            Add(row,"replay-dev-cut","Cortar",()=>DevControlLog.Run(app,"replay-dev-cut",()=>Player(app)?.Cut()));
        }
        private static ReplayPlayer Player(AppBootstrap app)=>app.GetComponent<ReplayPlayer>();
        private static void Add(VisualElement row,string name,string text,System.Action click)
        {
            var button=new Button(click){name=name,text=text};
            button.style.minHeight=44;button.style.flexGrow=1;button.style.flexBasis=0;button.style.minWidth=0;button.style.whiteSpace=WhiteSpace.Normal;row.Add(button);
        }
    }
}
