using System;
using System.Text;
using SquashClash.Core.Localization;
namespace SquashClash.Core.Rally
{
    public enum ChallengeOutcome { Won, Lost, Tied }
    // «Reto entre compañeros» (docs/reviews/2026-12-11-reto.md, decisions DELEGADAS a Claude): what one finished menu match hands a friend,
    // as eight characters. It carries the rival (level and style), the challenger's score and, when it fits, the match number that seeds
    // the rival's random stream (RallyDirector: MatchSeed comes from the menu's match counter), so the friend meets the same rival draws.
    //
    // Format, 40 bits written as 8 base-32 characters, most significant first:
    //   32 bits of payload, mixed by a fixed invertible hash so neighbouring challenges look unrelated, then an 8-bit CRC of those 32 bits.
    //   Payload: version (2, today 1) · level (2) · style (2) · challenger's points (5) · rival's points (5) · seeded (1) · match number (15).
    // The CRC (x^8+x^2+x+1) covers the characters as sent, so any one mistyped character is always caught (a burst of 5 bits or fewer).
    // The alphabet has no 0, 1, O or I, the characters people confuse.
    public readonly struct ChallengeCode : IEquatable<ChallengeCode>
    {
        public const int Length=8,MaxPoints=31,MaxMatchNumber=32767,NoMatchNumber=-1;
        public const string Alphabet="23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
        private const int Version=1;
        public readonly AiLevel Level;public readonly RivalStyleId Style;
        // The challenger's own score: Human for the challenger, Rival for the rival they played.
        public readonly int Human,Rival;
        // The menu's match counter of the challenger's match, or NoMatchNumber when the code carries no seed.
        public readonly int MatchNumber;
        public bool Seeded=>MatchNumber>=0;
        public bool ChallengerWon=>Human>Rival;
        private ChallengeCode(AiLevel level,RivalStyleId style,int human,int rival,int matchNumber){Level=level;Style=style;Human=human;Rival=rival;MatchNumber=matchNumber;}
        // False for what a code cannot carry: a level or style the game lacks, points outside 0..31, or a tie (no finished match is tied).
        // A match number outside 0..MaxMatchNumber is dropped: the challenge still works, without the seed.
        public static bool TryCreate(AiLevel level,RivalStyleId style,int human,int rival,int matchNumber,out ChallengeCode code)
        {
            code=default;
            if((int)level<0||(int)level>2||(int)style<0||(int)style>2)return false;
            if(human<0||rival<0||human>MaxPoints||rival>MaxPoints||human==rival)return false;
            code=new ChallengeCode(level,style,human,rival,matchNumber>=0&&matchNumber<=MaxMatchNumber?matchNumber:NoMatchNumber);
            return true;
        }
        public string Encode()=>FromPayload(Payload(Version,(int)Level,(int)Style,Human,Rival,Seeded,Seeded?MatchNumber:0));
        // Takes what the friend typed or pasted: the code alone (any case, with spaces or hyphens) or the whole shared message, whose last
        // eight-character word that is a valid code wins. False for anything else.
        public static bool TryDecode(string input,out ChallengeCode code)
        {
            code=default;
            if(input==null)return false;
            var compact=new StringBuilder();
            foreach(char c in input)if(!char.IsWhiteSpace(c)&&c!='-')compact.Append(char.ToUpperInvariant(c));
            if(compact.Length==Length&&TryDecodeExact(compact.ToString(),out code))return true;
            var words=Words(input);
            for(int i=words.Count-1;i>=0;i--)
                if(words[i].Length==Length&&TryDecodeExact(words[i].ToUpperInvariant(),out code))return true;
            code=default;return false;
        }
        // The friend's result against this challenge: the bigger margin (points for minus points against) wins; with the same margin,
        // fewer points conceded wins; the same score is a tie.
        public ChallengeOutcome Compare(int human,int rival)
        {
            int friend=human-rival,challenger=Human-Rival;
            if(friend!=challenger)return friend>challenger?ChallengeOutcome.Won:ChallengeOutcome.Lost;
            if(rival!=Rival)return rival<Rival?ChallengeOutcome.Won:ChallengeOutcome.Lost;
            return ChallengeOutcome.Tied;
        }
        // The message the challenger sends, in the current language: score, rival, level and the code last, so it can be pasted whole.
        public string ShareText=>Loc.Format(ChallengerWon?"challenge.text.won":"challenge.text.lost",Human,Rival,RivalStyle.DisplayName(Style),CareerLadder.LevelName(Level),Encode());
        // The result card's line on the friend's side: both scores and the outcome.
        public string ResultLine(int human,int rival)
        {
            var outcome=Compare(human,rival);
            return Loc.Format(outcome==ChallengeOutcome.Won?"challenge.result.won":outcome==ChallengeOutcome.Lost?"challenge.result.lost":"challenge.result.tied",Human,Rival,human,rival);
        }
        // WhatsApp's documented share link with no recipient: the app opens on its chat picker with the text written.
        public static string WhatsAppUrl(string text)=>"https://wa.me/?text="+Uri.EscapeDataString(text??"");

        internal static uint Payload(int version,int level,int style,int human,int rival,bool seeded,int number)
            =>(uint)(version&3)<<30|(uint)(level&3)<<28|(uint)(style&3)<<26|(uint)(human&31)<<21|(uint)(rival&31)<<16|(seeded?1u:0u)<<15|(uint)(number&0x7FFF);
        internal static string FromPayload(uint payload)
        {
            uint mixed=Mix(payload);
            ulong value=(ulong)mixed<<8|Crc(mixed);
            var text=new char[Length];
            for(int i=0;i<Length;i++)text[i]=Alphabet[(int)(value>>(5*(Length-1-i))&31)];
            return new string(text);
        }
        private static bool TryDecodeExact(string text,out ChallengeCode code)
        {
            code=default;
            ulong value=0;
            foreach(char c in text)
            {
                int digit=Alphabet.IndexOf(c);
                if(digit<0)return false;
                value=value<<5|(uint)digit;
            }
            uint mixed=(uint)(value>>8);
            if((byte)value!=Crc(mixed))return false;
            uint payload=Unmix(mixed);
            int version=(int)(payload>>30),level=(int)(payload>>28&3),style=(int)(payload>>26&3),human=(int)(payload>>21&31),rival=(int)(payload>>16&31);
            bool seeded=(payload>>15&1)==1;int number=(int)(payload&0x7FFF);
            if(version!=Version||(!seeded&&number!=0))return false;
            return TryCreate((AiLevel)level,(RivalStyleId)style,human,rival,seeded?number:NoMatchNumber,out code);
        }
        // CRC-8, polynomial 0x07, over the four bytes most significant first; a non-zero start so "22222222" is not a code.
        private static byte Crc(uint data)
        {
            int crc=0x5A;
            for(int shift=24;shift>=0;shift-=8)
            {
                crc^=(int)(data>>shift&0xFF);
                for(int bit=0;bit<8;bit++)crc=(crc&0x80)!=0?(crc<<1^0x07)&0xFF:crc<<1&0xFF;
            }
            return (byte)crc;
        }
        // A fixed invertible 32-bit mix (xor-shift and odd multipliers) and its inverse.
        private const uint MulA=0x7FEB352Du,MulB=0x846CA68Bu;
        private static readonly uint InvA=Inverse(MulA),InvB=Inverse(MulB);
        private static uint Mix(uint x){unchecked{x^=x>>16;x*=MulA;x^=x>>15;x*=MulB;x^=x>>16;return x;}}
        private static uint Unmix(uint x){unchecked{x^=x>>16;x*=InvB;x^=x>>15^x>>30;x*=InvA;x^=x>>16;return x;}}
        // Multiplicative inverse of an odd number modulo 2^32 (Newton's iteration doubles the correct bits each step).
        private static uint Inverse(uint odd){unchecked{uint x=odd;for(int i=0;i<5;i++)x*=2-odd*x;return x;}}
        // The message's words: runs of letters and digits.
        private static System.Collections.Generic.List<string> Words(string input)
        {
            var words=new System.Collections.Generic.List<string>();var word=new StringBuilder();
            foreach(char c in input+" ")
            {
                if(char.IsLetterOrDigit(c)){word.Append(c);continue;}
                if(word.Length>0){words.Add(word.ToString());word.Clear();}
            }
            return words;
        }
        public bool Equals(ChallengeCode other)=>Level==other.Level&&Style==other.Style&&Human==other.Human&&Rival==other.Rival&&MatchNumber==other.MatchNumber;
        public override bool Equals(object obj)=>obj is ChallengeCode other&&Equals(other);
        public override int GetHashCode()=>((((int)Level*3+(int)Style)*32+Human)*32+Rival)*65536+MatchNumber;
        public override string ToString()=>Level+" "+Style+" "+Human+"-"+Rival+(Seeded?" #"+MatchNumber:"");
    }
}
