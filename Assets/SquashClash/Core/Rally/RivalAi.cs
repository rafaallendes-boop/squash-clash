using System;
using SquashClash.Core.Court;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using UnityEngine;
namespace SquashClash.Core.Rally
{
    // Rival styles (design docs/superpowers/specs/2026-11-19-rival-styles-design.md). Display names: Fondista, Definidor, Completo.
    public enum RivalStyleId { Fondista, Definidor, Completo }
    // How a style chooses, and nothing else: utility weights, risk aversion, defence threshold, when the drop is open, volley
    // willingness, wait W and recovery cover. Difficulty (AiDifficulty) stays a separate axis shared by every style (spec 11.5).
    public readonly struct RivalStyle
    {
        public readonly RivalStyleId Id;
        public readonly double LongWeight,AwayWeight,TimeWeight,DropWeight,RiskAversion,DefenseSlackS,DropMinSlackS;
        // Drop also open when the own contact P* is at most this far behind the T (z); -inf: only with the opponent back (Fondo).
        public readonly double DropZoneAhead;
        // Attack feature (drop or low shot): base + ahead * how far in front of the T the own contact is (0..1 over 2 m).
        public readonly double AttackBase,AttackAhead;
        public readonly double VolleyBias,VolleyMinKS,VolleySteal;
        public readonly double WaitBehindT;
        // Recovery after an own short shot: 0 none, < 0 to the T, > 0 that far behind the predicted bounce.
        public readonly double CoverDepth;
        // Two-wall shot (design 2026-11-20-boast-predeclaration, section 5): the boast's base utility; read only with the rival's boast on.
        public readonly double BoastWeight;
        public RivalStyle(RivalStyleId id,double longW,double awayW,double timeW,double dropW,double risk,double defense,double dropSlack,double dropZone,
            double attackBase,double attackAhead,double volleyBias,double volleyMinK,double volleySteal,double wait,double cover,double boast=0)
        {BoastWeight=boast;Id=id;LongWeight=longW;AwayWeight=awayW;TimeWeight=timeW;DropWeight=dropW;RiskAversion=risk;DefenseSlackS=defense;DropMinSlackS=dropSlack;DropZoneAhead=dropZone;
         AttackBase=attackBase;AttackAhead=attackAhead;VolleyBias=volleyBias;VolleyMinKS=volleyMinK;VolleySteal=volleySteal;WaitBehindT=wait;CoverDepth=cover;}
        public static RivalStyle For(RallyParams p,RivalStyleId id)
        {
            switch(id)
            {
                case RivalStyleId.Definidor:return new RivalStyle(id,p.StyleShooterLongWeight,p.StyleShooterAwayWeight,p.StyleShooterTimeWeight,p.StyleShooterDropWeight,p.StyleShooterRiskAversion,
                    p.StyleShooterDefenseSlackS,p.StyleShooterDropMinSlackS,p.StyleShooterDropZoneAhead,p.StyleShooterAttackBase,p.StyleShooterAttackAhead,
                    p.StyleShooterVolleyBias,p.StyleShooterVolleyMinKS,p.StyleShooterVolleySteal,p.StyleShooterWaitBehindT,p.StyleShooterCoverDepth,p.BoastWeightShooter);
                case RivalStyleId.Completo:return new RivalStyle(id,p.StyleAllRoundLongWeight,p.StyleAllRoundAwayWeight,p.StyleAllRoundTimeWeight,p.StyleAllRoundDropWeight,p.StyleAllRoundRiskAversion,
                    p.StyleAllRoundDefenseSlackS,p.StyleAllRoundDropMinSlackS,p.StyleAllRoundDropZoneAhead,p.StyleAllRoundAttackBase,p.StyleAllRoundAttackAhead,
                    p.StyleAllRoundVolleyBias,p.StyleAllRoundVolleyMinKS,p.StyleAllRoundVolleySteal,p.StyleAllRoundWaitBehindT,p.StyleAllRoundCoverDepth,p.BoastWeightAllRound);
                default:return new RivalStyle(id,p.FondoLongWeight,p.FondoAwayWeight,p.FondoTimeWeight,p.FondoDropWeight,p.FondoRiskAversion,
                    p.FondoDefenseSlackS,p.FondoDropMinSlackS,double.NegativeInfinity,0,0,p.StyleFondoVolleyBias,p.StyleFondoVolleyMinKS,0,p.RivalWaitBehindT,p.StyleFondoCoverDepth,p.BoastWeightFondo);
            }
        }
        // The noise factor of a (style, level): it scales the level's five execution/perception noises, never the temperature.
        public static double NoiseK(RallyParams p,RivalStyleId id,AiLevel level)
        {
            switch(id)
            {
                case RivalStyleId.Definidor:return level==AiLevel.Easy?p.StyleNoiseKShooterEasy:level==AiLevel.Hard?p.StyleNoiseKShooterHard:p.StyleNoiseKShooterMedium;
                case RivalStyleId.Completo:return level==AiLevel.Easy?p.StyleNoiseKAllRoundEasy:level==AiLevel.Hard?p.StyleNoiseKAllRoundHard:p.StyleNoiseKAllRoundMedium;
                default:return level==AiLevel.Easy?p.StyleNoiseKFondoEasy:level==AiLevel.Hard?p.StyleNoiseKFondoHard:p.StyleNoiseKFondoMedium;
            }
        }
        public static AiDifficulty Difficulty(RallyParams p,RivalStyleId id,AiLevel level)
        {
            var d=AiDifficulty.For(p,level);double k=NoiseK(p,id,level);
            return new AiDifficulty(d.PerceptionS*k,d.StanceSigma*k,d.AimSigma*k,d.PowerSigma*k,d.TimingSigmaMs*k,d.Temperature);
        }
        public static RivalStyleId FromSeed(long seed)=>(RivalStyleId)(int)(new RallyRng(seed).NextBits()%3);
        public static string Name(RivalStyleId id)=>id==RivalStyleId.Definidor?"Definidor":id==RivalStyleId.Completo?"Completo":"Fondista";
        // Name is also the metrics' and the DEV panel's label, so it never changes; DisplayName is what the player reads (spec 2026-12-11-ingles).
        public static string DisplayName(RivalStyleId id)=>Localization.Loc.Get(id==RivalStyleId.Definidor?"style.definidor":id==RivalStyleId.Completo?"style.completo":"style.fondista");
    }
    // Optional for a brain: where it waits and where it recovers after its own stroke. A brain without it uses RallyContext.WaitPosition.
    public interface IRallyPositioning
    {
        Vector2 Wait {get;}
        // afterOwnStroke: the observable state right after the brain's own contact (the ball as just struck).
        Vector2 Recovery(in AiObservation afterOwnStroke);
    }
    // The rival with a style (spec 11.3-11.4). FondoAi stays the historical reference; Fondista with the volley, the cover and the deep
    // defensive lob off decides exactly like it (same options, same draws in the same order).
    public sealed class RivalAi : IRallyBrain,IRallyPositioning,IRallyServer
    {
        private readonly RallyContext context;
        private readonly AiDifficulty difficulty;
        private readonly RallyRng random;
        // 18 front-wall options, at most 4 boasts and 2 deep defensive lobs, for the bounce and the volley contact.
        private readonly double[] weights=new double[48];
        private readonly ShotOption[] all=new ShotOption[48];
        private readonly bool[] atVolley=new bool[48];
        // Deep defensive lob bookkeeping: allowed front-wall option under pressure, forecast deep, one of the added lobs.
        private readonly bool[] pressured=new bool[48],deep=new bool[48],addedLob=new bool[48];
        public RivalStyle Style {get;}
        // The game's rival: the level's shared noise scaled by the (style, level) factor.
        public static RivalAi For(RallyContext context,AiLevel level,RivalStyleId style,long seed)
            =>new RivalAi(context,RivalStyle.Difficulty(context.Params,style,level),style,seed,level);
        // level: the rival's level when known (the game and the calibration pass it); it only gates the deep defensive lob at Hard. Unknown
        // (null) is treated as Hard, so a caller that does not pass it keeps main's defence unless DefenseDeepLobHard is on.
        public RivalAi(RallyContext context,AiDifficulty difficulty,RivalStyleId style,long seed,AiLevel? level=null)
            :this(context,difficulty,RivalStyle.For((context??throw new ArgumentNullException(nameof(context))).Params,style),seed,level){}
        // A style already built, such as a persona's (spec 2026-12-22-rivales-con-personalidad). RivalStyle.For gives today's rival exactly.
        public RivalAi(RallyContext context,AiDifficulty difficulty,RivalStyle style,long seed,AiLevel? level=null)
        {this.context=context??throw new ArgumentNullException(nameof(context));this.difficulty=difficulty;this.level=level;Style=style;random=new RallyRng(seed);serveRandom=new RallyRng(unchecked(seed*7919L+20261120L));}
        private readonly AiLevel? level;
        public int PerceptionSteps=>context.Steps(difficulty.PerceptionS);
        public Vector2 StanceNoise()=>new Vector2((float)random.NextGaussian(difficulty.StanceSigma),(float)random.NextGaussian(difficulty.StanceSigma));
        public Vector2 Wait=>context.ClampBody(context.T+new Vector2((float)context.Params.WaitLateralOffset,(float)Style.WaitBehindT));
        public Vector2 Recovery(in AiObservation afterOwnStroke)
        {
            var wait=Wait;double depth=Style.CoverDepth;bool follow=FollowOn;
            if(depth==0&&!follow)return wait;
            // The shared predictor from the ball just struck (symmetric with the human's planner); no opponent intention is read.
            var trajectory=context.Predict(afterOwnStroke.Ball);
            foreach(var c in trajectory.Contacts)
            {
                if(c.Surface!=SurfaceId.Floor)continue;
                if(c.Point.z>=context.Params.StyleCoverBounceZ)return follow?Follow(wait,c.Point):wait;
                if(depth==0)return wait;
                float x=Mathf.Lerp(context.T.x,c.Point.x,.3f);
                return context.ClampBody(new Vector2(x,depth<0?context.T.y:Mathf.Min(wait.y,c.Point.z+(float)depth)));
            }
            return wait;
        }
        // Follow a deep opponent (review 2026-12-11-rival-alcanza). After an own stroke whose first bounce is at or beyond RivalFollowFromZ,
        // the rival recovers deeper than its wait by RivalFollowGain times that excess (at most RivalFollowMax m), scaled by its read of the
        // opponent: 0 while OpponentRead is at or below RivalFollowReadFloor, 1 when it is 1. RivalFollowGain 0, or the level gated off,
        // is today's recovery exactly (no prediction, no read).
        public bool FollowOn=>context.Params.RivalFollowGain!=0&&(level!=AiLevel.Hard||context.Params.RivalFollowHard!=0)&&(level!=AiLevel.Easy||context.Params.RivalFollowEasy!=0);
        // The read: an exponential average (weight RivalFollowRead per rally shot received; serves excluded) of «the opponent's shot first
        // bounced at or beyond RivalFollowReadZ», from RivalFollowPrior. Only the ball as received and the shared predictor; no random draw.
        // Only legal shots count: the predicted contacts go through the point rules, and a shot that already lost the point (tin, out,
        // over the top or a bounce before the front wall) is not read.
        // The game builds a new RivalAi every point: carry this value from the previous point's rival so the read lasts the match.
        public double OpponentRead {get=>double.IsNaN(read)?context.Params.RivalFollowPrior:read;set=>read=value;}
        private double read=double.NaN;
        // Back to RivalFollowPrior: a new match (RallySim.PlayMatch, as RallyDirector does at ResetScore).
        public void ResetRead()=>read=double.NaN;
        private void ReadOpponent(in AiObservation observation)
        {
            if(observation.Shots==0)return;
            var trajectory=context.Predict(observation.Ball);
            long overTop=long.MaxValue;
            foreach(var s in trajectory.States)if(s.Position.y>context.Court.WallHeight){overTop=s.Step;break;}
            var rules=new PointRules(context.Court,(float)context.Params.FootprintRadius);rules.Begin(PlayerId.Human,PlayerId.Rival);
            foreach(var c in trajectory.Contacts)
            {
                if(c.Step>overTop)return;
                rules.OnBallContact(c);
                if(rules.Closed)return;
                if(rules.FloorBounces!=1)continue;
                read=OpponentRead+context.Params.RivalFollowRead*((c.Point.z>=context.Params.RivalFollowReadZ?1:0)-OpponentRead);
                return;
            }
        }
        private Vector2 Follow(Vector2 wait,Vector3 bounce)
        {
            var p=context.Params;if(bounce.z<p.RivalFollowFromZ)return wait;
            double extra=Math.Min(p.RivalFollowMax,p.RivalFollowGain*(bounce.z-p.RivalFollowFromZ));
            double weight=Math.Min(1,Math.Max(0,(OpponentRead-p.RivalFollowReadFloor)/Math.Max(1e-9,1-p.RivalFollowReadFloor)));
            return context.ClampBody(new Vector2(wait.x,wait.y+(float)(extra*weight)));
        }
        // Serve kinds (design 2026-11-20-serve): the style's drive share, drawn from its own stream so its strokes never change.
        public double ServeDriveShare=>Style.Id==RivalStyleId.Definidor?context.Params.ServeKindDriveShooter:Style.Id==RivalStyleId.Completo?context.Params.ServeKindDriveAllRound:context.Params.ServeKindDriveFondo;
        public ServeType ChooseServe(ServiceBox box)=>serveRandom.NextDouble()<ServeDriveShare?ServeType.Drive:ServeType.Lob;
        private readonly RallyRng serveRandom;
        public bool VolleyWanted(in ReceptionPlan own)
        {
            if(context.Params.StyleRivalVolley==0||!own.Volley.Exists)return false;
            var v=own.Volley.Plan;return (v.KOut.Steps-v.KIn.Steps)/context.StepHz>=Style.VolleyMinKS;
        }
        public AiShot Decide(in AiObservation observation,in ReceptionPlan own)
        {
            if(FollowOn)ReadOpponent(observation);
            bool bounce=own.Reachable&&own.Contact.Exists&&own.Contact.TStarStep>=0;
            bool volley=VolleyWanted(own);
            if(!bounce&&!volley)return default;
            var p=context.Params;bool defensive=own.SlackS<Style.DefenseSlackS;
            bool deepOn=p.DefenseDeepLob!=0&&(level.HasValue&&level.Value!=AiLevel.Hard||p.DefenseDeepLobHard!=0),anyDeep=false;
            // Volley own slack (off by default): a volley is judged by its own window, not by the bounce plan's arrival. Part of the deep
            // defensive lob: with the lob off (or gated off at Hard) the volley follows the bounce, as in main.
            bool volleyDefensive=volley&&deepOn&&p.DefenseVolleyOwnSlack!=0?VolleySlackS(own.Volley.Plan)<Style.DefenseSlackS:defensive;
            int count=0;double best=double.NegativeInfinity;var seen=observation;var mine=own;
            void Add(Vector3 at,bool isVolley,double bonus,bool underPressure)
            {
                var options=ShotOptions.Build(context,at);
                if(context.BoastOn)ShotOptions.AddBoasts(context,at,options);
                int lobsFrom=options.Count;
                if(deepOn&&underPressure)ShotOptions.AddDefenseLobs(context,at,options);
                for(int i=0;i<options.Count;i++)
                {
                    var o=options[i];bool allowed=!underPressure||(o.Height==ShotHeight.High&&o.Power==ShotPower.Medium&&o.Line!=ShotLine.Drop)||o.Line==ShotLine.Boast;
                    all[count]=o;atVolley[count]=isVolley;
                    weights[count]=allowed?Utility(o,seen,mine,at)+bonus:double.NegativeInfinity;
                    // Deep defensive lob: the own forecast of each allowed front-wall option under pressure (own shot only, no draw).
                    pressured[count]=deepOn&&underPressure&&allowed&&o.Line!=ShotLine.Boast;addedLob[count]=i>=lobsFrom;deep[count]=false;
                    if(pressured[count])
                    {
                        var forecast=RallyContact.Forecast(context,at,o.Aim,o.P);
                        deep[count]=forecast.Good&&forecast.FirstBounce.z>=p.DefenseDeepZ;anyDeep|=deep[count];
                    }
                    count++;
                }
            }
            // A boast stays open under pressure: from the back corner it is the classic way out.
            if(bounce)Add(own.Contact.PStar,false,0,defensive);
            if(volley)
            {
                var v=own.Volley.Plan;double kv=(v.KOut.Steps-v.KIn.Steps),bonus=Style.VolleyBias;
                if(bounce)
                {
                    double kb=Math.Max(1e-9,own.Contact.KOut.Steps-own.Contact.KIn.Steps);
                    bonus+=Style.VolleySteal*Math.Min(1,Math.Max(0,(own.Contact.TStarStep-v.TStarStep)/(double)context.StepHz))-Style.RiskAversion*(1-Math.Min(1,kv/kb));
                }
                Add(v.PStar,true,bonus,volleyDefensive);
            }
            // Spec 11.3 «alta y larga»: with a deep option, a defensive front-wall shot must be deep; without one, today's set (no added lob).
            // anyDeep spans both contacts on purpose: a deep lob from the volley also closes the bounce's shallow front-wall options, and back.
            if(deepOn)
                for(int i=0;i<count;i++)
                    if(pressured[i]&&!deep[i]&&(anyDeep||addedLob[i]))weights[i]=double.NegativeInfinity;
            for(int i=0;i<count;i++)if(weights[i]>best)best=weights[i];
            double total=0,temperature=Math.Max(1e-3,difficulty.Temperature);
            for(int i=0;i<count;i++){weights[i]=double.IsNegativeInfinity(weights[i])?0:Math.Exp((weights[i]-best)/temperature);total+=weights[i];}
            // Same draw as FondoAi: an option the AI itself predicts as a fault is dropped and the draw repeats.
            int chosen=-1,fallback=0;
            for(int i=1;i<count;i++)if(weights[i]>weights[fallback])fallback=i;
            for(int attempt=0;attempt<count&&total>0;attempt++)
            {
                double pick=random.NextDouble()*total;int candidate=-1;
                for(int i=0;i<count;i++){if(weights[i]<=0)continue;candidate=i;pick-=weights[i];if(pick<0)break;}
                if(candidate<0)break;
                var at=atVolley[candidate]?own.Volley.Plan.PStar:own.Contact.PStar;
                var forecast=all[candidate].Side.Exists?RallyContact.ForecastBoast(context,at,all[candidate].Side,all[candidate].P):RallyContact.Forecast(context,at,all[candidate].Aim,all[candidate].P);
                if(forecast.Good){chosen=candidate;break;}
                total-=weights[candidate];weights[candidate]=0;
            }
            int index=chosen>=0?chosen:fallback;var option=all[index];bool useVolley=atVolley[index];
            // The same two aim draws for every line; a boast spreads them over its side-wall point (z, y).
            var noise=new Vector2((float)random.NextGaussian(difficulty.AimSigma),(float)random.NextGaussian(difficulty.AimSigma));
            var side=option.Side.Exists?ShotOptions.ClampSide(context,option.Side.With(option.Side.Z+noise.x,option.Side.Y+noise.y)):default;
            var aim=option.Side.Exists?side.UV:ShotOptions.ClampAim(context,option.Aim+noise);
            float power=Mathf.Clamp01(option.P+(float)random.NextGaussian(difficulty.PowerSigma));
            double delta=random.NextGaussian(difficulty.TimingSigmaMs);
            var plan=useVolley?own.Volley.Plan:own.Contact;
            double rate=context.StepHz*context.Tempo;
            double lower=(plan.KIn.Steps-plan.TStarStep)*1000/rate;
            double upper=(plan.KOut.Steps-plan.TStarStep)*1000/rate;
            if(context.Timing.ValidLimitOn)
            {lower=Math.Max(lower,-context.Timing.ValidMs);upper=Math.Min(upper,context.Timing.ValidMs);}
            delta=RivalReleaseTiming.Adjust(delta,lower,upper,difficulty.TimingSigmaMs,p.FondoReleaseMarginSigma);
            return new AiShot(true,option,aim,power,delta,useVolley?volleyDefensive:defensive,useVolley,side);
        }
        // A volley's own slack: the ball is within reach on the body's path from K_in, so T* - K_in plays the part that arrival-to-T* plays
        // for the bounce plan. Read only with DefenseVolleyOwnSlack on.
        public double VolleySlackS(in ContactPlan volley)=>(volley.TStarStep-volley.KIn.Steps)/context.StepHz;
        // FondoAi.Utility plus the style's attack feature and drop zone. For Fondista both are zero/closed, so the value is FondoAi's.
        public double Utility(in ShotOption option,in AiObservation observation,in ReceptionPlan own,Vector3 at)
        {
            double away=Math.Min(1,Vector2.Distance(observation.OpponentPosition,option.Zone)/6);
            double need=Math.Min(1,Vector2.Distance(observation.SelfPosition,context.T)/4);
            double ahead=Math.Min(1,Math.Max(0,(context.T.y-at.z)/2));
            double time,risk;
            if(option.Line==ShotLine.Boast)
            {
                // Two-wall shot: away from the opponent (front opposite corner), little time, more risk when low or strong.
                risk=.35+(option.Height==ShotHeight.Low?.2:0)+(option.Power==ShotPower.Strong?.1:0);
                return Style.BoastWeight+Style.AwayWeight*away+Style.TimeWeight*.4*need-Style.RiskAversion*risk;
            }
            if(option.Line==ShotLine.Drop)
            {
                bool open=(observation.OpponentPosition.y>context.T.y+.5f&&own.SlackS>=Style.DropMinSlackS)||at.z<=context.T.y+Style.DropZoneAhead;
                time=.5;risk=.55+(option.Height==ShotHeight.Low?.2:0)+(option.Power==ShotPower.Strong?.1:0);
                double drop=(open?Style.DropWeight:-4)+Style.AwayWeight*away+Style.TimeWeight*time*need-Style.RiskAversion*risk;
                return Style.AttackBase==0&&Style.AttackAhead==0?drop:drop+Style.AttackBase+Style.AttackAhead*ahead;
            }
            time=(option.Height==ShotHeight.High?1:option.Height==ShotHeight.Mid?.6:.3)*(option.Power==ShotPower.Strong?.7:1);
            risk=option.Height==ShotHeight.Low?.35+.3*(1-own.Quality):option.Height==ShotHeight.Mid?.1:(option.Power==ShotPower.Strong?.45:.15);
            double length=option.Long?1:.6;
            double u=Style.LongWeight*length+Style.AwayWeight*away+Style.TimeWeight*time*need-Style.RiskAversion*risk;
            return option.Height==ShotHeight.Low&&(Style.AttackBase!=0||Style.AttackAhead!=0)?u+Style.AttackBase+Style.AttackAhead*ahead:u;
        }
    }
}
