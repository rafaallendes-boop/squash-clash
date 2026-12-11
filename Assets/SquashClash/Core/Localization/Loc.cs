using System.Collections.Generic;
namespace SquashClash.Core.Localization
{
    public enum Language { Spanish, English }
    // The game's two languages (spec 2026-12-11-ingles): one table of player-facing texts, Spanish by default. Pure strings: the app sets
    // Current once at boot from the device language and every screen asks Get, Format or Count. A key missing in English falls back to
    // the Spanish text, and a key missing everywhere returns itself, so a gap shows up on screen instead of throwing.
    public static class Loc
    {
        public static Language Current {get;set;}=Language.Spanish;
        // The device's language, as Unity names it (Application.systemLanguage): English only for "English", Spanish for anything else.
        public static Language FromSystem(string systemLanguage)=>systemLanguage=="English"?Language.English:Language.Spanish;
        public static IEnumerable<string> Keys=>LocStrings.Spanish.Keys;
        public static bool Has(string key)=>LocStrings.Spanish.ContainsKey(key);
        public static bool Has(string key,Language language)=>(language==Language.English?LocStrings.English:LocStrings.Spanish).ContainsKey(key);
        public static string Get(string key)=>Get(key,Current);
        public static string Get(string key,Language language)
        {
            if(language==Language.English&&LocStrings.English.TryGetValue(key,out var english))return english;
            return LocStrings.Spanish.TryGetValue(key,out var spanish)?spanish:key;
        }
        public static string Format(string key,params object[] args)=>string.Format(System.Globalization.CultureInfo.InvariantCulture,Get(key),args);
        // key.one for exactly one, key.other for any other count; both take the count as {0}.
        public static string Count(string key,int count)=>Format(key+(count==1?".one":".other"),count);
        public static bool TryTranslate(string text,Language from,Language to,out string translated){translated=text;return false;}
    }
}
