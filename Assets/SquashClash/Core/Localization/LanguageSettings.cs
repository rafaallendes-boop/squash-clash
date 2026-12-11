namespace SquashClash.Core.Localization
{
    public enum LanguageChoice { Automatic, Spanish, English }
    // «Ajustes» (docs/reviews/2026-12-11-ajustes.md): the language the player picks. Automático follows the iPhone (Loc.FromSystem), as the game
    // did before the setting existed; Español and English win over the iPhone. Stored as its number under Key; anything else reads as Automático.
    public static class LanguageSettings
    {
        public const string Key="sc.language";
        public static readonly LanguageChoice[] Choices={LanguageChoice.Automatic,LanguageChoice.Spanish,LanguageChoice.English};
        public static LanguageChoice FromStored(int stored)=>stored>=(int)LanguageChoice.Automatic&&stored<=(int)LanguageChoice.English?(LanguageChoice)stored:LanguageChoice.Automatic;
        public static Language Resolve(LanguageChoice choice,string systemLanguage)=>choice==LanguageChoice.Spanish?Language.Spanish
            :choice==LanguageChoice.English?Language.English:Loc.FromSystem(systemLanguage);
        // At launch. The Editor and batch (PlayMode, AutoQA) stay in Spanish whatever is stored, so a choice made while testing by hand never
        // reaches a test run.
        public static Language AtBoot(int stored,string systemLanguage,bool editorOrBatch)=>editorOrBatch?Language.Spanish:Resolve(FromStored(stored),systemLanguage);
        // On a tap in «Ajustes», applied at once. An explicit choice applies anywhere (a test can set it); Automático in the Editor or batch is
        // Spanish, as at launch.
        public static Language OnChoose(LanguageChoice choice,string systemLanguage,bool editorOrBatch)
            =>choice==LanguageChoice.Automatic&&editorOrBatch?Language.Spanish:Resolve(choice,systemLanguage);
        public static string LabelKey(LanguageChoice choice)=>choice==LanguageChoice.Spanish?"settings.language.spanish"
            :choice==LanguageChoice.English?"settings.language.english":"settings.language.auto";
    }
}
