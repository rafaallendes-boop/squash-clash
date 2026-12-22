using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Runtime.Court;
using UnityEngine;

namespace SquashClash.Runtime.Tests
{
    // The shader and FloorReflection cannot drift apart with two players on the floor either (spec 2026-12-21-pase-pro-3d-show-court, section 6.1: 4/255).
    public sealed partial class ZFloorReflectionTests
    {
        [Test]
        public void TheShader_DrawsBothPlayers_AsTheArithmeticSays()
        {
            var first = new FloorFigure { Feet = new Vector3(1.6f, 0, 3.4f), Shirt = new Color(.98f, .27f, .18f), Shorts = new Color(.5f, .45f, .6f), Strength = 1 };
            var second = new FloorFigure { Feet = new Vector3(3.9f, 0, 6.5f), Shirt = new Color(0, .6f, .52f), Shorts = new Color(.07f, .2f, .25f), Strength = 1 };
            int stained = 0;
            foreach (var eye in new[] { Match, Low, Corner })
                foreach (var figure in new[] { first, second })
                {
                    var run = eye - figure.Feet; run.y = 0; run.Normalize();
                    foreach (float along in new[] { -.12f, .05f, .3f, .8f, 1.7f })
                        foreach (float side in new[] { 0f, .17f, -.25f })
                        {
                            var at = figure.Feet + run * along + Vector3.Cross(run, Vector3.up) * side;
                            Build(CourtThemeId.Show, false, true); Color bare = Look(eye, at);
                            var floor = Build(CourtThemeId.Show, true, true);
                            Put(floor, 0, first); Put(floor, 1, second);
                            Color seen = Look(eye, at);
                            var shown = Covered();
                            Color said = FloorReflection.Shade(bare, shown, eye, Dimensions, FlatFront, 0, first, second);
                            Assert.That(Worst(seen, said), Is.LessThanOrEqualTo(4f / 255), $"{at} from {eye}: drawn {seen}, said {said}, bare {bare}");
                            if (Worst(said, FloorReflection.Shade(bare, shown, eye, Dimensions, FlatFront, 0)) > 6f / 255) stained++;
                        }
                }
            Assert.That(stained, Is.GreaterThan(20), "the players are seen");
        }

        // The point of the floor under the pixel Look reads: half a pixel off the axis of the lens, 2 cm further along from the low seat (Rafael, 22 dic 2026).
        private Vector3 Covered()
        {
            float half = Mathf.Tan(lens.fieldOfView * .5f * Mathf.Deg2Rad) / Size;
            var seat = lens.transform;
            var ray = seat.forward + (seat.right + seat.up) * half;
            return seat.position - ray * (seat.position.y / ray.y);
        }

        private static void Put(Material floor, int i, FloorFigure figure)
        {
            floor.SetVector("_FloorFigure" + i, new Vector4(figure.Feet.x, figure.Feet.z, figure.Strength, 0));
            floor.SetVector("_FloorShirt" + i, figure.Shirt);
            floor.SetVector("_FloorShorts" + i, figure.Shorts);
        }
    }
}
