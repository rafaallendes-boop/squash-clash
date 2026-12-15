using System.IO;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Core.Tests.Players
{
    public class PlayerTraitsTests
    {
        private PlayerCatalog catalog;

        [SetUp]
        public void SetUp() => catalog = PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath,
            "SquashClash/Editor/PlayerSelection/Players.v1.json")));

        [Test]
        public void ReferenceAndNullAreExactlyNeutral()
        {
            foreach (var traits in new[] { PlayerTraits.For(catalog.Resolve(PlayerCatalog.ReferenceId)), PlayerTraits.For(null), PlayerTraits.Neutral, default })
            {
                Assert.That(traits.IsNeutral, Is.True);
                Assert.That(traits.SpeedFactor, Is.EqualTo(1f));
                Assert.That(traits.EnduranceCostFactor, Is.EqualTo(1f));
                Assert.That(traits.PowerFraction, Is.EqualTo(0f));
                Assert.That(traits.ControlFactor, Is.EqualTo(1f));
                Assert.That(traits.VolleySprintFactor, Is.EqualTo(1f));
                Assert.That(traits.RecoveryFactor, Is.EqualTo(1f));
                Assert.That(traits.RecoveryBetweenFactor, Is.EqualTo(1f));
                Assert.That(traits.Sprint(2f), Is.EqualTo(2f));
                var move = new MoveSettings(3f, 5f, 4f, .05f, 60);
                Assert.That(traits.Movement(move), Is.EqualTo(move));
            }
        }

        [Test]
        public void RetrieverValues()
        {
            var t = PlayerTraits.For(catalog.Resolve(PlayerCatalog.RetrieverId));
            Assert.That(t.IsNeutral, Is.False);
            Assert.That(t.SpeedFactor, Is.EqualTo(1.09f).Within(1e-5f));
            Assert.That(t.EnduranceCostFactor, Is.EqualTo((float)System.Math.Exp(-.6)).Within(1e-5f));
            Assert.That(t.RecoveryBetweenFactor, Is.EqualTo(1.30f).Within(1e-5f));
            Assert.That(t.PowerFraction, Is.EqualTo(-.06f).Within(1e-5f));
            Assert.That(t.ControlFactor, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(t.RecoveryFactor, Is.EqualTo(.96f).Within(1e-5f));
            Assert.That(t.VolleySprintFactor, Is.EqualTo(.68f).Within(1e-5f));
        }

        [Test]
        public void FinisherValues()
        {
            var t = PlayerTraits.For(catalog.Resolve(PlayerCatalog.FinisherId));
            Assert.That(t.PowerFraction, Is.EqualTo(.09f).Within(1e-5f));
            Assert.That(t.VolleySprintFactor, Is.EqualTo(1.32f).Within(1e-5f));
            Assert.That(t.ControlFactor, Is.EqualTo(.88f).Within(1e-5f));
            Assert.That(t.SpeedFactor, Is.EqualTo(.97f).Within(1e-5f));
            Assert.That(t.RecoveryFactor, Is.EqualTo(.76f).Within(1e-5f));
            Assert.That(t.EnduranceCostFactor, Is.EqualTo((float)System.Math.Exp(.5)).Within(1e-5f));
            Assert.That(t.RecoveryBetweenFactor, Is.EqualTo(.75f).Within(1e-5f));
        }

        [Test]
        public void TacticianValues()
        {
            var t = PlayerTraits.For(catalog.Resolve(PlayerCatalog.TacticianId));
            Assert.That(t.ControlFactor, Is.EqualTo(.70f).Within(1e-5f));
            Assert.That(t.PowerFraction, Is.EqualTo(-.045f).Within(1e-5f));
            Assert.That(t.VolleySprintFactor, Is.EqualTo(.84f).Within(1e-5f));
            Assert.That(t.RecoveryFactor, Is.EqualTo(1.04f).Within(1e-5f));
            Assert.That(t.SpeedFactor, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(t.EnduranceCostFactor, Is.EqualTo((float)System.Math.Exp(.1)).Within(1e-5f));
            Assert.That(t.RecoveryBetweenFactor, Is.EqualTo(.95f).Within(1e-5f));
        }

        [Test]
        public void EveryPlayerSpendsTheSameSixAxisBudget()
        {
            Assert.That(PlayerTraits.Axes.Length, Is.EqualTo(6));
            foreach (var player in catalog.Players)
            {
                int sum = 0;
                foreach (var axis in PlayerTraits.Axes) sum += player.Rating(axis);
                Assert.That(sum, Is.EqualTo(300), player.Id);
            }
        }

        [Test]
        public void VolleySprintNeverDropsBelowWalking()
        {
            var weak = PlayerTraits.For(catalog.Resolve(PlayerCatalog.RetrieverId));
            Assert.That(weak.Sprint(2f), Is.EqualTo(1.68f).Within(1e-5f));
            Assert.That(weak.Sprint(1f), Is.EqualTo(1f));
            Assert.That(weak.Sprint(1.1f), Is.GreaterThanOrEqualTo(1f));
            var strong = PlayerTraits.For(catalog.Resolve(PlayerCatalog.FinisherId));
            Assert.That(strong.Sprint(2f), Is.EqualTo(2.32f).Within(1e-5f));
        }

        [Test]
        public void MovementScalesSpeedAndAccelerationTogether()
        {
            var move = new MoveSettings(3f, 5f, 4f, .05f, 60);
            var scaled = PlayerTraits.For(catalog.Resolve(PlayerCatalog.RetrieverId)).Movement(move);
            Assert.That(scaled.Accel, Is.EqualTo(3f * 1.09f).Within(1e-5f));
            Assert.That(scaled.MaxSpeed, Is.EqualTo(5f * 1.09f).Within(1e-5f));
            Assert.That(scaled.Brake, Is.EqualTo(4f));
        }

        [Test]
        public void PlayerTextsAreQualitativeAndTheEnduranceAxisIsCalledResistance()
        {
            foreach (var player in catalog.Players)
            {
                foreach (string text in new[] { player.Identity, player.Strength, player.Weakness })
                    Assert.That(text, Does.Not.Contain("%"), player.Id);
                foreach (var language in new[] { Language.Spanish, Language.English })
                    foreach (string part in new[] { "style", "plus", "minus" })
                        Assert.That(Loc.Get("picker." + player.Id + "." + part, language), Does.Not.Contain("%"), player.Id + " " + part + " " + language);
            }
            Assert.That(Loc.Get("trait.endurance", Language.Spanish), Is.EqualTo("Resistencia"));
            Assert.That(Loc.Get("trait.endurance", Language.English), Is.EqualTo("Stamina"));
            Assert.That(Loc.Get("picker.finisher.plus", Language.Spanish), Is.EqualTo("Pega más fuerte, sobre todo de derecha, con buen control, y llega a más voleas."));
            Assert.That(Loc.Get("picker.finisher.minus", Language.Spanish), Is.EqualTo("Se cansa antes, vuelve lento a la T y su revés es más flojo que su derecha."));
            Assert.That(Loc.Get("picker.tactician.plus", Language.Spanish), Is.EqualTo("Falla menos mal parado y su revés es mejor que su derecha."));
            Assert.That(Loc.Get("picker.tactician.minus", Language.Spanish), Is.EqualTo("Se cansa antes que Completo, pega más suave y su derecha es más floja que su revés."));
            Assert.That(Loc.Get("picker.tactician.plus", Language.English), Is.EqualTo("Misses less off balance and the backhand is better than the forehand."));
            Assert.That(Loc.Get("picker.finisher.minus", Language.English), Is.EqualTo("Tires sooner, is slow getting back to the T and the backhand is weaker than the forehand."));
            Assert.That(Loc.Get("picker.finisher.plus", Language.English), Is.EqualTo("Hits harder, especially off the forehand, with good control, and reaches more volleys."));
            Assert.That(Loc.Get("picker.tactician.minus", Language.English), Is.EqualTo("Tires sooner than the All-rounder, hits softer and the forehand is weaker than the backhand."));
            Assert.That(Loc.Get("picker.motion", Language.Spanish), Does.Contain("Derecha y Revés suman 100"));
            Assert.That(Loc.Get("trait.forehand", Language.English), Is.EqualTo("Forehand"));
            Assert.That(Loc.Get("trait.backhand", Language.Spanish), Is.EqualTo("Revés"));
            Assert.That(Loc.Get("picker.retriever.minus", Language.Spanish), Is.EqualTo("Pega más suave y le cuesta llegar a la volea."));
            Assert.That(Loc.Get("picker.motion", Language.Spanish), Does.Contain("suman lo mismo"));
            Assert.That(Loc.Get("picker.motion", Language.English), Does.Contain("same total"));
        }
    }
}
