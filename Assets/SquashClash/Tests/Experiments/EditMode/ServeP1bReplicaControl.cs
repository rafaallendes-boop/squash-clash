using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using UnityEngine;
namespace SquashClash.Experiments.EditMode
{
    // SP-58 P1b, control of the Python replica (docs/reviews/2026-12-08-diagnostico-saque-globo.md §4.2; evidence r2.tsv §3, rows 13.0).
    // Compares in Unity, for the lob of both boxes at the production defaults, the order of the contacts (front, side, floor, floor, no glass),
    // their positions within 0.01 m and their step within 1 (plus the 3-decimal rounding of the tsv). Unity's figures (first bounce,
    // second bounce, height over the T, glass) go to the test output. Explicit, outside the regression (AGENTS §3): it pins P1b's coordinates,
    // which the regression (ServeTests) must not do. If P1b stops being the current lob, this control is not rewritten: it is historical.
    public sealed class ServeP1bReplicaControl
    {
        private struct Expected{public SurfaceId Surface;public float X,Y,Z,T;public Expected(SurfaceId s,float x,float y,float z,float t){Surface=s;X=x;Y=y;Z=z;T=t;}}
        [Test,Explicit,Category("Experiments"),Timeout(600000)]
        public void Lob_P1b_MatchesTheReplicaOfTheDiagnosis([Values(ServiceBox.Right,ServiceBox.Left)]ServiceBox box)
        {
            var (_,preset,factory)=ServeDiagnosisExperiment.Setup();
            var ctx=new RallyContext(EffectiveConfig.From(preset),new RallyParams{ServeKindOn=1},factory);
            var expected=box==ServiceBox.Right
                ?new[]{new Expected(SurfaceId.FrontWall,3.6000f,4.400f,0f,.490f),new Expected(SurfaceId.LeftWall,6.4000f,1.1460f,6.8395f,1.543f),new Expected(SurfaceId.Floor,6.1825f,0f,7.6516f,1.679f),new Expected(SurfaceId.Floor,5.7455f,0f,9.4487f,2.500f)}
                :new[]{new Expected(SurfaceId.FrontWall,2.8000f,4.400f,0f,.490f),new Expected(SurfaceId.RightWall,0f,1.1460f,6.8395f,1.543f),new Expected(SurfaceId.Floor,.2175f,0f,7.6516f,1.679f),new Expected(SurfaceId.Floor,.6545f,0f,9.4487f,2.500f)};
            var trajectory=ctx.Predict(ctx.Serve(box,ServeType.Lob));
            List<ContactEvent> contacts=trajectory.Contacts.Where(c=>!c.Persistent).ToList();
            TestContext.Out.WriteLine(box+" Unity: "+string.Join("; ",contacts.Select(c=>c.Step+" "+c.Surface+" ("+c.Point.x.ToString("0.0000")+","+c.Point.y.ToString("0.0000")+","+c.Point.z.ToString("0.0000")+")")));
            var floors=contacts.Where(c=>c.Surface==SurfaceId.Floor).ToList();
            if(floors.Count>=2)TestContext.Out.WriteLine(box+" first bounce z "+floors[0].Point.z.ToString("0.0000")+"; second bounce z "+floors[1].Point.z.ToString("0.0000")+", "+(ctx.Court.Length-floors[1].Point.z).ToString("0.0000")+" m from the back wall; glass contacts "+contacts.Count(c=>c.Surface==SurfaceId.BackWall));
            var states=trajectory.States;float tz=ctx.Court.Length-ctx.Court.ShortLineNearBackEdgeFromBack,height=float.NaN;
            for(int i=1;i<states.Count;i++)if(states[i-1].Position.z<tz&&states[i].Position.z>=tz&&states[i].Step>0){float k=(tz-states[i-1].Position.z)/(states[i].Position.z-states[i-1].Position.z);height=Mathf.Lerp(states[i-1].Position.y,states[i].Position.y,k);break;}
            TestContext.Out.WriteLine(box+" height over the T (z "+tz.ToString("0.00")+"): "+height.ToString("0.000")+" m; contact order "+string.Join(" > ",contacts.Select(c=>c.Surface.ToString())));
            Assert.That(contacts.Count,Is.EqualTo(expected.Length),"contact order: front, side, floor, floor and no glass");
            for(int i=0;i<expected.Length;i++)
            {
                var c=contacts[i];var e=expected[i];string at=box+" contact "+i+" ("+e.Surface+")";
                Assert.That(c.Surface,Is.EqualTo(e.Surface),at+" surface");
                Assert.That(c.Point.x,Is.EqualTo(e.X).Within(.01f),at+" x");Assert.That(c.Point.y,Is.EqualTo(e.Y).Within(.01f),at+" y");Assert.That(c.Point.z,Is.EqualTo(e.Z).Within(.01f),at+" z");
                Assert.That(c.Step,Is.EqualTo(e.T*ctx.StepHz).Within(1.1),at+" step");
            }
        }
    }
}
