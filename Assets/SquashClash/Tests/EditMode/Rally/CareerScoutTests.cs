using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using UnityEditor;
using UnityEngine.TextCore.Text;

namespace SquashClash.Core.Tests.Rally
{
    // The rival line on each stage of «Camino a Los Ángeles» (spec docs/superpowers/specs/2026-12-15-linea-rival-etapa.md, approved 15 dic):
    // criteria 1 to 5 of §3, the content. The list itself (criteria 6 to 11) is in PlayMode, ZCareerScoutTests.
    public sealed class CareerScoutTests
    {
        private static readonly Language[] Languages = { Language.Spanish, Language.English };

        // Approved lines from §6 (P9) plus one new tip for each mini-boss.
        private static readonly string[] Spanish =
        {
            "Espera lejos de la T: juega corto.",
            "En la T suele atacar tus cortos: juega largo.",
            "Juega corto cuando se quede atrás.",
            "De todo un poco: mantenlo detrás de la T.",
            "Busca la volea: juégale globos altos al fondo.",
            "Lee tus largos y se va atrás: juega corto.",
            "Evita dejarle la pelota a media pista.",
            "Delante de la T suele atacar: tenlo al fondo.",
            "El que más arriesga: juega siempre largo.",
            "Sácalo del fondo con una dejada.",
            "Más adelantado, más ataca: juega alto y largo.",
        };

        private static readonly string[] English =
        {
            "Waits deep behind the T: play short.",
            "On the T, short balls invite attack: go deep.",
            "Play short when he hangs back.",
            "A bit of everything: keep him behind the T.",
            "Looks for the volley: lob him high and deep.",
            "Reads your deep game, drops back: go short.",
            "Keep the ball out of midcourt.",
            "In front of the T he tends to attack: go deep.",
            "Takes the most risks: keep your shots deep.",
            "Draw him forward with a drop.",
            "Further up, he attacks more: lob him deep.",
        };

        private static string Key(int stage) => "career.scout." + stage;

        // Without this, a missing key comes back as itself, which is short and narrow enough to pass the caps.
        private static void RequireKey(int stage, string criterion)
        {
            foreach (var language in Languages)
                Assert.That(Loc.Has(Key(stage), language), Is.True, criterion + ": " + Key(stage) + " has no " + language + " text");
        }

        // Criterion 1: the eleven keys exist in both languages and are not empty.
        [Test]
        public void Criterion01_EveryStageHasItsLineInBothLanguages([Values(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11)] int stage)
        {
            RequireKey(stage, "criterion 1");
            foreach (var language in Languages)
                Assert.That(string.IsNullOrWhiteSpace(Loc.Get(Key(stage), language)), Is.False, "criterion 1: " + Key(stage) + " is empty in " + language);
        }

        // Criterion 2: the texts are literally those of §6, in both languages.
        [Test]
        public void Criterion02_TheLinesAreLiterallyTheApprovedOnes([Values(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11)] int stage)
        {
            Assert.That(Loc.Get(Key(stage), Language.Spanish), Is.EqualTo(Spanish[stage - 1]), "criterion 2: " + Key(stage) + ", Spanish");
            Assert.That(Loc.Get(Key(stage), Language.English), Is.EqualTo(English[stage - 1]), "criterion 2: " + Key(stage) + ", English");
        }

        // Criterion 3 and P8: 46 characters at most (editorial cap) and 300 u at most with Rubik-Bold SDF at 13 px, the worst font the line
        // could inherit from the plate (advance of each glyph x 13 / pointSize; the asset has no kerning pairs).
        [Test]
        public void Criterion03_EveryLineFitsTheCharacterAndTheWidthCaps([Values(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11)] int stage)
        {
            RequireKey(stage, "criterion 3");
            var font = AssetDatabase.LoadAssetAtPath<FontAsset>("Assets/SquashClash/Runtime/Visual/Fonts/Rubik-Bold SDF.asset");
            Assert.That(font, Is.Not.Null, "criterion 3: Rubik-Bold SDF loads");
            float pointSize = font.faceInfo.pointSize;
            Assert.That(pointSize, Is.GreaterThan(0f), "criterion 3: Rubik-Bold SDF has a point size");
            foreach (var language in Languages)
            {
                string line = Loc.Get(Key(stage), language);
                Assert.That(line.Length, Is.LessThanOrEqualTo(46), "criterion 3: characters of " + Key(stage) + " in " + language + ": «" + line + "»");
                float width = 0f;
                foreach (char c in line)
                {
                    Assert.That(font.characterLookupTable.TryGetValue(c, out var character), Is.True, "criterion 3: Rubik-Bold SDF has no glyph for «" + c + "»");
                    width += character.glyph.metrics.horizontalAdvance * 13f / pointSize;
                }
                Assert.That(width, Is.LessThanOrEqualTo(300f), "criterion 3: width in u of " + Key(stage) + " in " + language + ": «" + line + "»");
            }
        }

