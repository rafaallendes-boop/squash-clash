namespace SquashClash.Core.Localization
{
    public enum LanguageChoice { Automatic, Spanish, English }
    public static class LanguageSettings
    {
        public const string Key="sc.language";
        public static readonly LanguageChoice[] Choices={LanguageChoice.Automatic,LanguageChoice.Spanish,LanguageChoice.English};
        public static LanguageChoice FromStored(int stored)=>LanguageChoice.Automatic;
        public static Language Resolve(LanguageChoice choice,string systemLanguage)=>Language.Spanish;
        public static Language AtBoot(int stored,string systemLanguage,bool editorOrBatch)=>Language.Spanish;
        public static Language OnChoose(LanguageChoice choice,string systemLanguage,bool editorOrBatch)=>Language.Spanish;
        public static string LabelKey(LanguageChoice choice)=>"";
    }
}
