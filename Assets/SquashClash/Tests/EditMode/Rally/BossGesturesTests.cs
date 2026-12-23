using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Core.Tests.Rally
{
    // Boss gestures (spec 2026-12-22-jefes-personalidad, §3): who has them, their curves and when the waiting one plays.
    public sealed class BossGesturesTests
    {
        private const RivalPersonaId Santi = RivalPersonaId.OwnsTheT;
        private MatchScore match;
        private BossWaitGesture gesture;
        [SetUp] public void Fresh() { match = MatchScore.ForFormat(MatchFormat.Seven, PlayerId.Human); gesture = new BossWaitGesture(); }

        [Test] public void OnlySantisStageHasThem()
        {
            Assert.That(CareerLadder.Stages.Where(BossGestures.Has).Select(s => s.Number), Is.EqualTo(new[] { 4 }));
            Assert.That(BossGestures.Has(Santi), Is.True);
            Assert.That(BossGestures.Has(RivalPersonaId.None), Is.False);
            Assert.That(BossGestures.Has((CareerStage)null), Is.False);
        }

        [TestCase(BossGestures.WaitFrom)] [TestCase(BossGestures.LatestStart)] public void TheWaitCurve_LivesBetweenItsTwoMoments_AndHasNoJump(double start)
        {
            Assert.That(BossGestures.Wait(0, start), Is.Zero); Assert.That(BossGestures.Wait(BossGestures.WaitFrom, start), Is.Zero);
            Assert.That(BossGestures.Wait(BossGestures.WaitUntil, start), Is.Zero); Assert.That(BossGestures.Wait(3, start), Is.Zero);
            Assert.That(BossGestures.Wait(1.7, start), Is.EqualTo(1f));
            float previous = 0, previousTap = 0; int taps = 0; bool down = false;
            for (int i = 0; i <= 360; i++)
            {
                double t = i / 120d; float w = BossGestures.Wait(t, start), tap = BossGestures.Tap(t, start);
                Assert.That(w, Is.InRange(0f, 1f)); Assert.That(tap, Is.InRange(0f, 1f));
                Assert.That(System.Math.Abs(w - previous), Is.LessThan(.15f), "jump at " + t);
                Assert.That(System.Math.Abs(tap - previousTap), Is.LessThan(.3f), "tap jump at " + t);
                if (tap > 0) Assert.That(w, Is.EqualTo(1f), "it taps only once the racket is there, at " + t);
                if (tap > .9f && !down) { taps++; down = true; } else if (tap < .1f) down = false;
                previous = w; previousTap = tap;
            }
            Assert.That(taps, Is.EqualTo(2));
        }

        private float Peak(int point, int game = 1, bool humanServes = true, double stillFrom = 0, RivalPersonaId id = Santi, double pausedAt = -1, double skipAt = -1)
        {
            float peak = 0;
            for (int i = 0; i <= 180; i++)
            {
                double t = i / 60d;
                gesture.Update(new BossWaitFrame { Persona = id, Match = match, Point = point, Game = game, HumanServePause = humanServes, Still = t >= stillFrom,
                    ClockRunning = !(pausedAt >= 0 && System.Math.Abs(t - pausedAt) < .02), Elapsed = skipAt >= 0 && t >= skipAt ? 3 : t });
                if (t <= BossGestures.WaitFrom || t >= BossGestures.WaitUntil) Assert.That(gesture.Weight, Is.Zero, "outside its window, at " + t);
                if (skipAt >= 0 && t >= skipAt || pausedAt >= 0 && t >= pausedAt) Assert.That(gesture.Weight, Is.Zero, "cut, at " + t);
                peak = System.Math.Max(peak, gesture.Weight);
            }
            gesture.Update(new BossWaitFrame { Persona = id, Match = match, Point = point + 1, Game = game, ClockRunning = true });
            Assert.That(gesture.Weight, Is.Zero, "in play");
            return peak;
        }

        [Test] public void ItPlaysOnceAGame_InTheFirstPauseOfTheHumansServe()
        {
            Assert.That(Peak(1, humanServes: false), Is.Zero, "the rival serves");
            Assert.That(Peak(2), Is.EqualTo(1f), "first pause of the human's serve");
            for (int point = 3; point < 9; point++) Assert.That(Peak(point), Is.Zero, "same game, point " + point);
            Assert.That(Peak(9, game: 2), Is.EqualTo(1f), "a new game");
        }
        [Test] public void TwoPausesOfTheHumansServe_PassBetweenTwoGestures()
        {
            Assert.That(Peak(1), Is.EqualTo(1f));
            Assert.That(Peak(2, game: 2), Is.Zero); Assert.That(Peak(3, game: 2, humanServes: false), Is.Zero); Assert.That(Peak(4, game: 2), Is.Zero);
            Assert.That(Peak(5, game: 2), Is.EqualTo(1f), "after two pauses");
        }
        [Test] public void IfHeIsStillWalking_ItWaitsForTheNextPause()
        {
            Assert.That(Peak(1, stillFrom: 1.5), Is.Zero);
            Assert.That(Peak(2), Is.EqualTo(1f)); Fresh();
            Assert.That(Peak(1, stillFrom: 1.3), Is.EqualTo(1f), "in time");
        }
        [Test] public void ServingOrPausing_CutsIt_AndItDoesNotComeBack()
        {
            Assert.That(Peak(1, skipAt: 1.6), Is.EqualTo(1f)); Fresh();
            Assert.That(Peak(1, pausedAt: 1.6), Is.EqualTo(1f));
        }
        [Test] public void AnotherRival_NeverPlaysIt_AndANewMatchStartsOver()
        {
            Assert.That(Peak(1, id: RivalPersonaId.None), Is.Zero); Assert.That(Peak(2, id: RivalPersonaId.Reader), Is.Zero);
            Assert.That(Peak(3), Is.EqualTo(1f));
            match = MatchScore.ForFormat(MatchFormat.Seven, PlayerId.Human);
            Assert.That(Peak(1), Is.EqualTo(1f), "a rematch");
        }
        [Test] public void SwitchedOff_NothingPlays()
        {
            try { BossGestures.Enabled = false; Assert.That(BossGestures.Has(Santi), Is.False); Assert.That(Peak(1), Is.Zero); }
            finally { BossGestures.Enabled = true; }
        }

        // The «VS»: Santi has his own stance and the player keeps the one of its profile; nobody else changes.
        [Test] public void TheIntro_GivesSantiHisStance_AndLeavesTheOthers()
        {
            var catalog = PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "SquashClash/Editor/PlayerSelection/Players.v1.json"))); var bars = new[] { PlayerAttribute.Power };
            foreach (var stage in CareerLadder.Stages.Where(s => s.IsBossMatch))
            {
                var card = MatchIntroCard.Career(catalog, catalog.Resolve(PlayerCatalog.ReferenceId), stage, bars);
                if (stage.Number != 4) { Assert.That((int)card.Rival.Stance, Is.LessThan(3), stage.Rival); continue; }
                Assert.That(card.Rival.Stance, Is.EqualTo(MatchIntroStance.OwnsTheT));
                Assert.That(card.Player.Stance, Is.EqualTo(MatchIntroStance.CrossedArms), "nobody to differ from");
            }
        }
        [Test] public void TheRallysHash_DoesNotMove() => Assert.That(new RallyParams().Hash, Is.EqualTo("188e3c238238"));
    }
}
