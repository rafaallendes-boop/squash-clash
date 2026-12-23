using System.Collections;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Capture
{
    // Santi Tongoy's gestures (spec 2026-12-22-jefes-personalidad, §3): his stance in the «VS», pointing at the T before your serve, a point
    // won and the match won, at 375x667 and 402x874.
    // Run: scripts/capture.sh <set> <dir> ZDeviceCapture.BossGestureShots
    public sealed partial class ZDeviceCapture
    {
#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator BossGestureShots()
        {
            Application.targetFrameRate = 60;
            PersonaDirectory(); written.Clear();
            var restore = PersonaPreferences();
            bool introWas = MatchIntroView.On, celebrationWas = MatchCelebrationPose.On;
            MatchCelebrationPose.On = true;
            SceneManager.sceneLoaded += SelectCareerLanguage;
            try
            {
                foreach (var each in PersonaPhones)
                {
                    phone = each; careerLanguage = Language.Spanish; index = 0;
                    MatchIntroView.On = true;
                    PlayerPrefs.SetString(CareerProgress.Key, "4:1110000000000000");
                    yield return Boot();
                    flow.enabled = false;
                    Click("menu-career"); flow.Refresh(); yield return Frames(5);
                    Click("career-stage-4"); flow.Refresh(); yield return null;
                    for (int i = 0; i < 240 && flow.Screen == FirstRunScreen.CareerPoster; i++) flow.TickCareerPoster(IntroFrame);
                    Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro));
                    yield return null; yield return null;
                    float time = 0;
                    IntroTo(ref time, .67f); yield return null; yield return Shoot("vs-toque");
                    IntroTo(ref time, 1.40f); yield return null; yield return Shoot("vs");
                    yield return Shutdown();
                    MatchIntroView.On = false;

                    yield return PersonaStage(4);
                    var gesture = app.GetComponent<BossGesturePose>();
                    yield return PersonaPoint(PlayerId.Human, false, 0);
                    for (int i = 0; i < 400 && gesture.Weight < 1 && rally.Phase == RallyPhase.PointOver; i++) yield return Frames(1);
                    Assert.That(gesture.Weight, Is.EqualTo(1f), "he points at the T");
                    yield return Shoot("espera");
                    PersonaResume();
                    yield return PersonaPoint(PlayerId.Rival, false, 0);
                    var reaction = app.Players.Rival.GetComponentInChildren<SquashClash.Runtime.App.PointReactionPose>(true);
                    for (int i = 0; i < 400 && reaction.Weight < 1 && rally.Phase == RallyPhase.PointOver; i++) yield return Frames(1);
                    Assert.That(reaction.Weight, Is.EqualTo(1f), "he celebrates the point");
                    yield return Shoot("punto");
                    PersonaResume();
                    for (int point = 0; point < 7 && rally.Phase != RallyPhase.MatchOver; point++)
                    {
                        yield return PersonaPoint(PlayerId.Rival, false, 0);
                        if (rally.Phase != RallyPhase.MatchOver) PersonaResume();
                    }
                    var celebration = app.GetComponent<MatchCelebrationPose>();
                    for (int i = 0; i < 3000 && celebration.Elapsed < 1; i++) yield return Frames(1);
                    Assert.That(celebration.Elapsed, Is.GreaterThanOrEqualTo(1), "he celebrates the match");
                    yield return Shoot("partido");
                    yield return Shutdown();
                }
            }
            finally
            {
                SceneManager.sceneLoaded -= SelectCareerLanguage;
                MatchIntroView.On = introWas; MatchCelebrationPose.On = celebrationWas;
                restore();
            }
            Assert.That(written.Count, Is.EqualTo(PersonaPhones.Length * 5));
            foreach (var path in written) Assert.That(new FileInfo(path).Length, Is.GreaterThan(2000), path);
        }
#endif
    }
}
