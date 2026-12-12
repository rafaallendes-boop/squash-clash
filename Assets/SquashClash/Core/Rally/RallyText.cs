using SquashClash.Core.Localization;
namespace SquashClash.Core.Rally
{
    // One-line HUD texts (R5). Pure strings: the scene only shows them. What the player sees comes from Loc (spec 2026-12-11-ingles);
    // the status line (Live, Point, LiveMatch, MatchOver) is a developer line and stays in Spanish.
    public static class RallyText
    {
        public static string Player(PlayerId who)=>Loc.Get(who==PlayerId.Human?"player.you":"player.rival");
        // Rival styles (design 2026-11-19): shown at the start of a match and on the scoreboard.
        public static string RivalIntro(RivalStyleId style)=>"Rival: "+RivalStyle.DisplayName(style);
        // Vs plate (Front 4): text is only the style name, no tagline per style. Total 1.48 s.
        public const float VsInSeconds=.18f,VsHoldSeconds=1.10f,VsOutSeconds=.20f;
        public static string VsYou=>Loc.Get("vs.you");
        public static string VsVersus=>Loc.Get("vs.versus");
        public static string VsRival=>Loc.Get("vs.rival");
        public static string VsStyle(RivalStyleId style)=>RivalStyle.DisplayName(style);
        private static string Score(int human,int rival)=>"Tú "+human+" – "+rival+" Rival";
        public static string Live(int human,int rival,int shots,PlayerId toHit)=>Score(human,rival)+" · golpes "+shots+" · turno: "+Player(toHit);
        public static string Point(PlayerId? winner,PointEndCause cause,ReceptionResult? reception,int shots,int human,int rival)
            =>(winner.HasValue?"Punto "+Player(winner.Value):"Sin punto")+": "+Cause(cause,reception)+" · "+shots+(shots==1?" golpe":" golpes")+" · "+Score(human,rival);
        // Serve kinds (design 2026-11-20-serve): the touch in the pause before the human's own serve.
        public static string ServeHint=>Loc.Get("serve.hint");
        public static string Box(ServiceBox box)=>Loc.Get(box==ServiceBox.Right?"box.right":"box.left");
        // Match line while a point is played: score, who serves and from where, strokes and turn.
        public static string LiveMatch(int human,int rival,int shots,PlayerId toHit,PlayerId server,ServiceBox box)
            =>Score(human,rival)+" · saca "+Player(server)+" ("+Box(box)+") · golpes "+shots+" · turno: "+Player(toHit);
        public static string MatchOver(PlayerId winner,int human,int rival)=>"Partido para "+Player(winner)+": "+Score(human,rival)+" · Revancha para jugar otro";
        public static string Cause(PointEndCause cause,ReceptionResult? reception)
        {
            switch(cause)
            {
                case PointEndCause.DoubleBounce:return reception.HasValue?Loc.Format("cause.doubleBounceWith",Reception(reception.Value)):Loc.Get("cause.doubleBounce");
                case PointEndCause.Tin:return Loc.Get("cause.tin");
                case PointEndCause.Out:return Loc.Get("cause.out");
                case PointEndCause.NotUp:return Loc.Get("cause.notUp");
                case PointEndCause.LaunchFault:return Loc.Get("cause.launchFault");
                case PointEndCause.ServiceFault:return Loc.Get("cause.serviceFault");
                default:return Loc.Get("cause.shotLimit");
            }
        }
        private static string Reception(ReceptionResult result)
        {
            switch(result)
            {
                case ReceptionResult.Air:return Loc.Get("reception.air");
                case ReceptionResult.Late:return Loc.Get("reception.late");
                case ReceptionResult.Unreachable:return Loc.Get("reception.unreachable");
                case ReceptionResult.NoSwing:return Loc.Get("reception.noSwing");
                case ReceptionResult.SystemFault:return Loc.Get("reception.systemFault");
                case ReceptionResult.NotEvaluable:return Loc.Get("reception.notEvaluable");
                default:return Loc.Get("reception.contact");
            }
        }
    }
}
