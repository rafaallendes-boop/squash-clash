using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
namespace SquashClash.Core.Tests.Localization
{
    // «Ajustes» (docs/reviews/2026-12-11-ajustes.md): the player's language choice and how it becomes the game's language.
    public sealed class LanguageSettingsTests
    {
        [TestCase(0,LanguageChoice.Automatic)][TestCase(1,LanguageChoice.Spanish)][TestCase(2,LanguageChoice.English)]
        [TestCase(-1,LanguageChoice.Automatic)][TestCase(3,LanguageChoice.Automatic)][TestCase(99,LanguageChoice.Automatic)]
        public void Stored_ReadsBack_AndAnythingElseIsAutomatic(int stored,LanguageChoice expected)=>Assert.That(LanguageSettings.FromStored(stored),Is.EqualTo(expected));
        [Test] public void Choices_AreAutomaticSpanishEnglish_InThatOrder()
        {
            Assert.That(LanguageSettings.Choices,Is.EqualTo(new[]{LanguageChoice.Automatic,LanguageChoice.Spanish,LanguageChoice.English}));
            foreach(var choice in LanguageSettings.Choices)Assert.That(LanguageSettings.FromStored((int)choice),Is.EqualTo(choice),"stored as its number");
        }
        [TestCase(LanguageChoice.Spanish,"English",Language.Spanish)]
        [TestCase(LanguageChoice.English,"Spanish",Language.English)]
        [TestCase(LanguageChoice.English,"Portuguese",Language.English)]
        [TestCase(LanguageChoice.Automatic,"English",Language.English)]
        [TestCase(LanguageChoice.Automatic,"Spanish",Language.Spanish)]
        [TestCase(LanguageChoice.Automatic,"French",Language.Spanish)]
        [TestCase(LanguageChoice.Automatic,"",Language.Spanish)]
        public void Resolve_AnExplicitChoiceWins_AutomaticFollowsTheIphone(LanguageChoice choice,string system,Language expected)
            =>Assert.That(LanguageSettings.Resolve(choice,system),Is.EqualTo(expected));
        // The Editor and batch (PlayMode, AutoQA) start in Spanish whatever is stored, as before the setting existed.
        [TestCase(2,"Spanish",false,Language.English)]
        [TestCase(0,"English",false,Language.English)]
        [TestCase(1,"English",false,Language.Spanish)]
        [TestCase(7,"English",false,Language.English)]
        [TestCase(2,"English",true,Language.Spanish)]
        [TestCase(0,"English",true,Language.Spanish)]
        public void AtBoot_TheStoredChoiceRules_ExceptInTheEditorAndBatch(int stored,string system,bool editorOrBatch,Language expected)
            =>Assert.That(LanguageSettings.AtBoot(stored,system,editorOrBatch),Is.EqualTo(expected));
        // A tap applies at once: an explicit choice anywhere (so a test can set it), Automático in the Editor or batch stays Spanish.
        [TestCase(LanguageChoice.English,"Spanish",true,Language.English)]
        [TestCase(LanguageChoice.Spanish,"English",true,Language.Spanish)]
        [TestCase(LanguageChoice.Automatic,"English",true,Language.Spanish)]
        [TestCase(LanguageChoice.Automatic,"English",false,Language.English)]
        [TestCase(LanguageChoice.English,"Spanish",false,Language.English)]
        public void OnChoose_AppliesAtOnce(LanguageChoice choice,string system,bool editorOrBatch,Language expected)
            =>Assert.That(LanguageSettings.OnChoose(choice,system,editorOrBatch),Is.EqualTo(expected));
        [Test] public void Labels_ReadInBothLanguages_AndNameEachLanguageInItsOwn()
        {
            var expected=new[]
            {
                (LanguageChoice.Automatic,"Automático (iPhone)","Automatic (iPhone)"),
                (LanguageChoice.Spanish,"Español","Español"),
                (LanguageChoice.English,"English","English"),
            };
            foreach(var (choice,spanish,english) in expected)
            {
                string key=LanguageSettings.LabelKey(choice);
                Assert.That(Loc.Get(key,Language.Spanish),Is.EqualTo(spanish),choice.ToString());
                Assert.That(Loc.Get(key,Language.English),Is.EqualTo(english),choice.ToString());
            }
            Assert.That(LanguageSettings.Choices.Select(LanguageSettings.LabelKey).Distinct().Count(),Is.EqualTo(3));
        }
        [Test] public void Key_IsTheGamesOwn()=>Assert.That(LanguageSettings.Key,Is.EqualTo("sc.language"));
        [Test] public void SettingsTexts_ReadInBothLanguages()
        {
            var expected=new[]
            {
                ("menu.settings","Ajustes","Settings"),
                ("settings.vibrationOn","Vibración: sí","Vibration: on"),
                ("settings.vibrationOff","Vibración: no","Vibration: off"),
                ("settings.language","Idioma","Language"),
            };
            foreach(var (key,spanish,english) in expected)
            {
                Assert.That(Loc.Get(key,Language.Spanish),Is.EqualTo(spanish),key);
                Assert.That(Loc.Get(key,Language.English),Is.EqualTo(english),key);
            }
            foreach(var key in new[]{"settings.switches","settings.language.note"})
            {
                Assert.That(Loc.Has(key,Language.Spanish),Is.True,key);Assert.That(Loc.Has(key,Language.English),Is.True,key);
            }
        }
    }
    // Changing the language in «Ajustes» relabels what is already on screen: a text that is exactly one table entry (no placeholders) is
    // swapped for the same entry in the other language. Texts built from a template are rebuilt by the screen that shows them.
    public sealed class LocTranslateTests
    {
        private static bool HasPlaceholder(string text)=>text.Contains("{");
        [TestCase("Jugar",Language.Spanish,Language.English,"Play")]
        [TestCase("Play",Language.English,Language.Spanish,"Jugar")]
        [TestCase("Volver",Language.Spanish,Language.English,"Back")]
        [TestCase("Sonido: no",Language.Spanish,Language.English,"Sound: off")]
        [TestCase("Automatic (iPhone)",Language.English,Language.Spanish,"Automático (iPhone)")]
        public void ATableText_IsSwapped(string text,Language from,Language to,string expected)
        {
            Assert.That(Loc.TryTranslate(text,from,to,out var translated),Is.True);
            Assert.That(translated,Is.EqualTo(expected));
        }
        [TestCase("Dificultad: Media")][TestCase("Dificultad: {0}")][TestCase("Práctica (dev)")][TestCase("v0.1.0")][TestCase("")][TestCase(null)]
        public void AnythingElse_IsLeftAlone(string text)
        {
            Assert.That(Loc.TryTranslate(text,Language.Spanish,Language.English,out var translated),Is.False);
            Assert.That(translated,Is.EqualTo(text));
        }
        [Test] public void SameLanguage_IsLeftAlone()
        {
            Assert.That(Loc.TryTranslate("Jugar",Language.Spanish,Language.Spanish,out var translated),Is.False);
            Assert.That(translated,Is.EqualTo("Jugar"));
        }
        // Every plain entry goes across and back, unless two entries share its text and disagree in the other language: then it is left alone.
        [Test] public void EveryPlainEntry_GoesAcrossAndBack_OrIsLeftAloneWhenAmbiguous()
        {
            int swapped=0;
            foreach(var (from,to) in new[]{(Language.Spanish,Language.English),(Language.English,Language.Spanish)})
                foreach(var key in Loc.Keys)
                {
                    string text=Loc.Get(key,from);if(HasPlaceholder(text))continue;
                    var targets=Loc.Keys.Where(k=>Loc.Get(k,from)==text).Select(k=>Loc.Get(k,to)).Distinct().ToArray();
                    bool ok=Loc.TryTranslate(text,from,to,out var translated);
                    if(targets.Length==1){Assert.That(ok,Is.True,key);Assert.That(translated,Is.EqualTo(Loc.Get(key,to)),key);swapped++;}
                    else{Assert.That(ok,Is.False,key+" is ambiguous");Assert.That(translated,Is.EqualTo(text),key);}
                }
            Assert.That(swapped,Is.GreaterThan(100));
        }
    }
}
