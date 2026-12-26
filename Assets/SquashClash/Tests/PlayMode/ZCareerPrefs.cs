using System.Collections.Generic;
using System.Linq;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Titan;
using UnityEngine.UIElements;
using UnityEngine;
namespace SquashClash.Runtime.Tests
{
    // PlayerPrefs isolation for the Camino a Los Ángeles tests: every key a match, a stage or the menu can write (the ladder, personal records, the hints,
    // the rival counter, the reception-practice flag, level, tutorial, sound, music, hand) is saved with its existence and value, cleared to a known
    // empty state, and put back on Restore (keys that did not exist are deleted). Same idea as ZVolleyPracticeTests.
    // Why Restore is also called from a fixture [OneTimeTearDown] (Unity Test Framework 1.6.0, Library/PackageCache/com.unity.test-framework*/UnityEngine.TestRunner):
    // NUnitExtensions/Runner/TestCommandBuilder.cs wraps [SetUp]/[TearDown] (SetUpTearDownCommand) INSIDE [UnitySetUp]/[UnityTearDown]
    // (EnumerableSetUpTearDownCommand), so a sync [TearDown] runs before [UnityTearDown] and before the app shutdown rewrites the prefs: too early.
    // A try/finally around a nested `yield return Shutdown()` is not enough either: Attributes/EnumeratorHelper.cs keeps nested iterators on a stack, and when
    // one throws, Commands/BeforeAfterTestCommandBase.cs (the after-action loop) records the exception and moves on without disposing the parent iterator.
    // That loop does go on to the next after action and the fixture's [OneTimeTearDown] still runs, after the last UnityTearDown, so it is the safety net.
    // The backup is static and taken once while pending: a skipped Restore leaves the true original for the next test and for the safety net.
    public sealed class ZCareerPrefs
    {
        internal static void Seed(int won)
        {
            PlayerPrefs.DeleteKey(WorldTourStore.Key);
            var ladder = new CareerLadder();
            for (int i = 0; i < won; i++) ladder.Record(i, true);
            CareerProgress.Save(ladder);
        }

        // A player entering the Andes final with a bonus cup from a replay can travel
        // after winning it with the defensive objective (8 + 2 = 17 - 7 imported wins).
        internal static void SeedAndesFinal()
        {
            Seed(7);
            var tour = WorldTourStore.Load(WorldTourCatalog.Default);
            NUnit.Framework.Assert.That(tour.Record(0, new WorldFacts(true, perfects: 1)), NUnit.Framework.Is.EqualTo(2));
            NUnit.Framework.Assert.That(WorldTourStore.Save(tour), NUnit.Framework.Is.True);
            NUnit.Framework.Assert.That(tour.TourOpen(2), NUnit.Framework.Is.False);
        }

        internal static void SkipPoster(VisualElement root)
        {
            var poster = root.Q("career-presentation");
            using var tap = ClickEvent.GetPooled();
            tap.target = poster;
            poster.SendEvent(tap);
        }

        internal static string[] AllKeys=>Keys;
        private static readonly string[] Keys=new[]{WorldTourStore.Key,CareerProgress.Key,CourtChoice.Key,FirstRunFlow.ReceivingPracticeSeenKey,FirstRunFlow.RivalMatchesKey,FirstRunFlow.LevelKey,FirstRunFlow.TutorialSeenKey,"sc.firstRun.guidedRally",MatchSetup.Key,"sc.firstRun.sound","sc.music","sc.hand",TitanProfile.Key,TitanProfile.BrokenKey}
            .Concat(PersonalRecords.AllKeys()).Concat(FirstMatchHints.AllKeys()).Distinct().ToArray();
        private static Dictionary<string,(bool exists,string text,int whole,float number)> pending;
        public static void SaveAndClear()
        {
            if(pending==null)
            {
                pending=new Dictionary<string,(bool,string,int,float)>();
                foreach(var key in Keys)
                {
                    bool isFloat=key==PersonalRecords.FastestWinKey,isText=key==WorldTourStore.Key||key==CareerProgress.Key||key==CourtChoice.Key||key==TitanProfile.Key||key==TitanProfile.BrokenKey;
                    pending[key]=(PlayerPrefs.HasKey(key),isText?PlayerPrefs.GetString(key,""):"",isFloat||isText?0:PlayerPrefs.GetInt(key,0),isFloat?PlayerPrefs.GetFloat(key,0f):0f);
                }
            }
            foreach(var key in Keys)PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
        // Idempotent: nothing pending, nothing to do; after restoring the backup is forgotten.
        public static void Restore()
        {
            if(pending==null)return;
            foreach(var pair in pending)
            {
                string key=pair.Key;var value=pair.Value;
                if(!value.exists)PlayerPrefs.DeleteKey(key);
                else if(key==WorldTourStore.Key||key==CareerProgress.Key||key==CourtChoice.Key||key==TitanProfile.Key||key==TitanProfile.BrokenKey)PlayerPrefs.SetString(key,value.text);
                else if(key==PersonalRecords.FastestWinKey)PlayerPrefs.SetFloat(key,value.number);
                else PlayerPrefs.SetInt(key,value.whole);
            }
            pending=null;
            PlayerPrefs.Save();
        }
    }
}
