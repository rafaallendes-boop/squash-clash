using System;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;

namespace SquashClash.Core.Tests.Rally
{
    // «Reto entre compañeros» (docs/reviews/2026-12-11-reto.md): the challenge code a player shares after a match and a friend types in,
    // and the texts around it. Pure logic only; Runtime shares the text and starts the friend's match.
    public sealed class ChallengeCodeTests
    {
        private static readonly AiLevel[] Levels = { AiLevel.Easy, AiLevel.Medium, AiLevel.Hard };
        private static readonly RivalStyleId[] Styles = { RivalStyleId.Fondista, RivalStyleId.Definidor, RivalStyleId.Completo };

        private static ChallengeCode Make(AiLevel level, RivalStyleId style, int human, int rival, int matchNumber = ChallengeCode.NoMatchNumber)
        {
            Assert.That(ChallengeCode.TryCreate(level, style, human, rival, matchNumber, out var code), Is.True, level + " " + style + " " + human + "-" + rival);
            return code;
        }

        private static void InEnglish(Action check)
        {
            var previous = Loc.Current;
            try { Loc.Current = Language.English; check(); }
            finally { Loc.Current = previous; }
        }

        [Test]
        public void Encode_IsEightCharacters_AllFromTheAlphabet_WithNoAmbiguousOnes()
        {
            Assert.That(ChallengeCode.Alphabet.Length, Is.EqualTo(32));
            foreach (char ambiguous in "01OI")
                Assert.That(ChallengeCode.Alphabet.IndexOf(ambiguous), Is.EqualTo(-1), "alphabet has " + ambiguous);
            foreach (var level in Levels)
                foreach (var style in Styles)
                {
                    string text = Make(level, style, 7, 4, 12).Encode();
                    Assert.That(text.Length, Is.EqualTo(ChallengeCode.Length), text);
                    foreach (char c in text) Assert.That(ChallengeCode.Alphabet.IndexOf(c), Is.GreaterThanOrEqualTo(0), text);
                }
        }

        [Test]
        public void RoundTrip_EveryLevelStyleAndSeed_ComesBackTheSame()
        {
            foreach (var level in Levels)
                foreach (var style in Styles)
                    foreach (int number in new[] { ChallengeCode.NoMatchNumber, 0, 1, 7, 4242, ChallengeCode.MaxMatchNumber })
                        foreach (var score in new[] { (7, 0), (0, 7), (7, 5), (12, 10), (9, 11) })
                        {
                            var code = Make(level, style, score.Item1, score.Item2, number);
                            Assert.That(ChallengeCode.TryDecode(code.Encode(), out var back), Is.True, code.ToString());
                            Assert.That(back, Is.EqualTo(code), code.ToString());
                            Assert.That(back.Seeded, Is.EqualTo(number >= 0), code.ToString());
                        }
        }

        [Test]
        public void RoundTrip_EveryFinishedScoreUpTo31()
        {
            for (int human = 0; human <= 31; human++)
                for (int rival = 0; rival <= 31; rival++)
                {
                    int winner = Math.Max(human, rival);
                    int loser = Math.Min(human, rival);
                    if (!(winner == 7 && loser <= 5) && !(winner > 7 && winner - loser == 2)) continue;
                    var code = Make(AiLevel.Medium, RivalStyleId.Completo, human, rival, 300);
                    Assert.That(ChallengeCode.TryDecode(code.Encode(), out var back), Is.True, code.ToString());
                    Assert.That(back.Human, Is.EqualTo(human));
                    Assert.That(back.Rival, Is.EqualTo(rival));
                }
        }

        [TestCase(6, 0)]
        [TestCase(7, 6)]
        [TestCase(0, 31)]
        [TestCase(31, 0)]
        [TestCase(31, 28)]
        [TestCase(30, 31)]
        public void Decode_RejectsImpossibleCompactScoreWithValidChecksum(int human, int rival)
        {
            string code = ChallengeCode.FromPayload(ChallengeCode.Payload(1, 1, 0, human, rival, true, 5));
            Assert.That(ChallengeCode.TryDecode(code, out _), Is.False, human + "–" + rival);
        }

