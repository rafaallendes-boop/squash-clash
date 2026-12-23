using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
namespace SquashClash.Core.Tests.Rally
{
    // Boss notices (spec docs/superpowers/specs/2026-12-22-jefes-personalidad.md, §4.3): which line a pause shows and which one closes the result card.
    public sealed class PersonaNoticeTests
    {
        [TestCase(RivalPersonaId.OwnsTheT, RivalPersonaMode.Base, 1, RivalPersonaMode.Hot, 1, "persona.santi.hot")]
        [TestCase(RivalPersonaId.OwnsTheT, RivalPersonaMode.Hot, 1, RivalPersonaMode.Base, 1, "persona.santi.cooled")]
        [TestCase(RivalPersonaId.FrontAttacker, RivalPersonaMode.Base, 1, RivalPersonaMode.Reckless, 1, "persona.cote.reckless")]
        [TestCase(RivalPersonaId.Reader, RivalPersonaMode.Base, 1, RivalPersonaMode.Reading, 1, "persona.nate.reading")]
        [TestCase(RivalPersonaId.Reader, RivalPersonaMode.Reading, 1, RivalPersonaMode.Base, 1, "persona.nate.lost")]
        [TestCase(RivalPersonaId.Champion, RivalPersonaMode.Clutch, 1, RivalPersonaMode.Attacking, 2, "persona.lucho.attacking")]
        [TestCase(RivalPersonaId.Champion, RivalPersonaMode.Patient, 1, RivalPersonaMode.Attacking, 2, "persona.lucho.attacking")]
        [TestCase(RivalPersonaId.Champion, RivalPersonaMode.Attacking, 2, RivalPersonaMode.Decider, 3, "persona.lucho.decider")]
        [TestCase(RivalPersonaId.Champion, RivalPersonaMode.Clutch, 2, RivalPersonaMode.Decider, 3, "persona.lucho.decider")]
        [TestCase(RivalPersonaId.Champion, RivalPersonaMode.Patient, 1, RivalPersonaMode.Clutch, 1, "persona.lucho.clutch")]
        public void AModeChange_HasItsNotice(RivalPersonaId id, RivalPersonaMode played, int playedGame, RivalPersonaMode next, int nextGame, string key)
            => Assert.That(PersonaNotice.Key(id, played, playedGame, next, nextGame, false, 0), Is.EqualTo(key));

        [TestCase(RivalPersonaId.OwnsTheT, RivalPersonaMode.Hot, 1, RivalPersonaMode.Hot, 1)]
        [TestCase(RivalPersonaId.FrontAttacker, RivalPersonaMode.Reckless, 1, RivalPersonaMode.Base, 1)]
        [TestCase(RivalPersonaId.Champion, RivalPersonaMode.Clutch, 1, RivalPersonaMode.Patient, 1)]
        [TestCase(RivalPersonaId.Champion, RivalPersonaMode.Clutch, 2, RivalPersonaMode.Attacking, 2)]
        [TestCase(RivalPersonaId.Champion, RivalPersonaMode.Clutch, 2, RivalPersonaMode.Clutch, 2)]
        [TestCase(RivalPersonaId.None, RivalPersonaMode.Base, 1, RivalPersonaMode.Base, 1)]
        public void WithoutALineInTheTable_ThereIsNoNotice(RivalPersonaId id, RivalPersonaMode played, int playedGame, RivalPersonaMode next, int nextGame)
            => Assert.That(PersonaNotice.Key(id, played, playedGame, next, nextGame, false, 0), Is.Empty);

        [Test]
        public void TheModeChange_BeatsTheWeakSpot()
            => Assert.That(PersonaNotice.Key(RivalPersonaId.OwnsTheT, RivalPersonaMode.Hot, 1, RivalPersonaMode.Base, 1, true, 0), Is.EqualTo("persona.santi.cooled"));

        [TestCase(RivalPersonaId.OwnsTheT, "persona.weak.deep")]
        [TestCase(RivalPersonaId.FrontAttacker, "persona.weak.deep")]
        [TestCase(RivalPersonaId.Champion, "persona.weak.deep")]
        [TestCase(RivalPersonaId.Reader, "persona.weak.reader")]
        public void TheWeakSpot_IsSaidTwiceAtMost(RivalPersonaId id, string key)
        {
            Assert.That(PersonaNotice.Key(id, RivalPersonaMode.Base, 1, RivalPersonaMode.Base, 1, true, 0), Is.EqualTo(key));
            Assert.That(PersonaNotice.Key(id, RivalPersonaMode.Base, 1, RivalPersonaMode.Base, 1, true, 1), Is.EqualTo(key));
            Assert.That(PersonaNotice.Key(id, RivalPersonaMode.Base, 1, RivalPersonaMode.Base, 1, true, 2), Is.Empty);
        }

