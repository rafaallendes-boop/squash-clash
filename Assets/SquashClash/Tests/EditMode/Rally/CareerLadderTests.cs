using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    // «Camino a Los Ángeles» (spec docs/superpowers/specs/2026-12-11-camino-a-lima.md, sixteen matches since 2026-12-21-camino-los-angeles-expansion): pure logic only.
    public sealed class CareerLadderTests
    {
        private static CareerLadder WonUpTo(int stages)
        {
            var ladder = new CareerLadder();
            for (int i = 0; i < stages; i++) ladder.Record(i, true);
            return ladder;
        }

        [Test]
        public void Table_HasSixteenStages_WithTheLevelOfEachTier()
        {
            Assert.That(CareerLadder.Stages.Count, Is.EqualTo(16));
            for (int i = 0; i < 16; i++)
            {
                var expected = i < 4 ? AiLevel.Easy : i < 8 ? AiLevel.Medium : AiLevel.Hard;
                Assert.That(CareerLadder.Stages[i].Level, Is.EqualTo(expected), "stage " + (i + 1));
                Assert.That(CareerLadder.Stages[i].Number, Is.EqualTo(i + 1));
            }
        }

        [Test]
        public void Table_MixesStyles_NoTwoNeighboursAlike_AndEveryTierHasTwoStyles()
        {
            var stages = CareerLadder.Stages;
            for (int i = 1; i < stages.Count; i++)
                Assert.That(stages[i].Style, Is.Not.EqualTo(stages[i - 1].Style), "stages " + i + " and " + (i + 1));
            foreach (var tier in new[] { new[] { 0, 1, 2, 3 }, new[] { 4, 5, 6, 7 }, new[] { 8, 9, 10, 11 }, new[] { 12, 13, 14, 15 } })
            {
                var styles = new HashSet<RivalStyleId>();
                foreach (int i in tier) styles.Add(stages[i].Style);
                Assert.That(styles.Count, Is.GreaterThanOrEqualTo(2), "tier from stage " + (tier[0] + 1));
            }
        }

        [Test]
        public void Table_EveryStageHasItsOwnRivalEventAndCity_AndTheLastIsInLosAngeles()
        {
            var rivals = new HashSet<string>();
            foreach (var stage in CareerLadder.Stages)
            {
                Assert.That(string.IsNullOrWhiteSpace(stage.Rival), Is.False, "rival of " + stage.Number);
                Assert.That(string.IsNullOrWhiteSpace(stage.Event), Is.False, "event of " + stage.Number);
                Assert.That(string.IsNullOrWhiteSpace(stage.City), Is.False, "city of " + stage.Number);
                Assert.That(rivals.Add(stage.Rival), Is.True, "rival repeated: " + stage.Rival);
            }
            Assert.That(CareerLadder.Stages[15].City, Is.EqualTo("Los Ángeles"));
        }

        [Test]
        public void New_OnlyTheFirstStageIsOpen()
        {
            var ladder = new CareerLadder();
            Assert.That(ladder.State(0), Is.EqualTo(CareerStageState.Open));
            for (int i = 1; i < 16; i++) Assert.That(ladder.State(i), Is.EqualTo(CareerStageState.Locked), "stage " + (i + 1));
            Assert.That(ladder.NextStage, Is.EqualTo(0));
            Assert.That(ladder.Won, Is.EqualTo(0));
            Assert.That(ladder.Complete, Is.False);
        }

        [Test]
        public void WinningTheOpenStage_WinsIt_AndOpensTheNext()
        {
            var ladder = new CareerLadder();
            Assert.That(ladder.Record(0, true), Is.EqualTo(CareerOutcome.StageWon));
            Assert.That(ladder.State(0), Is.EqualTo(CareerStageState.Won));
            Assert.That(ladder.State(1), Is.EqualTo(CareerStageState.Open));
            Assert.That(ladder.State(2), Is.EqualTo(CareerStageState.Locked));
            Assert.That(ladder.NextStage, Is.EqualTo(1));
        }

        [Test]
        public void Losing_ChangesNothing()
        {
            var ladder = WonUpTo(2);
            string before = ladder.Serialize();
            Assert.That(ladder.Record(2, false), Is.EqualTo(CareerOutcome.Lost));
            Assert.That(ladder.Record(0, false), Is.EqualTo(CareerOutcome.Lost), "losing a won stage again");
            Assert.That(ladder.Serialize(), Is.EqualTo(before));
            Assert.That(ladder.State(0), Is.EqualTo(CareerStageState.Won), "a later loss never takes a stage back");
            Assert.That(ladder.NextStage, Is.EqualTo(2));
        }

        [Test]
        public void ReplayingAWonStage_IsAllowed_AndChangesNothing()
        {
            var ladder = WonUpTo(3);
            Assert.That(ladder.IsUnlocked(1), Is.True);
            Assert.That(ladder.Record(1, true), Is.EqualTo(CareerOutcome.WonAgain));
            Assert.That(ladder.Won, Is.EqualTo(3));
            Assert.That(ladder.State(3), Is.EqualTo(CareerStageState.Open));
            Assert.That(ladder.State(4), Is.EqualTo(CareerStageState.Locked));
        }

        [TestCase(1)]
        [TestCase(5)]
        [TestCase(7)]
        [TestCase(8)]
        [TestCase(11)]
        [TestCase(15)]
        [TestCase(16)]
        [TestCase(-1)]
        public void ALockedOrUnknownStage_CountsForNothing(int index)
        {
            var ladder = new CareerLadder();
            Assert.That(ladder.IsUnlocked(index), Is.False);
            Assert.That(ladder.Record(index, true), Is.EqualTo(CareerOutcome.None));
            Assert.That(ladder.Record(index, false), Is.EqualTo(CareerOutcome.None));
            Assert.That(ladder.Won, Is.EqualTo(0));
            Assert.That(ladder.State(index), Is.EqualTo(CareerStageState.Locked));
        }

        [Test]
        public void BeatingTheFinal_CompletesTheLadder()
        {
            var ladder = WonUpTo(15);
            Assert.That(ladder.Complete, Is.False);
            Assert.That(ladder.Record(15, true), Is.EqualTo(CareerOutcome.Champion));
            Assert.That(ladder.Complete, Is.True);
            Assert.That(ladder.NextStage, Is.EqualTo(-1));
            for (int i = 0; i < 16; i++) Assert.That(ladder.State(i), Is.EqualTo(CareerStageState.Won));
            Assert.That(ladder.Record(15, true), Is.EqualTo(CareerOutcome.WonAgain), "the final can be replayed");
            Assert.That(ladder.Complete, Is.True);
        }

        [TestCase(0)]
        [TestCase(3)]
        [TestCase(8)]
        [TestCase(11)]
        [TestCase(16)]
        public void Serialize_RoundTrips(int won)
        {
            var ladder = WonUpTo(won);
            var back = CareerLadder.Parse(ladder.Serialize());
            Assert.That(back.Won, Is.EqualTo(won));
            Assert.That(back.Serialize(), Is.EqualTo(ladder.Serialize()));
        }

        [Test]
        public void Serialize_IsVersioned()
        {
            Assert.That(WonUpTo(3).Serialize(), Is.EqualTo("4:1110000000000000"));
            Assert.That(new CareerLadder().Serialize(), Is.EqualTo("1:0"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("basura")]
        [TestCase("1:")]
        [TestCase("1:x")]
        [TestCase("1:-1")]
        [TestCase("1:9")]
        [TestCase("1:3:extra")]
        [TestCase("2:3")]
        [TestCase("0:3")]
        [TestCase(":3")]
        [TestCase("3")]
        public void Parse_MissingOrCorruptData_StartsANewLadder(string text)
        {
            var ladder = CareerLadder.Parse(text);
            Assert.That(ladder.Won, Is.EqualTo(0));
            Assert.That(ladder.State(0), Is.EqualTo(CareerStageState.Open));
            Assert.That(ladder.State(1), Is.EqualTo(CareerStageState.Locked));
        }

        [Test]
        public void Texts_NameTheLevelsAsTheMenuDoes()
        {
            Assert.That(CareerLadder.LevelName(AiLevel.Easy), Is.EqualTo("Fácil"));
            Assert.That(CareerLadder.LevelName(AiLevel.Medium), Is.EqualTo("Media"));
            Assert.That(CareerLadder.LevelName(AiLevel.Hard), Is.EqualTo("Difícil"));
        }

        [Test]
        public void RowText_ShowsNumberEventRivalStyleLevelAndState()
        {
            var ladder = WonUpTo(1);
            var first = CareerLadder.Stages[0];
            Assert.That(ladder.RowText(0), Is.EqualTo("1. " + first.Event + " · " + first.City + "\n" + first.Rival + " · " + RivalStyle.Name(first.Style) + " · Fácil · Ganada"));
            Assert.That(ladder.RowText(1).EndsWith(" · Por jugar"), Is.True, ladder.RowText(1));
            Assert.That(ladder.RowText(2).EndsWith(" · Bloqueada"), Is.True, ladder.RowText(2));
            Assert.That(ladder.RowText(2).StartsWith("3. "), Is.True, ladder.RowText(2));
        }

        [Test]
        public void Lead_SaysWhereThePlayerIs_AndCrownsTheChampion()
        {
            Assert.That(new CareerLadder().Lead, Is.EqualTo("Etapa 1 de 16. Gana el partido para abrir la siguiente."));
            Assert.That(WonUpTo(4).Lead, Is.EqualTo("Etapa 5 de 16. Gana el partido para abrir la siguiente."));
            Assert.That(WonUpTo(16).Lead, Is.EqualTo("¡Campeón en Los Ángeles!"));
        }

        [Test]
        public void ResultLine_TellsWhatTheMatchDidToTheLadder()
        {
            var second = CareerLadder.Stages[1];
            Assert.That(CareerLadder.ResultLine(0, CareerOutcome.StageWon), Is.EqualTo("¡Etapa 1 superada! Se abre la etapa 2: " + second.Event + "."));
            Assert.That(CareerLadder.ResultLine(15, CareerOutcome.Champion), Is.EqualTo("¡Campeón en Los Ángeles!"));
            Assert.That(CareerLadder.ResultLine(2, CareerOutcome.Lost), Is.EqualTo("Camino a Los Ángeles · Etapa 3: vuelve a intentarlo."));
            Assert.That(CareerLadder.ResultLine(1, CareerOutcome.WonAgain), Is.EqualTo("Camino a Los Ángeles · Etapa 2 ganada otra vez."));
            Assert.That(CareerLadder.ResultLine(1, CareerOutcome.None), Is.EqualTo(""));
        }

        // Review of #190 (item 7): int.TryParse ignores trailing NULs, so "1:3\0" read as three stages won.
        [TestCase("1:3\0")]
        [TestCase("1:3\0\0")]
        [TestCase("1:\03")]
        [TestCase("1:3 ")]
        [TestCase("1:+3")]
        public void Parse_TrailingOrStrayCharacters_StartANewLadder(string text)
        {
            Assert.That(CareerLadder.Parse(text).Won, Is.EqualTo(0), "text: " + text.Replace("\0", "\\0"));
        }

        // Review of #190 (item 7): the last stage has no next one to open.
        // The card of the start menu (spec 2026-12-24-menu-titan-al-frente, M5).
        [TestCase(0, "Empezar etapa 1", "Contra Checho Valdivia")]
        [TestCase(4, "Continuar etapa 5", "Contra Feña Riquelme")]
        [TestCase(15, "Jugar la gran final", "Contra Lucho Paredes")]
        [TestCase(16, "Camino completo", "Vuelve a jugar cualquier etapa")]
        public void Home_SaysTheStageToPlayAndItsRival(int won, string title, string detail)
        {
            Assert.That(WonUpTo(won).HomeTitle, Is.EqualTo(title));
            Assert.That(WonUpTo(won).HomeDetail, Is.EqualTo(detail));
        }

        [Test]
        public void Lead_OnTheFinal_DoesNotPromiseANextStage()
        {
            Assert.That(WonUpTo(15).Lead, Is.EqualTo("Etapa 16 de 16. Gana la final para ser campeón en Los Ángeles."));
            Assert.That(WonUpTo(14).Lead, Is.EqualTo("Etapa 15 de 16. Gana el partido para abrir la siguiente."));
        }

        // Review of #190 (item 8): the table, written out as the spec's §2 states it, so a wrong name or event fails.
        [Test]
        public void Table_IsTheSpecsTable_Literally()
        {
            var expected = new[]
            {
                (1, "Liga del barrio", "Ñuñoa", "Checho Valdivia", RivalStyleId.Fondista, AiLevel.Easy),
                (2, "Abierto de verano", "Viña del Mar", "Nico Araneda", RivalStyleId.Definidor, AiLevel.Easy),
                (3, "Copa del Biobío", "Concepción", "Pancho Sanhueza", RivalStyleId.Fondista, AiLevel.Easy),
                (4, "Copa de Chile", "Santiago", "Santi Tongoy", RivalStyleId.Completo, AiLevel.Easy),
                (5, "Regional Metropolitano", "Santiago", "Feña Riquelme", RivalStyleId.Definidor, AiLevel.Medium),
                (6, "Abierto de Cuyo", "Mendoza", "Facu Giménez", RivalStyleId.Fondista, AiLevel.Medium),
                (7, "Copa del Plata", "Córdoba", "Tomi Peralta", RivalStyleId.Definidor, AiLevel.Medium),
                (8, "Nacional", "Santiago", "Cote Errázuriz", RivalStyleId.Completo, AiLevel.Medium),
                (9, "Abierto del Puerto", "Long Beach", "Danny Herrera", RivalStyleId.Definidor, AiLevel.Hard),
                (10, "Clásico de Pasadena", "Pasadena", "Kenji Sato", RivalStyleId.Fondista, AiLevel.Hard),
                (11, "Copa del Muelle", "Santa Mónica", "Marcus Reed", RivalStyleId.Definidor, AiLevel.Hard),
                (12, "Abierto de California", "Malibú", "Nate Holloway", RivalStyleId.Completo, AiLevel.Hard),
                (13, "Octavos de final", "Los Ángeles", "Gonza Ibarra", RivalStyleId.Fondista, AiLevel.Hard),
                (14, "Cuartos de final", "Los Ángeles", "Juanca Villacís", RivalStyleId.Definidor, AiLevel.Hard),
                (15, "Semifinal internacional", "Los Ángeles", "Leo Cruz", RivalStyleId.Fondista, AiLevel.Hard),
                (16, "Gran final", "Los Ángeles", "Lucho Paredes", RivalStyleId.Completo, AiLevel.Hard),
            };
            Assert.That(CareerLadder.Stages.Count, Is.EqualTo(expected.Length));
            for (int i = 0; i < expected.Length; i++)
            {
                var stage = CareerLadder.Stages[i];
                var (number, ev, city, rival, style, level) = expected[i];
                string at = "stage " + (i + 1);
                Assert.That(stage.Number, Is.EqualTo(number), at);
                Assert.That(stage.Event, Is.EqualTo(ev), at);
                Assert.That(stage.City, Is.EqualTo(city), at);
                Assert.That(stage.Rival, Is.EqualTo(rival), at);
                Assert.That(stage.Style, Is.EqualTo(style), at);
                Assert.That(stage.Level, Is.EqualTo(level), at);
            }
        }

        // Review of #190 (item 8): the list and the card, as literal strings, not rebuilt from the production table.
        [Test]
        public void RowText_AndResultLine_AreTheLiteralTexts()
        {
            var ladder = WonUpTo(1);
            Assert.That(ladder.RowText(0), Is.EqualTo("1. Liga del barrio · Ñuñoa\nChecho Valdivia · Fondista · Fácil · Ganada"));
            Assert.That(ladder.RowText(1), Is.EqualTo("2. Abierto de verano · Viña del Mar\nNico Araneda · Definidor · Fácil · Por jugar"));
            Assert.That(ladder.RowText(4), Is.EqualTo("5. Regional Metropolitano · Santiago\nFeña Riquelme · Definidor · Media · Bloqueada"));
            Assert.That(ladder.RowText(15), Is.EqualTo("16. Gran final · Los Ángeles\nLucho Paredes · Completo · Difícil · Bloqueada"));
            Assert.That(CareerLadder.ResultLine(0, CareerOutcome.StageWon), Is.EqualTo("¡Etapa 1 superada! Se abre la etapa 2: Abierto de verano."));
            Assert.That(CareerLadder.ResultLine(3, CareerOutcome.StageWon), Is.EqualTo("¡Etapa 4 superada! Se abre la etapa 5: Regional Metropolitano."));
            Assert.That(CareerLadder.ResultLine(14, CareerOutcome.StageWon), Is.EqualTo("¡Etapa 15 superada! Se abre la etapa 16: Gran final."));
        }
        // 13 dic: «Siguiente etapa» and «Empezar de nuevo». Pure rules and literal texts.
        [Test]
        public void HasOpenStageAfter_IsTrueOnlyWhenTheNextStageExistsAndIsOpen()
        {
            var ladder = WonUpTo(1);
            Assert.That(ladder.HasOpenStageAfter(0), Is.True, "stage 2 is open after winning stage 1");
            Assert.That(ladder.HasOpenStageAfter(1), Is.False, "stage 3 is still locked");
            Assert.That(new CareerLadder().HasOpenStageAfter(0), Is.False, "nothing won: stage 2 is locked");
            Assert.That(WonUpTo(16).HasOpenStageAfter(14), Is.True, "stage 16 is open");
            Assert.That(WonUpTo(16).HasOpenStageAfter(15), Is.False, "there is no stage after the final");
            Assert.That(WonUpTo(16).HasOpenStageAfter(-1), Is.False);
        }

        [Test]
        public void Restart_PutsTheLadderBackAtZero_AndSerializesAsNew()
        {
            var ladder = WonUpTo(5);
            ladder.Restart();
            Assert.That(ladder.Won, Is.EqualTo(0));
            Assert.That(ladder.NextStage, Is.EqualTo(0));
            Assert.That(ladder.Serialize(), Is.EqualTo("1:0"));
            Assert.That(ladder.IsUnlocked(1), Is.False);
            var complete = WonUpTo(16);
            complete.Restart();
            Assert.That(complete.Complete, Is.False);
        }

        [Test]
        public void SavedProgress_OfTheLimaVersion_StillParses()
        {
            Assert.That(CareerLadder.Parse("1:5").Won, Is.EqualTo(7), "the old chapter boss stays open");
            Assert.That(CareerLadder.Parse("1:8").Complete, Is.True);
        }

        [Test]
        public void NewTexts_AreTheLiteralSpanishOnes()
        {
            Assert.That(CareerLadder.Title, Is.EqualTo("Camino a Los Ángeles"));
            Assert.That(CareerLadder.NextStageText, Is.EqualTo("Siguiente etapa"));
            Assert.That(CareerLadder.RestartText, Is.EqualTo("Empezar de nuevo"));
            Assert.That(CareerLadder.RestartConfirmText, Is.EqualTo("¿Borrar tu avance del camino?"));
            Assert.That(CareerLadder.RestartYesText, Is.EqualTo("Sí, empezar de nuevo"));
            Assert.That(CareerLadder.RestartNoText, Is.EqualTo("Cancelar"));
            Assert.That(WonUpTo(13).RowText(13), Is.EqualTo("14. Cuartos de final · Los Ángeles\nJuanca Villacís · Definidor · Difícil · Por jugar"));
        }

        // Trademarks: no year, no event brand and no games wording in any text of the game, in either language.
        [Test]
        public void NoTextOfTheGame_NamesTheYearOrTheOlympicBrand()
        {
            var banned = new[] { "2028", "LA28", "olímp", "olimp", "olymp", "juegos" };
            foreach (var language in new[] { SquashClash.Core.Localization.Language.Spanish, SquashClash.Core.Localization.Language.English })
                foreach (var key in SquashClash.Core.Localization.Loc.Keys)
                {
                    string text = SquashClash.Core.Localization.Loc.Get(key, language).ToLowerInvariant();
                    foreach (var word in banned)
                        Assert.That(text.Contains(word.ToLowerInvariant()), Is.False, key + " (" + language + ") must not contain «" + word + "»");
                }
        }
    }
}
