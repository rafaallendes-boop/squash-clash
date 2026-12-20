using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
namespace SquashClash.Core.Tests.Shot
{
    // Assisted rhythm guide (spec 2026-12-20-assisted-rhythm-guide.md): the pure step table, the release window,
    // the compact streak, the between-points diagnosis, the graduation counter and the texts in both languages.
    public sealed class RhythmGuideTests
    {
        [TestCase(false,false,false,RhythmStep.Aim,1)]
        [TestCase(true,false,false,RhythmStep.WaitBounce,1)]
        [TestCase(false,true,false,RhythmStep.Charge,2)]
        [TestCase(true,true,false,RhythmStep.Charge,2)]
        [TestCase(false,false,true,RhythmStep.Release,3)]
        [TestCase(true,true,true,RhythmStep.Release,3)]
        public void Step_FollowsTheFingerAndTheWindow(bool waitBounce,bool holding,bool open,RhythmStep expected,int dots)
        {
            var step=RhythmGuide.StepFor(waitBounce,holding,open);
            Assert.That(step,Is.EqualTo(expected));
            Assert.That(RhythmGuide.Dots(step),Is.EqualTo(dots));
        }

        private const double KIn=10,KOut=10.3,Target=10.15;
        private static readonly TimingSettings Defaults=new TimingSettings(40,false,100,false,0);

        [Test] public void ReleaseWindow_OpensFiftyMsBeforeKInAndClosesAtKOut_Inclusive()
        {
            double edge=(KIn-50/1000d)+0;
            Assert.That(RhythmGuide.ReleaseOpen(edge,KIn,KOut,Target,50,Defaults),Is.True,"the early edge is inclusive");
            Assert.That(RhythmGuide.ReleaseOpen(edge-1e-9,KIn,KOut,Target,50,Defaults),Is.False,"before the early edge");
            Assert.That(RhythmGuide.ReleaseOpen(Target,KIn,KOut,Target,50,Defaults),Is.True,"at T*");
            Assert.That(RhythmGuide.ReleaseOpen(KOut,KIn,KOut,Target,50,Defaults),Is.True,"K-out is inclusive");
            Assert.That(RhythmGuide.ReleaseOpen(KOut+1e-9,KIn,KOut,Target,50,Defaults),Is.False,"after K-out");
        }

        [Test] public void ReleaseWindow_WithoutEarlyAllowance_OpensAtKIn()
        {
            Assert.That(RhythmGuide.ReleaseOpen(KIn-1e-9,KIn,KOut,Target,0,Defaults),Is.False);
            Assert.That(RhythmGuide.ReleaseOpen(KIn,KIn,KOut,Target,0,Defaults),Is.True);
        }

        [Test] public void ReleaseWindow_CompensatesLatencyLikeTheContract()
        {
            var timing=new TimingSettings(40,false,100,false,20);
            double edge=(KIn-50/1000d)+20/1000d;
            Assert.That(RhythmGuide.ReleaseOpen(edge,KIn,KOut,Target,50,timing),Is.True);
            Assert.That(RhythmGuide.ReleaseOpen(edge-1e-9,KIn,KOut,Target,50,timing),Is.False);
            Assert.That(RhythmGuide.ReleaseOpen(KOut+.02,KIn,KOut,Target,50,timing),Is.True);
            Assert.That(RhythmGuide.ReleaseOpen(KOut+.02+1e-9,KIn,KOut,Target,50,timing),Is.False);
        }

        [Test] public void ReleaseWindow_WithTheValidLimitOn_IsAlsoInsideV()
        {
            var timing=new TimingSettings(40,true,100,false,0);
            Assert.That(RhythmGuide.ReleaseOpen(Target-.1-1e-9,KIn,KOut,Target,50,timing),Is.False);
            Assert.That(RhythmGuide.ReleaseOpen(Target-.1,KIn,KOut,Target,50,timing),Is.True);
            Assert.That(RhythmGuide.ReleaseOpen(Target+.1,KIn,KOut,Target,50,timing),Is.True);
            Assert.That(RhythmGuide.ReleaseOpen(Target+.1+1e-9,KIn,KOut,Target,50,timing),Is.False);
        }

        [Test] public void Streak_ThreeGoodInARow_GoesCompact()
        {
            var s=new RhythmStreak();
            Assert.That(s.Compact,Is.False);
            s.Record(true);s.Record(true);
            Assert.That(s.Compact,Is.False);
            s.Record(true);
            Assert.That(s.Compact,Is.True);
        }

        [Test] public void Streak_AMissBeforeCompact_RestartsTheGoodRun()
        {
            var s=new RhythmStreak();
            s.Record(true);s.Record(true);s.Record(false);s.Record(true);s.Record(true);
            Assert.That(s.Compact,Is.False);
            s.Record(true);
            Assert.That(s.Compact,Is.True);
        }

        [Test] public void Streak_TwoMissesWhileCompact_ReturnToFull()
        {
            var s=new RhythmStreak();
            s.Record(true);s.Record(true);s.Record(true);
            s.Record(false);
            Assert.That(s.Compact,Is.True,"one miss keeps it compact");
            s.Record(true);
            s.Record(false);
            Assert.That(s.Compact,Is.False,"two misses since compact");
            s.Record(true);s.Record(true);
            Assert.That(s.Compact,Is.False,"the good run starts again from zero");
            s.Record(true);
            Assert.That(s.Compact,Is.True);
        }

