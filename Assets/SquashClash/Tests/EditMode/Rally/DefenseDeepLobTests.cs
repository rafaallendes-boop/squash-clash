using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using UnityEngine;
namespace SquashClash.Core.Tests.Rally
{
    // Deep defensive lob (review 2026-11-26-fondo-gana, option 4; spec 11.3 «alta y larga»): under pressure the rival keeps the defensive
    // options whose own forecast bounces at or beyond DefenseDeepZ. Switched off (DefenseDeepLob 0, DefenseVolleyOwnSlack 0), it decides
    // bit for bit like main 1444760, whose Decide is frozen below as the reference.
    public sealed class DefenseDeepLobTests
    {
        private static readonly RivalStyleId[] Styles={RivalStyleId.Fondista,RivalStyleId.Definidor,RivalStyleId.Completo};
        private static RallyContext Context(Action<RallyParams> edit=null){var p=new RallyParams();edit?.Invoke(p);return RallyFixtures.Context(p);}
        // The same plan shape as RivalAiTests: bounce window 100..140 with T* 120, arrival 90.
        private static ReceptionPlan OwnPlan(RallyContext c,double slack,Vector3 point)
        {
            var stance=new Vector2(point.x+(point.x<c.Court.Width*.5f?.6f:-.6f),point.z);
            var plan=new ContactPlan(true,new SimTime(100),new SimTime(140),120,point,StrokeSide.Drive,1,c.FrameAt(stance),c.Legal,c.Court);
            return new ReceptionPlan(true,stance,stance,plan,90,slack,Mathf.Clamp01((float)(slack/c.Params.SlackCapS)),"planned");
        }
        // A volley window kIn..78 with T* 70: its own slack, (70 - kIn) / StepHz, is independent of the bounce's.
        private static ReceptionPlan WithVolley(RallyContext c,ReceptionPlan own,Vector3 point,long kIn=60)
        {
            var stance=new Vector2(point.x+(point.x<c.Court.Width*.5f?.6f:-.6f),point.z);
            var v=new ContactPlan(true,new SimTime(kIn),new SimTime(78),70,point,StrokeSide.Drive,1,c.FrameAt(stance),c.Legal,c.Court);
            return own.WithVolley(new VolleyOpportunity(v,90,"offered"));
        }
        private static AiObservation Observe(RallyContext c,Vector2 opponent)=>new AiObservation(default,c.WaitPosition(PlayerId.Rival),Vector2.zero,opponent,Vector2.zero,3,0,false);
        // A Medium rival, built with its level as the game does (an unknown level is treated as Hard).
        private static RivalAi Ai(RallyContext c,RivalStyleId style,long seed=7)=>new RivalAi(c,AiDifficulty.For(c.Params,AiLevel.Medium),style,seed,AiLevel.Medium);
        private static ShotForecast Forecast(RallyContext c,Vector3 at,in ShotOption o)
            =>o.Side.Exists?RallyContact.ForecastBoast(c,at,o.Side,o.P):RallyContact.Forecast(c,at,o.Aim,o.P);
        private static Vector3 At(in ReceptionPlan own,in AiShot s)=>s.Volley?own.Volley.Plan.PStar:own.Contact.PStar;
        // Every field of the decision, floats by their bits, the option's zone and side-wall point included (review of #188, item 8).
        private static string Fields(in AiShot s)
            =>string.Join(" ",s.Swing,s.Option.Line,s.Option.Height,s.Option.Power,Bits(s.Option.Aim),Bits(s.Option.P),Bits(s.Option.Zone),Bits(s.Option.Side),
                Bits(s.Aim),Bits(s.P),BitConverter.DoubleToInt64Bits(s.DeltaMs).ToString("x16"),s.Defensive,s.Volley,Bits(s.Side));
        private static string Bits(float v)=>BitConverter.SingleToInt32Bits(v).ToString("x8");
        private static string Bits(Vector2 v)=>Bits(v.x)+","+Bits(v.y);
        private static string Bits(SideAim a)=>a.Exists?a.Wall+":"+Bits(a.Z)+","+Bits(a.Y):"-";

