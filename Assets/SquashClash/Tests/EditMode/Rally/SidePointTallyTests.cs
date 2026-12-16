using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using UnityEditor;
using UnityEngine;

namespace SquashClash.Core.Tests.Rally
{
    // «Puntos por lado» (spec 2026-12-15-puntos-por-lado): CA-1, CA-2, CA-3(a), CA-4, CA-5 and the pure part of CA-6.
    public sealed class SidePointTallyTests
    {
        private const StrokeSide Forehand = StrokeSide.Drive, Backhand = StrokeSide.Backhand;

        private static (int forehand, int backhand, int noSide, int accepted, int rejected) Counts(SidePointTally t)
            => (t.Forehand, t.Backhand, t.NoSide, t.Accepted, t.Rejected);

        private static void Point(SidePointTally t, PlayerId? winner, params (StrokeSide side, bool accepted)[] candidates)
        {
            t.BeginPoint();
            foreach (var c in candidates) t.OnCandidate(c.side, c.accepted);
            t.EndPoint(winner);
        }

        // ---- CA-1 ----
        [Test]
        public void CA01_RejectedAsFirstCandidate_LeavesThePointWithoutSide()
        {
            var t = new SidePointTally();
            Point(t, PlayerId.Human, (Backhand, false));
            Assert.That(Counts(t), Is.EqualTo((0, 0, 1, 0, 1)));
        }

        [Test]
        public void CA01_RejectedAfterAnAccepted_KeepsTheAcceptedSide()
        {
            var t = new SidePointTally();
            Point(t, PlayerId.Human, (Forehand, true), (Backhand, false));
            Assert.That(Counts(t), Is.EqualTo((1, 0, 0, 1, 1)));
        }

        [Test]
        public void CA01_RivalErrorAfterAHumanStroke_CountsForThatStrokeSide()
        {
            var t = new SidePointTally();
            Point(t, PlayerId.Human, (Backhand, true));
            Assert.That(Counts(t), Is.EqualTo((0, 1, 0, 1, 0)));
        }

        [Test]
        public void CA01_AnotherAcceptedStrokeInThePoint_ReplacesThePrevious()
        {
            var t = new SidePointTally();
            Point(t, PlayerId.Human, (Backhand, true), (Backhand, true), (Forehand, true));
            Assert.That(Counts(t), Is.EqualTo((1, 0, 0, 3, 0)));
        }

        [Test]
        public void CA01_HumanDirectServe_IsWithoutSide()
        {
            var t = new SidePointTally();
            Point(t, PlayerId.Human);
            Assert.That(Counts(t), Is.EqualTo((0, 0, 1, 0, 0)));
        }

        [Test]
        public void CA01_RivalServeFault_IsWithoutSide_AndThePointStartClearsThePendingSide()
        {
            var t = new SidePointTally();
            Point(t, PlayerId.Rival, (Forehand, true));
            Point(t, PlayerId.Human);
            Assert.That(Counts(t), Is.EqualTo((0, 0, 1, 1, 0)));
        }

        [Test]
        public void CA01_PointStart_ClearsASideThatNeverReachedAPointEnd()
        {
            var t = new SidePointTally();
            t.BeginPoint();
            t.OnCandidate(Backhand, true);
            Point(t, PlayerId.Human);
            Assert.That(Counts(t), Is.EqualTo((0, 0, 1, 1, 0)));
        }

        [Test]
        public void CA01_RivalPointsAndPointsWithoutWinner_AddToNoSideCount()
        {
            var t = new SidePointTally();
            Point(t, PlayerId.Rival, (Forehand, true));
            Point(t, null, (Backhand, true));
            Point(t, PlayerId.Rival);
            Point(t, null);
            Assert.That(Counts(t), Is.EqualTo((0, 0, 0, 2, 0)));
        }

        // The tally receives the drawn side of every evaluated stroke, whatever the stroke was.
        [Test]
        public void CA01_AVolleyCountsByItsSide()
        {
            var t = new SidePointTally();
            Point(t, PlayerId.Human, (Backhand, true), (Forehand, true));
            Assert.That(Counts(t), Is.EqualTo((1, 0, 0, 2, 0)));
        }

        [Test]
        public void CA01_ATwoWallShotCountsByItsSide()
        {
            var t = new SidePointTally();
            Point(t, PlayerId.Human, (Forehand, true), (Backhand, true));
            Assert.That(Counts(t), Is.EqualTo((0, 1, 0, 2, 0)));
        }

