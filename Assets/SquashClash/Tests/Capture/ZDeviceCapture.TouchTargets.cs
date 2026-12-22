using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Capture
{
    // RAL-211 (spec 2026-12-22-touch-targets-44pt.md): the screens with the shortest controls on the iPhone SE, each one twice: as the player sees
    // it, and with the zone that panel.Pick gives each button drawn on top (green from 44 pt on both sides, red below).
    // Run: scripts/capture.sh <set> <dir> ZDeviceCapture.TouchTargetScreens
    public sealed partial class ZDeviceCapture
    {
        private static bool Belongs(Button button,VisualElement picked){for(var e=picked;e!=null;e=e.parent)if(e==button)return true;return false;}
        private int ZoneRun(Button button,Vector2 from,Vector2 step,float unit)
        {
            int n=0;while(n<phone.Height&&Belongs(button,root.panel.Pick(from+step*((n+1)*unit))))n++;return n;
        }
        private IEnumerator ShootZones(string name)
        {
            foreach(var id in new[]{"dev-toggle","dev-panel","shot-overlay"}){var e=root.Q(id);if(e!=null)e.style.display=DisplayStyle.None;}
            root.Q("dev-bar")?.RemoveFromHierarchy();
            yield return null;yield return null;
            yield return Shoot(name);
            float unit=root.worldBound.height/phone.Height;var marks=new List<VisualElement>();
            foreach(var button in root.Query<Button>().ToList())
            {
                if(button.panel==null||button.resolvedStyle.visibility!=Visibility.Visible||button.worldBound.width<1||button.worldBound.height<1)continue;
                var p=button.worldBound.center-root.worldBound.min;
                var centre=root.worldBound.min+new Vector2(Mathf.Floor(p.x/unit)+.5f,Mathf.Floor(p.y/unit)+.5f)*unit;
                if(!Belongs(button,root.panel.Pick(centre)))continue;
                int l=ZoneRun(button,centre,Vector2.left,unit),r=ZoneRun(button,centre,Vector2.right,unit);
                int t=ZoneRun(button,centre,Vector2.down,unit),b=ZoneRun(button,centre,Vector2.up,unit);
                var color=l+r+1>=88&&t+b+1>=88?new Color(.2f,1f,.45f):new Color(1f,.2f,.25f);
                var mark=new VisualElement{pickingMode=PickingMode.Ignore};var s=mark.style;s.position=Position.Absolute;
                s.left=centre.x-root.worldBound.xMin-(l+.5f)*unit;s.top=centre.y-root.worldBound.yMin-(t+.5f)*unit;s.width=(l+r+1)*unit;s.height=(t+b+1)*unit;
                s.borderLeftWidth=s.borderRightWidth=s.borderTopWidth=s.borderBottomWidth=1f;
                s.borderLeftColor=s.borderRightColor=s.borderTopColor=s.borderBottomColor=color;color.a=.18f;s.backgroundColor=color;
                marks.Add(mark);
            }
            foreach(var mark in marks)root.Add(mark);
            yield return Shoot(name+"-zones");
            foreach(var mark in marks)mark.RemoveFromHierarchy();
        }
        [UnityTest] public IEnumerator TouchTargetScreens()
        {
            Application.targetFrameRate=60;
            string set=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET");if(string.IsNullOrEmpty(set))set="touch-targets";
            string dir=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR");
            if(string.IsNullOrEmpty(dir))dir=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Logs","capture");
            directory=Path.Combine(dir,set);Directory.CreateDirectory(directory);
            const string guidedKey="sc.firstRun.guidedRally",seenKey="sc.firstRun.tutorialSeen";
            int? guided=PlayerPrefs.HasKey(guidedKey)?PlayerPrefs.GetInt(guidedKey):(int?)null;
            int? seen=PlayerPrefs.HasKey(seenKey)?PlayerPrefs.GetInt(seenKey):(int?)null;
            int? language=PlayerPrefs.HasKey(LanguageSettings.Key)?PlayerPrefs.GetInt(LanguageSettings.Key):(int?)null;
            var previousLanguage=Loc.Current;
            try
            {
                phone=Phones[0];index=0;
                PlayerPrefs.SetInt(seenKey,1);PlayerPrefs.SetInt(guidedKey,2);
                yield return Boot();
                Click("menu-settings");Click("settings-language-spanish");Click("settings-back");yield return null;
                yield return ShootZones("menu");
                Click("menu-career");yield return ShootZones("career");Click("career-back");
                Click("menu-drill");yield return ShootZones("drills");Click("drills-back");
                Click("menu-player");yield return ShootZones("player");Click("picker-back");
                Click("menu-settings");yield return ShootZones("settings");Click("settings-back");
                PlayerPrefs.DeleteKey(MatchSetup.Key);Click("menu-play");yield return ShootZones("match-setup");Click("match-setup-back");
                PlayerPrefs.SetInt(MatchSetup.Key,0);
                rally.SetNewServe(false);rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
                Click("menu-play");
                for(int i=0;i<(int)(300/StepReal)&&rally.Phase!=RallyPhase.HumanReception;i++)Step(1);
                yield return ShootZones("match");
                Click("rally-pause");yield return ShootZones("pause");Click("pause-continue");yield return null;
                for(int i=0;i<(int)(1500/StepReal)&&rally.Phase!=RallyPhase.MatchOver;i++)Step(1);
                Assert.That(rally.Phase,Is.EqualTo(RallyPhase.MatchOver),"the demo match must finish");
                for(int i=0;i<24;i++)yield return null;
                yield return ShootZones("result");
                yield return Shutdown();
                PlayerPrefs.SetInt(guidedKey,0);
                yield return Boot();
                Click("menu-settings");Click("settings-language-spanish");Click("settings-back");yield return null;
                Click("menu-play");for(int i=0;i<30;i++)yield return null;
                yield return ShootZones("guided");
                yield return Shutdown();
            }
            finally
            {
                if(guided.HasValue)PlayerPrefs.SetInt(guidedKey,guided.Value);else PlayerPrefs.DeleteKey(guidedKey);
                if(seen.HasValue)PlayerPrefs.SetInt(seenKey,seen.Value);else PlayerPrefs.DeleteKey(seenKey);
                if(language.HasValue)PlayerPrefs.SetInt(LanguageSettings.Key,language.Value);else PlayerPrefs.DeleteKey(LanguageSettings.Key);
                Loc.Current=previousLanguage;PlayerPrefs.Save();
            }
            Debug.Log("[SquashClash] touch target capture set="+set+" files="+written.Count+" dir="+directory);
        }
    }
}