        [TestCase(RivalPersonaId.OwnsTheT, RivalPersonaMode.Hot, PlayerId.Human, "winner", "long", true)]
        [TestCase(RivalPersonaId.FrontAttacker, RivalPersonaMode.Base, PlayerId.Human, "unreachable", "long", true)]
        [TestCase(RivalPersonaId.Champion, RivalPersonaMode.Clutch, PlayerId.Human, "winner", "long", true)]
        [TestCase(RivalPersonaId.OwnsTheT, RivalPersonaMode.Base, PlayerId.Human, "winner", "short", false)]
        [TestCase(RivalPersonaId.OwnsTheT, RivalPersonaMode.Base, PlayerId.Human, "error", "long", false)]
        [TestCase(RivalPersonaId.OwnsTheT, RivalPersonaMode.Base, PlayerId.Rival, "winner", "long", false)]
        [TestCase(RivalPersonaId.Reader, RivalPersonaMode.Base, PlayerId.Human, "winner", "short", true)]
        [TestCase(RivalPersonaId.Reader, RivalPersonaMode.Base, PlayerId.Human, "unreachable", "none", true)]
        [TestCase(RivalPersonaId.Reader, RivalPersonaMode.Reading, PlayerId.Human, "winner", "long", false)]
        [TestCase(RivalPersonaId.Reader, RivalPersonaMode.Base, PlayerId.Human, "tin", "long", false)]
        [TestCase(RivalPersonaId.None, RivalPersonaMode.Base, PlayerId.Human, "winner", "long", false)]
        public void TheWeakSpot_IsReadFromThePointThatEnded(RivalPersonaId id, RivalPersonaMode played, PlayerId winner, string cause, string bounce, bool expected)
            => Assert.That(PersonaNotice.IsWeakSpot(id, played, winner, cause, bounce), Is.EqualTo(expected));

        // Notices belong to the four chapter bosses (§4.3). A mini-boss has a persona but no notice: «deep» would contradict Pancho's and
        // Leo's advice («play short»).
        [TestCase(RivalPersonaId.Mover)][TestCase(RivalPersonaId.MidcourtAttacker)][TestCase(RivalPersonaId.Volleyer)][TestCase(RivalPersonaId.Marathoner)]
        public void AMiniBoss_HasNoNotice_NoWeakSpot_AndNoResultLine(RivalPersonaId id)
        {
            Assert.That(PersonaNotice.Key(id, RivalPersonaMode.Base, 1, RivalPersonaMode.Base, 1, true, 0), Is.Empty, "no key");
            Assert.That(PersonaNotice.IsWeakSpot(id, RivalPersonaMode.Base, PlayerId.Human, "winner", "long"), Is.False, "no weak spot");
            var tally = new PersonaTally();
            for (int i = 0; i < PersonaTally.SummaryFrom; i++) tally.OnPoint(true);
            Assert.That(tally.ResultKey(id, true), Is.Empty, "no line on a win");
            Assert.That(tally.ResultKey(id, false), Is.Empty, "no line on a loss");
        }

        [Test]
        public void TheResultLine_NeedsThreePointsToSayHowYouWon_AndALossGivesTheRematchAdvice()
        {
            var tally = new PersonaTally();
            tally.OnPoint(true); tally.OnPoint(true); tally.OnPoint(false);
            Assert.That(tally.ResultKey(RivalPersonaId.OwnsTheT, true), Is.Empty, "two points");
            Assert.That(tally.ResultKey(RivalPersonaId.OwnsTheT, false), Is.EqualTo("persona.result.rematch"));
            tally.OnPoint(true);
            Assert.That(tally.WeakPoints, Is.EqualTo(3));
            Assert.That(tally.ResultKey(RivalPersonaId.OwnsTheT, true), Is.EqualTo("persona.result.deep"));
            Assert.That(tally.ResultKey(RivalPersonaId.Reader, true), Is.EqualTo("persona.result.unread"));
            Assert.That(tally.ResultKey(RivalPersonaId.None, false), Is.Empty);
            tally.Reset();
            Assert.That(tally.WeakPoints, Is.Zero);
        }

