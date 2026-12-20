using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Camera;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using Lens = UnityEngine.Camera;

namespace SquashClash.Core.Tests.Rally
{
    public sealed class ArenaReactionTests
    {
        private const PlayerId H = PlayerId.Human, R = PlayerId.Rival;
        private const RallyPhase Over = RallyPhase.PointOver, Final = RallyPhase.MatchOver;
        private ArenaReaction reaction;
        private MatchScore match;

        [SetUp]
        public void Start()
        {
            reaction = new ArenaReaction();
            match = new MatchScore(7, 2, H);
        }

        private ArenaMoment Win(PlayerId player, int shots = 1)
        {
            Assert.That(match.PointWon(player), Is.True);
            reaction.Close(match, new PointResult(player, default, shots, null));
            return reaction.Moment;
        }

        [Test]
        public void LongPointNeedsTwelveAndAWinner_EvenOutsideAMatch([Values(H, R)] PlayerId winner)
        {
            Assert.That(Win(winner, 11), Is.EqualTo(ArenaMoment.Quiet));
            reaction.Close(null, new PointResult(winner, default, 12, null));
            Assert.That(reaction.Moment, Is.EqualTo(ArenaMoment.LongRally));
            Assert.That(reaction.Cue(Over, .7f, 1).x, Is.GreaterThan(0));
            reaction.Close(null, new PointResult(null, default, 200, null));
            Assert.That(reaction.Moment, Is.EqualTo(ArenaMoment.Quiet));
            Assert.That(reaction.Cue(Over, .7f, 1), Is.EqualTo(Vector4.zero));
        }

        [Test]
        public void OnlyTheFirstTieAfterThreeDownGetsTheWave([Values(H, R)] PlayerId winner)
        {
            var other = winner == H ? R : H;
            Win(other); Win(other); Win(other);
            Win(winner);
            Assert.That(Win(winner), Is.EqualTo(ArenaMoment.Quiet));
            reaction.Close(match, new PointResult(null, default, 200, null));
            Assert.That(Win(winner, 12), Is.EqualTo(ArenaMoment.Comeback));
            Assert.That(reaction.Cue(Over, .7f, 1).z, Is.GreaterThan(.8f));
            Win(other); Win(other); Win(winner);
            Assert.That(Win(winner), Is.EqualTo(ArenaMoment.Quiet));
        }

        [Test]
        public void RematchDoesNotInheritAnUnfinishedComeback()
        {
            Win(R); Win(R); Win(R);
            match = new MatchScore(7, 2, H);
            Win(R);
            Assert.That(Win(H), Is.EqualTo(ArenaMoment.Quiet));
            Win(R); Win(R); Win(R); Win(H); Win(H);
            Assert.That(Win(H), Is.EqualTo(ArenaMoment.Comeback));
        }

        [Test]
        public void CareerGameResetAtSevenLoveIsNotAComeback()
        {
            match = new MatchScore(7, 2, H, bestOfThree: true);
            for (int i = 0; i < 6; i++) Win(R);
            var closingMoment = Win(R);
            Assert.That(match.CompletedGames[0], Is.EqualTo((0, 7)));
            Assert.That(match.Finished, Is.False);
            Assert.That((match.Human, match.Rival), Is.EqualTo((0, 0)));
            Assert.That(closingMoment, Is.EqualTo(ArenaMoment.Quiet));
        }

        [Test]
        public void MatchSetupGameDoesNotCarrySevenLoveIntoOneAll()
        {
            match = MatchScore.ForFormat(MatchFormat.BestOfThree, H);
            for (int i = 0; i < 7; i++) Win(R);
            Assert.That(match.CompletedGames[0], Is.EqualTo((0, 7)));
            Assert.That(match.BeginNextGame(), Is.True);
            Win(R);
            Assert.That(Win(H), Is.EqualTo(ArenaMoment.Quiet));
        }

        [Test]
        public void ThreeDownThenLevelInEitherGameIsAComeback([Values(true, false)] bool career)
        {
            match = career ? new MatchScore(7, 2, H, bestOfThree: true) : MatchScore.ForFormat(MatchFormat.BestOfThree, H);
            for (int game = 0; game < 2; game++)
            {
                for (int i = 0; i < 3; i++) Win(R);
                Win(H); Win(H);
                Assert.That(Win(H), Is.EqualTo(ArenaMoment.Comeback), $"game {game + 1} at 3–3");
                if (game == 0)
                {
                    for (int i = 0; i < 4; i++) Win(R);
                    if (!career) Assert.That(match.BeginNextGame(), Is.True);
                }
            }
        }

        [Test]
        public void MatchBallAndSaveFollowTheActualTargetAndMargin()
        {
            match = new MatchScore(4, 2, R);
            Win(R); Win(H); Win(R);
            Assert.That(Win(R, 12), Is.EqualTo(ArenaMoment.MatchBall));
            Assert.That(Win(H), Is.EqualTo(ArenaMoment.MatchBall), "still match ball");
            Assert.That(Win(H), Is.EqualTo(ArenaMoment.MatchBall), "saved to deuce");
            Assert.That(Win(H), Is.EqualTo(ArenaMoment.MatchBall));
            Assert.That(Win(H, 12), Is.EqualTo(ArenaMoment.Celebration));
            Assert.That(reaction.Push(Final, 4, 0, false, false), Is.GreaterThan(.9f));
            Assert.That(reaction.Push(Final, 4, 0, false, true), Is.Zero);
        }