        [Test] public void Streak_Reset_ReturnsToFull()
        {
            var s=new RhythmStreak();
            s.Record(true);s.Record(true);s.Record(true);
            s.Reset();
            Assert.That(s.Compact,Is.False);
            s.Record(true);s.Record(true);
            Assert.That(s.Compact,Is.False);
            s.Record(true);
            Assert.That(s.Compact,Is.True,"three new goods after the reset");
        }

        [TestCase(true,true,true,ReceptionResult.Air,RhythmMiss.Early,2)]
        [TestCase(true,true,true,ReceptionResult.Late,RhythmMiss.Late,3)]
        [TestCase(true,true,true,ReceptionResult.NoSwing,RhythmMiss.NoCharge,1)]
        [TestCase(true,true,true,ReceptionResult.Unreachable,RhythmMiss.None,0)]
        [TestCase(true,true,true,ReceptionResult.SystemFault,RhythmMiss.None,0)]
        [TestCase(true,true,true,ReceptionResult.NotEvaluable,RhythmMiss.None,0)]
        [TestCase(false,true,true,ReceptionResult.Air,RhythmMiss.None,0)]
        [TestCase(true,false,true,ReceptionResult.Air,RhythmMiss.None,0)]
        [TestCase(true,true,false,ReceptionResult.Air,RhythmMiss.None,0)]
        public void Diagnose_OnlyAnAssistedTimingLoss(bool assisted,bool humanLost,bool doubleBounce,ReceptionResult reception,RhythmMiss expected,int dots)
        {
            var miss=RhythmGuide.Diagnose(assisted,humanLost,doubleBounce,reception);
            Assert.That(miss,Is.EqualTo(expected));
            Assert.That(RhythmGuide.MissDots(miss),Is.EqualTo(dots));
        }

        [Test] public void Diagnose_WithoutAReception_IsNone()
            =>Assert.That(RhythmGuide.Diagnose(true,true,true,null),Is.EqualTo(RhythmMiss.None));

        [Test] public void Graduation_TwoAssistedWinsInARow_Invite()
        {
            int s=RhythmGuide.NextWinStreak(0,true,true);
            Assert.That(s,Is.EqualTo(1));Assert.That(RhythmGuide.InviteToGraduate(s),Is.False);
            s=RhythmGuide.NextWinStreak(s,true,true);
            Assert.That(s,Is.EqualTo(2));Assert.That(RhythmGuide.InviteToGraduate(s),Is.True);
            Assert.That(RhythmGuide.InviteToGraduate(RhythmGuide.NextWinStreak(s,true,true)),Is.True);
        }

        [Test] public void Graduation_ALossOrAnUnassistedMatch_ResetsTheCount()
        {
            Assert.That(RhythmGuide.NextWinStreak(2,true,false),Is.Zero);
            Assert.That(RhythmGuide.NextWinStreak(2,false,true),Is.Zero);
            Assert.That(RhythmGuide.NextWinStreak(1,false,false),Is.Zero);
        }

        [TestCase("rhythm.aim","Apunta")]
        [TestCase("rhythm.waitBounce","Espera el bote")]
        [TestCase("rhythm.charge","Carga")]
        [TestCase("rhythm.release","¡Suelta!")]
        [TestCase("rhythm.missEarly","Soltaste antes")]
        [TestCase("rhythm.missLate","Soltaste tarde")]
        [TestCase("rhythm.missCharge","Faltó cargar")]
        [TestCase("settings.assistedNote","Te marca cuándo apuntar, cargar y soltar")]
        [TestCase("result.assistInvite","Ya dominas el ritmo. ¿Pruebas sin ayuda?")]
        [TestCase("result.assistOff","Jugar sin ayuda")]
        public void Texts_SpanishWithTu_AndEnglishParity(string key,string spanish)
        {
            Assert.That(Loc.Get(key,Language.Spanish),Is.EqualTo(spanish));
            Assert.That(Loc.Has(key,Language.English),Is.True,key+" has English");
            Assert.That(Loc.Get(key,Language.English),Is.Not.EqualTo(spanish));
        }

        [Test] public void Keys_NameEveryStepAndMiss()
        {
            Assert.That(RhythmGuide.TextKey(RhythmStep.Aim),Is.EqualTo("rhythm.aim"));
            Assert.That(RhythmGuide.TextKey(RhythmStep.WaitBounce),Is.EqualTo("rhythm.waitBounce"));
            Assert.That(RhythmGuide.TextKey(RhythmStep.Charge),Is.EqualTo("rhythm.charge"));
            Assert.That(RhythmGuide.TextKey(RhythmStep.Release),Is.EqualTo("rhythm.release"));
            Assert.That(RhythmGuide.MissKey(RhythmMiss.Early),Is.EqualTo("rhythm.missEarly"));
            Assert.That(RhythmGuide.MissKey(RhythmMiss.Late),Is.EqualTo("rhythm.missLate"));
            Assert.That(RhythmGuide.MissKey(RhythmMiss.NoCharge),Is.EqualTo("rhythm.missCharge"));
            Assert.That(RhythmGuide.MissKey(RhythmMiss.None),Is.Null);
        }
    }
}
