using System;
namespace SquashClash.Core.Rally
{
    public enum ChallengeOutcome { Won, Lost, Tied }
    public readonly struct ChallengeCode : IEquatable<ChallengeCode>
    {
        public const int Length=8,MaxPoints=31,MaxMatchNumber=32767,NoMatchNumber=-1;
        public const string Alphabet="23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
        public readonly AiLevel Level;public readonly RivalStyleId Style;public readonly int Human,Rival,MatchNumber;
        public bool Seeded=>MatchNumber>=0;
        private ChallengeCode(AiLevel level,RivalStyleId style,int human,int rival,int matchNumber){Level=level;Style=style;Human=human;Rival=rival;MatchNumber=matchNumber;}
        public static bool TryCreate(AiLevel level,RivalStyleId style,int human,int rival,int matchNumber,out ChallengeCode code){code=default;return false;}
        public string Encode()=>"";
        public static bool TryDecode(string input,out ChallengeCode code){code=default;return false;}
        public ChallengeOutcome Compare(int human,int rival)=>ChallengeOutcome.Tied;
        public string ShareText=>"";
        public string ResultLine(int human,int rival)=>"";
        public static string WhatsAppUrl(string text)=>"";
        internal static uint Payload(int version,int level,int style,int human,int rival,bool seeded,int number)=>0;
        internal static string FromPayload(uint payload)=>"";
        public bool Equals(ChallengeCode other)=>Level==other.Level&&Style==other.Style&&Human==other.Human&&Rival==other.Rival&&MatchNumber==other.MatchNumber;
        public override bool Equals(object obj)=>obj is ChallengeCode other&&Equals(other);
        public override int GetHashCode()=>((((int)Level*3+(int)Style)*32+Human)*32+Rival)*65536+MatchNumber;
        public override string ToString()=>Level+"/"+Style+" "+Human+"-"+Rival+" #"+MatchNumber;
    }
}
