using System.IO;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Core.Tests.Rally
{
    // Match intro (spec 2026-12-21-match-intro-vs-psa, §3, §7 and §8): the data the screen shows. Which three attributes the bars
    // compare is question P2, still open, so the card takes them as an input; these tests pass the spec's recommendation.
    public sealed class MatchIntroCardTests
    {
        private static readonly PlayerAttribute[] Bars = { PlayerAttribute.Endurance, PlayerAttribute.Power, PlayerAttribute.Control };
        private PlayerCatalog catalog;
        private Language previous;

        [SetUp]
        public void SetUp()
        {
            previous = Loc.Current;
            Loc.Current = Language.Spanish;
            catalog = PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath,
                "SquashClash/Editor/PlayerSelection/Players.v1.json")));
        }

        [TearDown]
        public void TearDown() => Loc.Current = previous;

        private MatchIntroCard Classic(string player = PlayerCatalog.ReferenceId, RivalStyleId style = RivalStyleId.Definidor,
            AiLevel level = AiLevel.Medium, MatchFormat format = MatchFormat.Seven, CourtThemeId court = CourtThemeId.Cobre) =>
            MatchIntroCard.Classic(catalog, player == null ? null : catalog.Resolve(player), style, level, format, court, Bars);

        private MatchIntroCard Career(int number, string player = PlayerCatalog.ReferenceId) =>
            MatchIntroCard.Career(catalog, catalog.Resolve(player), CareerLadder.Stages[number - 1], Bars);

        [Test]
        public void AClassicCardInSpanish()
        {
            var card = Classic();
            Assert.That(card.Place, Is.EqualTo("Cobre"));
            Assert.That(card.Format, Is.EqualTo("A 7"));
            Assert.That(card.Court, Is.EqualTo(CourtThemeId.Cobre));
            Assert.That(card.Versus, Is.EqualTo("vs"));
            Assert.That(card.Skip, Is.EqualTo("Toca para saltar"));
            Assert.That(card.Quote, Is.Empty);
            Assert.That(card.Player.Name, Is.EqualTo("TÚ"));
            Assert.That(card.Player.FirstName, Is.Empty);
            Assert.That(card.Player.Detail, Is.EqualTo("Completo"));
            Assert.That(card.Rival.Name, Is.EqualTo("RIVAL"));
            Assert.That(card.Rival.FirstName, Is.Empty);
            Assert.That(card.Rival.Detail, Is.EqualTo("Definidor, Media"));
        }

        [Test]
        public void AClassicCardInEnglish()
        {
            Loc.Current = Language.English;
            var card = Classic(PlayerCatalog.FinisherId, RivalStyleId.Completo, AiLevel.Hard, MatchFormat.BestOfThree, CourtThemeId.Barrio);
            Assert.That(card.Place, Is.EqualTo("Neighborhood club"));
            Assert.That(card.Format, Is.EqualTo("Best of 3"));
            Assert.That(card.Skip, Is.EqualTo("Tap to skip"));
            Assert.That(card.Player.Name, Is.EqualTo("YOU"));
            Assert.That(card.Player.Detail, Is.EqualTo("Attacker"));
            Assert.That(card.Rival.Name, Is.EqualTo("RIVAL"));
            Assert.That(card.Rival.Detail, Is.EqualTo("All-round, Hard"));
        }

        [TestCase(MatchFormat.Seven, "A 7")]
        [TestCase(MatchFormat.Eleven, "A 11")]
        [TestCase(MatchFormat.BestOfThree, "Mejor de 3")]
        public void TheBandSaysTheFormat(MatchFormat format, string expected) =>
            Assert.That(Classic(format: format).Format, Is.EqualTo(expected));

        // §8: what each rival style is dressed with, the same rule as PlaceholderPlayers.DressForMatch.
        [TestCase(RivalStyleId.Fondista, PlayerCatalog.RetrieverId)]
        [TestCase(RivalStyleId.Definidor, PlayerCatalog.FinisherId)]
        [TestCase(RivalStyleId.Completo, PlayerCatalog.ReferenceId)]
        public void TheRivalWearsItsStylesProfile(RivalStyleId style, string profile) =>
            Assert.That(Classic(style: style).Rival.ProfileId, Is.EqualTo(profile));

        [TestCase(PlayerCatalog.ReferenceId)]
        [TestCase(PlayerCatalog.RetrieverId)]
        [TestCase(PlayerCatalog.FinisherId)]
        [TestCase(PlayerCatalog.TacticianId)]
        public void ThePlayerKeepsItsProfile(string id) => Assert.That(Classic(id).Player.ProfileId, Is.EqualTo(id));

        // A development build with the lab's switch off plays without a profile: the reference player, as the match itself does.
        [Test]
        public void WithoutAProfileThePlayerIsTheReference()
        {
            var card = Classic(null);
            Assert.That(card.Player.ProfileId, Is.EqualTo(PlayerCatalog.ReferenceId));
            Assert.That(card.Player.Detail, Is.EqualTo("Completo"));
        }

        // §8's table, from the catalog: endurance, power and control of each profile.
        [TestCase(PlayerCatalog.ReferenceId, 50, 50, 50)]
        [TestCase(PlayerCatalog.RetrieverId, 80, 30, 50)]
        [TestCase(PlayerCatalog.FinisherId, 25, 80, 60)]
        [TestCase(PlayerCatalog.TacticianId, 45, 35, 75)]
        public void TheBarsComparePlayerAndRival(string player, int endurance, int power, int control)
        {
            var card = Classic(player, RivalStyleId.Fondista);
            Assert.That(card.Bars.Count, Is.EqualTo(3));
            Assert.That(new[] { card.Bars[0].Player, card.Bars[1].Player, card.Bars[2].Player }, Is.EqualTo(new[] { endurance, power, control }));
            Assert.That(new[] { card.Bars[0].Rival, card.Bars[1].Rival, card.Bars[2].Rival }, Is.EqualTo(new[] { 80, 30, 50 }));
            Assert.That(new[] { card.Bars[0].Label, card.Bars[1].Label, card.Bars[2].Label }, Is.EqualTo(new[] { "Resistencia", "Potencia", "Control" }));
        }

        [Test]
        public void TheBarsFollowTheAttributesTheyAreGiven()
        {
            Loc.Current = Language.English;
            var card = MatchIntroCard.Classic(catalog, catalog.Resolve(PlayerCatalog.TacticianId), RivalStyleId.Definidor, AiLevel.Easy,
                MatchFormat.Seven, CourtThemeId.Cobre, new[] { PlayerAttribute.Speed, PlayerAttribute.Volley });
            Assert.That(card.Bars.Count, Is.EqualTo(2));
            Assert.That(card.Bars[0].Attribute, Is.EqualTo(PlayerAttribute.Speed));
            Assert.That(card.Bars[0].Label, Is.EqualTo("Speed"));
            Assert.That(card.Bars[0].Player, Is.EqualTo(50));
            Assert.That(card.Bars[0].Rival, Is.EqualTo(45));
            Assert.That(card.Bars[1].Player, Is.EqualTo(40));
            Assert.That(card.Bars[1].Rival, Is.EqualTo(70));
        }

        // §7: who strikes which pose.
        [TestCase(PlayerCatalog.ReferenceId, RivalStyleId.Definidor, MatchIntroStance.CrossedArms, MatchIntroStance.RacketSpin)]
        [TestCase(PlayerCatalog.TacticianId, RivalStyleId.Fondista, MatchIntroStance.CrossedArms, MatchIntroStance.WarmUpHops)]
        [TestCase(PlayerCatalog.FinisherId, RivalStyleId.Completo, MatchIntroStance.RacketSpin, MatchIntroStance.CrossedArms)]
        [TestCase(PlayerCatalog.RetrieverId, RivalStyleId.Definidor, MatchIntroStance.WarmUpHops, MatchIntroStance.RacketSpin)]
        public void EachProfileAndStyleHasItsPose(string player, RivalStyleId style, MatchIntroStance mine, MatchIntroStance theirs)
        {
            var card = Classic(player, style);
            Assert.That(card.Player.Stance, Is.EqualTo(mine), "player");
            Assert.That(card.Rival.Stance, Is.EqualTo(theirs), "rival");
        }

        // §7: when they match, the rival keeps its pose and the player takes the next one in the table. No draw.
        [TestCase(PlayerCatalog.ReferenceId, RivalStyleId.Completo, MatchIntroStance.RacketSpin, MatchIntroStance.CrossedArms)]
        [TestCase(PlayerCatalog.TacticianId, RivalStyleId.Completo, MatchIntroStance.RacketSpin, MatchIntroStance.CrossedArms)]
        [TestCase(PlayerCatalog.FinisherId, RivalStyleId.Definidor, MatchIntroStance.WarmUpHops, MatchIntroStance.RacketSpin)]
        [TestCase(PlayerCatalog.RetrieverId, RivalStyleId.Fondista, MatchIntroStance.CrossedArms, MatchIntroStance.WarmUpHops)]
        public void MatchingPosesMoveThePlayerToTheNextOne(string player, RivalStyleId style, MatchIntroStance mine, MatchIntroStance theirs)
        {
            var card = Classic(player, style);
            Assert.That(card.Player.Stance, Is.EqualTo(mine), "player");
            Assert.That(card.Rival.Stance, Is.EqualTo(theirs), "rival");
        }

        // The sixteen stages in both languages: tournament, format, the rival's name on two lines, style, level and the sub-boss's line.
        [Test]
        public void TheSixteenStagesInSpanishAndEnglish()
        {
            foreach (var language in new[] { Language.Spanish, Language.English })
            {
                Loc.Current = language;
                bool es = language == Language.Spanish;
                for (int number = 1; number <= 16; number++)
                {
                    var stage = CareerLadder.Stages[number - 1];
                    var card = Career(number);
                    string at = language + " stage " + number;
                    Assert.That(card.Place, Is.EqualTo(stage.Event), at);
                    Assert.That(card.Court, Is.EqualTo(stage.Venue), at);
                    Assert.That(card.Format, Is.EqualTo(number == 16 ? (es ? "Mejor de 3" : "Best of 3") : (es ? "A 7" : "To 7")), at);
                    Assert.That(card.Player.Name, Is.EqualTo(es ? "TÚ" : "YOU"), at);
                    Assert.That(card.Rival.FirstName + " " + card.Rival.Name, Is.EqualTo(stage.Rival), at);
                    Assert.That(card.Rival.FirstName, Is.Not.Empty, at);
                    Assert.That(card.Rival.Detail, Is.EqualTo(RivalStyle.DisplayName(stage.Style) + ", " + CareerLadder.LevelName(stage.Level)), at);
                    Assert.That(card.Style, Is.EqualTo(stage.Style), at);
                    Assert.That(card.Level, Is.EqualTo(stage.Level), at);
                    bool subBoss = number == 3 || number == 7 || number == 11 || number == 15;
                    Assert.That(card.Quote, Is.EqualTo(subBoss ? Loc.Get("career.quote." + number) : ""), at);
                }
            }
        }

        [Test]
        public void TheSemifinalReadsAsTheSpecsExample()
        {
            var card = Career(15);
            Assert.That(card.Place, Is.EqualTo("Semifinal internacional"));
            Assert.That(card.Rival.FirstName, Is.EqualTo("Leo"));
            Assert.That(card.Rival.Name, Is.EqualTo("Cruz"));
            Assert.That(card.Rival.Detail, Is.EqualTo("Fondista, Difícil"));
            Assert.That(card.Quote, Is.EqualTo("Llego a todas."));
            Loc.Current = Language.English;
            card = Career(3);
            Assert.That(card.Place, Is.EqualTo("Biobío Cup"));
            Assert.That(card.Rival.Name, Is.EqualTo("Sanhueza"));
            Assert.That(card.Rival.Detail, Is.EqualTo("Retriever, Easy"));
            Assert.That(card.Quote, Is.EqualTo("Give me the T and I’ll make you run."));
        }
    }
}