        // Criterion 4: the lines go through the trademark test that already exists, unchanged. It walks Loc.Keys, so the eleven keys have to be
        // there; then that same test is run as it is.
        [Test]
        public void Criterion04_TheLinesPassTheExistingTrademarkTest()
        {
            var keys = Loc.Keys.ToArray();
            var missing = Enumerable.Range(1, 11).Select(Key).Where(key => !keys.Contains(key)).ToArray();
            Assert.That(missing, Is.Empty, "criterion 4: these lines are not in Loc.Keys, so the trademark test does not read them");
            new CareerLadderTests().NoTextOfTheGame_NamesTheYearOrTheOlympicBrand();
        }

        // Criterion 5: lock down both lines of every plate, including the inserted stages.
        // Four stages won, so the eleven rows cover the three states.
        [Test]
        public void Criterion05_EveryRowHasItsLiteralText([Values(Language.Spanish, Language.English)] Language language)
        {
            var expected = language == Language.Spanish
                ? new[]
                {
                    "1. Liga del barrio · Ñuñoa\nChecho Valdivia · Fondista · Fácil · Ganada",
                    "2. Abierto de verano · Viña del Mar\nNico Araneda · Definidor · Fácil · Ganada",
                    "3. Copa del Biobío · Concepción\nPancho Sanhueza · Fondista · Fácil · Ganada",
                    "4. Copa de Chile · Santiago\nSanti Tongoy · Completo · Fácil · Ganada",
                    "5. Regional Metropolitano · Santiago\nFeña Riquelme · Definidor · Media · Por jugar",
                    "6. Abierto de Cuyo · Mendoza\nFacu Giménez · Fondista · Media · Bloqueada",
                    "7. Copa del Plata · Córdoba\nTomi Peralta · Definidor · Media · Bloqueada",
                    "8. Nacional · Santiago\nCote Errázuriz · Completo · Media · Bloqueada",
                    "9. Cuartos de final · Los Ángeles\nJuanca Villacís · Definidor · Difícil · Bloqueada",
                    "10. Semifinal internacional · Los Ángeles\nLeo Cruz · Fondista · Difícil · Bloqueada",
                    "11. Gran final · Los Ángeles\nLucho Paredes · Completo · Difícil · Bloqueada",
                }
                : new[]
                {
                    "1. Neighborhood League · Ñuñoa\nChecho Valdivia · Retriever · Easy · Won",
                    "2. Summer Open · Viña del Mar\nNico Araneda · Attacker · Easy · Won",
                    "3. Biobío Cup · Concepción\nPancho Sanhueza · Retriever · Easy · Won",
                    "4. Chile Cup · Santiago\nSanti Tongoy · All-round · Easy · Won",
                    "5. Metropolitan Regional · Santiago\nFeña Riquelme · Attacker · Medium · To play",
                    "6. Cuyo Open · Mendoza\nFacu Giménez · Retriever · Medium · Locked",
                    "7. Plata Cup · Córdoba\nTomi Peralta · Attacker · Medium · Locked",
                    "8. Nationals · Santiago\nCote Errázuriz · All-round · Medium · Locked",
                    "9. Quarterfinals · Los Ángeles\nJuanca Villacís · Attacker · Hard · Locked",
                    "10. International Semifinal · Los Ángeles\nLeo Cruz · Retriever · Hard · Locked",
                    "11. Grand Final · Los Ángeles\nLucho Paredes · All-round · Hard · Locked",
                };
            var previous = Loc.Current;
            try
            {
                Loc.Current = language;
                var ladder = CareerLadder.Parse("1:3");
                for (int i = 0; i < expected.Length; i++)
                    Assert.That(ladder.RowText(i), Is.EqualTo(expected[i]), "criterion 5: stage " + (i + 1) + " in " + language);
            }
            finally { Loc.Current = previous; }
        }
    }
}
