using System.Collections.Generic;
using System.Linq;
using SquashClash.Runtime.Menu;
using UnityEngine;
namespace SquashClash.Runtime.Tests
{
    // PlayerPrefs isolation for the Camino a Lima tests: every key a match, a stage or the menu can write (the ladder, personal records, the hints,
    // the rival counter, the reception-practice flag, level, tutorial, sound, music, hand) is saved with its existence and value, cleared to a known
    // empty state, and put back on Restore (keys that did not exist are deleted). Same idea as ZVolleyPracticeTests.
    public sealed class ZCareerPrefs
    {
        private static readonly string[] Keys=new[]{CareerProgress.Key,FirstRunFlow.ReceivingPracticeSeenKey,FirstRunFlow.RivalMatchesKey,FirstRunFlow.LevelKey,FirstRunFlow.TutorialSeenKey,"sc.firstRun.sound","sc.music","sc.hand"}
            .Concat(PersonalRecords.AllKeys()).Concat(FirstMatchHints.AllKeys()).Distinct().ToArray();
        private readonly Dictionary<string,(bool exists,string text,int whole,float number)> saved=new Dictionary<string,(bool,string,int,float)>();
        public static ZCareerPrefs SaveAndClear()
        {
            var guard=new ZCareerPrefs();
            foreach(var key in Keys)
            {
                bool has=PlayerPrefs.HasKey(key);
                // A key keeps one type: the ladder is text, the fastest win a float, the others ints.
                bool isFloat=key==PersonalRecords.FastestWinKey,isText=key==CareerProgress.Key;
                guard.saved[key]=(has,isText?PlayerPrefs.GetString(key,""):"",isFloat||isText?0:PlayerPrefs.GetInt(key,0),isFloat?PlayerPrefs.GetFloat(key,0f):0f);
                PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
            return guard;
        }
        public void Restore()
        {
            foreach(var pair in saved)
            {
                string key=pair.Key;var value=pair.Value;
                if(!value.exists)PlayerPrefs.DeleteKey(key);
                else if(key==CareerProgress.Key)PlayerPrefs.SetString(key,value.text);
                else if(key==PersonalRecords.FastestWinKey)PlayerPrefs.SetFloat(key,value.number);
                else PlayerPrefs.SetInt(key,value.whole);
            }
            PlayerPrefs.Save();
        }
    }
}
