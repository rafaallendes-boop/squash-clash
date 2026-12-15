using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.Players;
using UnityEditor;
using UnityEngine;

namespace SquashClash.Core.Tests
{
    public class PlayerSelectionRulesTests
    {
        private string json;
        private PlayerCatalog catalog;
        private string key;

        [SetUp]
        public void SetUp()
        {
            json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/SquashClash/Editor/PlayerSelection/Players.v1.json").text;
            catalog = PlayerCatalog.Parse(json);
            key = "sc.test.players." + Guid.NewGuid().ToString("N");
        }

        [TearDown]
        public void TearDown() => PlayerPrefs.DeleteKey(key);

        [Test]
        public void RosterHasFourDistinctTradeoffsAndANeutralReference()
        {
            var axes = Enum.GetValues(typeof(PlayerAttribute)).Cast<PlayerAttribute>().ToArray();
            Assert.That(axes.Length, Is.EqualTo(22));
            Assert.That(catalog.Players.Select(p => p.Id), Is.EquivalentTo(
                new[] { "all-round", "retriever", "finisher", "tactician" }));
            var baseline = catalog.Resolve("all-round");
            foreach (var axis in axes) Assert.That(baseline.Rating(axis), Is.EqualTo(50), axis.ToString());
            foreach (var a in catalog.Players)
                foreach (var b in catalog.Players.Where(p => p != a))
                    Assert.That(axes.Any(axis => a.Rating(axis) < b.Rating(axis)), Is.True, a.Id + " vs " + b.Id);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("retired-player")]
        public void MissingOrUnknownIdsOpenOnReferenceWithoutWriting(string saved)
        {
            if (saved != null) PlayerPrefs.SetString(key, saved);
            var selection = new PlayerSelection(catalog, key);
            Assert.That(selection.Preview.Id, Is.EqualTo("all-round"));
            Assert.That(PlayerPrefs.GetString(key, "absent"), Is.EqualTo(saved ?? "absent"));
        }

        [Test]
        public void BrowsingIsTemporaryAndConfirmationSurvivesReopening()
        {
            var selection = new PlayerSelection(catalog, key);
            selection.Browse("finisher");
            Assert.That(new PlayerSelection(catalog, key).Saved.Id, Is.EqualTo("all-round"));
            selection.Confirm();
            selection.Browse("retriever");
            var reopened = new PlayerSelection(catalog, key);
            Assert.That(reopened.Saved.Id, Is.EqualTo("finisher"));
            Assert.That(reopened.Preview, Is.SameAs(reopened.Saved));
        }

        [TestCase("\"Speed\"", "\"Drop\"")]
        [TestCase("\"Speed\"", "\"Sprint\"")]
        [TestCase("\"retriever\"", "\"finisher\"")]
        [TestCase("\"all-round\"", "\"retired\"")]
        [TestCase("\"version\": 1", "\"version\": 2")]
        [TestCase("[50, 50,", "[51, 50,")]
        [TestCase("[75, 35,", "[101, 35,")]
        public void InvalidCatalogIsRejected(string before, string after)
        {
            Assert.That(json, Does.Contain(before));
            Assert.Throws<InvalidDataException>(() => PlayerCatalog.Parse(json.Replace(before, after)));
        }

        [Test]
        public void MovementTrialUsesTheActualBodyAndRewardsDifferentDistances()
        {
            var config = EffectiveConfig.From(PresetCodec.LoadDefault(Resources.Load<TextAsset>("DefaultPreset").text));
            var context = new RallyContext(config, new RallyParams(), new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
            var move = context.Move;
            var reference = new PlayerBody(PlayerId.Human, Vector2.zero, move);
            foreach (float distance in new[] { 1f, 6f })
                Assert.That(PlayerTrials.RunSteps(catalog.Resolve("all-round"), move, distance),
                    Is.EqualTo(reference.StepsToReach(new Vector2(0, distance), 0, out _)));

            int Steps(string id, float meters) => PlayerTrials.RunSteps(catalog.Resolve(id), move, meters);
            // Player types (2026-12-13): Speed alone moves acceleration and top speed, so the run follows each profile's SpeedFactor.
            var byPace = catalog.Players.OrderByDescending(p => PlayerTraits.For(p).SpeedFactor).ToArray();
            foreach (float meters in new[] { 1f, 6f })
            {
                for (int i = 1; i < byPace.Length; i++)
                    Assert.That(Steps(byPace[i - 1].Id, meters), Is.LessThanOrEqualTo(Steps(byPace[i].Id, meters)), byPace[i - 1].Id + " vs " + byPace[i].Id + " at " + meters + " m");
                Assert.That(Steps(byPace[0].Id, meters), Is.LessThan(Steps(byPace[byPace.Length - 1].Id, meters)));
            }
            Assert.That(Steps("retriever", 6), Is.EqualTo(Steps("retriever", 6)));
        }

        [Test]
        public void TechniqueSampleIsNeutralForReferenceAndFavorsTheBackhandDropSpecialist()
        {
            Assert.That(PlayerTrials.BackhandDropErrorCm(catalog.Resolve("all-round")), Is.EqualTo(20f));
            var tactician = PlayerTrials.BackhandDropErrorCm(catalog.Resolve("tactician"));
            Assert.That(tactician, Is.InRange(17f, 19.99f));
            Assert.That(tactician, Is.LessThan(PlayerTrials.BackhandDropErrorCm(catalog.Resolve("finisher"))));
        }
    }
}