        [Test]
        public void OnlyWeakSpotNotices_CountTowardsTheCap()
        {
            var tally = new PersonaTally();
            tally.OnShown("persona.santi.hot");
            Assert.That(tally.NoticesShown, Is.Zero);
            tally.OnShown("persona.weak.deep"); tally.OnShown("persona.weak.reader");
            Assert.That(tally.NoticesShown, Is.EqualTo(2));
            tally.Reset();
            Assert.That(tally.NoticesShown, Is.Zero);
        }

        // In the pause of a finished game the next point is the new game's 0-0, whether or not the match already zeroed the score.
        [Test]
        public void BetweenGames_TheSituationIsTheNewGamesZeroZero_WithoutTouchingTheMatch()
        {
            var match = MatchScore.ForFormat(MatchFormat.BestOfThree, PlayerId.Human);
            for (int i = 0; i < 7; i++) match.PointWon(PlayerId.Rival);
            Assert.That(match.BetweenGames, Is.True);
            var s = new PersonaRuns().Situation(match, .6);
            Assert.That(new[] { s.Own, s.Opponent, s.Game }, Is.EqualTo(new[] { 0, 0, 2 }));
            Assert.That(s.OwnGameBall, Is.False);
            Assert.That(match.Rival, Is.EqualTo(7), "the match is not mutated");
        }

        [TestCase("persona.santi.hot", "Santi va en racha y se adueña de la T", "Santi is on a run and owns the T", "Santi Tongoy")]
        [TestCase("persona.santi.cooled", "Le cortaste la racha a Santi", "You broke Santi’s run", "Santi Tongoy")]
        [TestCase("persona.cote.reckless", "Cote va al todo o nada", "Cote is going for broke", "Cote Errázuriz")]
        [TestCase("persona.nate.reading", "Nate te está leyendo: varía", "Nate is reading you: mix it up", "Nate Holloway")]
        [TestCase("persona.nate.lost", "Nate ya no te lee", "Nate can’t read you anymore", "Nate Holloway")]
        [TestCase("persona.lucho.attacking", "Lucho cambia de plan: sale al ataque", "Lucho switches plans: he’s on the attack", "Lucho Paredes")]
        [TestCase("persona.lucho.decider", "Lucho se juega todo en este juego", "Lucho puts it all on this game", "Lucho Paredes")]
        [TestCase("persona.lucho.clutch", "Bola de juego: Lucho no arriesga", "Game ball: Lucho plays it safe", "Lucho Paredes")]
        [TestCase("persona.weak.deep", "¡Ahí le duele! Al fondo", "That’s the weak spot! Deep", "Santi Tongoy")]
        [TestCase("persona.weak.reader", "¡Ahí le duele! No supo leerte", "That’s the weak spot! He couldn’t read you", "Nate Holloway")]
        public void EveryNotice_IsTheSpecsTextInBothLanguages(string key, string spanish, string english, string rival)
        {
            var previous = Loc.Current;
            try
            {
                Assert.That(Loc.Has(key, Language.Spanish) && Loc.Has(key, Language.English), Is.True, key);
                Loc.Current = Language.Spanish; Assert.That(PersonaNotice.Text(key, rival), Is.EqualTo(spanish));
                Loc.Current = Language.English; Assert.That(PersonaNotice.Text(key, rival), Is.EqualTo(english));
            }
            finally { Loc.Current = previous; }
        }

        [TestCase("persona.result.deep", "Le ganaste al fondo: 4 puntos", "You beat him deep: 4 points")]
        [TestCase("persona.result.unread", "No pudo leerte: 4 puntos", "He couldn’t read you: 4 points")]
        [TestCase("persona.result.rematch", "Para la revancha: 4", "For the rematch: 4")]
        public void EveryResultLine_IsTheSpecsTextInBothLanguages(string key, string spanish, string english)
        {
            Assert.That(Loc.Has(key, Language.Spanish) && Loc.Has(key, Language.English), Is.True, key);
            Assert.That(string.Format(Loc.Get(key, Language.Spanish), 4), Is.EqualTo(spanish));
            Assert.That(string.Format(Loc.Get(key, Language.English), 4), Is.EqualTo(english));
        }
    }
}
