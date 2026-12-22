using NUnit.Framework;
using SquashClash.Runtime.Court;
using UnityEngine;

namespace SquashClash.Core.Tests.Court
{
    // A player's stain on the varnish (spec 2026-12-21-pase-pro-3d-show-court, criterion 12): the pure part. RED-first: the skeleton shows nobody.
    public sealed class FloorFigureTests
    {
        private static readonly Vector3 Match = new Vector3(3.2f, 8, 14.75f), Low = new Vector3(3.2f, 1.45f, 14.95f), Feet = new Vector3(2.4f, 0, 5.4f);
        private static readonly FloorFigure Player = new FloorFigure { Feet = Feet, Shirt = new Color(0, .6f, .52f), Shorts = new Color(.07f, .2f, .25f), Strength = 1 };

        private static float At(Vector3 p, Vector3 eye) => FloorReflection.Stain(p, eye, Player, out _);
        // From the feet toward the seat, along the floor.
        private static Vector3 Toward(Vector3 eye, float metres) { var d = eye - Feet; d.y = 0; return Feet + d.normalized * metres; }

        [Test]
        public void TheStain_StartsAtTheFeet_AndStretchesTowardTheCamera()
        {
            foreach (var eye in new[] { Match, Low, new Vector3(5.8f, 2.9f, 15.35f) })
            {
                Assert.That(At(Toward(eye, .04f), eye), Is.GreaterThan(.5f), "less than 5 cm from the feet, from " + eye);
                Assert.That(At(Toward(eye, .35f), eye), Is.GreaterThan(.2f), "toward the seat " + eye);
                Assert.That(At(Toward(eye, -.45f), eye), Is.LessThan(.02f), "and not behind the player, from " + eye);
            }
        }

        [Test]
        public void ItFadesBeforeTheChest_AndHasSoftSides()
        {
            // Where the mirrored ray passes the player at a height: distance = height * run / rise of the eye.
            float Metres(float height) { var d = Match - Feet; float rise = d.y; d.y = 0; return height * d.magnitude / (rise + height); }
            float shins = At(Toward(Match, Metres(.15f)), Match), hips = At(Toward(Match, Metres(.7f)), Match), chest = At(Toward(Match, Metres(1.25f)), Match);
            Assert.That(shins, Is.GreaterThan(hips));
            Assert.That(hips, Is.GreaterThan(.1f));
            Assert.That(chest, Is.LessThan(.05f), "varnish, not a mirror");
            var across = Vector3.Cross((Match - Feet).normalized, Vector3.up).normalized;
            float middle = At(Toward(Match, .2f), Match), edge = At(Toward(Match, .2f) + across * .2f, Match), outside = At(Toward(Match, .2f) + across * .6f, Match);
            Assert.That(edge, Is.InRange(.02f, middle * .85f), "a soft edge");
            Assert.That(outside, Is.LessThan(.01f));
        }

        [Test]
        public void LowItIsTheShorts_AndHigherTheShirt()
        {
            FloorReflection.Stain(Toward(Match, .1f), Match, Player, out var low);
            FloorReflection.Stain(Toward(Low, 3.8f), Low, Player, out var high); // about 95 cm up the player
            Assert.That(Vector4.Distance(low, Player.Shorts), Is.LessThan(Vector4.Distance(low, Player.Shirt)), "near the feet");
            Assert.That(Vector4.Distance(high, Player.Shirt), Is.LessThan(Vector4.Distance(high, Player.Shorts)), "further along");
        }

        [Test]
        public void AFigureThatIsNotDrawn_LeavesNoStain()
        {
            var gone = Player;
            gone.Strength = 0;
            var p = Toward(Match, .1f);
            Assert.That(FloorReflection.Stain(p, Match, Player, out _), Is.GreaterThan(.3f));
            Assert.That(FloorReflection.Stain(p, Match, gone, out _), Is.Zero);
        }
    }
}