        // The back corners and the back middle: the deep drive's landing spots.
        private static readonly Vector3[] Back={new Vector3(1f,.8f,8.6f),new Vector3(5.4f,.8f,8.8f),new Vector3(3.2f,.8f,8.2f)};

        [Test] public void Defaults_DeepLobOn_VolleyOwnSlackOff()
        {
            var p=new RallyParams();
            Assert.That((p.DefenseDeepLob,p.DefenseDeepZ,p.DefenseLobAim,p.DefenseLobPower,p.DefenseVolleyOwnSlack,p.DefenseDeepLobHard),Is.EqualTo((1d,7d,3.6,.7,0d,0d)));
        }
        // (6) Hard stays as main by default (DefenseDeepLobHard 0): the game's rival (RivalAi.For) and the calibration's (built with its level)
        // decide bit for bit like main at Hard, under pressure from the back, with a volley or not. Easy and Medium are not affected.
        [Test] public void Hard_OffByDefault_DecidesBitForBitLikeMain()
        {
            var c=Context();var o=Observe(c,new Vector2(3.6f,5.2f));
            foreach(var style in Styles)
            foreach(var slack in new[]{.02,.05})
            foreach(var at in Back)
            foreach(bool withVolley in new[]{false,true})
            {
                var own=OwnPlan(c,slack,at);if(withVolley)own=WithVolley(c,own,new Vector3(at.x,1.2f,at.z-1.2f));
                var difficulty=RivalStyle.Difficulty(c.Params,style,AiLevel.Hard);long seed=19+(long)style*5;
                var game=RivalAi.For(c,AiLevel.Hard,style,seed);var built=new RivalAi(c,difficulty,style,seed,AiLevel.Hard);
                var main=new MainReference(c,difficulty,style,seed);
                for(int i=0;i<40;i++)
                {
                    var expected=Fields(main.Decide(o,own));
                    Assert.That(Fields(game.Decide(o,own)),Is.EqualTo(expected),"For "+style+" slack "+slack+" "+at+" volley "+withVolley+" decision "+i);
                    Assert.That(Fields(built.Decide(o,own)),Is.EqualTo(expected),"built "+style+" slack "+slack+" "+at+" volley "+withVolley+" decision "+i);
                }
            }
        }
        // Review of #188, item 6: a rival built without its level (the four-argument constructor) is treated as Hard, so by default it
        // decides bit for bit like main even when its difficulty is Hard's; only RivalAi.For and callers that pass the level get the lob.
        [Test] public void UnknownLevel_OffByDefault_DecidesBitForBitLikeMain()
        {
            var c=Context();var o=Observe(c,new Vector2(3.6f,5.2f));
            foreach(var style in Styles)
            foreach(var level in new[]{AiLevel.Medium,AiLevel.Hard})
            foreach(var at in Back)
            foreach(bool withVolley in new[]{false,true})
            {
                var own=OwnPlan(c,.02,at);if(withVolley)own=WithVolley(c,own,new Vector3(at.x,1.2f,at.z-1.2f));
                var difficulty=RivalStyle.Difficulty(c.Params,style,level);long seed=23+(long)style*5;
                var unknown=new RivalAi(c,difficulty,style,seed);var main=new MainReference(c,difficulty,style,seed);
                for(int i=0;i<40;i++)
                    Assert.That(Fields(unknown.Decide(o,own)),Is.EqualTo(Fields(main.Decide(o,own))),style+" "+level+" "+at+" volley "+withVolley+" decision "+i);
            }
        }
        // With DefenseDeepLobHard 1 the unknown level defends deep, like Hard.
        [Test] public void UnknownLevel_HardSwitchOn_EveryFrontWallChoiceForecastsADeepBounce()
        {
            var c=Context(p=>p.DefenseDeepLobHard=1);var o=Observe(c,new Vector2(3.6f,5.2f));int frontWall=0;
            foreach(var at in Back)
            {
                var own=OwnPlan(c,.02,at);var ai=new RivalAi(c,RivalStyle.Difficulty(c.Params,RivalStyleId.Definidor,AiLevel.Hard),RivalStyleId.Definidor,43);
                for(int i=0;i<150;i++)
                {
                    var s=ai.Decide(o,own);
                    if(!s.Swing||s.Option.Line==ShotLine.Boast)continue;
                    frontWall++;var f=Forecast(c,at,s.Option);
                    Assert.That(f.Good&&f.FirstBounce.z>=(float)c.Params.DefenseDeepZ,Is.True,at+" decision "+i+": "+s.Option.Line+" bounce "+f.FirstBounce.z);
                }
            }
            Assert.That(frontWall,Is.GreaterThan(0),"some front-wall lobs were chosen");
        }
        // Review of #188, item 5: the volley's own slack belongs to the deep defensive lob, so switching the lob off (DefenseDeepLob 0, or Hard
        // with DefenseDeepLobHard 0) restores main's decision even with DefenseVolleyOwnSlack 1.
        [Test] public void Off_WithVolleyOwnSlackOn_DecidesBitForBitLikeMain()
            =>AssertLikeMain(Context(p=>{p.DefenseDeepLob=0;p.DefenseVolleyOwnSlack=1;}),new[]{.02,.05,.35},AllLevels);
        [Test] public void Hard_OffByDefault_WithVolleyOwnSlackOn_DecidesBitForBitLikeMain()
        {
            var c=Context(p=>p.DefenseVolleyOwnSlack=1);var o=Observe(c,new Vector2(3.6f,5.2f));
            foreach(var style in Styles)
            foreach(var slack in new[]{.02,.05,.35})
            foreach(var at in Back)
            foreach(long kIn in new long[]{40,60})
            {
                var own=WithVolley(c,OwnPlan(c,slack,at),new Vector3(at.x,1.2f,at.z-1.2f),kIn);
                var difficulty=RivalStyle.Difficulty(c.Params,style,AiLevel.Hard);long seed=29+(long)style*5;
                var game=RivalAi.For(c,AiLevel.Hard,style,seed);var main=new MainReference(c,difficulty,style,seed);
                for(int i=0;i<40;i++)
                    Assert.That(Fields(game.Decide(o,own)),Is.EqualTo(Fields(main.Decide(o,own))),style+" slack "+slack+" "+at+" kIn "+kIn+" decision "+i);
            }
        }
        // (7) DefenseDeepLobHard 1 switches it on at Hard: every front-wall choice under pressure from the back forecasts a deep good bounce.
        [TestCase(RivalStyleId.Fondista)][TestCase(RivalStyleId.Definidor)][TestCase(RivalStyleId.Completo)]
        public void Hard_SwitchedOn_EveryFrontWallChoiceForecastsADeepBounce(RivalStyleId style)
        {
            var c=Context(p=>p.DefenseDeepLobHard=1);var o=Observe(c,new Vector2(3.6f,5.2f));int frontWall=0;
            foreach(var at in Back)
            {
                var own=OwnPlan(c,.02,at);var ai=RivalAi.For(c,AiLevel.Hard,style,37);
                for(int i=0;i<150;i++)
                {
                    var s=ai.Decide(o,own);
                    if(!s.Swing||s.Option.Line==ShotLine.Boast)continue;
                    frontWall++;var f=Forecast(c,at,s.Option);
                    Assert.That(f.Good&&f.FirstBounce.z>=(float)c.Params.DefenseDeepZ,Is.True,at+" decision "+i+": "+s.Option.Line+" bounce "+f.FirstBounce.z);
                }
            }
            Assert.That(frontWall,Is.GreaterThan(0),"some front-wall lobs were chosen");
        }
        // (8) The level only gates Hard: Easy and Medium built with their level defend deep as before.
        [TestCase(AiLevel.Easy)][TestCase(AiLevel.Medium)]
        public void EasyAndMedium_BuiltWithTheirLevel_StillDefendDeep(AiLevel level)
        {
            var c=Context();var o=Observe(c,new Vector2(3.6f,5.2f));int frontWall=0;
            foreach(var at in Back)
            {
                var own=OwnPlan(c,.02,at);var ai=new RivalAi(c,RivalStyle.Difficulty(c.Params,RivalStyleId.Fondista,level),RivalStyleId.Fondista,41,level);
                for(int i=0;i<150;i++)
                {
                    var s=ai.Decide(o,own);
                    if(!s.Swing||s.Option.Line==ShotLine.Boast)continue;
                    frontWall++;var f=Forecast(c,at,s.Option);
                    Assert.That(f.Good&&f.FirstBounce.z>=(float)c.Params.DefenseDeepZ,Is.True,level+" "+at+" decision "+i);
                }
            }
            Assert.That(frontWall,Is.GreaterThan(0),"some front-wall lobs were chosen");
        }
        // (1) With the feature on, every front-wall choice under pressure from the back forecasts a good first bounce at or beyond DefenseDeepZ.
        [TestCase(RivalStyleId.Fondista)][TestCase(RivalStyleId.Definidor)][TestCase(RivalStyleId.Completo)]
        public void On_UnderPressureFromTheBack_EveryFrontWallChoiceForecastsADeepBounce(RivalStyleId style)
        {
            var c=Context();var o=Observe(c,new Vector2(3.6f,5.2f));int frontWall=0;
            foreach(var at in Back)
            {
                var own=OwnPlan(c,.02,at);var ai=Ai(c,style,31);
                for(int i=0;i<150;i++)
                {
                    var s=ai.Decide(o,own);
                    Assert.That(s.Swing&&s.Defensive,Is.True,"a defensive swing");
                    if(s.Option.Line==ShotLine.Boast)continue;
                    frontWall++;var f=Forecast(c,at,s.Option);
                    Assert.That(f.Good,Is.True,at+" decision "+i);
                    Assert.That(f.FirstBounce.z,Is.GreaterThanOrEqualTo((float)c.Params.DefenseDeepZ),at+" decision "+i+": "+s.Option.Line+" aim "+s.Option.Aim+" P "+s.Option.P);
                }
            }
            Assert.That(frontWall,Is.GreaterThan(0),"some front-wall lobs were chosen");
        }
        // (2) Switched off, the rival is main's: same options, same draws in the same order, under pressure or not, with a volley or not.
        [Test] public void Off_DecidesBitForBitLikeMain()
            =>AssertLikeMain(Context(p=>p.DefenseDeepLob=0),new[]{.02,.05,.35},AllLevels);
        // Only pressure changes anything: with the feature on and no pressure, the rival is still main's. Easy and Medium only: those are
        // the levels where the lob is on by default (Hard keeps it off, DefenseDeepLobHard 0).
        [Test] public void On_WithoutPressure_DecidesBitForBitLikeMain()
            =>AssertLikeMain(Context(),new[]{.35},LobOnLevels);
        // (3) When no defensive option can reach DefenseDeepZ, the choice is main's set (without the added lobs), bit for bit. Easy and
        // Medium, where the lob is on.
        [Test] public void On_NoOptionReachesTheDepth_FallsBackToMainsSet_BitForBit()
            =>AssertLikeMain(Context(p=>p.DefenseDeepZ=50),new[]{.02,.05},LobOnLevels);
        // (4) The existing redraw still holds: when a good allowed option exists, the chosen option's own forecast is good, including when the
        // added lobs are faults (power 1 from the back).
        [TestCase(.65)][TestCase(1.0)]
        public void On_NeverPicksAFault_WhenAGoodOptionExists(double lobPower)
        {
            var c=Context(p=>p.DefenseLobPower=lobPower);var o=Observe(c,new Vector2(3.6f,5.2f));int judged=0;
            var contacts=Back.Concat(new[]{new Vector3(1.6f,.8f,6.5f),new Vector3(4.6f,.9f,4.0f)});
            foreach(var style in Styles)
            foreach(var at in contacts)
            foreach(bool withVolley in new[]{false,true})
            {
                var own=OwnPlan(c,.02,at);if(withVolley)own=WithVolley(c,own,new Vector3(at.x,1.2f,at.z-1.2f));
                bool good=AnyGoodDefensive(c,own.Contact.PStar)||withVolley&&AnyGoodDefensive(c,own.Volley.Plan.PStar);
                if(!good)continue;
                var ai=Ai(c,style,53);
                for(int i=0;i<60;i++)
                {
                    var s=ai.Decide(o,own);judged++;
                    Assert.That(Forecast(c,At(own,s),s.Option).Good,Is.True,style+" "+at+" volley "+withVolley+" decision "+i+": "+s.Option.Line+" "+s.Option.Height+" P "+s.Option.P);
                }
            }
            Assert.That(judged,Is.GreaterThan(0),"at least one situation with a good option");
        }
        // D2, behind its own switch: a volley with a wide own window is not defensive although the bounce is; off, it follows the bounce.
        [TestCase(RivalStyleId.Definidor)][TestCase(RivalStyleId.Completo)]
        public void VolleyOwnSlack_On_JudgesTheVolleyByItsOwnSlack_Off_ByTheBounce(RivalStyleId style)
        {
            var at=new Vector3(1.6f,.8f,8.4f);var volleyAt=new Vector3(1.7f,1.2f,6.2f);
            List<AiShot> Volleys(RallyContext c)
            {
                // Bounce slack 0.02 s (defensive for every style); volley window 40..78 with T* 70: own slack 0.25 s (above every threshold).
                var own=WithVolley(c,OwnPlan(c,.02,at),volleyAt,40);var ai=Ai(c,style,71);var o=Observe(c,new Vector2(3.6f,5.2f));
                return Enumerable.Range(0,400).Select(_=>ai.Decide(o,own)).Where(s=>s.Volley).ToList();
            }
            var on=Volleys(Context(p=>p.DefenseVolleyOwnSlack=1));var off=Volleys(Context());
            Assert.That(on.Count,Is.GreaterThan(0),"the style volleys here (switch on)");Assert.That(off.Count,Is.GreaterThan(0),"the style volleys here (switch off)");
            Assert.That(off.All(s=>s.Defensive&&(s.Option.Line==ShotLine.Boast||s.Option.Height==ShotHeight.High&&s.Option.Power==ShotPower.Medium&&s.Option.Line!=ShotLine.Drop)),Is.True,"off: the bounce's pressure");
            Assert.That(on.All(s=>!s.Defensive),Is.True,"on: the volley's own slack");
            Assert.That(on.Any(s=>s.Option.Height!=ShotHeight.High||s.Option.Power!=ShotPower.Medium||s.Option.Line==ShotLine.Drop),Is.True,"on: an attacking volley is open");
        }

