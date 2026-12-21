using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, sections 4.4 and 5.3, A7): the texts, exact, in both languages; no years and no other brands.
    public sealed class ClipTextTests
    {
        private static readonly (string key, string spanish, string english)[] Table =
        {
            ("clip.share", "Compartir video", "Share video"),
            ("clip.creating", "Creando video", "Creating video"),
            ("clip.cancel", "Cancelar", "Cancel"),
            ("clip.copy", "Copiar texto", "Copy text"),
            ("clip.copied", "Copiado", "Copied"),
            ("clip.back", "Volver", "Back"),
            ("clip.best", "MEJOR PUNTO", "BEST POINT"),
            ("clip.longest", "RALLY MÁS LARGO", "LONGEST RALLY"),
            ("clip.caption.best", "Mi mejor punto en Squash Titans: {0}. @squashtitans", "My best point in Squash Titans: {0}. @squashtitans"),
            ("clip.caption.longest", "Mi rally más largo en Squash Titans: {0}. @squashtitans", "My longest rally in Squash Titans: {0}. @squashtitans"),
            ("clip.error.disk", "No hay espacio en el iPhone para crear el video. Libera espacio y vuelve a intentarlo.",
                "Not enough space on your iPhone to create the video. Free up space and try again."),
            ("clip.error.interrupted", "El video se interrumpió. Vuelve a intentarlo sin salir de la app.",
                "The video was interrupted. Try again without leaving the app."),
            ("clip.error.general", "No se pudo crear el video. Vuelve a intentarlo.", "The video could not be created. Try again.")
        };

        [Test]
        public void EveryText_IsTheOneOfTheSpec_InBothLanguages()
        {
            foreach (var (key, spanish, english) in Table)
            {
                Assert.That(Loc.Get(key, Language.Spanish), Is.EqualTo(spanish), key + " es");
                Assert.That(Loc.Get(key, Language.English), Is.EqualTo(english), key + " en");
            }
        }

        [Test]
        public void TheBrand_HasItsAccount()
        {
            Assert.That(GameBrand.Handle, Is.EqualTo("@squashtitans"));
            Assert.That(ClipText.Plate, Is.EqualTo("Squash Titans · @squashtitans"));
            Assert.That(ClipText.Handle, Is.EqualTo("@squashtitans"));
        }

        [TestCase(Language.Spanish, "MEJOR PUNTO", "RALLY MÁS LARGO", "Punto 10 · 17 golpes",
            "Mi mejor punto en Squash Titans: 17 golpes. @squashtitans", "Mi rally más largo en Squash Titans: 1 golpe. @squashtitans")]
        [TestCase(Language.English, "BEST POINT", "LONGEST RALLY", "Point 10 · 17 shots",
            "My best point in Squash Titans: 17 shots. @squashtitans", "My longest rally in Squash Titans: 1 shot. @squashtitans")]
        public void TheTagAndTheCaption_FollowTheLanguageAndTheKind(Language language, string best, string longest, string context, string bestCaption, string longestCaption)
        {
            var previous = Loc.Current;
            try
            {
                Loc.Current = language;
                Assert.That(ClipText.Title(BestPointKind.HumanWon), Is.EqualTo(best));
                Assert.That(ClipText.Title(BestPointKind.LongestRally), Is.EqualTo(longest));
                Assert.That(ClipText.Context(10, 17), Is.EqualTo(context));
                Assert.That(ClipText.Caption(BestPointKind.HumanWon, 17), Is.EqualTo(bestCaption));
                Assert.That(ClipText.Caption(BestPointKind.LongestRally, 1), Is.EqualTo(longestCaption));
            }
            finally { Loc.Current = previous; }
        }

        [Test]
        public void NoText_CarriesAYear_OrAnotherBrand()
        {
            var year = new Regex(@"\b(19|20)\d\d\b");
            var brand = new Regex("PSA|Instagram|WhatsApp", RegexOptions.IgnoreCase);
            var keys = Loc.Keys.Where(key => key.StartsWith("clip.")).ToArray();
            Assert.That(keys.Length, Is.EqualTo(Table.Length), "not vacuous: every clip text is here");
            foreach (var key in keys)
                foreach (var language in new[] { Language.Spanish, Language.English })
                {
                    string text = Loc.Get(key, language);
                    Assert.That(year.IsMatch(text), Is.False, key + ": " + text);
                    Assert.That(brand.IsMatch(text), Is.False, key + ": " + text);
                }
        }
    }
}
