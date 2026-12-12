using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Runtime.Audio;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Physics;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // Arena pass (12 dec, docs/reviews/2026-12-12-grada.md): on every phone of the device tests, a match has its stands, and they
    // stay a view. No colliders, no surface tags, every renderer's bounds outside the court's column (the court, the wall caps and
    // the air above it), spectators that this phone's placed camera sees on the front and on both sides, a crowd that waits with
    // the paused clock, and the switch that turns it all off.
    public sealed class ZArenaStandsTests : ZDeviceFixture
    {
        [UnityTearDown] public IEnumerator Cleanup(){ArenaView.On=true;yield return Shutdown();}
        private IEnumerator Settle(){Refresh();yield return null;yield return null;Refresh();yield return null;}
        private ArenaView Arena()
        {
            var views=Object.FindObjectsByType<ArenaView>(FindObjectsSortMode.None).Where(v=>v.gameObject.scene==app.gameObject.scene).ToArray();
            Assert.That(views.Length,Is.EqualTo(1),phone+": one arena");
            return views[0];
        }

        [UnityTest] public IEnumerator Match_HasStands_OutsideTheCourt_WithoutColliders([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen,true);yield return Settle();
            Click("menu-play");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null,phone+": the match must start");
            var arena=Arena();
            Assert.That(arena.Spectators,Is.InRange(150,ArenaLayout.MaxSpectators),phone+": spectators");
            Assert.That(arena.Animated,Is.True,phone+": the crowd shader runs on this platform");
            Assert.That(arena.Applause,Is.SameAs(app.GetComponent<RallyApplause>()),phone+": the crowd listens to the long-rally applause");
            var renderers=arena.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers.Length,Is.EqualTo(3),phone+": one renderer per stand");
            Assert.That(renderers.Select(r=>r.sharedMaterial).Distinct().Count(),Is.EqualTo(1),phone+": one material");
            Assert.That(arena.GetComponentsInChildren<Collider>(true),Is.Empty,phone+": no colliders");
            Assert.That(arena.GetComponentsInChildren<SurfaceTag>(true),Is.Empty,phone+": nothing gameplay reads");
            Assert.That(arena.GetComponentsInChildren<Transform>(true).All(t=>t.CompareTag("Untagged")),Is.True,phone+": no tags");
            var court=app.Config.Court;var column=new Bounds();
            column.SetMinMax(arena.transform.TransformPoint(new Vector3(-.18f,-1,-.18f)),arena.transform.TransformPoint(new Vector3(court.Width+.18f,50,court.Length)));
            foreach(var r in renderers)
            {
                Assert.That(r.enabled&&!r.forceRenderingOff,Is.True,phone+": "+r.name+" is drawn");
                Assert.That(r.bounds.Intersects(column),Is.False,phone+": "+r.name+" "+r.bounds+" stays out of the court's column "+column);
                Assert.That(r.shadowCastingMode,Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
            }
            // This phone's camera, in its placed pose, sees people behind the front wall and beyond both side walls.
            var camera=UnityEngine.Camera.main;var t=camera.transform;
            var view=new ArenaCamera(arena.transform.InverseTransformPoint(t.position),arena.transform.InverseTransformDirection(t.forward),
                arena.transform.InverseTransformDirection(t.up),camera.fieldOfView,phone.Width/(float)phone.Height);
            foreach(StandSide side in System.Enum.GetValues(typeof(StandSide)))
            {
                int seen=arena.Layout.Seats.Count(s=>s.Side==side&&view.Contains(s.Position+Vector3.up*ArenaLayout.HeadHeight,0)
                    &&!ArenaLayout.HiddenByCourt(court,view.Position,s.Position+Vector3.up*ArenaLayout.HeadHeight));
                Assert.That(seen,Is.GreaterThanOrEqualTo(side==StandSide.Front?60:4),phone+": "+side+" spectators seen");
            }
        }

        [UnityTest] public IEnumerator Crowd_WaitsWithThePausedClock_AndTheSwitchHidesIt()
        {
            yield return Boot(Phones[2],true);yield return Settle();
            Click("menu-play");yield return Settle();
            var arena=Arena();bool was=app.Clock.Paused;
            try
            {
                app.Clock.Paused=false;yield return null;yield return null;
                float running=arena.CrowdTime;yield return null;yield return null;
                Assert.That(arena.CrowdTime,Is.Not.EqualTo(running),"the crowd moves while the game runs");
                app.Clock.Paused=true;yield return null;
                float paused=arena.CrowdTime;yield return null;yield return null;yield return null;
                Assert.That(arena.CrowdTime,Is.EqualTo(paused),"the crowd waits with the paused clock");
            }
            finally{app.Clock.Paused=was;}
            ArenaView.On=false;yield return null;
            Assert.That(arena.GetComponentsInChildren<Renderer>(true).All(r=>!r.enabled||r.forceRenderingOff),Is.True,"switched off: nothing is drawn");
            ArenaView.On=true;yield return null;
            Assert.That(arena.GetComponentsInChildren<Renderer>(true).All(r=>r.enabled&&!r.forceRenderingOff),Is.True,"switched on again");
            Assert.That(arena.Spectators,Is.GreaterThan(0));
        }
    }
}
