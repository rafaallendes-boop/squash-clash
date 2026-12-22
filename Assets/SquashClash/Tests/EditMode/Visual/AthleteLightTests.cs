using System;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Players;
using SquashClash.Runtime.Visual;
using UnityEngine;

namespace SquashClash.Core.Tests.Visual
{
    // The players' light per court (spec 2026-12-21-pase-pro-3d-show-court, section 5, criteria 4 to 7): the pure part. RED-first: the skeleton gives every
    // court the light of Cobre and ignores the new terms.
    public sealed class AthleteLightTests
    {
        private static readonly CourtThemeId[] Courts = { CourtThemeId.Barrio, CourtThemeId.Cobre, CourtThemeId.Noche, CourtThemeId.Show };
        private static readonly string[] Athletes = { PlayerCatalog.ReferenceId, PlayerCatalog.RetrieverId, PlayerCatalog.FinisherId, PlayerCatalog.TacticianId };
        // From a player on the T toward the match camera, behind the court and above it.
        private static readonly Vector3 MatchView = new Vector3(0, 6.8f, 9.25f);
        private static readonly Vector3 Back = Vector3.forward;

        // Today's shader, written out: the reference the neutral values must reproduce.
        private static Color Today(Color paint, Vector3 normal, Vector3 view)
        {
            Vector3 n = normal.normalized;
            float t = Mathf.Clamp01((Vector3.Dot(n, new Vector3(-.45f, .85f, .30f).normalized) + .06f) / .16f);
            t = t * t * (3 - 2 * t);
            float rim = 1 - Mathf.Clamp01(Vector3.Dot(n, view.normalized));
            rim = rim * rim * rim * .34f;
            Color shade = new Color(.68f, .62f, .71f), edge = new Color(1f, .88f, .72f);
            return new Color(
                Mathf.Lerp(paint.r * Mathf.Lerp(shade.r, 1, t), edge.r, rim),
                Mathf.Lerp(paint.g * Mathf.Lerp(shade.g, 1, t), edge.g, rim),
                Mathf.Lerp(paint.b * Mathf.Lerp(shade.b, 1, t), edge.b, rim));
        }

        private static double Luminance(Color c)
        {
            double Lin(float v) => v <= .04045f ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4);
            return .2126 * Lin(c.r) + .7152 * Lin(c.g) + .0722 * Lin(c.b);
        }

        private static float Distance(Color a, Color b) => new Vector3(a.r - b.r, a.g - b.g, a.b - b.b).magnitude;

