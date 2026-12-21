using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // The Show Court in the app (spec 2026-12-21-show-court-trails-shadows, sections 4 and 5): Settings, Jugar, the grand final, and the new
    // ball trail and player shadow in a real match.
    public sealed class ZShowCourtTests : ZFirstRunFixture
    {
        [System.Serializable] private sealed class Line {public string kind,payload;}
        [System.Serializable] private sealed class Payload {public string screen,action;}
        [SetUp] public void SavePrefs(){ZCareerPrefs.SaveAndClear();}
        [OneTimeTearDown] public void RestorePrefs(){ZCareerPrefs.Restore();}
        [UnityTearDown] public IEnumerator Cleanup()
        {
            try{yield return Shutdown();}
            finally{ZCareerPrefs.Restore();}
        }
        private int baseline;
        private CourtView Court=>Object.FindFirstObjectByType<CourtView>();
        private IEnumerator Settle(){Refresh();yield return null;yield return null;Refresh();yield return null;}
        private List<string> Actions(string screen)=>File.ReadAllLines(app.Metrics.CurrentFilePath).Skip(baseline).Select(JsonUtility.FromJson<Line>)
            .Where(l=>l.kind=="menu").Select(l=>JsonUtility.FromJson<Payload>(l.payload)).Where(p=>p.screen==screen).Select(p=>p.action).ToList();
        private IEnumerator OpenMenu(int stagesWon=0,CourtThemeId? chosen=null)
        {
            if(stagesWon>0)ZCareerPrefs.Seed(stagesWon);
            if(chosen.HasValue)CourtChoice.Set(chosen.Value);
            yield return Boot(true);
            baseline=File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);rally.SetNewServe(false);
            Refresh();yield return null;
        }
        private IEnumerator StartStage(int index)
        {
            Click("menu-career");Refresh();yield return null;
            Click("career-stage-"+(index+1));Refresh();yield return null;
            if(CareerLadder.Stages[index].IsBossMatch)
            {
                Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.CareerPoster));
                ZCareerPrefs.SkipPoster(root);Refresh();yield return null;
            }
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(index),"the stage match started");Assert.That(rally.Match,Is.Not.Null);
        }

        [UnityTest] public IEnumerator TheGrandFinal_IsPlayedOnTheShowCourt_WithTheSameStageRules()
        {
            yield return OpenMenu(15,CourtThemeId.Barrio);
            yield return StartStage(15);
            Assert.That(Court.Theme,Is.EqualTo(CourtThemeId.Show),"the final is drawn on the Show Court");
            Assert.That(app.ActiveCourtTheme,Is.EqualTo(CourtThemeId.Show));
            Assert.That(Actions("court"),Does.Contain("theme-show"),"the build is counted");
            Assert.That(rally.Stage,Is.SameAs(CareerLadder.Stages[15]),"the same stage object drives the match");
            Assert.That(rally.Stage.BestOfThree,Is.True);
            Assert.That(rally.Stage.Court,Is.EqualTo(CourtThemeId.Noche),"its chapter court, read by the mechanics, is unchanged");
            Assert.That(PlayerPrefs.GetString(CourtChoice.Key),Is.EqualTo("barrio"),"the final does not change the court chosen in Settings");
        }

        [UnityTest] public IEnumerator TheSemifinal_StaysAtNight()
        {
            yield return OpenMenu(14);
            yield return StartStage(14);
            Assert.That(Court.Theme,Is.EqualTo(CourtThemeId.Noche));
        }

        [UnityTest] public IEnumerator SettingsCourt_ReachesShowCourt_SavesIt_AndJugarBuildsIt()
        {
            yield return OpenMenu();
            Click("menu-settings");yield return Settle();
            var expected=new[]{CourtThemeId.Barrio,CourtThemeId.Noche,CourtThemeId.Show};
            foreach(var id in expected){Click("settings-court");yield return Settle();Assert.That(CourtChoice.Current,Is.EqualTo(id));}
            Assert.That(PlayerPrefs.GetString(CourtChoice.Key),Is.EqualTo("show"));
            Assert.That(Find<UnityEngine.UIElements.Button>("settings-court").text,Is.EqualTo("Cancha: Show Court"));
            Assert.That(Actions("settings"),Does.Contain("court-show"));
            Click("settings-back");yield return Settle();
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
            Click("menu-play");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null);
            Assert.That(Court.Theme,Is.EqualTo(CourtThemeId.Show));
            var material=Court.GetComponentsInChildren<MeshRenderer>().Select(r=>r.sharedMaterial).Single(m=>m!=null&&m.HasProperty("_ArenaCue"));
            Assert.That(material.GetTexture("_BaseMap").name,Is.EqualTo("Court-show"));
            flow.OpenMenu();Refresh();yield return null;
            Click("menu-settings");yield return Settle();
            Click("settings-court");yield return Settle();
            Assert.That(CourtChoice.Current,Is.EqualTo(CourtThemeId.Cobre),"and the cycle closes on Cobre");
        }

        [UnityTest] public IEnumerator BallTrail_IsWhite_WithItsInkEdge_InAMatch()
        {
            yield return OpenMenu(0,CourtThemeId.Show);
            var aids=app.GetComponent<LegibilityAids>();Assert.That(aids,Is.Not.Null);
            var trail=aids.transform.Find("Ball trail").GetComponent<LineRenderer>();
            var edge=aids.transform.Find("Ball trail edge")?.GetComponent<LineRenderer>();
            Assert.That(edge,Is.Not.Null,"a dark edge under the trail");
            Assert.That(trail.startColor,Is.EqualTo(BallTrailLook.Tail),"a clear tail");
            Assert.That(trail.endColor,Is.EqualTo(BallTrailLook.Head),"a white head");
            float diameter=app.LiveBall.transform.lossyScale.x;
            Assert.That(trail.endWidth,Is.EqualTo(diameter*BallTrailLook.WidthInDiameters).Within(1e-5f));
            Assert.That(edge.endWidth,Is.EqualTo(trail.endWidth*BallTrailLook.EdgeWidthFactor).Within(1e-5f));
            Assert.That(edge.endColor,Is.EqualTo(BallTrailLook.Edge));
            aids.Tick(new Vector3(2,1,5),.01f);aids.Tick(new Vector3(2.3f,1.2f,5),.01f);aids.Tick(new Vector3(2.6f,1.3f,5),.01f);
            Assert.That(edge.positionCount,Is.EqualTo(trail.positionCount),"the edge follows the same points");
            for(int i=0;i<trail.positionCount;i++)Assert.That(edge.GetPosition(i),Is.EqualTo(trail.GetPosition(i)));
            Assert.That(edge.enabled,Is.EqualTo(trail.enabled));
            app.Tuning.Set("aids.trail",0);
            Assert.That(edge.enabled,Is.False,"the edge goes with the trail");Assert.That(edge.positionCount,Is.Zero);
            app.Tuning.Set("aids.trail",1);
        }

        [UnityTest] public IEnumerator Players_CastASoftBlobShadow_OnTheFloor()
        {
            yield return OpenMenu(0,CourtThemeId.Show);
            foreach(var player in new[]{app.Players.Human,app.Players.Rival})
            {
                var shadow=player.Find("Figure/Contact shadow");Assert.That(shadow,Is.Not.Null,player.name);
                var renderer=shadow.GetComponent<MeshRenderer>();
                Assert.That(renderer.sharedMaterial.GetTexture("_BaseMap").name,Is.EqualTo("Blob shadow"),player.name);
                Assert.That(renderer.sharedMaterial.GetColor("_BaseColor").a,Is.EqualTo(BlobShadowLook.Core).Within(1e-4f),player.name);
                Assert.That(shadow.localScale.x,Is.EqualTo(BlobShadowLook.Footprint.x).Within(1e-4f),player.name);
                Assert.That(shadow.localScale.z,Is.EqualTo(BlobShadowLook.Footprint.y).Within(1e-4f),player.name);
                Assert.That(Mathf.Abs(shadow.position.y),Is.LessThan(.02f),player.name+" lies on the floor");
                Assert.That(renderer.shadowCastingMode,Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off),"no real shadow pass");
            }
        }
    }
}
