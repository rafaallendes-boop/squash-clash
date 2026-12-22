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
    // Rival personalities for the chapter bosses (spec docs/superpowers/specs/2026-12-22-rivales-con-personalidad.md, §5, criteria 1-9).
    // A persona only re-weights how the rival chooses; these tests read the choices from a fixed own plan, as RivalAiTests does.
    public sealed class RivalPersonaTests
    {
        private static RallyContext Context() => RallyFixtures.Context(new RallyParams());
        private static ReceptionPlan OwnPlan(RallyContext context, Vector3 point, double slack = .35)
        {
            var stance = new Vector2(point.x + .6f, point.z);
            var plan = new ContactPlan(true, new SimTime(100), new SimTime(140), 120, point, StrokeSide.Drive, 1, context.FrameAt(stance), context.Legal, context.Court);
            return new ReceptionPlan(true, stance, stance, plan, 90, slack, Mathf.Clamp01((float)(slack / context.Params.SlackCapS)), "planned");
        }
        private static ReceptionPlan WithVolley(RallyContext context, ReceptionPlan own, Vector3 point)
        {
            var stance = new Vector2(point.x + .6f, point.z);
            var v = new ContactPlan(true, new SimTime(60), new SimTime(78), 70, point, StrokeSide.Drive, 1, context.FrameAt(stance), context.Legal, context.Court);
            return own.WithVolley(new VolleyOpportunity(v, 90, "offered"));
        }
        private static AiObservation Observe(RallyContext context, Vector2 opponent)
            => new AiObservation(default, context.WaitPosition(PlayerId.Rival), Vector2.zero, opponent, Vector2.zero, 3, 0, false);
        private static PersonaSituation At(int own = 0, int opponent = 0, int ownGames = 0, int opponentGames = 0, int ownRun = 0, int opponentRun = 0,
            double read = .6, bool bestOfThree = false)
            => new PersonaSituation(own, opponent, ownGames, opponentGames, ownRun, opponentRun, 7, 2, bestOfThree, read);
        private static RivalStyle Completo(RallyContext c) => RivalStyle.For(c.Params, RivalStyleId.Completo);
        private static RivalStyle Styled(RallyContext c, RivalPersonaId id, PersonaSituation s) => RivalPersona.Get(id).Apply(Completo(c), s);
        private static RivalAi Ai(RallyContext c, RivalStyle style, long seed = 7)
            => new RivalAi(c, AiDifficulty.For(c.Params, AiLevel.Medium), style, seed, AiLevel.Medium);
        private static List<AiShot> Sample(IRallyBrain ai, AiObservation o, ReceptionPlan own, int count = 3000)
        { var list = new List<AiShot>(count); for (int i = 0; i < count; i++) list.Add(ai.Decide(o, own)); return list; }
        private static double Share(List<AiShot> s, Func<AiShot, bool> f) => s.Count(f) / (double)s.Count;
        private static bool Attack(AiShot s) => s.Option.Line == ShotLine.Drop || s.Option.Line == ShotLine.Boast || s.Option.Height == ShotHeight.Low;

        // Criterion 1: the personas live outside RallyParams, so its hash (AGENTS §5) does not move.
        [Test] public void Criterion01_RallyParamsHash_IsUnchanged()
            => Assert.That(new RallyParams().Hash, Is.EqualTo("188e3c238238"));

        // Criterion 2: only the eight boss-match stages have a persona (spec 2026-12-22-jefes-personalidad, §4.2, increment 3 added the mini-bosses);
        // every ordinary stage decides as today.
        [Test] public void Criterion02_OnlyTheBossMatchStagesHaveAPersona()
        {
            var expected = new Dictionary<int, RivalPersonaId>
            { { 4, RivalPersonaId.OwnsTheT }, { 8, RivalPersonaId.FrontAttacker }, { 12, RivalPersonaId.Reader }, { 16, RivalPersonaId.Champion },
              { 3, RivalPersonaId.Mover }, { 7, RivalPersonaId.MidcourtAttacker }, { 11, RivalPersonaId.Volleyer }, { 15, RivalPersonaId.Marathoner } };
            foreach (var stage in CareerLadder.Stages)
            {
                var persona = RivalPersona.For(stage);
                if (expected.TryGetValue(stage.Number, out var id))
                {
                    Assert.That(persona, Is.Not.Null, "stage " + stage.Number);
                    Assert.That(persona.Id, Is.EqualTo(id), "stage " + stage.Number);
                    Assert.That(stage.IsBossMatch, Is.True, "stage " + stage.Number + " is a boss match");
                }
                else Assert.That(persona, Is.Null, "stage " + stage.Number);
            }
            Assert.That(RivalPersona.For(null), Is.Null);
        }

        // Criterion 3: the new constructor fed with RivalStyle.For decides exactly like today's (same options, same draws in the same order).
        [TestCase(RivalStyleId.Fondista)][TestCase(RivalStyleId.Definidor)][TestCase(RivalStyleId.Completo)]
        public void Criterion03_StyleConstructor_DecidesExactlyLikeTheIdConstructor(RivalStyleId style)
        {
            var c = Context();
            foreach (var (opponent, contact) in new[] { (new Vector2(2, 8.5f), new Vector3(1.6f, .8f, 6.5f)), (new Vector2(3.2f, 7.5f), new Vector3(1.6f, .8f, 3.5f)), (new Vector2(1.5f, 6.5f), new Vector3(.9f, .8f, 8.6f)) })
            {
                var own = WithVolley(c, OwnPlan(c, contact), new Vector3(contact.x, 1.2f, Mathf.Max(1, contact.z - 1)));
                var a = new RivalAi(c, AiDifficulty.For(c.Params, AiLevel.Medium), style, 11, AiLevel.Medium);
                var b = new RivalAi(c, AiDifficulty.For(c.Params, AiLevel.Medium), RivalStyle.For(c.Params, style), 11, AiLevel.Medium);
                Assert.That(b.Style.Id, Is.EqualTo(style));
                Assert.That(b.Wait, Is.EqualTo(a.Wait));
                for (int i = 0; i < 400; i++)
                {
                    var x = a.Decide(Observe(c, opponent), own); var y = b.Decide(Observe(c, opponent), own);
                    Assert.That(y.Option.Line, Is.EqualTo(x.Option.Line), "decision " + i);
                    Assert.That(y.Option.Height, Is.EqualTo(x.Option.Height), "decision " + i);
                    Assert.That(y.Option.Power, Is.EqualTo(x.Option.Power), "decision " + i);
                    Assert.That(y.Aim, Is.EqualTo(x.Aim), "decision " + i);
                    Assert.That(y.P, Is.EqualTo(x.P), "decision " + i);
                    Assert.That(y.DeltaMs, Is.EqualTo(x.DeltaMs), "decision " + i);
                    Assert.That(y.Volley, Is.EqualTo(x.Volley), "decision " + i);
                }
            }
        }

        // Criterion 4: a persona keeps its stage's style family and only produces finite weights, in every mode.
        [Test] public void Criterion04_PersonasKeepTheStyleAndFiniteWeights()
        {
            var c = Context();
            var situations = new List<PersonaSituation>();
            foreach (var read in new[] { 0, .6, .75, 1 })
                foreach (var (ownGames, opponentGames) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) })
                    foreach (var (own, opponent, ownRun, opponentRun) in new[] { (0, 0, 0, 0), (2, 0, 2, 0), (0, 3, 0, 3), (6, 5, 1, 0), (5, 6, 0, 1), (10, 10, 0, 0) })
                        situations.Add(At(own, opponent, ownGames, opponentGames, ownRun, opponentRun, read, true));
            foreach (RivalPersonaId id in Enum.GetValues(typeof(RivalPersonaId)))
            {
                if (id == RivalPersonaId.None) { Assert.That(RivalPersona.Get(id), Is.Null); continue; }
                foreach (var s in situations)
                {
                    var style = RivalPersona.Get(id).Apply(Completo(c), s);
                    Assert.That(style.Id, Is.EqualTo(RivalStyleId.Completo), id + " keeps the style");
                    foreach (var w in new[] { style.LongWeight, style.AwayWeight, style.TimeWeight, style.DropWeight, style.RiskAversion, style.DefenseSlackS, style.DropMinSlackS,
                        style.DropZoneAhead, style.AttackBase, style.AttackAhead, style.VolleyBias, style.VolleyMinKS, style.VolleySteal, style.WaitBehindT, style.CoverDepth, style.BoastWeight })
                        Assert.That(double.IsNaN(w) || double.IsInfinity(w), Is.False, id + " has a finite weight");
                }
            }
        }

        // Criterion 5: Santi owns the T. He waits on it and takes the volley far more than the plain Completo; on a run, more still.
        [Test] public void Criterion05_Santi_WaitsOnTheT_AndTakesTheVolley_MoreOnARun()
        {
            var c = Context();
            var plain = Ai(c, Completo(c)); var santi = Ai(c, Styled(c, RivalPersonaId.OwnsTheT, At()));
            Assert.That(santi.Wait.y, Is.LessThan(plain.Wait.y), "closer to the front wall than the Completo's wait");
            Assert.That(santi.Style.WaitBehindT, Is.EqualTo(0).Within(1e-12), "on the T");
            // The geometry of RivalAiTests.Volley_OnlyWithAnOpportunity…, where the plain Completo already volleys sometimes.
            var own = WithVolley(c, OwnPlan(c, new Vector3(1.6f, .8f, 5.4f), .4), new Vector3(1.7f, 1.2f, 4.6f));
            var o = Observe(c, new Vector2(3.2f, 7.5f));
            double basic = Share(Sample(plain, o, own), s => s.Volley), owner = Share(Sample(santi, o, own), s => s.Volley);
            Assert.That(owner - basic, Is.GreaterThanOrEqualTo(.15), "Santi volleys more: " + owner + " vs " + basic);
            var persona = RivalPersona.Get(RivalPersonaId.OwnsTheT);
            Assert.That(persona.Mode(At(ownRun: 2)), Is.EqualTo(RivalPersonaMode.Hot));
            Assert.That(persona.Mode(At(ownRun: 1)), Is.EqualTo(RivalPersonaMode.Base));
            double hot = Share(Sample(Ai(c, Styled(c, RivalPersonaId.OwnsTheT, At(ownRun: 2))), o, own), s => s.Volley);
            Assert.That(hot, Is.GreaterThan(owner), "on a run he volleys more: " + hot + " vs " + owner);
        }

        // Criterion 6: Cote attacks from in front of the T, plays like the Completo from the back, and goes for broke from the back when 2 down.
        [Test] public void Criterion06_Cote_AttacksFromTheFront_NotFromTheBack_UntilHeIsTwoDown()
        {
            var c = Context();
            var front = OwnPlan(c, new Vector3(1.6f, .8f, 3.5f)); var behind = Observe(c, new Vector2(3.2f, 7.5f));
            double plainFront = Share(Sample(Ai(c, Completo(c)), behind, front), Attack);
            double coteFront = Share(Sample(Ai(c, Styled(c, RivalPersonaId.FrontAttacker, At())), behind, front), Attack);
            Assert.That(coteFront - plainFront, Is.GreaterThanOrEqualTo(.10), "front: " + coteFront + " vs " + plainFront);
            var back = OwnPlan(c, new Vector3(1.6f, .8f, 8f)); var ahead = Observe(c, new Vector2(3.2f, 4.5f));
            double plainBack = Share(Sample(Ai(c, Completo(c)), ahead, back), Attack);
            double coteBack = Share(Sample(Ai(c, Styled(c, RivalPersonaId.FrontAttacker, At())), ahead, back), Attack);
            Assert.That(coteBack - plainBack, Is.LessThanOrEqualTo(.05), "back: " + coteBack + " vs " + plainBack);
            var persona = RivalPersona.Get(RivalPersonaId.FrontAttacker);
            Assert.That(persona.Mode(At(own: 1, opponent: 3)), Is.EqualTo(RivalPersonaMode.Reckless));
            Assert.That(persona.Mode(At(own: 2, opponent: 3)), Is.EqualTo(RivalPersonaMode.Base));
            double reckless = Share(Sample(Ai(c, Styled(c, RivalPersonaId.FrontAttacker, At(own: 1, opponent: 3))), ahead, back), Attack);
            Assert.That(reckless, Is.GreaterThan(coteBack), "two down he attacks from the back: " + reckless + " vs " + coteBack);
        }

        // Criterion 7 (changed by the PO on 22 Dec): from 0.75 Nate reads a deep opponent. He no longer has to attack from the back corner with
        // two-wall shots, which gave points back; reading, he attacks from there at most 5 pp more than in his base mode.
        [Test] public void Criterion07_Nate_ReadsADeepOpponent_AndDoesNotForceTheCorner()
        {
            var c = Context();
            var persona = RivalPersona.Get(RivalPersonaId.Reader);
            Assert.That(persona.Mode(At(read: .75)), Is.EqualTo(RivalPersonaMode.Reading));
            Assert.That(persona.Mode(At(read: .74)), Is.EqualTo(RivalPersonaMode.Base));
            var corner = OwnPlan(c, new Vector3(.9f, .8f, 8.6f)); var o = Observe(c, new Vector2(1.5f, 6.5f));
            double calm = Share(Sample(Ai(c, Styled(c, RivalPersonaId.Reader, At(read: .6))), o, corner), Attack);
            double reading = Share(Sample(Ai(c, Styled(c, RivalPersonaId.Reader, At(read: .9))), o, corner), Attack);
            Assert.That(reading - calm, Is.LessThanOrEqualTo(.05), "reading: " + reading + " vs " + calm);
        }

        // Criterion 7 bis (review of 22 Dec): answering short from the T gave the point back to a deep player (0.45 -> 0.61 of the points in the
        // headless probe). Reading must show in where he waits, and he must not chase the drop; varied play leaves him the plain Completo.
        [Test] public void Criterion07b_Nate_ReadingWaitsForTheDeepBall_AndVariedPlayFacesAPlainCompleto()
        {
            var c = Context(); var plain = Completo(c);
            var reading = Styled(c, RivalPersonaId.Reader, At(read: .9));
            Assert.That(reading.WaitBehindT - plain.WaitBehindT, Is.InRange(.3, .6), "waits deeper, still ahead of the back quarter");
            Assert.That(reading.DropWeight, Is.EqualTo(plain.DropWeight), "no extra drops: they leave him in front of the next deep ball");
            Assert.That(reading.AttackBase, Is.EqualTo(plain.AttackBase));
            var varied = Styled(c, RivalPersonaId.Reader, At(read: .4));
            Assert.That(varied, Is.EqualTo(plain), "nothing to read: the Completo's weights exactly");
        }

        // Criterion 7 ter (asked by the PO on 22 Dec, criterion 13): waiting deeper was not enough, always playing long still paid more than varying.
        // Reading, from the back half he answers the long ball with a long ball instead of leaving one short.
        [Test] public void Criterion07c_Nate_ReadingAnswersLongWithLong()
        {
            var c = Context(); var own = OwnPlan(c, new Vector3(1.6f, .8f, 6.5f)); var o = Observe(c, new Vector2(2, 8.5f));
            double calm = Share(Sample(Ai(c, Styled(c, RivalPersonaId.Reader, At(read: .6))), o, own), s => s.Option.Long);
            double reading = Share(Sample(Ai(c, Styled(c, RivalPersonaId.Reader, At(read: .9))), o, own), s => s.Option.Long);
            Assert.That(reading - calm, Is.GreaterThanOrEqualTo(.10), "long: " + reading + " vs " + calm);
        }

        // Criterion 7 quater: both are needed for varying to pay (without them the edge fell from 7 pp to a tie, 22 Dec). Reading, a short-of-time
        // reply is chosen, not forced; and after his own short ball he goes back to his wait instead of running up to the T.
        [Test] public void Criterion07d_Nate_ReadingIsNotRushed_AndDoesNotRunUpToTheT()
        {
            var c = Context(); var plain = Completo(c); var reading = Styled(c, RivalPersonaId.Reader, At(read: .9));
            Assert.That(plain.DefenseSlackS, Is.GreaterThan(0)); Assert.That(plain.CoverDepth, Is.LessThan(0), "the Completo runs up to the T");
            var tight = OwnPlan(c, new Vector3(1.6f, .8f, 6.5f), plain.DefenseSlackS / 2); var o = Observe(c, new Vector2(2, 8.5f));
            Assert.That(Sample(Ai(c, plain), o, tight, 200).All(s => s.Defensive), Is.True, "short of time the Completo only defends");
            Assert.That(Sample(Ai(c, reading), o, tight, 200).Any(s => s.Defensive), Is.False, "Nate knew where it was going");
            Assert.That(reading.CoverDepth, Is.EqualTo(0));
        }

        // Criterion 8: Lucho changes plan with each game of the final, his own game ball comes first, and game 2 attacks more than game 1.
        [Test] public void Criterion08_Lucho_ChangesPlanEachGame_AndPlaysSafeOnHisGameBall()
        {
            var c = Context();
            var persona = RivalPersona.Get(RivalPersonaId.Champion);
            Assert.That(persona.Mode(At(bestOfThree: true)), Is.EqualTo(RivalPersonaMode.Patient));
            Assert.That(persona.Mode(At(ownGames: 1, bestOfThree: true)), Is.EqualTo(RivalPersonaMode.Attacking));
            Assert.That(persona.Mode(At(opponentGames: 1, bestOfThree: true)), Is.EqualTo(RivalPersonaMode.Attacking));
            Assert.That(persona.Mode(At(ownGames: 1, opponentGames: 1, bestOfThree: true)), Is.EqualTo(RivalPersonaMode.Decider));
            Assert.That(persona.Mode(At(own: 6, opponent: 3, bestOfThree: true)), Is.EqualTo(RivalPersonaMode.Clutch), "6-3 to 7 by 2 is his game ball");
            Assert.That(persona.Mode(At(own: 6, opponent: 6, bestOfThree: true)), Is.EqualTo(RivalPersonaMode.Patient), "6-6 is not: 7-6 does not close by 2");
            Assert.That(persona.Mode(At(own: 7, opponent: 6, bestOfThree: true)), Is.EqualTo(RivalPersonaMode.Clutch), "8-6 closes");
            Assert.That(persona.Apply(Completo(c), At(own: 6, opponent: 3, bestOfThree: true)).RiskAversion,
                Is.GreaterThan(persona.Apply(Completo(c), At(bestOfThree: true)).RiskAversion), "safer on his game ball");
            var mid = OwnPlan(c, new Vector3(1.6f, .8f, 6.5f)); var o = Observe(c, new Vector2(2, 8.5f));
            double first = Share(Sample(Ai(c, persona.Apply(Completo(c), At(bestOfThree: true))), o, mid), Attack);
            double second = Share(Sample(Ai(c, persona.Apply(Completo(c), At(ownGames: 1, bestOfThree: true))), o, mid), Attack);
            Assert.That(second, Is.GreaterThan(first), "game 2 attacks more: " + second + " vs " + first);
        }

        // Criterion 9: the mode depends only on the situation, and the same situation always gives the same style.
        [Test] public void Criterion09_ModeAndStyle_DependOnlyOnTheSituation()
        {
            var c = Context();
            foreach (RivalPersonaId id in Enum.GetValues(typeof(RivalPersonaId)))
            {
                if (id == RivalPersonaId.None) continue;
                var persona = RivalPersona.Get(id);
                foreach (var s in new[] { At(), At(ownRun: 3), At(own: 1, opponent: 4, opponentRun: 3), At(read: .9), At(own: 6, opponent: 2, ownGames: 1, opponentGames: 1, bestOfThree: true) })
                {
                    Assert.That(persona.Mode(s), Is.EqualTo(persona.Mode(s)));
                    var a = persona.Apply(Completo(c), s); var b = persona.Apply(Completo(c), s);
                    Assert.That(a.VolleyBias, Is.EqualTo(b.VolleyBias)); Assert.That(a.AttackAhead, Is.EqualTo(b.AttackAhead));
                    Assert.That(a.RiskAversion, Is.EqualTo(b.RiskAversion)); Assert.That(a.BoastWeight, Is.EqualTo(b.BoastWeight));
                }
            }
            // Personas that do not read a field ignore it: Santi does not care about the read, Nate does not care about runs.
            Assert.That(RivalPersona.Get(RivalPersonaId.OwnsTheT).Mode(At(read: 1)), Is.EqualTo(RivalPersonaMode.Base));
            Assert.That(RivalPersona.Get(RivalPersonaId.Reader).Mode(At(ownRun: 5)), Is.EqualTo(RivalPersonaMode.Base));
        }

        // Mini-bosses (spec 2026-12-22-jefes-personalidad, §4.2): one habit each over the stage's own style, no modes. Choices are read at the
        // stage's own level and boss noise, as the game plays them. Margins fixed before the weights.
        private static CareerStage Stage(int number) => CareerLadder.Stages[number - 1];
        private static RivalStyle Plain(RallyContext c, int number) => RivalStyle.For(c.Params, Stage(number).Style);
        private static RivalStyle Mini(RallyContext c, int number, RivalPersonaId id) => RivalPersona.Get(id).Apply(Plain(c, number), At());
        private static RivalAi StageAi(RallyContext c, int number, RivalStyle style)
            => new RivalAi(c, Stage(number).Difficulty(c.Params), style, 7, Stage(number).Level);

        [Test] public void Criterion14_Pancho_MovesYou_ToTheSideAwayFromYou()
        {
            var c = Context(); var own = OwnPlan(c, new Vector3(1.6f, .8f, 6.5f));
            // Mirrored opponents beside the T, so neither straight nor cross is favoured by the geometry.
            double AwaySide(RivalStyle style)
            {
                double total = 0;
                foreach (var x in new[] { 1.5f, 4.9f })
                    total += Share(Sample(StageAi(c, 3, style), Observe(c, new Vector2(x, 5.9f)), own), s => (s.Option.Zone.x - 3.2f) * (x - 3.2f) < 0);
                return total / 2;
            }
            double plain = AwaySide(Plain(c, 3)), pancho = AwaySide(Mini(c, 3, RivalPersonaId.Mover));
            Assert.That(pancho - plain, Is.GreaterThanOrEqualTo(.10), "away side: " + pancho + " vs " + plain);
            Assert.That(Mini(c, 3, RivalPersonaId.Mover).WaitBehindT, Is.EqualTo(Plain(c, 3).WaitBehindT), "he still hangs back: short balls are his weakness");
        }

        [Test] public void Criterion15_Tomi_AttacksFromMidcourt_NotFromTheBackCorner()
        {
            var c = Context(); var onT = Observe(c, new Vector2(3.2f, 5.5f));
            var mid = OwnPlan(c, new Vector3(1.6f, .8f, 6.8f)); var corner = OwnPlan(c, new Vector3(.9f, .8f, 8.6f));
            var plain = Plain(c, 7); var tomi = Mini(c, 7, RivalPersonaId.MidcourtAttacker);
            double plainMid = Share(Sample(StageAi(c, 7, plain), onT, mid), Attack), tomiMid = Share(Sample(StageAi(c, 7, tomi), onT, mid), Attack);
            Assert.That(tomiMid - plainMid, Is.GreaterThanOrEqualTo(.10), "midcourt: " + tomiMid + " vs " + plainMid);
            double plainBack = Share(Sample(StageAi(c, 7, plain), onT, corner), Attack), tomiBack = Share(Sample(StageAi(c, 7, tomi), onT, corner), Attack);
            Assert.That(tomiBack - plainBack, Is.LessThanOrEqualTo(.05), "back corner: " + tomiBack + " vs " + plainBack);
        }

        [Test] public void Criterion16_Marcus_VolleysWhatHeIsOffered()
        {
            var c = Context();
            // A volley from behind the T against a bounce he could attack in front of it: the plain Definidor already volleys most offers in the
            // usual geometries (.83-.90), which leaves no room for the margin; here he volleys about half.
            var own = WithVolley(c, OwnPlan(c, new Vector3(1.6f, .8f, 3.5f), .4), new Vector3(1.7f, 1.2f, 6.8f));
            var o = Observe(c, new Vector2(3.2f, 7.5f));
            double plain = Share(Sample(StageAi(c, 11, Plain(c, 11)), o, own), s => s.Volley);
            double marcus = Share(Sample(StageAi(c, 11, Mini(c, 11, RivalPersonaId.Volleyer)), o, own), s => s.Volley);
            Assert.That(marcus - plain, Is.GreaterThanOrEqualTo(.15), "volleys: " + marcus + " vs " + plain);
        }

        [Test] public void Criterion17_Leo_WaitsDeeper_AndPlaysLonger()
        {
            var c = Context(); var plain = Plain(c, 15); var leo = Mini(c, 15, RivalPersonaId.Marathoner);
            Assert.That(StageAi(c, 15, leo).Wait.y - StageAi(c, 15, plain).Wait.y, Is.InRange(.2f - 1e-4f, .6f + 1e-4f), "waits deeper");
            var own = OwnPlan(c, new Vector3(1.6f, .8f, 6.5f)); var o = Observe(c, new Vector2(2, 8.5f));
            double basic = Share(Sample(StageAi(c, 15, plain), o, own), s => s.Option.Long), longer = Share(Sample(StageAi(c, 15, leo), o, own), s => s.Option.Long);
            Assert.That(longer - basic, Is.GreaterThanOrEqualTo(.05), "long: " + longer + " vs " + basic);
        }

        // One habit, no plan changes: Base in every situation, the stage's style family, finite weights (Fondista's closed drop zone, -inf,
        // is the style's own and is inherited).
        [TestCase(3, RivalPersonaId.Mover)][TestCase(7, RivalPersonaId.MidcourtAttacker)][TestCase(11, RivalPersonaId.Volleyer)][TestCase(15, RivalPersonaId.Marathoner)]
        public void Criterion18_MiniBosses_HaveNoModes(int number, RivalPersonaId id)
        {
            var c = Context(); var persona = RivalPersona.Get(id); var plain = Plain(c, number);
            var first = persona.Apply(plain, At());
            foreach (var s in new[] { At(), At(ownRun: 5), At(opponent: 5, opponentRun: 5), At(own: 6, opponent: 2), At(read: 1), At(read: 0),
                At(ownGames: 1, opponentGames: 1, bestOfThree: true) })
            {
                Assert.That(persona.Mode(s), Is.EqualTo(RivalPersonaMode.Base));
                var style = persona.Apply(plain, s);
                Assert.That(style, Is.EqualTo(first), "the same weights in every situation");
                Assert.That(style.Id, Is.EqualTo(Stage(number).Style));
                foreach (var w in new[] { style.LongWeight, style.AwayWeight, style.TimeWeight, style.DropWeight, style.RiskAversion, style.DefenseSlackS, style.DropMinSlackS,
                    style.AttackBase, style.AttackAhead, style.VolleyBias, style.VolleyMinKS, style.VolleySteal, style.WaitBehindT, style.CoverDepth, style.BoastWeight })
                    Assert.That(double.IsNaN(w) || double.IsInfinity(w), Is.False, id + " has a finite weight");
                Assert.That(style.DropZoneAhead == plain.DropZoneAhead || !double.IsNaN(style.DropZoneAhead) && !double.IsInfinity(style.DropZoneAhead), Is.True);
            }
        }

        // Criterion 11: the runs follow the points (a replayed point changes nothing) and the situation is read from the rival's side.
        [Test] public void Criterion11_Runs_FollowThePoints_AndTheSituationIsTheRivals()
        {
            var runs = new PersonaRuns(); var match = new MatchScore(7, 2, PlayerId.Human);
            runs.OnPoint(PlayerId.Rival); match.PointWon(PlayerId.Rival);
            runs.OnPoint(null);
            runs.OnPoint(PlayerId.Rival); match.PointWon(PlayerId.Rival);
            Assert.That((runs.Rival, runs.Human), Is.EqualTo((2, 0)));
            var s = runs.Situation(match, .8);
            Assert.That((s.Own, s.Opponent, s.OwnRun, s.OpponentRun, s.Target, s.Margin, s.OpponentRead), Is.EqualTo((2, 0, 2, 0, 7, 2, .8)));
            Assert.That(RivalPersona.Get(RivalPersonaId.OwnsTheT).Mode(s), Is.EqualTo(RivalPersonaMode.Hot), "two straight: Santi is on a run");
            runs.OnPoint(PlayerId.Human); match.PointWon(PlayerId.Human);
            Assert.That((runs.Rival, runs.Human), Is.EqualTo((0, 1)));
            Assert.That(RivalPersona.Get(RivalPersonaId.OwnsTheT).Mode(runs.Situation(match, .8)), Is.EqualTo(RivalPersonaMode.Base), "a human point ends the run");
            runs.Reset();
            Assert.That((runs.Rival, runs.Human), Is.EqualTo((0, 0)));
        }
    }
}
