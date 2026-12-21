using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Core.Tests.Rally
{
    // RAL-209 (spec docs/superpowers/specs/2026-12-21-camino-los-angeles-expansion.md): sixteen stages in four chapters of four, criteria 1 to 6 of §6.
    // Every test asserts the count first, so on the eleven-stage road it fails by assertion and never by an index out of range.
    public sealed class CareerExpansionTests
    {
        private const int Total = 16;

        private static void RequireSixteen() =>
            Assert.That(CareerLadder.Stages.Count, Is.EqualTo(Total), "the road has sixteen stages (spec §1)");

        private static CareerLadder WonUpTo(int stages)
        {
            var ladder = new CareerLadder();
            for (int i = 0; i < stages; i++) ladder.Record(i, true);
            return ladder;
        }

        // Criterion 1: the table of §2, literally.
        [Test]
        public void Criterion01_TheTableIsTheSpecsTable_Literally()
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
            var previous = Loc.Current;
            try
            {
                Loc.Current = Language.Spanish;
                RequireSixteen();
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
            finally { Loc.Current = previous; }
        }

        // Criterion 1: four chapters of four, bosses at 4, 8, 12 and 16, mini-bosses one stage before, the final alone at best of three on the Show Court.
        [Test]
        public void Criterion01_FourChaptersOfFour_WithTheirBossesCourtsAndTheFinal()
        {
            RequireSixteen();
            var stages = CareerLadder.Stages;
            for (int i = 0; i < Total; i++)
            {
                var stage = stages[i];
                int n = stage.Number;
                string at = "stage " + n;
                Assert.That(stage.Chapter, Is.EqualTo((n - 1) / 4 + 1), at + ": chapter");
                Assert.That(stage.IsBoss, Is.EqualTo(n % 4 == 0), at + ": boss");
                Assert.That(stage.IsMiniBoss, Is.EqualTo(n % 4 == 3), at + ": mini-boss");
                Assert.That(stage.BestOfThree, Is.EqualTo(n == 16), at + ": best of three");
                var court = n <= 4 ? CourtThemeId.Barrio : n <= 8 ? CourtThemeId.Cobre : CourtThemeId.Noche;
                Assert.That(stage.Court, Is.EqualTo(court), at + ": court");
                Assert.That(CourtThemes.ForStage(i), Is.EqualTo(court), at + ": ForStage");
                Assert.That(stage.Venue, Is.EqualTo(n == 16 ? CourtThemeId.Show : court), at + ": venue");
            }
            Assert.That(stages[3].Rival, Is.EqualTo("Santi Tongoy"), "Santi Tongoy keeps chapter I's boss (PO permission)");
            for (int i = 1; i < Total; i++)
                Assert.That(stages[i].Style, Is.Not.EqualTo(stages[i - 1].Style), "stages " + i + " and " + (i + 1));
            for (int chapter = 0; chapter < 4; chapter++)
            {
                var styles = new HashSet<RivalStyleId>();
                for (int i = chapter * 4; i < chapter * 4 + 4; i++) styles.Add(stages[i].Style);
                Assert.That(styles.Count, Is.GreaterThanOrEqualTo(2), "chapter " + (chapter + 1));
                Assert.That(stages[chapter * 4 + 3].Style, Is.EqualTo(RivalStyleId.Completo), "chapter " + (chapter + 1) + " closes with a Completo");
            }
            var rivals = new HashSet<string>();
            foreach (var stage in stages) Assert.That(rivals.Add(stage.Rival), Is.True, "rival repeated: " + stage.Rival);
        }

        // Criterion 2: the factors of §1 on aim and power only; every other stage plays its style as it is; the hash stays.
        [TestCase(3, .925)]
        [TestCase(4, .85)]
        [TestCase(7, .90)]
        [TestCase(8, .80)]
        [TestCase(11, .8875)]
        [TestCase(12, .775)]
        [TestCase(15, .875)]
        [TestCase(16, .75)]
        public void Criterion02_BossFactorsOnlyTouchAimAndPower(int number, double factor)
        {
            RequireSixteen();
            var stage = CareerLadder.Stages[number - 1];
            var p = new RallyParams();
            var normal = RivalStyle.Difficulty(p, stage.Style, stage.Level);
            var boss = stage.Difficulty(p);
            Assert.That(boss.AimSigma, Is.EqualTo(normal.AimSigma * factor).Within(1e-12));
            Assert.That(boss.PowerSigma, Is.EqualTo(normal.PowerSigma * factor).Within(1e-12));
            Assert.That(boss.PerceptionS, Is.EqualTo(normal.PerceptionS));
            Assert.That(boss.StanceSigma, Is.EqualTo(normal.StanceSigma));
            Assert.That(boss.TimingSigmaMs, Is.EqualTo(normal.TimingSigmaMs));
            Assert.That(boss.Temperature, Is.EqualTo(normal.Temperature));
            Assert.That(p.Hash, Is.EqualTo("188e3c238238"));
            foreach (var other in CareerLadder.Stages)
                if (!other.IsBossMatch)
                    Assert.That(other.Difficulty(p), Is.EqualTo(RivalStyle.Difficulty(p, other.Style, other.Level)), "stage " + other.Number);
        }

        // Criterion 3: the crowd of stages 1-8 as it is today, then a straight line to 1.08 at the final.
        [Test]
        public void Criterion03_CrowdKeepsTheFirstEightAndGrowsToTheFinal()
        {
            RequireSixteen();
            var today = new[] { .73f, .78f, .805f, .83f, .88f, .93f, .955f, .98f };
            float last = 0;
            foreach (var stage in CareerLadder.Stages)
            {
                int n = stage.Number;
                float expected = n <= 8 ? today[n - 1] : .98f + .0125f * (n - 8);
                Assert.That(stage.CrowdScale, Is.EqualTo(expected).Within(1e-5f), "stage " + n);
                Assert.That(stage.CrowdScale, Is.GreaterThan(last), "stage " + n + " grows");
                Assert.That(stage.CrowdScale * .9f, Is.InRange(.51f, 1f), "stage " + n);
                last = stage.CrowdScale;
            }
            Assert.That(CareerLadder.Stages[15].CrowdScale, Is.EqualTo(1.08f).Within(1e-5f));
        }

        // Criterion 4: the migration table of §4.
        [TestCase(1)]
        [TestCase(2)]
        public void Criterion04_EightStageSavesMigrateByTheTable(int version)
        {
            int[] migrated = { 0, 1, 3, 4, 5, 7, 8, 15, 16 };
            for (int old = 0; old <= 8; old++)
            {
                string text = version == 1 ? "1:" + old : "2:" + new string('1', old).PadRight(8, '0');
                var ladder = CareerProgress.Decode(text);
                Assert.That(ladder.Won, Is.EqualTo(migrated[old]), text);
                Assert.That(ladder.Complete, Is.EqualTo(old == 8), text);
            }
        }

        [Test]
        public void Criterion04_ElevenStageSavesKeepTheLastWinAndEverythingBefore()
        {
            int[] migrated = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 14, 15, 16 };
            for (int old = 0; old <= 11; old++)
            {
                string text = "3:" + new string('1', old).PadRight(11, '0');
                var ladder = CareerProgress.Decode(text);
                Assert.That(ladder.Won, Is.EqualTo(migrated[old]), text);
                Assert.That(ladder.NextStage, Is.EqualTo(old == 11 ? -1 : migrated[old]), text + ": the stage that was open is open");
                if (old >= 9) Assert.That(CareerLadder.Stages[migrated[old] - 1].Rival,
                    Is.EqualTo(new[] { "Juanca Villacís", "Leo Cruz", "Lucho Paredes" }[old - 9]), text + ": the last rival beaten keeps the star");
            }
        }

        [Test]
        public void Criterion04_SixteenStarsRoundTripAndOnlyANewWinRewrites()
        {
            RequireSixteen();
            var ladder = new CareerLadder();
            for (int won = 0; won <= Total; won++)
            {
                string saved = CareerProgress.Encode(ladder);
                Assert.That(saved, Is.EqualTo(won == 0 ? "1:0" : "4:" + new string('1', won).PadRight(Total, '0')));
                var restored = CareerProgress.Decode(saved);
                Assert.That(restored.Won, Is.EqualTo(won));
                if (won < Total) restored.Record(won, false);
                if (won > 0) restored.Record(won - 1, true);
                Assert.That(CareerProgress.Encode(restored), Is.EqualTo(saved), "a loss or a replay changes nothing");
                restored.Restart();
                Assert.That(CareerProgress.Encode(restored), Is.EqualTo("1:0"));
                if (won < Total) ladder.Record(won, true);
            }
            var migratedOld = CareerProgress.Decode("3:11111111100");
            Assert.That(migratedOld.Record(14, true), Is.EqualTo(CareerOutcome.StageWon), "the old semifinal, now stage 15");
            Assert.That(CareerProgress.Encode(migratedOld), Is.EqualTo("4:111111111111111" + "0"));
        }

        [TestCase("4:11111111111")]
        [TestCase("4:11111111111111111")]
        [TestCase("4:1010000000000000")]
        [TestCase("4:111111x000000000")]
        [TestCase("3:1111111111111111")]
        [TestCase("5:1111111111111111")]
        [TestCase("4:")]
        // A guard: it also passes on the eleven-stage road, where no «4:» is read at all.
        public void Criterion04_CorruptOrMismatchedSavesStartANewRoad(string text)
        {
            Assert.That(CareerProgress.Decode(text).Won, Is.Zero, text);
        }

        [Test]
        public void Criterion04_LoadingNeverRewritesTheKey()
        {
            bool had = PlayerPrefs.HasKey(CareerProgress.Key);
            string before = PlayerPrefs.GetString(CareerProgress.Key, "");
            try
            {
                foreach (var old in new[] { "1:5", "2:11111100", "3:11111111100" })
                {
                    PlayerPrefs.SetString(CareerProgress.Key, old);
                    var ladder = CareerProgress.Load();
                    Assert.That(PlayerPrefs.GetString(CareerProgress.Key), Is.EqualTo(old), "reading " + old + " writes nothing");
                    Assert.That(ladder.Won, Is.GreaterThan(0));
                }
                PlayerPrefs.SetString(CareerProgress.Key, "3:11111111100");
                Assert.That(CareerProgress.Load().Won, Is.EqualTo(14), "the old semifinal stays open as stage 15");
            }
            finally
            {
                if (had) PlayerPrefs.SetString(CareerProgress.Key, before); else PlayerPrefs.DeleteKey(CareerProgress.Key);
                PlayerPrefs.Save();
            }
        }

        // Criterion 5: every stage's texts in both languages, the new tips and lines literally, the chapter names.
        private static readonly string[] SpanishScouts =
        {
            "Remata lo corto: juega pegado a la pared.",
            "Corre todo atrás: cánsalo con dejadas.",
            "Volea en cuanto puede: pásale globos altos.",
            "Sin punto débil: varía alto, bajo y largo.",
            "Paciente atrás: ábrele la cancha con cortos.",
            "El que más arriesga: juega siempre largo.",
            "Sácalo del fondo con una dejada.",
            "Más adelantado, más ataca: juega alto y largo.",
        };
        private static readonly string[] EnglishScouts =
        {
            "Punishes short balls: hug the side wall.",
            "Chases everything deep: tire him with drops.",
            "Volleys whenever he can: lob over him.",
            "No clear weakness: mix high, low and deep.",
            "Patient at the back: open him up with drops.",
            "Takes the most risks: keep your shots deep.",
            "Draw him forward with a drop.",
            "Further up, he attacks more: lob him deep.",
        };

        [Test]
        public void Criterion05_EveryStageHasItsTextsInBothLanguages()
        {
            RequireSixteen();
            foreach (var language in new[] { Language.Spanish, Language.English })
            {
                for (int n = 1; n <= Total; n++)
                {
                    Assert.That(Loc.Has("career.event." + n, language), Is.True, "career.event." + n + " " + language);
                    Assert.That(Loc.Has("career.scout." + n, language), Is.True, "career.scout." + n + " " + language);
                    if (CareerLadder.Stages[n - 1].IsBossMatch)
                        Assert.That(Loc.Has("career.quote." + n, language), Is.True, "career.quote." + n + " " + language);
                }
                for (int c = 1; c <= 4; c++) Assert.That(Loc.Has("career.chapter." + c, language), Is.True, "career.chapter." + c + " " + language);
            }
            for (int n = 9; n <= Total; n++)
            {
                Assert.That(Loc.Get("career.scout." + n, Language.Spanish), Is.EqualTo(SpanishScouts[n - 9]), "career.scout." + n);
                Assert.That(Loc.Get("career.scout." + n, Language.English), Is.EqualTo(EnglishScouts[n - 9]), "career.scout." + n);
            }
            Assert.That(Loc.Get("career.chapter.3", Language.Spanish), Is.EqualTo("California"));
            Assert.That(Loc.Get("career.chapter.3", Language.English), Is.EqualTo("California"));
            Assert.That(Loc.Get("career.chapter.4", Language.Spanish), Is.EqualTo("Los Ángeles"));
            Assert.That(Loc.Get("career.chapter.4", Language.English), Is.EqualTo("Los Angeles"));
            Assert.That(Loc.Get("career.quote.11", Language.Spanish), Is.EqualTo("En el muelle mando yo."));
            Assert.That(Loc.Get("career.quote.11", Language.English), Is.EqualTo("On this pier, I rule."));
            Assert.That(Loc.Get("career.quote.12", Language.Spanish), Is.EqualTo("Antes de Los Ángeles,\nestoy yo."));
            Assert.That(Loc.Get("career.quote.12", Language.English), Is.EqualTo("Before Los Angeles,\nthere’s me."));
            Assert.That(Loc.Get("career.quote.15", Language.English), Is.EqualTo("I get to every ball."), "Leo keeps his line");
            Assert.That(Loc.Get("career.quote.16", Language.English), Is.EqualTo("Tonight,\nevery corner is mine."), "Lucho keeps his line");
            Assert.That(Loc.Get("career.event.13", Language.English), Is.EqualTo("Round of 16"));
            Assert.That(Loc.Get("career.event.16", Language.English), Is.EqualTo("Grand Final"));
        }

        // Criterion 6: the posters, the stage list's guide and the final's line.
        [TestCase(Language.Spanish)]
        [TestCase(Language.English)]
        public void Criterion06_PostersNameTheirChapterAndLastTheirTime(Language language)
        {
            var previous = Loc.Current;
            try
            {
                Loc.Current = language;
                RequireSixteen();
                var chapters = language == Language.Spanish
                    ? new[] { "Chile", "Sudamérica", "California", "Los Ángeles" }
                    : new[] { "Chile", "South America", "California", "Los Angeles" };
                var poster = new CareerPresentation();
                int launches = 0;
                foreach (int n in new[] { 3, 4, 7, 8, 11, 12, 15, 16 })
                {
                    var stage = CareerLadder.Stages[n - 1];
                    poster.Show(stage, false, () => launches++);
                    Assert.That(poster.View.Q<Label>("career-kicker").text, Does.StartWith(chapters[stage.Chapter - 1]), "stage " + n);
                    Assert.That(poster.View.Q<Label>("career-boss-name").text, Is.EqualTo(stage.Rival));
                    Assert.That(poster.View.Q<Label>("career-quote").text, Is.EqualTo(Loc.Get("career.quote." + n)));
                    int before = launches;
                    float time = stage.IsMiniBoss ? 2f : 4f;
                    poster.Tick(time - .01f);
                    Assert.That(launches, Is.EqualTo(before), "stage " + n + " still on screen");
                    poster.Tick(.02f);
                    Assert.That(launches, Is.EqualTo(before + 1), "stage " + n + " lasted " + time + " s");
                }
            }
            finally { Loc.Current = previous; }
        }

        [Test]
        public void Criterion06_TheGuideCountsSixteenAndTheFinalCrowns()
        {
            var previous = Loc.Current;
            try
            {
                Loc.Current = Language.Spanish;
                Assert.That(new CareerLadder().Lead, Is.EqualTo("Etapa 1 de 16. Gana el partido para abrir la siguiente."));
                Assert.That(WonUpTo(8).Lead, Is.EqualTo("Etapa 9 de 16. Gana el partido para abrir la siguiente."));
                Assert.That(WonUpTo(15).Lead, Is.EqualTo("Etapa 16 de 16. Gana la final para ser campeón en Los Ángeles."));
                Assert.That(WonUpTo(16).Lead, Is.EqualTo("¡Campeón en Los Ángeles!"));
                Assert.That(CareerLadder.ResultLine(11, CareerOutcome.StageWon), Is.EqualTo("¡Etapa 12 superada! Se abre la etapa 13: Octavos de final."));
                Assert.That(WonUpTo(8).RowText(8), Is.EqualTo("9. Abierto del Puerto · Long Beach\nDanny Herrera · Definidor · Difícil · Por jugar"));
                Loc.Current = Language.English;
                Assert.That(WonUpTo(12).RowText(12), Is.EqualTo("13. Round of 16 · Los Ángeles\nGonza Ibarra · Retriever · Hard · To play"));
            }
            finally { Loc.Current = previous; }
        }
    }
}