        [Test]
        public void CA01_Reset_ZeroesEverything()
        {
            var t = new SidePointTally();
            Point(t, PlayerId.Human, (Forehand, true));
            Point(t, PlayerId.Human, (Backhand, true), (Forehand, false));
            Point(t, PlayerId.Human);
            Assert.That(Counts(t), Is.EqualTo((1, 1, 1, 2, 1)), "premise: every counter holds something");
            t.Reset();
            Assert.That(Counts(t), Is.EqualTo((0, 0, 0, 0, 0)));
            Point(t, PlayerId.Human);
            Assert.That(Counts(t), Is.EqualTo((0, 0, 1, 0, 0)), "no pending side survives the reset");
        }

        [Test]
        public void CA01_EveryCandidateIsReportedWithItsSideAndVerdict()
        {
            var t = new SidePointTally();
            var seen = new List<(StrokeSide, bool)>();
            t.CandidateReceived += (side, accepted) => seen.Add((side, accepted));
            Point(t, PlayerId.Human, (Backhand, true), (Forehand, false), (Forehand, true));
            Assert.That(seen, Is.EqualTo(new[] { (Backhand, true), (Forehand, false), (Forehand, true) }));
        }

        // ---- CA-2 ----
        private static PlayerCatalog Catalog()
            => PlayerCatalog.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/SquashClash/Editor/PlayerSelection/Players.v1.json").text);

        [Test]
        public void CA02_TheDrawnSide_IsTheSideWhoseRatingFatigueArmApplies()
        {
            // Finisher: forehand above neutral and backhand below, so the sign of the side's power term tells which rating was applied.
            var profile = Catalog().Resolve(PlayerCatalog.FinisherId);
            Assert.That(profile.Rating(PlayerAttribute.Forehand), Is.GreaterThan(50), "premise");
            Assert.That(profile.Rating(PlayerAttribute.Backhand), Is.LessThan(50), "premise");
            var traits = PlayerTraits.For(profile);
            var cases = new[]
            {
                (geometric: Forehand, left: false, drawn: Forehand),
                (geometric: Backhand, left: false, drawn: Backhand),
                (geometric: Forehand, left: true, drawn: Backhand),
                (geometric: Backhand, left: true, drawn: Forehand),
            };
            var wrong = new List<string>();
            foreach (var c in cases)
            {
                var arm = FatigueArm.None.WithPlayer(traits, c.left).ForSide(c.geometric);
                Assert.That(arm.PowerFraction, Is.Not.EqualTo(traits.PowerFraction), "premise: the side term acts");
                var applied = arm.PowerFraction > traits.PowerFraction ? Forehand : Backhand;
                Assert.That(applied, Is.EqualTo(c.drawn), "premise: FatigueArm applies the rating of the expected drawn side");
                var actual = SidePointTally.DrawnSide(c.geometric, c.left);
                if (actual != applied) wrong.Add($"geometric {c.geometric}, leftHanded {c.left}: expected {applied}, got {actual}");
            }
            Assert.That(wrong, Is.Empty, string.Join("; ", wrong));
        }

        // ---- CA-3(a) ----
        private static BodyFrame Body(float x) => new BodyFrame(new Vector2(x, 6f), true, 1.6f, .7f, .5f, 1.2f, .2f);

        private static CausalReference Reference(long firstStep, params float[] bodyX)
        {
            var frames = new BodyFrame[bodyX.Length];
            for (int i = 0; i < bodyX.Length; i++) frames[i] = Body(bodyX[i]);
            return new CausalReference(new CausalReference.Segment[0], new long[0], 0, 1, default, 0, frames, firstStep);
        }

        [Test]
        public void CA03a_ACrossingFromDriveToBackhand_FollowsTheRealContact()
        {
            // The plan was made at step 10, body at x = 3: the ball at x = 2.5 is a drive. At the real contact step the body is at x = 2.
            var reference = Reference(10, 3f, 2f);
            var contact = new Vector3(2.5f, 1f, 6f);
            Assert.That(reference.BodyAt(10).SideFor(contact), Is.EqualTo(StrokeSide.Drive), "premise: the plan says drive");
            Assert.That(reference.BodyAt(11).SideFor(contact), Is.EqualTo(StrokeSide.Backhand), "premise: the contact is a backhand");
            Assert.That(SidePointTally.ContactSide(reference, 11, contact), Is.EqualTo(StrokeSide.Backhand));
        }

        [Test]
        public void CA03a_ACrossingFromBackhandToDrive_FollowsTheRealContact()
        {
            var reference = Reference(20, 2f, 3f);
            var contact = new Vector3(2.5f, 1f, 6f);
            var seen = new[] { SidePointTally.ContactSide(reference, 20, contact), SidePointTally.ContactSide(reference, 21, contact) };
            Assert.That(seen, Is.EqualTo(new[] { StrokeSide.Backhand, StrokeSide.Drive }), "body at the contact step, at each step");
        }