        [Test]
        public void Decode_RejectsImpossibleExtendedScoreWithValidChecksum()
        {
            // Medium, Fondista, seed 5, score 32–0, with the extended-format checksum.
            Assert.That(ChallengeCode.TryDecode("B2272222232222222258", out _), Is.False, "32–0");
        }

        [TestCase(32, 30, 5)]
        [TestCase(30, 32, ChallengeCode.MaxMatchNumber)]
        [TestCase(int.MaxValue, int.MaxValue - 2, ChallengeCode.NoMatchNumber)]
        public void ExtendedScore_RoundTripsExactScoresAndSeed(int human, int rival, int number)
        {
            var code = Make(AiLevel.Hard, RivalStyleId.Completo, human, rival, number);
            string text = code.Encode();
            Assert.That(ChallengeCode.TryDecode(text.ToLowerInvariant(), out var decoded), Is.True);
            Assert.That(decoded, Is.EqualTo(code));
            Assert.That(ChallengeCode.TryDecode(text.Insert(4, "- "), out decoded), Is.True);
            Assert.That(decoded, Is.EqualTo(code));
            Assert.That(ChallengeCode.TryDecode(code.ShareText, out decoded), Is.True);
            Assert.That(decoded, Is.EqualTo(code));
            InEnglish(() =>
            {
                Assert.That(ChallengeCode.TryDecode(code.ShareText, out var english), Is.True);
                Assert.That(english, Is.EqualTo(code));
            });
        }

        [Test]
        public void ExtendedScore_RejectsEveryOneCharacterTypo()
        {
            string text = Make(AiLevel.Hard, RivalStyleId.Completo, 32, 30, 7).Encode();
            for (int i = 0; i < text.Length; i++)
                foreach (char c in ChallengeCode.Alphabet)
                {
                    if (c == text[i]) continue;
                    string typo = text.Substring(0, i) + c + text.Substring(i + 1);
                    Assert.That(ChallengeCode.TryDecode(typo, out _), Is.False, text + " -> " + typo);
                }
        }

        [Test]
        public void NeighbouringChallenges_GiveCodesThatLookUnrelated()
        {
            var first = Make(AiLevel.Easy, RivalStyleId.Fondista, 7, 1, 0).Encode();
            var next = Make(AiLevel.Easy, RivalStyleId.Fondista, 7, 1, 1).Encode();
            int same = 0;
            for (int i = 0; i < ChallengeCode.Length; i++) if (first[i] == next[i]) same++;
            Assert.That(same, Is.LessThanOrEqualTo(3), first + " " + next);
        }

        [Test]
        public void TryCreate_RejectsWhatACodeCannotCarry()
        {
            Assert.That(ChallengeCode.TryCreate(AiLevel.Medium, RivalStyleId.Fondista, 7, -1, 5, out _), Is.False, "negative");
            Assert.That(ChallengeCode.TryCreate(AiLevel.Medium, RivalStyleId.Fondista, 6, 6, 5, out _), Is.False, "a tie is no finished match");
            Assert.That(ChallengeCode.TryCreate((AiLevel)3, RivalStyleId.Fondista, 7, 4, 5, out _), Is.False, "level");
            Assert.That(ChallengeCode.TryCreate(AiLevel.Medium, (RivalStyleId)3, 7, 4, 5, out _), Is.False, "style");
        }

        [Test]
        public void TryCreate_AMatchNumberTooBigForTheCode_KeepsTheChallengeWithoutTheSeed()
        {
            var code = Make(AiLevel.Hard, RivalStyleId.Definidor, 7, 3, ChallengeCode.MaxMatchNumber + 1);
            Assert.That(code.Seeded, Is.False);
            Assert.That(code.MatchNumber, Is.EqualTo(ChallengeCode.NoMatchNumber));
            Assert.That(Make(AiLevel.Hard, RivalStyleId.Definidor, 7, 3, -5).Seeded, Is.False);
        }

