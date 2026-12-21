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

        // Approved lines from §6 (P9), one new tip for each mini-boss (#257) and the five new stages of RAL-209 (9-13); the old 9-11 are now 14-16.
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
            "Remata lo corto: juega pegado a la pared.",
            "Corre todo atrás: cánsalo con dejadas.",
            "Volea en cuanto puede: pásale globos altos.",
            "Sin punto débil: varía alto, bajo y largo.",
            "Paciente atrás: ábrele la cancha con cortos.",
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
            "Punishes short balls: hug the side wall.",
            "Chases everything deep: tire him with drops.",
            "Volleys whenever he can: lob over him.",
            "No clear weakness: mix high, low and deep.",
            "Patient at the back: open him up with drops.",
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

        // Criterion 1: the sixteen keys exist in both languages and are not empty.
        [Test]
        public void Criterion01_EveryStageHasItsLineInBothLanguages([Values(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16)] int stage)
        {
            RequireKey(stage, "criterion 1");
            foreach (var language in Languages)
                Assert.That(string.IsNullOrWhiteSpace(Loc.Get(Key(stage), language)), Is.False, "criterion 1: " + Key(stage) + " is empty in " + language);
        }

        // Criterion 2: the texts are literally those of §6, in both languages.
        [Test]
        public void Criterion02_TheLinesAreLiterallyTheApprovedOnes([Values(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16)] int stage)
        {
            Assert.That(Loc.Get(Key(stage), Language.Spanish), Is.EqualTo(Spanish[stage - 1]), "criterion 2: " + Key(stage) + ", Spanish");
            Assert.That(Loc.Get(Key(stage), Language.English), Is.EqualTo(English[stage - 1]), "criterion 2: " + Key(stage) + ", English");
        }

        // Criterion 3 and P8: 46 characters at most (editorial cap) and 300 u at most with Rubik-Bold SDF at 13 px, the worst font the line
        // could inherit from the plate (advance of each glyph x 13 / pointSize; the asset has no kerning pairs).
        [Test]
        public void Criterion03_EveryLineFitsTheCharacterAndTheWidthCaps([Values(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16)] int stage)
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

        // Criterion 4: the lines go through the trademark test that already exists, unchanged. It walks Loc.Keys, so the sixteen keys have to be
        // there; then that same test is run as it is.
        [Test]
        public void Criterion04_TheLinesPassTheExistingTrademarkTest()
        {
            var keys = Loc.Keys.ToArray();
            var missing = Enumerable.Range(1, 16).Select(Key).Where(key => !keys.Contains(key)).ToArray();
            Assert.That(missing, Is.Empty, "criterion 4: these lines are not in Loc.Keys, so the trademark test does not read them");
            new CareerLadderTests().NoTextOfTheGame_NamesTheYearOrTheOlympicBrand();
        }

        // Criterion 5: lock down both lines of every plate, including the inserted stages.
        // Four stages won, so the sixteen rows cover the three states.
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
                    "9. Abierto del Puerto · Long Beach\nDanny Herrera · Definidor · Difícil · Bloqueada",
                    "10. Clásico de Pasadena · Pasadena\nKenji Sato · Fondista · Difícil · Bloqueada",
                    "11. Copa del Muelle · Santa Mónica\nMarcus Reed · Definidor · Difícil · Bloqueada",
                    "12. Abierto de California · Malibú\nNate Holloway · Completo · Difícil · Bloqueada",
                    "13. Octavos de final · Los Ángeles\nGonza Ibarra · Fondista · Difícil · Bloqueada",
                    "14. Cuartos de final · Los Ángeles\nJuanca Villacís · Definidor · Difícil · Bloqueada",
                    "15. Semifinal internacional · Los Ángeles\nLeo Cruz · Fondista · Difícil · Bloqueada",
                    "16. Gran final · Los Ángeles\nLucho Paredes · Completo · Difícil · Bloqueada",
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
                    "9. Harbor Open · Long Beach\nDanny Herrera · Attacker · Hard · Locked",
                    "10. Pasadena Classic · Pasadena\nKenji Sato · Retriever · Hard · Locked",
                    "11. Pier Cup · Santa Mónica\nMarcus Reed · Attacker · Hard · Locked",
                    "12. California Open · Malibú\nNate Holloway · All-round · Hard · Locked",
                    "13. Round of 16 · Los Ángeles\nGonza Ibarra · Retriever · Hard · Locked",
                    "14. Quarterfinals · Los Ángeles\nJuanca Villacís · Attacker · Hard · Locked",
                    "15. International Semifinal · Los Ángeles\nLeo Cruz · Retriever · Hard · Locked",
                    "16. Grand Final · Los Ángeles\nLucho Paredes · All-round · Hard · Locked",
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
