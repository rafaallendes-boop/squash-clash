using System.Collections;
using NUnit.Framework;
using SquashClash.Runtime.Audio;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // Test hygiene (Z1, 14 dic): a fixture must leave the process as it found it. Each case here first failed against the leak it names.
    // The device fixture used to delete the player's hand, music, sound and menu keys at the end and force the sound on.
    public sealed class ZDeviceFixtureStateTests : ZDeviceFixture
    {
        [UnityTest] public IEnumerator Shutdown_PutsBack_TheHand_TheMusic_TheSound_AndTheMenuKeys()
        {
            var backup=ZPrefsBackup.Capture();bool hand=Handedness.Left,music=SquashClash.Runtime.Audio.MusicPlayer.MusicOn,sound=AudioScape.SoundOn;float volume=AudioListener.volume;
            try
            {
                Handedness.Left=true;SquashClash.Runtime.Audio.MusicPlayer.MusicOn=false;AudioScape.SoundOn=false;PlayerPrefs.SetInt(MatchSetup.Key,1);
                PlayerPrefs.SetString(ZPrefsBackup.ReviewProgressKey,"{\"completedMatches\":7}");
                yield return Boot(Phones[0],false);
                yield return Shutdown();
                Assert.That(PlayerPrefs.GetInt(Handedness.Key,-1),Is.EqualTo(1),"hand key");
                Assert.That(PlayerPrefs.GetInt("sc.music",-1),Is.EqualTo(0),"music key");
                Assert.That(PlayerPrefs.GetInt(AudioScape.SoundKey,-1),Is.EqualTo(0),"sound key");
                Assert.That(AudioScape.SoundOn,Is.False,"the sound the test had must not be forced on");
                Assert.That(AudioListener.volume,Is.EqualTo(0f),"listener volume follows the sound switch");
                Assert.That(PlayerPrefs.GetInt(MatchSetup.Key,-1),Is.EqualTo(1),"the Prepara el partido switch");
                Assert.That(PlayerPrefs.GetString(ZPrefsBackup.ReviewProgressKey,""),Does.Contain("\"completedMatches\":7"),"review progress");
            }
            finally
            {
                Handedness.Left=hand;SquashClash.Runtime.Audio.MusicPlayer.MusicOn=music;AudioScape.SoundOn=sound;AudioListener.volume=volume;backup.Restore();
            }
        }
    }
    // Pair ordered one after the other: the first stands for any test that plays a match and leaves the review progress written
    // (with SQUASH_DEV the editor build keeps it); the second must find the key as it was. The runner callback in PlayModeTestWorld
    // brackets every case, so the second passes only if that callback restores the key.
    public sealed class ZReviewProgressIsolationTests
    {
        private const string Sentinel="{\"completedMatches\":424242}";
        private static string original;private static bool hadOriginal;
        [Test,Order(1)] public void AnyTest_ThatWritesTheProgress_IsNotTrusted_ToCleanUp()
        {
            hadOriginal=PlayerPrefs.HasKey(ZPrefsBackup.ReviewProgressKey);original=PlayerPrefs.GetString(ZPrefsBackup.ReviewProgressKey,"");
            PlayerPrefs.SetString(ZPrefsBackup.ReviewProgressKey,Sentinel);
        }
        [Test,Order(2)] public void TheNextTest_FindsTheProgress_AsItWas()
        {
            try{Assert.That(PlayerPrefs.GetString(ZPrefsBackup.ReviewProgressKey,""),Is.Not.EqualTo(Sentinel),"the previous test's review progress leaked");}
            finally
            {
                if(PlayerPrefs.GetString(ZPrefsBackup.ReviewProgressKey,"")==Sentinel)
                {if(hadOriginal)PlayerPrefs.SetString(ZPrefsBackup.ReviewProgressKey,original);else PlayerPrefs.DeleteKey(ZPrefsBackup.ReviewProgressKey);}
            }
        }
    }
    public sealed class ZCameraAspectTests
    {
        [Test] public void Restore_ReturnsAnAutomaticAspect_ToAutomatic()
        {
            var go=new GameObject("aspect-fixture");var rt=new RenderTexture(100,200,16);
            try
            {
                var camera=go.AddComponent<UnityEngine.Camera>();camera.targetTexture=rt;
                var scope=ZCameraAspect.Override(camera,1206f/2622);
                Assert.That(camera.aspect,Is.EqualTo(1206f/2622).Within(1e-5f));
                scope.Restore();
                Assert.That(camera.aspect,Is.EqualTo(.5f).Within(1e-5f),"back to following the target");
                camera.targetTexture=null;rt.Release();rt=new RenderTexture(300,100,16);camera.targetTexture=rt;
                Assert.That(camera.aspect,Is.EqualTo(3f).Within(1e-5f),"still automatic after the target changes: no fixed override left behind");
            }
            finally{if(rt!=null){rt.Release();Object.Destroy(rt);}Object.Destroy(go);}
        }
        [Test] public void Restore_KeepsAFixedAspect_ThatWasAlreadyThere()
        {
            var go=new GameObject("aspect-fixture");
            try
            {
                var camera=go.AddComponent<UnityEngine.Camera>();camera.aspect=2.5f;
                var scope=ZCameraAspect.Override(camera,.4f);scope.Restore();
                Assert.That(camera.aspect,Is.EqualTo(2.5f).Within(1e-5f));
            }
            finally{Object.Destroy(go);}
        }
    }
}