        [Test]
        public void Decode_ForgivesCaseSpacesAndHyphens()
        {
            var code = Make(AiLevel.Easy, RivalStyleId.Definidor, 7, 2, 99);
            string text = code.Encode();
            foreach (var typed in new[] { text.ToLowerInvariant(), "  " + text + "\n", text.Substring(0, 4) + "-" + text.Substring(4), text.Substring(0, 4).ToLowerInvariant() + " " + text.Substring(4) })
            {
                Assert.That(ChallengeCode.TryDecode(typed, out var back), Is.True, "'" + typed + "'");
                Assert.That(back, Is.EqualTo(code), typed);
            }
        }

        [Test]
        public void Decode_FindsTheCodeInsideThePastedMessage_InBothLanguages()
        {
            var won = Make(AiLevel.Medium, RivalStyleId.Fondista, 7, 4, 12);
            var lost = Make(AiLevel.Hard, RivalStyleId.Definidor, 4, 7, 13);
            foreach (var code in new[] { won, lost })
            {
                Assert.That(ChallengeCode.TryDecode(code.ShareText, out var back), Is.True, code.ShareText);
                Assert.That(back, Is.EqualTo(code));
                InEnglish(() =>
                {
                    Assert.That(ChallengeCode.TryDecode(code.ShareText, out var english), Is.True, code.ShareText);
                    Assert.That(english, Is.EqualTo(code));
                });
            }
        }

        [Test]
        public void Decode_RejectsGarbage()
        {
            var valid = Make(AiLevel.Medium, RivalStyleId.Completo, 7, 5, 40).Encode();
            foreach (var garbage in new[] { null, "", "   ", "hola", "Squash Clash", "12345678", "OOOOOOOO", "AAAAAAAA", "ZZZZZZZZ", "22222222",
                         valid.Substring(0, 7), valid + "A", "A" + valid, valid.Substring(1) + valid[0] })
                Assert.That(ChallengeCode.TryDecode(garbage, out _), Is.False, "'" + garbage + "'");
        }

        [Test]
        public void Decode_RejectsEveryOneCharacterTypo()
        {
            foreach (var code in new[] { Make(AiLevel.Easy, RivalStyleId.Fondista, 7, 0, 0), Make(AiLevel.Medium, RivalStyleId.Completo, 9, 11, 32767),
                         Make(AiLevel.Hard, RivalStyleId.Definidor, 7, 5) })
            {
                string text = code.Encode();
                for (int i = 0; i < text.Length; i++)
                    foreach (char c in ChallengeCode.Alphabet)
                    {
                        if (c == text[i]) continue;
                        string typo = text.Substring(0, i) + c + text.Substring(i + 1);
                        Assert.That(ChallengeCode.TryDecode(typo, out _), Is.False, text + " -> " + typo);
                    }
            }
        }

        [Test]
        public void Decode_RejectsAGoodChecksumOverValuesTheGameDoesNotHave()
        {
            Assert.That(ChallengeCode.TryDecode(ChallengeCode.FromPayload(ChallengeCode.Payload(1, 1, 0, 7, 4, true, 5)), out _), Is.True, "control");
            Assert.That(ChallengeCode.TryDecode(ChallengeCode.FromPayload(ChallengeCode.Payload(1, 3, 0, 7, 4, true, 5)), out _), Is.False, "level 3");
            Assert.That(ChallengeCode.TryDecode(ChallengeCode.FromPayload(ChallengeCode.Payload(1, 1, 3, 7, 4, true, 5)), out _), Is.False, "style 3");
            Assert.That(ChallengeCode.TryDecode(ChallengeCode.FromPayload(ChallengeCode.Payload(0, 1, 0, 7, 4, true, 5)), out _), Is.False, "version 0");
            Assert.That(ChallengeCode.TryDecode(ChallengeCode.FromPayload(ChallengeCode.Payload(2, 1, 0, 7, 4, true, 5)), out _), Is.False, "version 2");
            Assert.That(ChallengeCode.TryDecode(ChallengeCode.FromPayload(ChallengeCode.Payload(1, 1, 0, 6, 6, true, 5)), out _), Is.False, "tied score");
            Assert.That(ChallengeCode.TryDecode(ChallengeCode.FromPayload(ChallengeCode.Payload(1, 1, 0, 7, 4, false, 5)), out _), Is.False, "a number without the seed flag");
        }

