using System.IO;
using NUnit.Framework;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Core.Tests.Rally
{
    public class DevMobilityTests
    {
        private PlayerCatalog catalog;
        private RallyContext context;

        [SetUp]
        public void SetUp()
        {
            catalog = PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath,
                "SquashClash/Editor/PlayerSelection/Players.v1.json")));
            context = RallyFixtures.Context();
        }

        private RallySim Trial(string id) => RallySim.ForMobilityTrial(context, new BotBrain(context, 30, 1),
            new FondoAi(context, AiDifficulty.For(context.Params, AiLevel.Medium), 2), catalog.Resolve(id));

        [Test]
        public void OnlyTheHumanGetsTheSelectedMovementAtConstruction()
        {
            using var retriever = Trial(PlayerCatalog.RetrieverId);
            using var finisher = Trial(PlayerCatalog.FinisherId);
            int Steps(PlayerBody body, float meters) =>
                body.StepsToReach(body.Position + Vector2.up * meters, 0, out _);
            // Player types (2026-12-13): Speed alone moves the run, so the profile with the larger SpeedFactor is faster at every distance.
            Assert.That(PlayerTraits.For(catalog.Resolve(PlayerCatalog.RetrieverId)).SpeedFactor, Is.GreaterThan(PlayerTraits.For(catalog.Resolve(PlayerCatalog.FinisherId)).SpeedFactor));
            Assert.That(Steps(retriever.Human, 1), Is.LessThan(Steps(finisher.Human, 1)));
            Assert.That(Steps(retriever.Human, 6), Is.LessThan(Steps(finisher.Human, 6)));
            foreach (int meters in new[] { 1, 6 })
            {
                Assert.That(Steps(finisher.Rival, meters), Is.EqualTo(Steps(retriever.Rival, meters)));
                Assert.That(Steps(finisher.Human, meters), Is.EqualTo(
                    PlayerTrials.RunSteps(catalog.Resolve(PlayerCatalog.FinisherId), context.Move, meters)));
            }
        }

        [Test]
        public void TacticianUsesTheSameMovementInTheSimulatorAndTheLab()
        {
            RallySim trial = null;
            Assert.DoesNotThrow(() => trial = Trial(PlayerCatalog.TacticianId));
            using var match = trial;
            foreach (int meters in new[] { 1, 6 })
            {
                int steps = match.Human.StepsToReach(match.Human.Position + Vector2.up * meters, 0, out _);
                Assert.That(steps, Is.EqualTo(PlayerTrials.RunSteps(catalog.Resolve(PlayerCatalog.TacticianId), context.Move, meters)));
            }
        }
    }
}
