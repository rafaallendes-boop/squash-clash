using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Audio;
using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // «Jugar sin escalas» (SP-53, spec docs/superpowers/specs/2026-12-07-jugar-sin-escalas.md, criteria C1–C13).
    // Jugar goes straight to the match with the saved level; the level is changed on a screen of its own. Since 14 Dec the entry to that screen
    // is in Ajustes (the level itself is chosen in «Prepara el partido», see ZMatchSetupTests), and its Volver goes back to Ajustes.
    // The screen and its controls are looked up by name (never by FirstRunScreen.Difficulty or OpenDifficulty at compile time)
    // so that, before the feature exists, these tests fail by assertion and not by a compile error.
    public sealed class ZPlayDirectTests : ZFirstRunFixture
    {
        [Serializable] private sealed class Line {public string kind,payload;}
        [Serializable] private sealed class Payload {public string action,screen,difficulty;}
        private static readonly string[] LevelNames={"easy","medium","hard"},LevelTexts={"Fácil","Media","Difícil"};
        [UnityTearDown] public IEnumerator Cleanup()=>Shutdown();
        private static void MarkTutorialSeen(){PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);}
        private string EntryText=>Find<Button>("settings-difficulty").text;
        private static string EntryTextOf(int level)=>"Dificultad: "+LevelTexts[level];
        private string ScreenName=>flow.Screen.ToString();
        // The flow's public entry points by name: a missing one is a failed assertion.
        private void CallFlow(string method)
        {
            var info=typeof(FirstRunFlow).GetMethod(method,BindingFlags.Public|BindingFlags.Instance,null,Type.EmptyTypes,null);
            Assert.That(info,Is.Not.Null,"FirstRunFlow."+method+"() is missing");info.Invoke(flow,null);
        }
        private void SetScreen(FirstRunScreen screen)
        {
            var setter=typeof(FirstRunFlow).GetProperty("Screen").GetSetMethod(true);setter.Invoke(flow,new object[]{screen});
        }
        private void OpenDifficultyScreen(){Click("menu-settings");Click("settings-difficulty");Refresh();}
        private void Choose(int level){Click("difficulty-level-"+LevelNames[level]);Refresh();}
        private void Back(){Click("difficulty-back");Click("settings-back");Refresh();}
        private IEnumerator BootAt(int? level)
        {
            yield return Boot(true,level);MarkTutorialSeen();
        }
        private IEnumerator Reboot(int? level)
        {
            yield return Shutdown();yield return BootAt(level);
        }
        // C1. One tap on Jugar, with no earlier tap on any level control, starts the match at the saved level.
        [UnityTest] public IEnumerator Play_StartsTheMatchAtTheSavedLevel_WithOneTap([Values(0,1,2)] int level)
        {
            yield return BootAt(level);
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));
            Click("menu-play");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None));
            Assert.That(rally.Match,Is.Not.Null,"Jugar starts a match");
            Assert.That(rally.Level,Is.EqualTo((AiLevel)level));
            Assert.That(app.Clock.Paused,Is.False);Assert.That(Shown(Find("menu-layer")),Is.False);
        }
        // C2. No saved level, or an invalid one: Medium.
        [UnityTest] public IEnumerator Play_WithoutAValidSavedLevel_StartsAtMedium()
        {
            bool booted=false;
            foreach(int? saved in new int?[]{null,-1,3,int.MinValue,int.MaxValue})
            {
                if(booted)yield return Shutdown();
                yield return BootAt(saved);booted=true;
                string context="saved level "+(saved.HasValue?saved.Value.ToString():"none");
                Assert.That(EntryText,Is.EqualTo("Dificultad: Media"),context);
                Click("menu-play");Refresh();yield return null;
                Assert.That(rally.Match,Is.Not.Null,context);Assert.That(rally.Level,Is.EqualTo(AiLevel.Medium),context);
            }
        }
        // A saved level that is never the one a case chooses, so the choice has to change something to pass.
        private static int OtherThan(int level)=>(level+1)%3;
        // C3. Open the screen, choose, come back, play.
        [UnityTest] public IEnumerator DifficultyScreen_ChooseComeBackAndPlay([Values(0,2,1)] int level)
        {
            int initial=OtherThan(level);
            yield return BootAt(initial);
            Assert.That(flow.Level,Is.EqualTo((AiLevel)initial),"starts at a level other than the one chosen");
            Assert.That(EntryText,Is.EqualTo(EntryTextOf(initial)));
            OpenDifficultyScreen();yield return null;
            Assert.That(ScreenName,Is.EqualTo("Difficulty"));
            Assert.That(Shown(Find("difficulty-layer")),Is.True);Assert.That(Shown(Find("menu-layer")),Is.False);
            Assert.That(app.Clock.Paused,Is.True,"nothing plays behind the screen");Assert.That(rally.Active,Is.False);
            Assert.That(Find<Button>("difficulty-level-"+LevelNames[initial]).ClassListContains("sc-level--selected"),Is.True,"the saved level is marked on opening");
            Choose(level);
            Assert.That(flow.Level,Is.EqualTo((AiLevel)level));
            Assert.That(PlayerPrefs.GetInt("sc.firstRun.level",-1),Is.EqualTo(level),"the choice is saved");
            for(int i=0;i<3;i++)
                Assert.That(Find<Button>("difficulty-level-"+LevelNames[i]).ClassListContains("sc-level--selected"),Is.EqualTo(i==level),LevelNames[i]);
            Assert.That(ScreenName,Is.EqualTo("Difficulty"),"the screen stays open until Volver (P5)");
            Back();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));Assert.That(Shown(Find("menu-layer")),Is.True);
            Assert.That(EntryText,Is.EqualTo(EntryTextOf(level)));
            Click("menu-play");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None));
            Assert.That(rally.Match,Is.Not.Null,"Jugar starts a match");
            Assert.That(rally.Level,Is.EqualTo((AiLevel)level),"the match runs at the chosen level, not the one the app started with");
        }
        [UnityTest] public IEnumerator DifficultyScreen_SaysWhatItIs_AndOffersTheThreeLevels()
        {
            yield return BootAt(null);
            Assert.That(EntryText,Is.EqualTo("Dificultad: Media"));
            OpenDifficultyScreen();yield return null;
            Assert.That(Find<Label>("difficulty-title").text,Is.EqualTo("Dificultad"));
            Assert.That(Find<Label>("difficulty-lead").text,Is.EqualTo("Elige el nivel del rival."));
            Assert.That(Find("difficulty-levels").ClassListContains("sc-level-row"),Is.True);
            for(int i=0;i<3;i++)Assert.That(Find<Button>("difficulty-level-"+LevelNames[i]).text,Is.EqualTo(LevelTexts[i]));
            Assert.That(Find<Button>("difficulty-back").text,Is.EqualTo("Volver"));
            Assert.That(Find<Button>("difficulty-back").ClassListContains("sc-button--primary"),Is.True);
            Assert.That(Find<Button>("difficulty-level-medium").ClassListContains("sc-level--selected"),Is.True,"the saved level is marked on opening");
        }
        // C4. Write, and restore with the value re-injected (it does not prove survival of a real app close; that is the iPhone step).
        [UnityTest] public IEnumerator Level_IsWrittenOnTheScreen_AndRestoredWithTheInjectedValue([Values(0,1,2)] int level)
        {
            int initial=OtherThan(level);
            yield return BootAt(initial);
            Assert.That(PlayerPrefs.GetInt("sc.firstRun.level",-1),Is.EqualTo(initial),"starts at a saved level other than the one chosen");
            OpenDifficultyScreen();Choose(level);
            int written=PlayerPrefs.GetInt("sc.firstRun.level",-1);
            Assert.That(written,Is.EqualTo(level),"written before Shutdown");
            Back();
            yield return Reboot(written);
            Assert.That(flow.Level,Is.EqualTo((AiLevel)level));
            Assert.That(EntryText,Is.EqualTo(EntryTextOf(level)));
            OpenDifficultyScreen();
            for(int i=0;i<3;i++)
                Assert.That(Find<Button>("difficulty-level-"+LevelNames[i]).ClassListContains("sc-level--selected"),Is.EqualTo(i==level),LevelNames[i]);
            Back();Click("menu-play");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None));
            Assert.That(rally.Match,Is.Not.Null,"Jugar starts a match");
            Assert.That(rally.Level,Is.EqualTo((AiLevel)level),"the match runs at the restored level");
        }
        // C5. The menu no longer asks for a level.
        [UnityTest] public IEnumerator Menu_NoLongerAsksForALevel_AndHasNoDifficultyEntry()
        {
            yield return BootAt(null);
            Assert.That(root.Q("menu-levels"),Is.Null,"menu-levels is gone");
            foreach(var name in LevelNames)Assert.That(root.Q("menu-level-"+name),Is.Null,"menu-level-"+name+" is gone");
            var shown=ShownUnder("menu-layer");
            Assert.That(shown.OfType<Label>().Any(l=>l.text=="Nivel del rival"),Is.False,"no «Nivel del rival» label");
            Assert.That(shown.OfType<Button>().Any(b=>LevelTexts.Contains(b.text)),Is.False,"no Fácil / Media / Difícil button in the menu");
            Assert.That(root.Q("menu-difficulty"),Is.Null,"the «Dificultad: …» button left the menu (14 Dec): it is in Ajustes and in «Prepara el partido»");
        }
        // C7. The tutorial gate is untouched.
        [UnityTest] public IEnumerator Tutorial_StillGuardsTheFirstJugar_AndThenStartsAtTheSavedLevel()
        {
            yield return Boot(true,2);
            Assert.That(PlayerPrefs.GetInt("sc.firstRun.tutorialSeen",0),Is.EqualTo(0));
            Click("menu-play");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Tutorial));
            int guard=0;while(Find<Button>("tutorial-next").text!="¡A jugar!"&&guard++<10)Click("tutorial-next");
            Assert.That(Find<Button>("tutorial-next").text,Is.EqualTo("¡A jugar!"));
            Click("tutorial-next");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None));Assert.That(rally.Match,Is.Not.Null);
            Assert.That(rally.Level,Is.EqualTo(AiLevel.Hard));
        }
        // The difficulty layer hangs from the root: its own inline display and what is drawn must both say hidden.
        private IEnumerator AssertDifficultyLayerHidden(string context)
        {
            Refresh();yield return null;
            var layer=Find("difficulty-layer");
            Assert.That(layer.style.display.value,Is.EqualTo(DisplayStyle.None),"difficulty-layer display, "+context);
            Assert.That(Shown(layer),Is.False,"difficulty-layer shown, "+context);
        }
        // C8. Only from Ajustes (it was the menu until 14 Dec).
        [UnityTest] public IEnumerator OpenDifficulty_DoesNothing_OutsideAjustes()
        {
            yield return BootAt(2);
            foreach(FirstRunScreen screen in Enum.GetValues(typeof(FirstRunScreen)))
            {
                if(screen==FirstRunScreen.Settings)continue;
                SetScreen(screen);CallFlow("OpenDifficulty");
                Assert.That(flow.Screen,Is.EqualTo(screen),"OpenDifficulty from "+screen+" does nothing");
            }
            SetScreen(FirstRunScreen.Menu);
            CallFlow("CloseDifficulty");Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu),"CloseDifficulty from the menu does nothing");
            SetScreen(FirstRunScreen.Settings);CallFlow("CloseDifficulty");Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Settings),"CloseDifficulty from Ajustes does nothing");SetScreen(FirstRunScreen.Menu);
            yield return AssertDifficultyLayerHidden("on the menu");
            OpenDifficultyScreen();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Difficulty));Assert.That(Shown(Find("difficulty-layer")),Is.True,"the layer is visible while the screen is open");
            Click("difficulty-back");yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Settings),"Volver goes back to Ajustes, where it was opened");
            yield return AssertDifficultyLayerHidden("after Volver");
            Click("settings-back");yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));
            Click("menu-play");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None));Assert.That(rally.Level,Is.EqualTo(AiLevel.Hard));
            CallFlow("OpenDifficulty");Refresh();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None),"not during a match");Assert.That(rally.Level,Is.EqualTo(AiLevel.Hard),"the match keeps its level");
            yield return AssertDifficultyLayerHidden("during a match");
            Click("rally-pause");Refresh();yield return null;
            Assert.That(flow.PauseVisible,Is.True);
            CallFlow("OpenDifficulty");Refresh();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None),"not from the pause card");Assert.That(rally.Level,Is.EqualTo(AiLevel.Hard));
            Assert.That(flow.PauseVisible,Is.True,"the pause card stays up");
            yield return AssertDifficultyLayerHidden("in the pause card");
            var pause=Find("pause-layer");
            Assert.That(pause.Query<VisualElement>().ToList().Any(e=>e.name!=null&&e.name.StartsWith("difficulty-")),Is.False,"the pause card has no level control");
            Assert.That(pause.Query<Button>().ToList().Any(b=>LevelTexts.Contains(b.text)),Is.False,"the pause card has no Fácil / Media / Difícil button");
        }
        // C10. The screen writes into the existing «menu» line, with no new line class.
        // Every line a tap adds is compared whole and in order: kind, screen and action (screen and action are null for kinds that carry neither).
        private List<(string kind,string screen,string action)> Lines()=>
            File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<Line>).Select(r=>
            {
                var p=string.IsNullOrEmpty(r.payload)?null:JsonUtility.FromJson<Payload>(r.payload);
                return (r.kind,p?.screen,p?.action);
            }).ToList();
        private HashSet<string> Kinds()=>new HashSet<string>(File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<Line>).Select(r=>r.kind));
        [UnityTest] public IEnumerator Metrics_AreTheTableOfTheSpec_WithNoNewLineClass()
        {
            yield return BootAt(null);
            var kindsBefore=Kinds();int n=Lines().Count;
            Click("menu-settings");Refresh();n=Lines().Count;
            Click("settings-difficulty");Refresh();
            Assert.That(Lines().Skip(n).ToArray(),Is.EqualTo(new[]{("menu","settings","settings-difficulty"),("menu","difficulty","open")}),"entering");
            n=Lines().Count;
            Click("difficulty-level-hard");Refresh();
            Assert.That(Lines().Skip(n).ToArray(),Is.EqualTo(new[]{("menu","difficulty","difficulty-level-hard")}),"choosing writes only the tap");
            n=Lines().Count;
            Click("difficulty-back");Refresh();
            Assert.That(Lines().Skip(n).ToArray(),Is.EqualTo(new[]{("menu","difficulty","difficulty-back"),("menu","settings","open")}),"leaving");
            Click("settings-back");Refresh();
            Click("menu-play");Refresh();yield return null;
            var kindsAfter=Kinds();kindsAfter.ExceptWith(kindsBefore);
            Assert.That(kindsAfter.Except(new[]{"match-start","rally-point","pause","match-end"}).ToArray(),Is.Empty,"no line class beyond the ones a match already writes");
            var start=File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<Line>).Last(r=>r.kind=="match-start");
            Assert.That(JsonUtility.FromJson<Payload>(start.payload).difficulty,Is.EqualTo("Hard"),"match-start carries the chosen level");
        }
        // C11. No garbage per frame while the screen is open.
        [UnityTest] public IEnumerator Refresh_AllocatesNothing_WhileTheDifficultyScreenIsOpen()
        {
            yield return BootAt(null);
            OpenDifficultyScreen();yield return null;
            Assert.That(ScreenName,Is.EqualTo("Difficulty"));
            for(int i=0;i<10;i++)flow.Refresh();
            long before=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<2000;i++)flow.Refresh();
            Assert.That(GC.GetAllocatedBytesForCurrentThread()-before,Is.EqualTo(0),"bytes for 2000 refreshes with the difficulty screen open");
        }
        // C13. The new buttons click like the menu's.
        [UnityTest] public IEnumerator NewButtons_Click_ExactlyOnce()
        {
            yield return BootAt(null);
            int clicks=scape.Requests(ScapeSound.UiClick);
            Click("menu-settings");Refresh();
            Assert.That(scape.Requests(ScapeSound.UiClick),Is.EqualTo(clicks+1),"menu-settings");clicks++;
            // Ajustes' own buttons are outside AudioScape.ClickPrefixes (as before this change): the entry makes no sound, the difficulty screen's do.
            Click("settings-difficulty");Refresh();
            foreach(var name in LevelNames.Select(n=>"difficulty-level-"+n).Append("difficulty-back"))
            {
                Click(name);Refresh();
                Assert.That(scape.Requests(ScapeSound.UiClick),Is.EqualTo(clicks+1),name);clicks++;
            }
            yield return null;
        }
    }
    // C9: the entry and the screen fit, read and respond to a finger on the four phones, with the developer tools on and off.
    public sealed class ZPlayDirectLayoutTests : ZDeviceFixture
    {
        private static readonly bool[] Profiles={false,true};
        private static readonly string[] LevelNames={"easy","medium","hard"};
        [UnityTearDown] public IEnumerator Cleanup(){yield return Shutdown();PlayerPrefs.DeleteKey("sc.firstRun.level");}
        private IEnumerator Settle(){Refresh();yield return null;Refresh();yield return null;Refresh();yield return null;}
        private static string Context(PhoneScreen phone,bool dev)=>phone+(dev?" dev":" prod");
        [UnityTest] public IEnumerator EntryAndScreen_FitReadAndRespondToAFinger([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            PlayerPrefs.DeleteKey("sc.firstRun.level");
            yield return Boot(screen,true);
            foreach(bool dev in Profiles)
            {
                app.DevTools=dev;yield return Settle();
                string context=Context(screen,dev);
                AssertFits("menu-layer",context);
                Assert.That(root.Q("menu-difficulty"),Is.Null,context+" the menu has no difficulty entry");
                Click("menu-settings");yield return Settle();
                AssertFits("settings-layer",context);
                var entry=Find<Button>("settings-difficulty");
                // The entry in Ajustes keeps one line with the longest text, whatever level it names.
                foreach(var level in new[]{AiLevel.Easy,AiLevel.Medium,AiLevel.Hard})
                {
                    flow.SelectLevel(level);yield return Settle();
                    string named=context+" "+entry.text;
                    var need=entry.MeasureTextSize(entry.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
                    Assert.That(need.x,Is.LessThanOrEqualTo(entry.contentRect.width+1.5f),named+" fits on one line");
                    Assert.That(entry.worldBound.height,Is.GreaterThanOrEqualTo(44),named+" height");
                    AssertReadable(entry,named);
                }
                Assert.That(entry.text,Is.EqualTo("Dificultad: Difícil"),context+" the longest text");
                Click("settings-difficulty");yield return Settle();
                AssertFits("difficulty-layer",context);
                var layer=Find("difficulty-layer");
                foreach(var button in layer.Query<Button>().ToList().Where(Shown))
                {
                    Assert.That(button.worldBound.width,Is.GreaterThanOrEqualTo(44),context+" "+button.name+" width");
                    Assert.That(button.worldBound.height,Is.GreaterThanOrEqualTo(44),context+" "+button.name+" height");
                }
                foreach(var name in LevelNames.Select(n=>"difficulty-level-"+n).Append("difficulty-back"))Assert.That(Shown(Find(name)),Is.True,context+" "+name);
                foreach(var text in layer.Query<TextElement>().ToList().Where(Shown))AssertReadable(text,context);
                Click("difficulty-back");yield return Settle();
                Assert.That(Shown(Find("settings-layer")),Is.True,context+" Volver is back in Ajustes");
                Click("settings-back");yield return Settle();
            }
        }
        // The same contrast rule and background compositing as ZShotDrillMenuLayoutTests.AssertReadable (4.5:1, or 3:1 for large type).
        private static void AssertReadable(TextElement element,string context)
        {
            if(string.IsNullOrEmpty(element.text)||!element.enabledInHierarchy)return;
            var layers=new List<Color>();
            for(var parent=(VisualElement)element;parent!=null;parent=parent.parent)
            {
                var color=parent.resolvedStyle.backgroundColor;if(color.a<=0)continue;
                layers.Add(color);if(color.a>=.85f)break;
            }
            var back=Color.black;int bottom=layers.Count-1;
            if(bottom>=0&&layers[bottom].a>=.85f){back=layers[bottom];bottom--;}
            for(int i=bottom;i>=0;i--)back=Over(layers[i],back);
            float foreground=Luminance(Over(element.resolvedStyle.color,back)),background=Luminance(back);
            float ratio=(Mathf.Max(foreground,background)+.05f)/(Mathf.Min(foreground,background)+.05f);
            var font=element.resolvedStyle.unityFontDefinition;
            string fontName=font.font!=null?font.font.name:font.fontAsset!=null?font.fontAsset.name:"";
            bool regular=fontName.EndsWith("Regular")||fontName.EndsWith("Regular SDF");
            bool large=element.resolvedStyle.fontSize>=24||(element.resolvedStyle.fontSize>=18.6f&&!regular);
            Assert.That(ratio,Is.GreaterThanOrEqualTo(large?3f:4.5f),context+" "+element.name);
        }
        private static Color Over(Color top,Color under)=>new Color(Mathf.Lerp(under.r,top.r,top.a),Mathf.Lerp(under.g,top.g,top.a),Mathf.Lerp(under.b,top.b,top.a),1);
        private static float Luminance(Color c)=>.2126f*Channel(c.r)+.7152f*Channel(c.g)+.0722f*Channel(c.b);
        private static float Channel(float c)=>c<=.04045f?c/12.92f:Mathf.Pow((c+.055f)/1.055f,2.4f);
    }
}
