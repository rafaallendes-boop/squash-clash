using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using UnityEngine;

namespace SquashClash.Core.Tests.Rally
{
    // Match intro (spec 2026-12-21-match-intro-vs-psa, §4.3 and §4.5, criterion 6): the intro reads the rival's style and the player's
    // profile before the match exists, so both readings must be the match's own, bit for bit.
    public sealed class RivalPeekTests
    {
        private GameObject host;
        private RallyDirector director;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("rival-peek");
            director = host.AddComponent<RallyDirector>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(host);

        // The director's own pick, the one StartMatch runs.
        private void PickStyle() =>
            typeof(RallyDirector).GetMethod("PickStyle", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(director, new object[] { null });

        // The formula as it stood before the extraction (f269273a).
        private static long Historic(long seed, int counter) => (long)(new RallyRng(seed * 1000003L + counter).NextBits() >> 2);

        [TestCase(1L)]
        [TestCase(77L)]
        [TestCase(-5L)]
        public void TwoHundredCountersPeekTheStyleTheMatchPlays(long seed)
        {
            var styles = new HashSet<RivalStyleId>();
            for (int counter = 0; counter < 200; counter++)
            {
                long peeked = RallyDirector.SeedFor(seed, counter);
                Assert.That(peeked, Is.EqualTo(Historic(seed, counter)), "seed of counter " + counter);
                director.Seed = seed; director.RandomStyles = true; director.StyleOverride = null; director.StyleCounter = counter;
                PickStyle();
                Assert.That(director.MatchSeed, Is.EqualTo(peeked), "the match's seed at " + counter);
                Assert.That(director.Style, Is.EqualTo(RivalStyle.FromSeed(peeked)), "the match's style at " + counter);
                Assert.That(director.StyleCounter, Is.EqualTo(counter + 1), "counted once");
                styles.Add(director.Style);
            }
            Assert.That(styles.Count, Is.EqualTo(3), "the three styles come up");
        }

        [Test]
        public void SeedForReadsWithoutConsumingAnything()
        {
            director.StyleCounter = 9;
            Assert.That(RallyDirector.SeedFor(1, 9), Is.EqualTo(Historic(1, 9)));
            Assert.That(RallyDirector.SeedFor(1, 9), Is.EqualTo(RallyDirector.SeedFor(1, 9)));
            Assert.That(director.StyleCounter, Is.EqualTo(9));
        }

        [Test]
        public void WithoutRandomStylesOrWithAnOverrideTheMatchIsAsBefore()
        {
            director.Seed = 42; director.RandomStyles = false; director.StyleCounter = 3;
            PickStyle();
            Assert.That(director.MatchSeed, Is.EqualTo(42));
            Assert.That(director.Style, Is.EqualTo(RivalStyleId.Fondista));
            Assert.That(director.StyleCounter, Is.EqualTo(3));
            director.RandomStyles = true; director.StyleOverride = RivalStyleId.Definidor;
            PickStyle();
            Assert.That(director.MatchSeed, Is.EqualTo(RallyDirector.SeedFor(42, 3)));
            Assert.That(director.Style, Is.EqualTo(RivalStyleId.Definidor));
        }

        // NextMatchProfile: the rule NewMatch applies, so the intro shows the profile that will play.
        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void NextMatchProfileIsTheMatchRule(bool devTools, bool lab)
        {
            var keys = new[] { PlayerSelection.PublicPreferenceKey, PlayerSelection.PreferenceKey };
            var saved = new[] { Saved(keys[0]), Saved(keys[1]) };
            bool hadLab = PlayerPrefs.HasKey(MatchPlayerMobility.EnabledKey);
            int priorLab = PlayerPrefs.GetInt(MatchPlayerMobility.EnabledKey, 0);
            try
            {
                PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.RetrieverId);
                PlayerPrefs.SetString(PlayerSelection.PreferenceKey, PlayerCatalog.FinisherId);
                PlayerPrefs.SetInt(MatchPlayerMobility.EnabledKey, lab ? 1 : 0);
                var profile = MatchPlayerMobility.NextMatchProfile(devTools);
                // Public build or no developer tools: the public pick. With them: the lab's pick, or no profile with the lab off.
                string expected = !devTools ? PlayerCatalog.RetrieverId : lab ? PlayerCatalog.FinisherId : null;
                Assert.That(profile?.Id, Is.EqualTo(expected));
            }
            finally
            {
                for (int i = 0; i < keys.Length; i++)
                    if (saved[i] == null) PlayerPrefs.DeleteKey(keys[i]); else PlayerPrefs.SetString(keys[i], saved[i]);
                if (hadLab) PlayerPrefs.SetInt(MatchPlayerMobility.EnabledKey, priorLab); else PlayerPrefs.DeleteKey(MatchPlayerMobility.EnabledKey);
            }
        }

        private static string Saved(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
    }
}