        // ---- CA-4 ----
        [TestCase(6, 3, 67, 33)]
        [TestCase(1, 0, 100, 0)]
        [TestCase(0, 1, 0, 100)]
        [TestCase(1, 7, 13, 87)]
        [TestCase(4, 4, 50, 50)]
        [TestCase(1, 2, 33, 67)]
        [TestCase(9, 3, 75, 25)]
        public void CA04_TextInSpanish(int forehand, int backhand, int forehandPercent, int backhandPercent)
        {
            Assert.That(SidePointTally.Line(forehand, backhand, Language.Spanish),
                Is.EqualTo($"Por lado: Drive {forehandPercent} % · Revés {backhandPercent} %"));
        }

        [TestCase(6, 3, 67, 33)]
        [TestCase(1, 0, 100, 0)]
        [TestCase(0, 1, 0, 100)]
        [TestCase(1, 7, 13, 87)]
        [TestCase(4, 4, 50, 50)]
        [TestCase(1, 2, 33, 67)]
        [TestCase(9, 3, 75, 25)]
        public void CA04_TextInEnglish(int forehand, int backhand, int forehandPercent, int backhandPercent)
        {
            Assert.That(SidePointTally.Line(forehand, backhand, Language.English),
                Is.EqualTo($"By side: Forehand {forehandPercent}% · Backhand {backhandPercent}%"));
        }

        [TestCase(Language.Spanish)]
        [TestCase(Language.English)]
        public void CA04_TheNamesComeFromTheTraitStrings(Language language)
        {
            var line = SidePointTally.Line(6, 3, language);
            Assert.That(line, Does.Contain(Loc.Get("trait.forehand", language)));
            Assert.That(line, Does.Contain(Loc.Get("trait.backhand", language)));
        }

        // ---- CA-5 ----
        [Test]
        public void CA05_NoSidedPoints_NoText_AndOneSideShowsBoth()
        {
            Assert.That(SidePointTally.Line(0, 0, Language.Spanish), Is.Empty, "no sided points: the row has nothing to say");
            Assert.That(SidePointTally.Line(0, 0, Language.English), Is.Empty);
            Assert.That(SidePointTally.Line(1, 0, Language.Spanish), Is.EqualTo("Por lado: Drive 100 % · Revés 0 %"), "one sided point is enough");
            Assert.That(SidePointTally.Line(0, 1, Language.English), Is.EqualTo("By side: Forehand 0% · Backhand 100%"));
        }

        [Test]
        public void CA05_OnlyPointsWithoutSide_NoText()
        {
            var t = new SidePointTally();
            for (int i = 0; i < 7; i++) Point(t, PlayerId.Human);
            Assert.That(t.NoSide, Is.EqualTo(7), "premise: seven points won without a side");
            Assert.That(SidePointTally.Line(t.Forehand, t.Backhand, Language.Spanish), Is.Empty);
        }

        [Test]
        public void CA05_NothingDependsOnTheMatchEndingAtSeven()
        {
            var t = new SidePointTally();
            for (int i = 0; i < 12; i++) Point(t, PlayerId.Human, (i < 9 ? Forehand : Backhand, true));
            Assert.That(SidePointTally.Line(t.Forehand, t.Backhand, Language.Spanish), Is.EqualTo("Por lado: Drive 75 % · Revés 25 %"));
        }

        // ---- CA-6, pure part ----
        [Test]
        public void CA06_TheFinisherHighlightsTheForehand()
        {
            Assert.That(SidePointTally.StrongSide(Catalog().Resolve(PlayerCatalog.FinisherId)), Is.EqualTo((StrokeSide?)Forehand));
        }

        [Test]
        public void CA06_TheTacticianHighlightsTheBackhand()
        {
            Assert.That(SidePointTally.StrongSide(Catalog().Resolve(PlayerCatalog.TacticianId)), Is.EqualTo((StrokeSide?)Backhand));
        }

        [Test]
        public void CA06_AnEvenPairOrNoProfile_HighlightsNothing()
        {
            var catalog = Catalog();
            Assert.That(SidePointTally.StrongSide(catalog.Resolve(PlayerCatalog.ReferenceId)), Is.Null);
            Assert.That(SidePointTally.StrongSide(catalog.Resolve(PlayerCatalog.RetrieverId)), Is.Null);
            Assert.That(SidePointTally.StrongSide(null), Is.Null);
        }
    }
}
