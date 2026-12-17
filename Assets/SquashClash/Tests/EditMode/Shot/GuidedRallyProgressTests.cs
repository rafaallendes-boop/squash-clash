using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Runtime.Menu;
using UnityEngine;

namespace SquashClash.Core.Tests.Shot
{
    public sealed class GuidedRallyProgressTests
    {
        private const string Key = "sc.firstRun.guidedRally";
        private int? guided, cards;

        [SetUp]
        public void SetUp()
        {
            guided = Read(Key);
            cards = Read(FirstRunFlow.TutorialSeenKey);
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(FirstRunFlow.TutorialSeenKey);
        }

        [TearDown]
        public void TearDown()
        {
            Restore(Key, guided);
            Restore(FirstRunFlow.TutorialSeenKey, cards);
            PlayerPrefs.Save();
        }

        private static int? Read(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;
        private static void Restore(string key, int? previous)
        {
            if (previous.HasValue) PlayerPrefs.SetInt(key, previous.Value);
            else PlayerPrefs.DeleteKey(key);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FreshAndUpdatedInstallationsInitializeOnceToPending(bool sawCards)
        {
            if (sawCards) PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            Assert.That(GuidedRallyProgress.Initialize(), Is.Zero);
            Assert.That(Read(Key), Is.EqualTo(0), "initialize the preference before showing the menu");
            Assert.That(Read(FirstRunFlow.TutorialSeenKey), Is.EqualTo(sawCards ? 1 : (int?)null));
            Assert.That(GuidedRallyProgress.Initialize(), Is.Zero, "opening again reads the same pending state");
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void UpdatingPreservesExistingValues(int existing)
        {
            PlayerPrefs.SetInt(Key, existing);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            Assert.That(GuidedRallyProgress.Initialize(), Is.EqualTo(existing));
            Assert.That(Read(Key), Is.EqualTo(existing));
        }

        [TestCase(0, false, 1)] [TestCase(0, true, 2)]
        [TestCase(1, false, 1)] [TestCase(1, true, 1)]
        [TestCase(2, false, 2)] [TestCase(2, true, 2)]
        public void ResolveSavesBeforeNavigatingAndReplaysPreserveExistingValue(int previous, bool skip, int expected)
        {
            PlayerPrefs.SetInt(Key, previous);
            if (!skip) PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            int calls = 0;
            void Navigate()
            {
                calls++;
                Assert.That(Read(Key), Is.EqualTo(expected));
                Assert.That(Read(FirstRunFlow.TutorialSeenKey), Is.EqualTo(skip ? (int?)null : 1));
            }
            if (skip) GuidedRallyProgress.Skip(Navigate);
            else GuidedRallyProgress.Complete(Navigate);
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(GuidedRallyProgress.Initialize(), Is.EqualTo(expected));
        }
    }

    public sealed class GuidedRallyLocalizationTests
    {
        [TestCase("guidedRally.start", "Práctica guiada", "Guided practice")]
        [TestCase("guidedRally.replay", "Repetir tutorial", "Replay tutorial")]
        [TestCase("guidedRally.aim", "Toca la pared del frente donde quieres mandar la pelota.", "Touch the front wall where you want the ball to go.")]
        [TestCase("guidedRally.pull", "Sin levantar el dedo, deslízalo hacia abajo para cargar el golpe.", "Keep your finger down and pull down to build power.")]
        [TestCase("guidedRally.waitForRing", "Mantén el dedo apoyado hasta que el anillo calce dentro del triángulo.", "Keep your finger down until the ring fits inside the triangle.")]
        [TestCase("guidedRally.releaseNow", "¡Suelta ahora!", "Release now!")]
        [TestCase("guidedRally.tryAgain", "Vuelve a tocar la pared del frente y mantén el dedo apoyado hasta que te avisemos.", "Touch the front wall again and keep your finger down until you see the cue.")]
        [TestCase("guidedRally.watchShot", "Mira el golpe.", "Watch the shot.")]
        [TestCase("guidedRally.releaseLive", "Suelta cuando el anillo calce dentro del triángulo.", "Release when the ring fits inside the triangle.")]
        [TestCase("guidedRally.held", "Soltaste un poco antes. Te ayudamos.", "You released a little early. We helped.")]
        [TestCase("guidedRally.normalAttempt", "Sin ayuda. Intento {0} de {1}.", "No assist. Attempt {0} of {1}.")]
        [TestCase("guidedRally.nextBall", "Inténtalo con la siguiente pelota.", "Try with the next ball.")]
        [TestCase("guidedRally.done", "Práctica guiada completa", "Guided practice complete")]
        [TestCase("guidedRally.summaryPerfect", "Perfectos: {0} de {1}", "Perfect shots: {0} of {1}")]
        [TestCase("guidedRally.again", "Otra vez", "Play again")]
        [TestCase("guidedRally.goToMatch", "Ir al partido", "Go to match")]
        [TestCase("guidedRally.back", "Volver", "Back")]
        [TestCase("guidedRally.unavailable", "No pudimos preparar la pelota.", "We couldn't set up the ball.")]
        [TestCase("guidedRally.retry", "Reintentar", "Try again")]
        [TestCase("hint.stamina", "Esta es tu barra de energía. Si baja lo suficiente, corres más despacio.", "This is your stamina bar. If it drops low enough, you run slower.")]
        [TestCase("menu.play", "Jugar", "Play")]
        [TestCase("menu.howTo", "¿Cómo se juega?", "How to play")]
        [TestCase("menu.drills", "Entrena tu golpe", "Train your shot")]
        [TestCase("tutorial.skip", "Saltar", "Skip")]
        [TestCase("pause.continue", "Continuar", "Resume")]
        [TestCase("drills.toMenu", "Volver al menú", "Back to menu")]
        public void ApprovedTextExistsInBothCatalogs(string key, string es, string en)
        {
            Assert.That(Loc.Has(key, Language.Spanish), Is.True, key);
            Assert.That(Loc.Has(key, Language.English), Is.True, key);
            Assert.That(Loc.Get(key, Language.Spanish), Is.EqualTo(es));
            Assert.That(Loc.Get(key, Language.English), Is.EqualTo(en));
        }

        [TestCase(Language.Spanish, "Sin ayuda. Intento ", " de 4.", "Perfectos: 0 de 4")]
        [TestCase(Language.English, "No assist. Attempt ", " of 4.", "Perfect shots: 0 of 4")]
        public void FormatsAllFourAttemptsAndZeroPerfects(Language language, string prefix, string suffix, string summary)
        {
            var last = Loc.Current;
            try
            {
                Loc.Current = language;
                for (int i = 1; i <= 4; i++)
                    Assert.That(Loc.Format("guidedRally.normalAttempt", i, 4), Is.EqualTo(prefix + i + suffix));
                Assert.That(Loc.Format("guidedRally.summaryPerfect", 0, 4), Is.EqualTo(summary));
            }
            finally { Loc.Current = last; }
        }
    }
}
