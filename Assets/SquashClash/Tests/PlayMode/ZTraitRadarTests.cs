using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // Player types (spec 2026-12-13, section 6): the eight ratings (six axes plus Forehand / Backhand) as a radar in «Tu jugador» (with names and numbers) and a small one in
    // «Prepara el partido». Both fit on the SE and on the Pro, in both languages, without touching the arrows or the 3D player.
    public sealed class ZTraitRadarTests : ZDeviceFixture
    {
        private (Language language, int? stored)? previousLanguage;
        private string savedPublic, savedLab;

        [SetUp]
        public void SavePrefs()
        {
            ZCareerPrefs.SaveAndClear();
            savedPublic = PlayerPrefs.HasKey(PlayerSelection.PublicPreferenceKey) ? PlayerPrefs.GetString(PlayerSelection.PublicPreferenceKey) : null;
            savedLab = PlayerPrefs.HasKey(PlayerSelection.PreferenceKey) ? PlayerPrefs.GetString(PlayerSelection.PreferenceKey) : null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            try
            {
                if (previousLanguage is { } previous)
                {
                    Loc.Current = previous.language;
                    if (previous.stored.HasValue) PlayerPrefs.SetInt(LanguageSettings.Key, previous.stored.Value); else PlayerPrefs.DeleteKey(LanguageSettings.Key);
                    previousLanguage = null;
                }
                yield return Shutdown();
            }
            finally
            {
                ZCareerPrefs.Restore();
                if (savedPublic != null) PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, savedPublic); else PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
                if (savedLab != null) PlayerPrefs.SetString(PlayerSelection.PreferenceKey, savedLab); else PlayerPrefs.DeleteKey(PlayerSelection.PreferenceKey);
                PlayerPrefs.Save();
            }
        }

        private IEnumerator Settle() { Refresh(); yield return null; yield return null; Refresh(); yield return null; }

        private IEnumerator OpenMenu(PhoneScreen screen, Language language)
        {
            previousLanguage = (Loc.Current, PlayerPrefs.HasKey(LanguageSettings.Key) ? PlayerPrefs.GetInt(LanguageSettings.Key) : (int?)null);
            yield return Boot(screen, true);
            PlayerPrefs.DeleteKey(MatchSetup.Key);
            PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            yield return Settle();
            Click("menu-settings");
            Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
            yield return Settle();
            Click("settings-back");
            yield return Settle();
        }

        private static bool Overlap(Rect a, Rect b) => a.xMin < b.xMax - .5f && b.xMin < a.xMax - .5f && a.yMin < b.yMax - .5f && b.yMin < a.yMax - .5f;

        [UnityTest]
        public IEnumerator Picker_ShowsTheSixCatalogValuesOfEveryPlayerWhileBrowsing([Values(0, 2)] int phoneIndex, [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return OpenMenu(Phones[phoneIndex], language);
            Click("menu-player");
            yield return Settle();
            string context = Phones[phoneIndex] + ", " + language;
            foreach (var player in MatchPlayerMobility.Catalog.Players)
            {
                Refresh();
                yield return null;
                yield return null;
                var radar = Find("picker-radar");
                Assert.That(Shown(radar), Is.True, context + " " + player.Id);
                foreach (var axis in PlayerTraits.RadarAxes)
                {
                    Assert.That(Find<Label>("trait-" + axis + "-value").text, Is.EqualTo(player.Rating(axis).ToString()), context + " " + player.Id + " " + axis);
                    Assert.That(Find<Label>("trait-" + axis + "-name").text, Is.EqualTo(Loc.Get("trait." + axis.ToString().ToLowerInvariant())), context + " " + axis);
                }
                // A1: the forehand / backhand pair lives inside the radar; the separate bar of #223 is gone.
                Assert.That(radar.Q<VisualElement>("picker-sides"), Is.Null, context);
                Assert.That(Find("picker-layer").Q<VisualElement>("picker-sides"), Is.Null, context + ": no separate bar");
                Assert.That(((TraitRadar)radar).Rating(PlayerAttribute.Forehand) + ((TraitRadar)radar).Rating(PlayerAttribute.Backhand), Is.EqualTo(100), context);
                // The eight labels fit inside the radar and do not collide with each other.
                var rects = PlayerTraits.RadarAxes.Select(a => Find("trait-" + a).worldBound).ToArray();
                for (int i = 0; i < rects.Length; i++)
                {
                    Assert.That(rects[i].xMin, Is.GreaterThanOrEqualTo(radar.worldBound.xMin - .5f), context + " label " + i);
                    Assert.That(rects[i].xMax, Is.LessThanOrEqualTo(radar.worldBound.xMax + .5f), context + " label " + i);
                    for (int j = i + 1; j < rects.Length; j++) Assert.That(Overlap(rects[i], rects[j]), Is.False, context + " labels " + i + "," + j);
                }
                AssertFits("picker-layer", context + " " + player.Id);
                var area = radar.worldBound;
                Assert.That(Overlap(area, Find("picker-stage").worldBound), Is.False, context + ": the radar must not overlap the 3D player");
                foreach (string arrow in new[] { "picker-prev", "picker-next", "picker-confirm", "picker-back" })
                    Assert.That(Overlap(area, Find(arrow).worldBound), Is.False, context + ": the radar must not overlap " + arrow);
                Click("picker-next");
            }
        }

        [UnityTest]
        public IEnumerator MatchSetup_RadarFollowsTheArrowsAndFits([Values(0, 2)] int phoneIndex, [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return OpenMenu(Phones[phoneIndex], language);
            Click("menu-play");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchSetup));
            string context = Phones[phoneIndex] + ", " + language;
            var seen = new System.Collections.Generic.List<string>();
            foreach (var _ in MatchPlayerMobility.Catalog.Players)
            {
                var radar = Find<TraitRadar>("match-setup-radar");
                Assert.That(Shown(radar), Is.True, context);
                var name = Find<Label>("match-setup-player-name").text;
                var player = MatchPlayerMobility.Catalog.Players.Single(p => Loc.Get("picker." + p.Id + ".name") == name);
                foreach (var axis in PlayerTraits.RadarAxes) Assert.That(radar.Rating(axis), Is.EqualTo(player.Rating(axis)), context + " " + player.Id + " " + axis);
                seen.Add(string.Join(",", PlayerTraits.RadarAxes.Select(a => radar.Rating(a))));
                Assert.That(Inside(radar.worldBound), Is.True, context + ": the radar is inside the safe area " + radar.worldBound + " vs " + Safe);
                AssertFits("match-setup-layer", context + " " + player.Id);
                Assert.That(Overlap(radar.worldBound, Find("match-setup-prev").worldBound) || Overlap(radar.worldBound, Find("match-setup-next").worldBound), Is.False, context);
                Click("match-setup-next");
                yield return Settle();
            }
            Assert.That(seen.Distinct().Count(), Is.EqualTo(MatchPlayerMobility.Catalog.Players.Count), "each player draws its own shape");
        }

        // Written after the director wiring (not RED first): the human of a match carries the chosen type, the rival and practice carry none.
        [UnityTest]
        public IEnumerator Match_GivesTheHumanTheChosenTraitsAndTheRivalNone([Values(PlayerCatalog.ReferenceId, PlayerCatalog.FinisherId)] string id)
        {
            yield return OpenMenu(Phones[2], Language.Spanish);
            app.DevTools = false;
            PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, id);
            Assert.That(rally.StartMatch(), Is.True);
            var expected = PlayerTraits.For(MatchPlayerMobility.Catalog.Resolve(id));
            Assert.That(rally.HumanTraits.IsNeutral, Is.EqualTo(expected.IsNeutral));
            Assert.That(rally.Human.RecoveryFactor, Is.EqualTo(expected.RecoveryFactor));
            Assert.That(rally.HumanEnergy.CostFactor, Is.EqualTo((double)expected.EnduranceCostFactor).Within(1e-9));
            Assert.That(rally.Rival.RecoveryFactor, Is.EqualTo(1f));
            Assert.That(rally.RivalEnergy.CostFactor, Is.EqualTo(1.0));
            rally.StopMode();
            Assert.That(rally.StartMode(), Is.True);
            Assert.That(rally.HumanTraits.IsNeutral, Is.True, "practice stays neutral");
        }

        private bool Inside(Rect r) => r.xMin >= Safe.xMin - .5f && r.xMax <= Safe.xMax + .5f && r.yMin >= Safe.yMin - .5f && r.yMax <= Safe.yMax + .5f;
    }
}
