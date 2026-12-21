using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Capture
{
    // SP-98 (spec 2026-12-21-assisted-shot-default-pause-tutorial.md): the pause card with its «Golpe asistido» switch, on and off, in
    // Spanish and English, and the guided tutorial's first step with the guide's dots (assist on) and without them (assist off), on the SE
    // and a Pro. Run: scripts/capture.sh <set> <dir> ZDeviceCapture.AssistPauseScreens
    public sealed partial class ZDeviceCapture
    {
        [UnityTest] public IEnumerator AssistPauseScreens()
        {
            Application.targetFrameRate=60;
            string set=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET");if(string.IsNullOrEmpty(set))set="assist-pause";
            string dir=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR");
            if(string.IsNullOrEmpty(dir))dir=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Logs","capture");
            directory=Path.Combine(dir,set);Directory.CreateDirectory(directory);
            const string guidedKey="sc.firstRun.guidedRally",seenKey="sc.firstRun.tutorialSeen";
            int? assist=PlayerPrefs.HasKey(AssistKey)?PlayerPrefs.GetInt(AssistKey):(int?)null;
            int? guided=PlayerPrefs.HasKey(guidedKey)?PlayerPrefs.GetInt(guidedKey):(int?)null;
            int? seen=PlayerPrefs.HasKey(seenKey)?PlayerPrefs.GetInt(seenKey):(int?)null;
            int? language=PlayerPrefs.HasKey(LanguageSettings.Key)?PlayerPrefs.GetInt(LanguageSettings.Key):(int?)null;
            var previousLanguage=Loc.Current;
            try
            {
                foreach(var each in AssistPhones)
                {
                    if(each.Name.StartsWith("promax",StringComparison.Ordinal))continue;
                    phone=each;index=0;
                    foreach(var english in new[]{false,true})
                    foreach(var on in new[]{true,false})
                    {
                        PlayerPrefs.SetInt(seenKey,1);PlayerPrefs.SetInt(guidedKey,2);PlayerPrefs.SetInt(AssistKey,on?1:0);
                        yield return Boot();
                        Click("menu-settings");Click(english?"settings-language-english":"settings-language-spanish");Click("settings-back");
                        yield return null;
                        rally.SetNewServe(false);rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
                        Click("menu-play");for(int i=0;i<4;i++)yield return null;
                        Click("rally-pause");for(int i=0;i<4;i++)yield return null;
                        yield return Shoot("pause-"+(english?"en":"es")+"-"+(on?"on":"off"));
                        yield return Shutdown();
                    }
                    foreach(var on in new[]{true,false})
                    {
                        PlayerPrefs.SetInt(seenKey,1);PlayerPrefs.SetInt(guidedKey,0);PlayerPrefs.SetInt(AssistKey,on?1:0);
                        yield return Boot();
                        Click("menu-settings");Click("settings-language-spanish");Click("settings-back");
                        yield return null;
                        Click("menu-play");
                        var guide=app.GetComponent<GuidedTutorial>();
                        for(int i=0;i<900&&(guide==null||guide.Step!=GuidedStep.Aim);i++){yield return null;guide=app.GetComponent<GuidedTutorial>();}
                        for(int i=0;i<4;i++)yield return null;
                        yield return Shoot("tutorial-"+(guide!=null&&guide.Step==GuidedStep.Aim?"aim":"step-"+guide?.Step)+"-"+(on?"on":"off"));
                        yield return Shutdown();
                    }
                }
            }
            finally
            {
                if(assist.HasValue)PlayerPrefs.SetInt(AssistKey,assist.Value);else PlayerPrefs.DeleteKey(AssistKey);
                if(guided.HasValue)PlayerPrefs.SetInt(guidedKey,guided.Value);else PlayerPrefs.DeleteKey(guidedKey);
                if(seen.HasValue)PlayerPrefs.SetInt(seenKey,seen.Value);else PlayerPrefs.DeleteKey(seenKey);
                if(language.HasValue)PlayerPrefs.SetInt(LanguageSettings.Key,language.Value);else PlayerPrefs.DeleteKey(LanguageSettings.Key);
                Loc.Current=previousLanguage;
                PlayerPrefs.Save();
            }
            Debug.Log("[SquashClash] assist pause capture set="+set+" files="+written.Count+" dir="+directory);
        }
    }
}
