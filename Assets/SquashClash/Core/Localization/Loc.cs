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
        // «Ajustes» (docs/reviews/2026-12-11-ajustes.md): when the player changes the language, what is already on screen is relabeled. A text
        // that is exactly one entry of the table (one without placeholders) in `from` becomes that entry in `to`. Anything else is left as it
        // is: a text built from a template, a text that is not in the table, and a text two entries share while they differ in `to`.
        public static bool TryTranslate(string text,Language from,Language to,out string translated)
        {
            translated=text;
            if(string.IsNullOrEmpty(text)||from==to)return false;
            var index=from==Language.English?englishToSpanish??(englishToSpanish=Index(Language.English,Language.Spanish))
                :spanishToEnglish??(spanishToEnglish=Index(Language.Spanish,Language.English));
            if(!index.TryGetValue(text,out var found)||found==null)return false;
            translated=found;return true;
        }
        private static Dictionary<string,string> spanishToEnglish,englishToSpanish;
        // Text in `from` -> the same entry in `to`; null where entries that share the text disagree in `to`.
        private static Dictionary<string,string> Index(Language from,Language to)
        {
            var index=new Dictionary<string,string>();
            foreach(var key in Keys)
            {
                string text=Get(key,from),other=Get(key,to);
                if(text.Contains("{"))continue;
                if(index.TryGetValue(text,out var seen)){if(seen!=other)index[text]=null;}
                else index.Add(text,other);
            }
            return index;
        }
    }
}
