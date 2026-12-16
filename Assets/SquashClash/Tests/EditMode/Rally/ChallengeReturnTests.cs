using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    // «Devolver el reto» (docs/superpowers/specs/2026-12-15-devolver-reto.md, r3, approved by Rafael on 15 dec): the [E] criteria.
    // Pure logic only: the seed rule, the message and its keys. The card, the button and PlayerPrefs are in ZChallengeReturnTests.
    public sealed class ChallengeReturnTests
    {
        private static readonly AiLevel[] Levels = { AiLevel.Easy, AiLevel.Medium, AiLevel.Hard };
        private static readonly RivalStyleId[] Styles = { RivalStyleId.Fondista, RivalStyleId.Definidor, RivalStyleId.Completo };

        private Language previous;

        [SetUp]
        public void SaveLanguage()
        {
            previous = Loc.Current;
            Loc.Current = Language.Spanish;
        }

        [TearDown]
        public void RestoreLanguage() => Loc.Current = previous;

        private static ChallengeCode Make(AiLevel level, RivalStyleId style, int human, int rival, int matchNumber)
        {
            Assert.That(ChallengeCode.TryCreate(level, style, human, rival, matchNumber, out var code), Is.True,
                level + " " + style + " " + human + "-" + rival + " #" + matchNumber);
            return code;
        }

        // The approved texts of spec §3.4, copied literally: {0}-{1} the friend, {2}-{3} who returns, {4} style, {5} level, {6} code.
        private static string Template(ChallengeOutcome outcome, Language language)
        {
            if (language == Language.English)
            {
                const string head = "I'm sending you a new challenge in Squash Titans against the {4} ({5}). You: {0}–{1}. Me: {2}–{3}. ";
                switch (outcome)
                {
                    case ChallengeOutcome.Won: return head + "I beat your score; your turn. Code: {6}";
                    case ChallengeOutcome.Lost: return head + "You beat me; let's go again. Code: {6}";
                    default: return head + "We tied. Can you break the tie? Code: {6}";
                }
            }
            const string inicio = "Te devuelvo el reto en Squash Titans contra el {4} ({5}). Tú: {0}–{1}. Yo: {2}–{3}. ";
            switch (outcome)
            {
                case ChallengeOutcome.Won: return inicio + "Te gané; te toca a ti. Código: {6}";
                case ChallengeOutcome.Lost: return inicio + "Me ganaste; juguemos otra. Código: {6}";
                default: return inicio + "Empatamos; ¿puedes desempatar? Código: {6}";
            }
        }

        private static string StyleName(RivalStyleId style, Language language)
        {
            bool english = language == Language.English;
            switch (style)
            {
                case RivalStyleId.Definidor: return english ? "Attacker" : "Definidor";
                case RivalStyleId.Completo: return english ? "All-round" : "Completo";
                default: return english ? "Retriever" : "Fondista";
            }
        }

        private static string LevelName(AiLevel level, Language language)
        {
            bool english = language == Language.English;
            switch (level)
            {
                case AiLevel.Easy: return english ? "Easy" : "Fácil";
                case AiLevel.Hard: return english ? "Hard" : "Difícil";
                default: return english ? "Medium" : "Media";
            }
        }

        // C1: the three variants (by Compare), both languages, the three styles and the three levels; the code goes last.
        // The last case is a lost match that wins the challenge: Compare decides the variant, not the match's winner.
        [TestCase(Language.Spanish, ChallengeOutcome.Won, 7, 4, 7, 2)]
        [TestCase(Language.Spanish, ChallengeOutcome.Lost, 7, 4, 5, 7)]
        [TestCase(Language.Spanish, ChallengeOutcome.Tied, 7, 4, 7, 4)]
        [TestCase(Language.English, ChallengeOutcome.Won, 7, 4, 7, 2)]
        [TestCase(Language.English, ChallengeOutcome.Lost, 7, 4, 5, 7)]
        [TestCase(Language.English, ChallengeOutcome.Tied, 7, 4, 7, 4)]
        [TestCase(Language.Spanish, ChallengeOutcome.Won, 4, 7, 5, 7)]
        [TestCase(Language.English, ChallengeOutcome.Won, 4, 7, 5, 7)]
        public void C1_ReturnText_IsTheApprovedText(Language language, ChallengeOutcome outcome,
            int friendHuman, int friendRival, int human, int rival)
        {
            Loc.Current = language;
            foreach (var level in Levels)
                foreach (var style in Styles)
                {
                    var received = Make(level, style, friendHuman, friendRival, 4);
                    var returned = Make(level, style, human, rival, 13);
                    Assert.That(received.Compare(human, rival), Is.EqualTo(outcome), "fixture: the variant under test");
                    string expected = string.Format(Template(outcome, language), friendHuman, friendRival, human, rival,
                        StyleName(style, language), LevelName(level, language), returned.Encode());
                    Assert.That(received.ReturnText(returned), Is.EqualTo(expected), language + " " + outcome + " " + level + " " + style);
                }
        }

        // C2: TryDecode of the whole message gives back the returned code, compact and extended (32–30), in every combination of C1.
        [TestCase(Language.Spanish, 7, 4, 7, 2)]
        [TestCase(Language.Spanish, 7, 4, 5, 7)]
        [TestCase(Language.Spanish, 7, 4, 7, 4)]
        [TestCase(Language.English, 7, 4, 7, 2)]
        [TestCase(Language.English, 7, 4, 5, 7)]
        [TestCase(Language.English, 7, 4, 7, 4)]
        [TestCase(Language.Spanish, 4, 7, 32, 30)]
        [TestCase(Language.Spanish, 7, 4, 32, 30)]
        [TestCase(Language.Spanish, 32, 30, 32, 30)]
        [TestCase(Language.English, 4, 7, 32, 30)]
        [TestCase(Language.English, 7, 4, 32, 30)]
        [TestCase(Language.English, 32, 30, 32, 30)]
        public void C2_TheWholeMessage_DecodesToTheReturnedCode(Language language, int friendHuman, int friendRival, int human, int rival)
        {
            Loc.Current = language;
            foreach (var level in Levels)
                foreach (var style in Styles)
                {
                    var received = Make(level, style, friendHuman, friendRival, 4);
                    var returned = Make(level, style, human, rival, 13);
                    string message = received.ReturnText(returned);
                    string where = language + " " + returned + " '" + message + "'";
                    Assert.That(ChallengeCode.TryDecode(message, out var decoded), Is.True, "the message holds a valid code: " + where);
                    Assert.That(decoded, Is.EqualTo(returned), where);
                }
        }

        // C3: the returned code keeps the received rival, carries the returner's score and M in 0..32767, seeded, in today's format
        // (compact with version 1, or extended), and today's TryDecode accepts it.
        [TestCase(7, 2, 13, 4, 13, 8)]
        [TestCase(5, 7, 13, 4, 13, 8)]
        [TestCase(7, 4, 41, 41, 42, 8)]
        [TestCase(7, 4, 32768, 5, 0, 8)]
        [TestCase(32, 30, 13, 4, 13, 20)]
        [TestCase(30, 32, 32767, 32767, 0, 20)]
        public void C3_TheReturnedCode_HasTheRivalTheScoreAndTheNewSeed_InTheCurrentFormat(
            int human, int rival, int counter, int answered, int expectedSeed, int expectedLength)
        {
            foreach (var level in Levels)
                foreach (var style in Styles)
                {
                    var received = Make(level, style, 7, 4, answered);
                    int number = ChallengeCode.ReturnSeed(counter, answered).MatchNumber;
                    Assert.That(number, Is.EqualTo(expectedSeed), "M for c=" + counter + " N=" + answered);
                    var returned = Make(received.Level, received.Style, human, rival, number);
                    Assert.That((returned.Level, returned.Style, returned.Human, returned.Rival, returned.MatchNumber, returned.Seeded),
                        Is.EqualTo((level, style, human, rival, expectedSeed, true)));
                    string code = returned.Encode();
                    Assert.That(code.Length, Is.EqualTo(expectedLength), code);
                    if (expectedLength == ChallengeCode.Length)
                        Assert.That(code, Is.EqualTo(ChallengeCode.FromPayload(
                            ChallengeCode.Payload(1, (int)level, (int)style, human, rival, true, expectedSeed))), "compact, version 1");
                    string message = received.ReturnText(returned);
                    Assert.That(message, Does.EndWith(code), "the message ends with the code in the current format");
                    Assert.That(ChallengeCode.TryDecode(message, out var decoded), Is.True, message);
                    Assert.That(decoded, Is.EqualTo(returned));
                }
        }

        private static void CheckSeed(int counter, int answered, int expectedSeed, int expectedCounter)
        {
            var result = ChallengeCode.ReturnSeed(counter, answered);
            string where = "c=" + counter + " N=" + answered;
            Assert.That(result.MatchNumber, Is.EqualTo(expectedSeed), "M for " + where);
            Assert.That(result.NextCounter, Is.EqualTo(expectedCounter), "new key value for " + where);
            Assert.That(result.MatchNumber, Is.Not.EqualTo(answered), "M != N for " + where);
            // C4 (g)
            Assert.That(result.MatchNumber, Is.InRange(0, ChallengeCode.MaxMatchNumber), "M in range for " + where);
            Assert.That(Make(AiLevel.Medium, RivalStyleId.Fondista, 7, 4, result.MatchNumber).Seeded, Is.True, "the code carries a seed for " + where);
        }

        // C4 (a), and (g) through CheckSeed.
        [TestCase(42, 7, 42, 43)]
        [TestCase(0, 5, 0, 1)]
        [TestCase(14, 13, 14, 15)]
        public void C4a_ACounterThatIsNotN_IsTheSeed(int counter, int answered, int seed, int next) => CheckSeed(counter, answered, seed, next);

        // C4 (b)
        [TestCase(41, 41, 42, 43)]
        [TestCase(0, 0, 1, 2)]
        [TestCase(32766, 32766, 32767, 32768)]
        public void C4b_ACounterEqualToN_SkipsToTheNextOne(int counter, int answered, int seed, int next) => CheckSeed(counter, answered, seed, next);

        // C4 (c)
        [TestCase(32767, 5, 32767, 32768)]
        [TestCase(32767, 0, 32767, 32768)]
        public void C4c_TheLastRepresentableCounter_IsTheSeed(int counter, int answered, int seed, int next) => CheckSeed(counter, answered, seed, next);

        // C4 (d)
        [TestCase(32767, 32767, 0, 32769)]
        public void C4d_TheLastRepresentableCounterEqualToN_WrapsToZero(int counter, int answered, int seed, int next) => CheckSeed(counter, answered, seed, next);

        // C4 (e)
        [TestCase(32768, 5, 0, 32769)]
        [TestCase(32768, 0, 1, 32770)]
        public void C4e_TheFirstCounterPastTheFormat_Wraps(int counter, int answered, int seed, int next) => CheckSeed(counter, answered, seed, next);

        // C4 (f): a challenge received without a seed was played with N = c-1.
        [TestCase(42, 41, 42, 43)]
        [TestCase(32768, 32767, 0, 32769)]
        [TestCase(40001, 40000, 7233, 40002)]
        public void C4f_AnUnseededChallenge_TakesTheCounterModulo32768(int counter, int answered, int seed, int next) => CheckSeed(counter, answered, seed, next);

        // C4 (h)
        [TestCase(32773, 5, 6, 32775)]
        public void C4h_AWrappedCounterThatLandsOnN_SkipsIt(int counter, int answered, int seed, int next) => CheckSeed(counter, answered, seed, next);

        // C4 (i): the end of the domain. Neither M nor the key overflows.
        [TestCase(2147483645, 32765, 32766, 2147483647)]
        public void C4i_TheEndOfTheDomain_DoesNotOverflow(int counter, int answered, int seed, int next) => CheckSeed(counter, answered, seed, next);

        // C14: the four new keys, in both languages, with the approved texts.
        [TestCase("result.challengeReturn", Language.Spanish)]
        [TestCase("result.challengeReturn", Language.English)]
        [TestCase("challenge.return.won", Language.Spanish)]
        [TestCase("challenge.return.won", Language.English)]
        [TestCase("challenge.return.lost", Language.Spanish)]
        [TestCase("challenge.return.lost", Language.English)]
        [TestCase("challenge.return.tied", Language.Spanish)]
        [TestCase("challenge.return.tied", Language.English)]
        public void C14_TheKeyExistsWithTheApprovedText(string key, Language language)
        {
            string expected;
            switch (key)
            {
                case "challenge.return.won": expected = Template(ChallengeOutcome.Won, language); break;
                case "challenge.return.lost": expected = Template(ChallengeOutcome.Lost, language); break;
                case "challenge.return.tied": expected = Template(ChallengeOutcome.Tied, language); break;
                default: expected = language == Language.English ? "Challenge back" : "Devolver el reto"; break;
            }
            Assert.That(Loc.Has(key, language), Is.True, key + " is missing in " + language);
            Assert.That(Loc.Get(key, language), Is.EqualTo(expected));
        }
    }
}