        private static IEnumerable<Vector3> Directions()
        {
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++)
                        if (x != 0 || y != 0 || z != 0) yield return new Vector3(x, y, z).normalized;
        }

        [Test]
        public void Cobre_ShadesEveryNormalAndViewAsToday()
        {
            var cobre = AthleteLight.For(CourtThemeId.Cobre);
            foreach (var paint in new[] { new Color(0, .6f, .52f), new Color(1, .95f, .85f), new Color(.13f, .12f, .17f) })
                foreach (var n in Directions())
                    foreach (var v in Directions())
                        foreach (float height in new[] { 0f, .1f, 1f })
                        {
                            Color expected = Today(paint, n, v), got = cobre.Lit(paint, n, v, height);
                            Assert.That(Mathf.Max(Mathf.Abs(got.r - expected.r), Mathf.Abs(got.g - expected.g), Mathf.Abs(got.b - expected.b)),
                                Is.LessThan(1f / 255), $"normal {n} view {v} height {height}");
                        }
        }

        [Test]
        public void EveryCourt_HasItsOwnLight()
        {
            for (int a = 0; a < Courts.Length; a++)
                for (int b = a + 1; b < Courts.Length; b++)
                {
                    var one = AthleteLight.For(Courts[a]); var two = AthleteLight.For(Courts[b]);
                    float apart = Distance(one.Shade, two.Shade) + Distance(one.Rim, two.Rim) + Vector3.Distance(one.RimFrom * one.RimFocus, two.RimFrom * two.RimFocus);
                    Assert.That(apart, Is.GreaterThan(.1f), Courts[a] + " vs " + Courts[b]);
                }
        }

        [Test]
        public void ShowCourt_BackLightIsColderThanCobres()
        {
            Color show = AthleteLight.For(CourtThemeId.Show).Rim, cobre = AthleteLight.For(CourtThemeId.Cobre).Rim;
            Assert.That(show.b, Is.GreaterThan(show.r), "white-blue LEDs: more blue than red");
            Assert.That(cobre.b, Is.LessThan(cobre.r), "Cobre keeps its warm outline");
        }

        [Test]
        public void ShowCourt_BackLightDrawsOnlyTheEdgesThatLookAtTheGantry()
        {
            var show = AthleteLight.For(CourtThemeId.Show);
            Color dark = new Color(.1f, .1f, .12f);
            // Two edges of the same figure, both almost side-on to the camera: a shoulder that looks at the gantry and a shin that looks away from it.
            Vector3 view = MatchView.normalized, top = Vector3.Cross(view, Vector3.right).normalized;
            if (top.y < 0) top = -top;
            Vector3 away = -top;
            float toward = Distance(show.Lit(dark, top, view), show.Lit(dark, Back, view));
            float off = Distance(show.Lit(dark, away, view), show.Lit(dark, Back, view));
            Assert.That(toward, Is.GreaterThan(.2f), "the shoulder line is cut out against the dark floor");
            Assert.That(off, Is.LessThan(toward * .35f), "the opposite edge is not");
        }

        [Test]
        public void ShowCourt_HasAHalfToneBetweenLightAndShade()
        {
            var show = AthleteLight.For(CourtThemeId.Show);
            Vector3 key = show.Key.normalized, across = Vector3.Cross(key, Vector3.right).normalized;
            Color At(float ndl) { var n = key * ndl + across * Mathf.Sqrt(1 - ndl * ndl); return show.Lit(Color.grey, n, n); } // seen face on: no rim
            double lit = Luminance(At(.9f)), half = Luminance(At(.1f)), shade = Luminance(At(-.5f));
            Assert.That(half, Is.LessThan(lit * .92), "the half tone is darker than the light");
            Assert.That(half, Is.GreaterThan(shade * 1.15), "and lighter than the shade");
        }

        [Test]
        public void Floor_SendsWarmLightBackInBarrio_AndColdOnTheShowCourt()
        {
            Color Under(CourtThemeId id) => AthleteLight.For(id).Lit(Color.grey, Vector3.down, Vector3.down);
            Color barrio = Under(CourtThemeId.Barrio), show = Under(CourtThemeId.Show);
            Color barrioShade = AthleteLight.For(CourtThemeId.Barrio).Shade * Color.grey, showShade = AthleteLight.For(CourtThemeId.Show).Shade * Color.grey;
            Assert.That(barrio.r - barrioShade.r, Is.GreaterThan(barrio.b - barrioShade.b), "pale wood: what comes back is warm");
            Assert.That(show.b - showShade.b, Is.GreaterThan(show.r - showShade.r), "navy varnish: what comes back is cold");
        }

        [Test]
        public void ShowCourt_DarkensTheFeet_AndNothingAboveTheAnkles()
        {
            var show = AthleteLight.For(CourtThemeId.Show);
            double Level(float y) => Luminance(show.Lit(Color.grey, Back, MatchView, y));
            Assert.That(Level(0), Is.LessThan(Level(1) * .8), "the shoe sinks into its shadow");
            Assert.That(Level(.45f), Is.EqualTo(Level(1)).Within(1e-6), "the shin is untouched");
        }

        [Test]
        public void Gloss_NeedsAMarkedVertex_AndNeverShinesInCobre()
        {
            var show = AthleteLight.For(CourtThemeId.Show);
            Vector3 view = MatchView.normalized, mirror = (show.Key.normalized + view).normalized;
            Color cloth = show.Lit(Color.grey, mirror, view), frame = show.Lit(Color.grey, mirror, view, 1f, .45f);
            Assert.That(Luminance(frame), Is.GreaterThan(Luminance(cloth) * 1.2), "a marked part catches the light");
            var cobre = AthleteLight.For(CourtThemeId.Cobre);
            Vector3 there = (cobre.Key.normalized + view).normalized;
            Assert.That(Distance(cobre.Lit(Color.grey, there, view, 1f, .45f), cobre.Lit(Color.grey, there, view)), Is.LessThan(1e-6f), "Cobre stays as it is");
        }

        [Test]
        public void Jerseys_KeepTheirBrightnessFromBehind_AndTheirDistance_OnEveryCourt()
        {
            foreach (var court in Courts)
            {
                var light = AthleteLight.For(court);
                foreach (string home in Athletes)
                {
                    Color shirt = AthleteModel.Kit(home).Shirt;
                    Assert.That(Luminance(light.Lit(shirt, Back, MatchView)), Is.GreaterThanOrEqualTo(.75 * Luminance(Today(shirt, Back, MatchView))), court + " " + home);
                    foreach (string rival in Athletes)
                    {
                        Color away = AthleteModel.Kit(rival, away: true).Shirt;
                        Assert.That(Luminance(light.Lit(away, Back, MatchView)), Is.GreaterThanOrEqualTo(.75 * Luminance(Today(away, Back, MatchView))), court + " away " + rival);
                        Assert.That(Distance(light.Lit(shirt, Back, MatchView), light.Lit(away, Back, MatchView)), Is.GreaterThanOrEqualTo(.45f), court + ": " + home + " vs " + rival);
                    }
                }
            }
        }
    }
}