        [Test]
        public void TheMoveIsConfinedToTheBreakAndNeverMovesTheServeGuide()
        {
            Win(H, 12);
            float Push(float age, float remaining) => reaction.Push(Over, age, remaining, false, false);
            Assert.That(Push(.05f, 2), Is.Zero);
            Assert.That(Push(.8f, 1), Is.InRange(.15f, .8f));
            Assert.That(Push(.8f, .1f), Is.LessThan(Push(.8f, 1)));
            Assert.That(Push(.8f, 0), Is.Zero);
            Assert.That(reaction.Push(Over, .8f, 1, true, false), Is.Zero);
            Assert.That(reaction.Push(Over, .8f, 1, false, true), Is.Zero);
            Assert.That(reaction.Cue(Over, .8f, 0), Is.EqualTo(Vector4.zero));
            foreach (var phase in new[] { RallyPhase.Off, RallyPhase.HumanReception, RallyPhase.RivalReception })
            {
                Assert.That(reaction.Push(phase, .8f, 1, false, false), Is.Zero);
                Assert.That(reaction.Cue(phase, .8f, 1), Is.EqualTo(Vector4.zero));
            }
        }

        [Test]
        public void OnlyTheDrawSeesThePushAndDisablingRestoresTheLens()
        {
            var root = new GameObject("Game lens", typeof(Lens));
            try
            {
                var view = root.GetComponent<Lens>();
                var rig = root.AddComponent<CourtCameraRig>();
                view.fieldOfView = 90;
                root.transform.position = new Vector3(3.2f, 8, 14.75f);
                root.transform.LookAt(new Vector3(3.2f, .4f, 0));
                var world = view.worldToCameraMatrix;
                var projection = view.projectionMatrix;
                rig.DrawPose(view, 0);
                Assert.That(view.worldToCameraMatrix, Is.EqualTo(world));
                Assert.That(view.projectionMatrix, Is.EqualTo(projection));
                rig.DrawPose(view, 1);
                Assert.That(root.transform.position.y, Is.LessThan(8));
                Assert.That(view.fieldOfView, Is.LessThan(90));
                rig.Restore();
                Assert.That(view.worldToCameraMatrix, Is.EqualTo(world));
                Assert.That(view.projectionMatrix, Is.EqualTo(projection));
                rig.DrawPose(view, 1);
                rig.OnDisable();
                Assert.That(view.worldToCameraMatrix, Is.EqualTo(world));
                Assert.That(view.projectionMatrix, Is.EqualTo(projection));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ReplaySeatFollowsLastVisibleSideAndFitsBothBackCorners(
            [Values(.46f, .562f)] float aspect, [Values(-1, 1)] int side)
        {
            var root = new GameObject("Replay lens", typeof(Lens));
            try
            {
                var view = root.GetComponent<Lens>();
                view.aspect = aspect;
                var court = CourtDimensions.Standard();
                float mid = court.Width / 2;
                var clip = new ReplayBuffer(3, 1, 1);
                var points = new[] { new Vector3(mid - side * mid, .05f, court.Length),
                    new Vector3(mid + side * mid, .05f, court.Length) };
                foreach (var p in points) clip.Append(.05f, p, false);
                clip.Append(.05f, points[0], true);
                ReplayLens.Compose(view, court, clip);
                Assert.That((view.transform.position.x - mid) * side, Is.InRange(.4f, mid));
                foreach (var p in points)
                {
                    var panel = view.WorldToViewportPoint(p);
                    Assert.That(panel.z, Is.Positive);
                    Assert.That(panel.x, Is.InRange(.01f, .99f));
                    Assert.That(panel.y, Is.InRange(.15f, .85f));
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ExistingCourtShaderCarriesEachVenuesLight([Values(CourtThemeId.Barrio,
            CourtThemeId.Cobre, CourtThemeId.Noche)] CourtThemeId theme)
        {
            var material = new Material(Resources.Load<Shader>("Visual/CobreCourt"));
            try
            {
                var palette = CourtPalette.For(theme);
                var court = CourtDimensions.Standard();
                ArenaReaction.Light(material, court, palette);
                Assert.That(material.HasProperty("_ArenaCue"), Is.True);
                Assert.That(material.GetVector("_ArenaCue"), Is.EqualTo(Vector4.zero));
                Assert.That(material.GetVector("_ArenaSize"), Is.EqualTo(new Vector4(
                    court.Width, court.WallHeight, court.Length, (int)palette.Lights)));
                Assert.That(material.GetVector("_ArenaAccent"), Is.EqualTo((Vector4)(Color)palette.Brass));
                Assert.That(material.GetVector("_ArenaLamp"), Is.EqualTo((Vector4)(Color)palette.Lamp));
            }
            finally { Object.DestroyImmediate(material); }
        }
    }
}