        private static bool AnyGoodDefensive(RallyContext c,Vector3 at)
        {
            var options=ShotOptions.Build(c,at);if(c.BoastOn)ShotOptions.AddBoasts(c,at,options);
            return options.Where(x=>x.Line==ShotLine.Boast||x.Height==ShotHeight.High&&x.Power==ShotPower.Medium&&x.Line!=ShotLine.Drop).Any(x=>Forecast(c,at,x).Good);
        }
        private static readonly AiLevel[] AllLevels={AiLevel.Easy,AiLevel.Medium,AiLevel.Hard},LobOnLevels={AiLevel.Easy,AiLevel.Medium};
        // Second review of #188: the rival is built with its level, as the game does. Without it the level counts as Hard and the lob is off,
        // so a test that claims to run with the lob on would not.
        private static void AssertLikeMain(RallyContext c,double[] slacks,AiLevel[] levels)
        {
            var o=Observe(c,new Vector2(3.6f,5.2f));
            var contacts=Back.Concat(new[]{new Vector3(1.6f,.8f,6.5f),new Vector3(4.6f,.9f,3.5f)});
            foreach(var style in Styles)
            foreach(var level in levels)
            foreach(var slack in slacks)
            foreach(var at in contacts)
            foreach(bool withVolley in new[]{false,true})
            {
                var own=OwnPlan(c,slack,at);if(withVolley)own=WithVolley(c,own,new Vector3(at.x,1.2f,at.z-1.2f));
                var difficulty=AiDifficulty.For(c.Params,level);long seed=11+(long)style*7+(long)level;
                var ai=new RivalAi(c,difficulty,style,seed,level);var main=new MainReference(c,difficulty,style,seed);
                for(int i=0;i<40;i++)
                    Assert.That(Fields(ai.Decide(o,own)),Is.EqualTo(Fields(main.Decide(o,own))),style+" "+level+" slack "+slack+" "+at+" volley "+withVolley+" decision "+i);
            }
        }
        // RivalAi.Decide as it stands in main 1444760, frozen: the reference for the switched-off rival. Utility, VolleyWanted and Style are
        // read from a RivalAi that never decides (they draw nothing); the draws come from a RallyRng with the same seed, as in RivalAi.
        private sealed class MainReference
        {
            private readonly RallyContext context;private readonly AiDifficulty difficulty;private readonly RivalAi utility;private readonly RallyRng random;
            private readonly double[] weights=new double[44];private readonly ShotOption[] all=new ShotOption[44];private readonly bool[] atVolley=new bool[44];
            public MainReference(RallyContext context,AiDifficulty difficulty,RivalStyleId style,long seed)
            {this.context=context;this.difficulty=difficulty;utility=new RivalAi(context,difficulty,style,seed);random=new RallyRng(seed);}
            public AiShot Decide(in AiObservation observation,in ReceptionPlan own)
            {
                var Style=utility.Style;
                bool bounce=own.Reachable&&own.Contact.Exists&&own.Contact.TStarStep>=0;
                bool volley=utility.VolleyWanted(own);
                if(!bounce&&!volley)return default;
                var p=context.Params;bool defensive=own.SlackS<Style.DefenseSlackS;
                int count=0;double best=double.NegativeInfinity;var seen=observation;var mine=own;
                void Add(Vector3 at,bool isVolley,double bonus)
                {
                    var options=ShotOptions.Build(context,at);
                    if(context.BoastOn)ShotOptions.AddBoasts(context,at,options);
                    for(int i=0;i<options.Count;i++)
                    {
                        var o=options[i];bool allowed=!defensive||(o.Height==ShotHeight.High&&o.Power==ShotPower.Medium&&o.Line!=ShotLine.Drop)||o.Line==ShotLine.Boast;
                        all[count]=o;atVolley[count]=isVolley;
                        weights[count]=allowed?utility.Utility(o,seen,mine,at)+bonus:double.NegativeInfinity;
                        if(weights[count]>best)best=weights[count];
                        count++;
                    }
                }
                if(bounce)Add(own.Contact.PStar,false,0);
                if(volley)
                {
                    var v=own.Volley.Plan;double kv=(v.KOut.Steps-v.KIn.Steps),bonus=Style.VolleyBias;
                    if(bounce)
                    {
                        double kb=Math.Max(1e-9,own.Contact.KOut.Steps-own.Contact.KIn.Steps);
                        bonus+=Style.VolleySteal*Math.Min(1,Math.Max(0,(own.Contact.TStarStep-v.TStarStep)/(double)context.StepHz))-Style.RiskAversion*(1-Math.Min(1,kv/kb));
                    }
                    Add(v.PStar,true,bonus);
                }
                double total=0,temperature=Math.Max(1e-3,difficulty.Temperature);
                for(int i=0;i<count;i++){weights[i]=double.IsNegativeInfinity(weights[i])?0:Math.Exp((weights[i]-best)/temperature);total+=weights[i];}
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
                return new AiShot(true,option,aim,power,delta,defensive,useVolley,side);
            }
        }
    }
}
