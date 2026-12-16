using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Tests.Config;
using SquashClash.Runtime.Rally;
using UnityEngine;

namespace SquashClash.Core.Tests.Rally
{
    public sealed class StaminaHintTests
    {
        private const string Key = "sc.hints.stamina";
        private StaminaHint hint;
        private FatigueSettings settings;
        private MatchScore match;
        private FatigueState human;
        private int? saved;
        private double time;

        [SetUp]
        public void SetUp()
        {
            saved = PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetInt(Key) : (int?)null;
            PlayerPrefs.DeleteKey(Key);
            settings = FatigueSettings.From(ConfigFixtures.Default().With("fatigue.enabled", 1));
            match = NewMatch();
            human = At(settings.Onset);
            hint = new StaminaHint();
            time = 100;
            StaminaHint.Now = () => time;
        }

        [TearDown]
        public void TearDown()
        {
            StaminaHint.Now = null;
            if (saved.HasValue) PlayerPrefs.SetInt(Key, saved.Value);
            else PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        private static MatchScore NewMatch() => new MatchScore(7, 2, PlayerId.Human);
        private FatigueState At(double energy)
        {
            var player = new FatigueState(settings, energy);
            player.BeginPoint();
            return player;
        }

        private void Observe(RallyPhase phase = RallyPhase.PointOver, bool clear = true, bool foreground = true,
            bool manual = false, bool system = false, bool publicMatch = true) =>
            hint.Observe(match, settings, human, phase, publicMatch, phase == RallyPhase.PointOver, clear, foreground, manual, system);

        [TestCase("cross", true)]
        [TestCase("equal", false)]
        [TestCase("above", false)]
        [TestCase("recovering", false)]
        [TestCase("rival", false)]
        [TestCase("disabled", false)]
        [TestCase("recovered-after-cross", true)]
        public void OnlyAHumanOnsetCrossingArmsTheHint(string scenario, bool arms)
        {
            if (scenario == "disabled")
                settings = FatigueSettings.From(ConfigFixtures.Default().With("fatigue.enabled", 0));
            human = At(settings.Onset + (scenario == "recovering" ? -.5 : 1));
            var rival = At(settings.Onset);
            Observe(RallyPhase.HumanReception);
            switch (scenario)
            {
                case "cross": case "disabled": case "recovered-after-cross": human.Volley(2); break;
                case "equal": human.Volley(1); break;
                case "above": human.Volley(.5); break;
                case "rival": rival.Volley(2); break;
            }
            if (scenario == "recovering" || scenario == "recovered-after-cross")
            {
                human.ClosePoint();
                Assert.That(human.Energy, Is.GreaterThanOrEqualTo(settings.Onset));
            }
            Observe();
            Assert.That(hint.Armed, Is.EqualTo(arms));
            Assert.That(hint.Visible, Is.EqualTo(arms));
        }

        [TestCase("play")]
        [TestCase("occlusion")]
        [TestCase("focus")]
        [TestCase("manual")]
        [TestCase("system")]
        public void OnlyVisibleTimeAccumulatesAcrossPausesAndRetiresAtFourSeconds(string blocker)
        {
            human.Volley(1);
            Observe();
            Assert.That(hint.Visible, Is.True);
            time += .5;
            Observe();
            void Block() => Observe(blocker == "play" ? RallyPhase.HumanReception : RallyPhase.PointOver,
                blocker != "occlusion", blocker != "focus", blocker == "manual", blocker == "system");
            Block();
            time += 8;
            Block();
            Assert.That(hint.Visible, Is.False);
            Assert.That(PlayerPrefs.GetInt(Key, 0), Is.Zero);
            Observe();
            time += .25;
            Observe();
            Assert.That(PlayerPrefs.GetInt(Key, 0), Is.Zero);
            time += .25;
            Observe();
            Assert.That(PlayerPrefs.GetInt(Key, 0), Is.EqualTo(2));
            time += 2.75;
            Observe();
            Assert.That(hint.Visible, Is.True);
            time += .25;
            Observe();
            Assert.That(hint.Visible, Is.False);
        }

        [Test]
        public void PartialExposureBelongsToTheMatchAndOnlySeenPersistsAcrossRestart()
        {
            Assert.That(hint.Eligible, Is.True);
            human.Volley(1);
            Observe();
            time += .75;
            Observe();
            match = NewMatch();
            human = At(settings.Onset);
            Observe();
            Assert.That(hint.Armed, Is.False);
            Assert.That(hint.Visible, Is.False);

            hint = new StaminaHint();
            Assert.That(hint.Eligible, Is.True);
            human.Volley(1);
            Observe();
            time += .25;
            Observe();
            Assert.That(PlayerPrefs.GetInt(Key, 0), Is.Zero);
            time += .75;
            Observe();
            Assert.That(PlayerPrefs.GetInt(Key, 0), Is.EqualTo(2));
            Assert.That(new StaminaHint().Eligible, Is.False);
        }
    }
}