        [Test]
        public void Compare_TheBiggerMarginWins_ThenFewerPointsConceded_ThenItIsATie()
        {
            var friend = Make(AiLevel.Medium, RivalStyleId.Fondista, 7, 4);
            Assert.That(friend.Compare(7, 2), Is.EqualTo(ChallengeOutcome.Won));
            Assert.That(friend.Compare(7, 5), Is.EqualTo(ChallengeOutcome.Lost));
            Assert.That(friend.Compare(5, 7), Is.EqualTo(ChallengeOutcome.Lost));
            Assert.That(friend.Compare(10, 7), Is.EqualTo(ChallengeOutcome.Lost), "same margin, more conceded");
            Assert.That(friend.Compare(7, 4), Is.EqualTo(ChallengeOutcome.Tied));
            var lost = Make(AiLevel.Medium, RivalStyleId.Fondista, 4, 7);
            Assert.That(lost.Compare(5, 7), Is.EqualTo(ChallengeOutcome.Won), "a closer loss beats a loss");
            Assert.That(lost.Compare(7, 9), Is.EqualTo(ChallengeOutcome.Won), "a closer loss wins, even with more points against");
            Assert.That(lost.Compare(2, 7), Is.EqualTo(ChallengeOutcome.Lost));
            Assert.That(lost.Compare(7, 0), Is.EqualTo(ChallengeOutcome.Won));
        }

        [Test]
        public void ShareText_NamesTheScoreTheRivalAndTheCode_InSpanish()
        {
            var won = Make(AiLevel.Medium, RivalStyleId.Fondista, 7, 4, 12);
            Assert.That(won.ShareText, Is.EqualTo("Te reto en Squash Titans: le gané 7–4 al Fondista (Media). Código: " + won.Encode()));
            var lost = Make(AiLevel.Hard, RivalStyleId.Definidor, 4, 7, 12);
            Assert.That(lost.ShareText, Is.EqualTo("Te reto en Squash Titans: perdí 4–7 con el Definidor (Difícil). ¿Lo haces mejor? Código: " + lost.Encode()));
        }

        [Test]
        public void ShareText_InEnglish() => InEnglish(() =>
        {
            var won = Make(AiLevel.Medium, RivalStyleId.Fondista, 7, 4, 12);
            Assert.That(won.ShareText, Is.EqualTo("I challenge you in Squash Titans: I beat the Retriever 7–4 (Medium). Code: " + won.Encode()));
            var lost = Make(AiLevel.Hard, RivalStyleId.Definidor, 4, 7, 12);
            Assert.That(lost.ShareText, Is.EqualTo("I challenge you in Squash Titans: I lost 4–7 to the Attacker (Hard). Can you do better? Code: " + lost.Encode()));
        });

        [Test]
        public void ResultLine_ComparesBothScores_InSpanish()
        {
            var friend = Make(AiLevel.Medium, RivalStyleId.Fondista, 7, 4);
            Assert.That(friend.ResultLine(7, 2), Is.EqualTo("Tu amigo: 7–4. Tú: 7–2. ¡Ganaste el reto!"));
            Assert.That(friend.ResultLine(5, 7), Is.EqualTo("Tu amigo: 7–4. Tú: 5–7. Perdiste el reto."));
            Assert.That(friend.ResultLine(7, 4), Is.EqualTo("Tu amigo: 7–4. Tú: 7–4. Empate en el reto."));
        }

        [Test]
        public void ResultLine_InEnglish() => InEnglish(() =>
        {
            var friend = Make(AiLevel.Medium, RivalStyleId.Fondista, 7, 4);
            Assert.That(friend.ResultLine(7, 2), Is.EqualTo("Your friend: 7–4. You: 7–2. You won the challenge!"));
            Assert.That(friend.ResultLine(5, 7), Is.EqualTo("Your friend: 7–4. You: 5–7. You lost the challenge."));
            Assert.That(friend.ResultLine(7, 4), Is.EqualTo("Your friend: 7–4. You: 7–4. The challenge is a tie."));
        });
    }
}
