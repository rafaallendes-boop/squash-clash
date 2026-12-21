using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // SP-97, the polished stylized 3D player (spec 2026-12-21-stylized-3d-player, section 6). View only: these read the meshes the figure
    // draws, never the game. Same rig, same 15 parts and names, same shared material: only the surfaces are sculpted. Named Z… to run late.
    public sealed class ZStylizedPlayerTests
    {
        private static readonly string[] Ids={PlayerCatalog.ReferenceId,PlayerCatalog.RetrieverId,PlayerCatalog.FinisherId,PlayerCatalog.TacticianId};
        private static readonly Vector3 RacketBox=new Vector3(.22f,.03f,.30f);
        private GameObject root;private PlaceholderPlayers players;
        [SetUp] public void SetUp()
        {
            root=new GameObject("Stylized player test");players=root.AddComponent<PlaceholderPlayers>();
            players.Apply(PresetCodec.LoadDefault(Resources.Load<TextAsset>("DefaultPreset").text));
        }
        [UnityTearDown] public IEnumerator TearDown(){Object.Destroy(root);yield return null;}
        private CharacterView Figure(Transform player)=>player.Find("Figure").GetComponent<CharacterView>();
        private static Mesh MeshOf(Component figure,string part)=>figure.transform.Find(part).GetComponent<MeshFilter>().sharedMesh;
        private IEnumerable<(string who,CharacterView figure)> Both()
        {
            yield return ("human",Figure(players.Human));yield return ("rival",Figure(players.Rival));
        }
        // Every profile in the human's home kit and in the rival's away kit.
        private IEnumerable<(string label,CharacterView figure)> EveryKit()
        {
            foreach(var (who,figure) in Both())foreach(var id in Ids){figure.SetProfile(id);yield return (who+" "+id,figure);}
        }
        private static float Luminance(Color c)=>.2126f*c.r+.7152f*c.g+.0722f*c.b;
        // The colour that covers the most surface among the triangles whose centre passes `keep`: what the eye reads as "the" colour of a region.
        private static Color Dominant(Mesh mesh,System.Func<Vector3,bool> keep)
        {
            var v=mesh.vertices;var c=mesh.colors32;var t=mesh.triangles;var area=new Dictionary<Color32,float>();
            for(int i=0;i<t.Length;i+=3)
            {
                Vector3 a=v[t[i]],b=v[t[i+1]],d=v[t[i+2]];if(!keep((a+b+d)/3))continue;
                var colour=c[t[i]];area.TryGetValue(colour,out float sum);area[colour]=sum+Vector3.Cross(b-a,d-a).magnitude/2;
            }
            return area.OrderByDescending(e=>e.Value).First().Key;
        }
        // Radius of a round limb along its bone, linear between the rings: (height, radius) sorted by height, widest ring at a repeated height.
        private static float[] Radii(Mesh mesh,float lo,float hi)
        {
            var rings=mesh.vertices.GroupBy(p=>Mathf.RoundToInt(p.y*1e4f)).Select(g=>(y:g.Key/1e4f,r:g.Max(p=>new Vector2(p.x,p.z).magnitude))).OrderBy(e=>e.y).ToArray();
            var samples=new float[21];
            for(int k=0;k<samples.Length;k++)
            {
                float y=Mathf.Lerp(lo,hi,k/20f);int j=0;while(j<rings.Length-2&&rings[j+1].y<y)j++;
                samples[k]=Mathf.Lerp(rings[j].r,rings[j+1].r,Mathf.InverseLerp(rings[j].y,rings[j+1].y,y));
            }
            return samples;
        }

        [UnityTest] public IEnumerator Racket_IsALongTeardrop_WithASixBySixStringBed_AndAClearSweetSpot()
        {
            yield return null;
            foreach(var (who,figure) in Both())
            {
                var mesh=MeshOf(figure,"Racket");var v=mesh.vertices;var t=mesh.triangles;
                Assert.That(mesh,Is.Not.SameAs(MeshOf(Figure(who=="human"?players.Rival:players.Human),"Racket")),who+": each player owns its racket");
                // Silhouette in metres (the swing code scales the unit box to 0.22 x 0.03 x 0.30): widest head width against the length from the
                // top of the head to where the outline has narrowed to the shaft. A round head on a stick is about 1.2; a teardrop about 1.5.
                float top=v.Max(p=>p.z),widest=v.Max(p=>Mathf.Abs(p.x)),width=2*widest*RacketBox.x;
                // From the widest point down, the first line z whose outline (where the triangle edges cross it, seen from above) is no
                // wider than the shaft. Edges, not vertices: a coarse ring has long stretches with no vertex at a given height.
                float shaft=.09f,neck=top,z0=v.First(p=>Mathf.Abs(p.x)==widest).z;
                float Outline(float z)
                {
                    float half=0;
                    for(int i=0;i<t.Length;i+=3)for(int e=0;e<3;e++)
                    {
                        Vector3 p=v[t[i+e]],q=v[t[i+(e+1)%3]];
                        if((p.z-z)*(q.z-z)>0)continue;
                        float x=Mathf.Approximately(p.z,q.z)?Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(q.x)):Mathf.Abs(Mathf.Lerp(p.x,q.x,(z-p.z)/(q.z-p.z)));
                        half=Mathf.Max(half,x);
                    }
                    return half;
                }
                for(float z=z0;z>-1.3f;z-=.01f)if(Outline(z)<=shaft){neck=z;break;}
                float length=(top-neck)*RacketBox.z;
                Assert.That(length/width,Is.GreaterThanOrEqualTo(1.45f),who+": a teardrop head that flows into the throat (length "+length.ToString("0.000")+" m, width "+width.ToString("0.000")+" m)");
                // The string bed: thin flat strips inside the head, grouped by direction and offset.
                var lines=new HashSet<(bool along,int offset)>();
                for(int i=0;i<t.Length;i+=3)
                {
                    Vector3 a=v[t[i]],b=v[t[i+1]],c=v[t[i+2]];
                    if(Mathf.Abs(a.y)>.02f||Mathf.Abs(b.y)>.02f||Mathf.Abs(c.y)>.02f)continue;
                    var edges=new[]{b-a,c-b,a-c};var longest=edges.OrderByDescending(e=>e.sqrMagnitude).First();
                    float area=Vector3.Cross(b-a,c-a).magnitude/2;
                    if(area<1e-7f||longest.sqrMagnitude/(2*area)<20)continue;
                    var centre=(a+b+c)/3;if(centre.z<-.6f)continue;
                    bool along=Mathf.Abs(longest.z)>Mathf.Abs(longest.x);
                    lines.Add((along,Mathf.RoundToInt((along?centre.x:centre.z)*50)));
                }
                Assert.That(lines.Count(l=>l.along),Is.GreaterThanOrEqualTo(6),who+": at least six mains");
                Assert.That(lines.Count(l=>!l.along),Is.GreaterThanOrEqualTo(6),who+": at least six crosses");
                // Nothing over the middle of the head, so the ball stays visible at impact.
                for(int i=0;i<t.Length;i+=3)
                    Assert.That(Covers(v[t[i]],v[t[i+1]],v[t[i+2]],Vector2.zero,.14f),Is.False,who+": the sweet spot is clear");
                // The hand still holds the end of the handle the swing code expects (GripBack 0.32 m behind the head centre).
                Assert.That(v.Min(p=>p.z),Is.InRange(-1.25f,-1.10f),who+": the butt of the grip");
            }
        }
        // Whether the triangle, seen from above, comes within `radius` of `point` (XZ).
        private static bool Covers(Vector3 a,Vector3 b,Vector3 c,Vector2 point,float radius)
        {
            Vector2 A=new Vector2(a.x,a.z),B=new Vector2(b.x,b.z),C=new Vector2(c.x,c.z);
            float Side(Vector2 p,Vector2 q,Vector2 r)=>(q.x-p.x)*(r.y-p.y)-(q.y-p.y)*(r.x-p.x);
            float d1=Side(A,B,point),d2=Side(B,C,point),d3=Side(C,A,point);
            // Strictly inside; a point on an edge's line (a zero) is settled by the distance to the edges below.
            if(d1>0&&d2>0&&d3>0||d1<0&&d2<0&&d3<0)return true;
            float Dist(Vector2 p,Vector2 q){var e=q-p;float k=Mathf.Clamp01(Vector2.Dot(point-p,e)/Mathf.Max(e.sqrMagnitude,1e-9f));return Vector2.Distance(point,p+k*e);}
            return Mathf.Min(Dist(A,B),Mathf.Min(Dist(B,C),Dist(C,A)))<radius;
        }

        [UnityTest] public IEnumerator Head_IsAthleticallyScaled_AgainstCappedShoulders_ForEveryKit()
        {
            yield return null;
            foreach(var (label,figure) in EveryKit())
            {
                var head=MeshOf(figure,"Head").bounds;var jersey=MeshOf(figure,"Torso").bounds;
                Assert.That(head.size.x,Is.LessThanOrEqualTo(.34f),label+": head width (hair, band and ears included)");
                Assert.That(head.size.y,Is.LessThanOrEqualTo(.40f),label+": head height (hair included)");
                Assert.That(jersey.size.x/head.size.x,Is.GreaterThanOrEqualTo(1.5f),label+": shoulders at least one and a half heads wide");
            }
        }

        [UnityTest] public IEnumerator Torso_HasShoulderCapsOverTheArmJoint_AndAChestAheadOfTheBack_ForEveryKit()
        {
            yield return null;
            foreach(var (label,figure) in EveryKit())
            {
                var v=MeshOf(figure,"Torso").vertices;
                // The arms hang from ±0.205 m at 0.50 m (CharacterView): a cap must cover that joint for every build.
                float cap=v.Where(p=>p.y>.44f&&p.y<.58f).Max(p=>Mathf.Abs(p.x));
                Assert.That(cap,Is.GreaterThanOrEqualTo(.245f),label+": the shoulder cap covers the arm joint");
                // Features face local -Z: the chest is ahead of a flatter back.
                var chest=v.Where(p=>p.y>.33f&&p.y<.45f&&Mathf.Abs(p.x)<.08f).ToArray();
                Assert.That(-chest.Min(p=>p.z),Is.GreaterThanOrEqualTo(chest.Max(p=>p.z)+.015f),label+": chest ahead of the back");
                float Half(float lo,float hi)=>v.Where(p=>p.y>lo&&p.y<hi&&Mathf.Abs(p.z)<.06f).Max(p=>Mathf.Abs(p.x));
                Assert.That(Half(.40f,.47f),Is.GreaterThanOrEqualTo(1.2f*Half(.12f,.20f)),label+": a V from the waist to the chest");
            }
        }

        // SP-97 fix 1 (Codex r1, blocker 1). The jersey is a stack of rings joined bottom to top: where a slanted or chevroned sash ring dips
        // below the ring under it (or rises above the one over it), the band between them turns inside out and shows as a fold across the
        // flank. A turned-in band faces into the body while its vertex normals still face out, so every triangle must face its own normals.
        [UnityTest] public IEnumerator Torso_KeepsEveryRingInOrder_SoTheSashNeverFolds_ForEveryKit()
        {
            yield return null;
            // Every kit is checked before the verdict, so the message names each one that folds.
            var folds=new List<string>();
            foreach(var (label,figure) in EveryKit())
            {
                var mesh=MeshOf(figure,"Torso");var v=mesh.vertices;var n=mesh.normals;var t=mesh.triangles;
                int folded=0;float worst=1,lowest=0;
                for(int i=0;i<t.Length;i+=3)
                {
                    Vector3 a=v[t[i]],b=v[t[i+1]],c=v[t[i+2]];var face=Vector3.Cross(b-a,c-a);
                    if(face.sqrMagnitude<1e-18f)continue;
                    float facing=Vector3.Dot(face.normalized,(n[t[i]]+n[t[i+1]]+n[t[i+2]]).normalized);
                    if(facing<0){folded++;if(facing<worst){worst=facing;lowest=Mathf.Min(a.y,Mathf.Min(b.y,c.y));}}
                }
                if(folded>0)folds.Add(label+": "+folded+" (worst "+worst.ToString("0.00")+" at "+lowest.ToString("0.000")+" m)");
            }
            Assert.That(folds,Is.Empty,"triangles turned against their normals: "+string.Join("; ",folds));
        }

        // SP-97 fix 1 (Codex r1, blocker 2). The fist closes at the end of the forearm: no open edge past the wristband (a ring left open
        // shows as a hole through the hand in close-ups). Vertices are welded by position, so a colour seam (a repeated ring) is not an edge.
        [UnityTest] public IEnumerator Fist_IsClosedAtTheEndOfEveryForearm_ForEveryKit()
        {
            yield return null;
            var holes=new List<string>();
            foreach(var (label,figure) in EveryKit())
                foreach(var part in new[]{"ForearmL","ForearmR"})
                {
                    var mesh=MeshOf(figure,part);var v=mesh.vertices;var t=mesh.triangles;
                    var weld=new Dictionary<Vector3Int,int>();var id=new int[v.Length];
                    for(int i=0;i<v.Length;i++)
                    {
                        var key=Vector3Int.RoundToInt(v[i]*1e5f);
                        if(!weld.TryGetValue(key,out id[i])){id[i]=weld.Count;weld[key]=id[i];}
                    }
                    var edges=new Dictionary<(int,int),int>();
                    for(int i=0;i<t.Length;i+=3)for(int e=0;e<3;e++)
                    {
                        int p=id[t[i+e]],q=id[t[i+(e+1)%3]];if(p==q)continue;
                        var edge=p<q?(p,q):(q,p);edges.TryGetValue(edge,out int count);edges[edge]=count+1;
                    }
                    var position=new Vector3[weld.Count];for(int i=0;i<v.Length;i++)position[id[i]]=v[i];
                    // The wristband ends at 0.82 m along the bone; the hand and the fist are everything past it.
                    var open=edges.Where(e=>e.Value==1&&position[e.Key.Item1].y>.8f&&position[e.Key.Item2].y>.8f).ToArray();
                    float far=open.Length==0?0:open.Max(e=>Mathf.Max(position[e.Key.Item1].y,position[e.Key.Item2].y));
                    if(open.Length>0)holes.Add(label+" "+part+": "+open.Length+" (furthest at "+far.ToString("0.000")+" m)");
                }
            Assert.That(holes,Is.Empty,"open edges past the wristband: "+string.Join("; ",holes));
        }

        // SP-97 fix 2 (Codex r2, blocker 2). The shoe is a closed shell: the rear foot of a lunge, seen from the side and behind, showed the
        // inside of the shoe through the open ring at its collar. Vertices are welded by position (a colour seam is not an edge); an open
        // edge of a millimetre or more is a cut the camera can see (the poles of the small ovals close on rings of a few hundredths of a
        // millimetre). Every triangle also faces its own normals, so a cap wound the wrong way (culled, so still a hole) fails too.
        [UnityTest] public IEnumerator Shoe_IsAClosedShell_SoTheLungeNeverShowsItsInside_ForEveryKit()
        {
            yield return null;
            var cuts=new List<string>();
            foreach(var (label,figure) in EveryKit())
                foreach(var part in new[]{"ShoeL","ShoeR"})
                {
                    var mesh=MeshOf(figure,part);var v=mesh.vertices;var n=mesh.normals;var t=mesh.triangles;
                    var weld=new Dictionary<Vector3Int,int>();var id=new int[v.Length];
                    for(int i=0;i<v.Length;i++)
                    {
                        var key=Vector3Int.RoundToInt(v[i]*1e5f);
                        if(!weld.TryGetValue(key,out id[i])){id[i]=weld.Count;weld[key]=id[i];}
                    }
                    var position=new Vector3[weld.Count];for(int i=0;i<v.Length;i++)position[id[i]]=v[i];
                    var edges=new Dictionary<(int,int),int>();int inverted=0;
                    for(int i=0;i<t.Length;i+=3)
                    {
                        for(int e=0;e<3;e++)
                        {
                            int p=id[t[i+e]],q=id[t[i+(e+1)%3]];if(p==q)continue;
                            var edge=p<q?(p,q):(q,p);edges.TryGetValue(edge,out int count);edges[edge]=count+1;
                        }
                        Vector3 a=v[t[i]],b=v[t[i+1]],c=v[t[i+2]];var face=Vector3.Cross(b-a,c-a);
                        if(face.sqrMagnitude<1e-18f)continue;
                        if(Vector3.Dot(face.normalized,(n[t[i]]+n[t[i+1]]+n[t[i+2]]).normalized)<0)inverted++;
                    }
                    var open=edges.Where(e=>e.Value==1&&Vector3.Distance(position[e.Key.Item1],position[e.Key.Item2])>=.001f).ToArray();
                    if(open.Length>0)
                    {
                        float low=open.Min(e=>Mathf.Min(position[e.Key.Item1].y,position[e.Key.Item2].y)),high=open.Max(e=>Mathf.Max(position[e.Key.Item1].y,position[e.Key.Item2].y));
                        cuts.Add(label+" "+part+": "+open.Length+" open edges (from "+low.ToString("0.000")+" to "+high.ToString("0.000")+" m)");
                    }
                    if(inverted>0)cuts.Add(label+" "+part+": "+inverted+" triangles turned against their normals");
                }
            Assert.That(cuts,Is.Empty,"cuts in the shoe: "+string.Join("; ",cuts));
        }

        [UnityTest] public IEnumerator Limbs_AreSculpted_AndStayRoundSoTheBoneRollNeverShows()
        {
            yield return null;
            foreach(var (label,figure) in EveryKit())
            {
                // (bone, sample range where it is widest, range where it is narrowest, minimum ratio)
                foreach(var (part,wideLo,wideHi,narrowLo,narrowHi,ratio) in new[]{("ThighL",.05f,.5f,.85f,1.0f,1.45f),("ShinL",.1f,.45f,.8f,.95f,1.45f),("ForearmL",.05f,.35f,.6f,.95f,1.25f)})
                {
                    var mesh=MeshOf(figure,part);var v=mesh.vertices;
                    float R(Vector3 p)=>new Vector2(p.x,p.z).magnitude;
                    // The IK places bones with FromToRotation, whose roll is arbitrary: every ring must be round. A colour seam repeats a
                    // height with another colour, so a ring is the vertices of one height and one colour.
                    var colours=mesh.colors32;
                    foreach(var ring in Enumerable.Range(0,v.Length).GroupBy(i=>(Mathf.RoundToInt(v[i].y*1e4f),colours[i])))
                        Assert.That(ring.Max(i=>R(v[i]))-ring.Min(i=>R(v[i])),Is.LessThan(1e-3f),label+" "+part+": ring at "+ring.Key.Item1/1e4f+" is round");
                    float wide=Radii(mesh,wideLo,wideHi).Max(),narrow=Radii(mesh,narrowLo,narrowHi).Min();
                    Assert.That(wide,Is.GreaterThanOrEqualTo(ratio*narrow),label+" "+part+": muscle over the joint");
                }
            }
        }

        [UnityTest] public IEnumerator Shoes_HaveAnOutsoleThatContrastsWithTheUpper_AndAToeBumper_ForEveryKit()
        {
            yield return null;
            foreach(var (label,figure) in EveryKit())
            {
                var mesh=MeshOf(figure,"ShoeL");var v=mesh.vertices;
                var sole=Enumerable.Range(0,v.Length).Where(i=>v[i].y<=-.03f).ToArray();
                var upper=Enumerable.Range(0,v.Length).Where(i=>v[i].y>=.01f).ToArray();
                float soleTone=Luminance(Dominant(mesh,p=>p.y<=-.025f)),upperTone=Luminance(Dominant(mesh,p=>p.y>=.005f));
                Assert.That(Mathf.Abs(soleTone-upperTone),Is.GreaterThanOrEqualTo(.25f),label+": outsole against upper");
                Assert.That(sole.Min(i=>v[i].z),Is.LessThanOrEqualTo(upper.Min(i=>v[i].z)-.02f),label+": the toe bumper runs ahead of the upper");
                Assert.That(v.Min(p=>p.y),Is.GreaterThanOrEqualTo(-.05f),label+": the sole still meets the floor where the old one did");
            }
        }

        [UnityTest] public IEnumerator HumanAndRival_ReadApart_InKitAndRacket_ForEveryPairing()
        {
            yield return null;
            var human=Figure(players.Human);var rival=Figure(players.Rival);
            // The jersey: what covers the most of the torso above the waist. The frame: the most vivid colour of the racket.
            Color Primary(CharacterView figure)=>Dominant(MeshOf(figure,"Torso"),p=>p.y>.2f&&p.y<.5f);
            Color Frame(CharacterView figure)=>MeshOf(figure,"Racket").colors32.Select(x=>(Color)x).OrderByDescending(x=>{Color.RGBToHSV(x,out _,out float sat,out float val);return sat*val;}).First();
            foreach(var a in Ids)foreach(var b in Ids)
            {
                human.SetProfile(a);rival.SetProfile(b);
                Color h=Primary(human),r=Primary(rival);
                Assert.That(new Vector3(h.r-r.r,h.g-r.g,h.b-r.b).magnitude,Is.GreaterThanOrEqualTo(.45f),a+" vs "+b+": home and away jerseys");
                Color.RGBToHSV(Frame(human),out float hh,out _,out _);Color.RGBToHSV(Frame(rival),out float rh,out _,out _);
                float hue=Mathf.Abs(hh-rh);hue=Mathf.Min(hue,1-hue);
                Assert.That(hue,Is.GreaterThanOrEqualTo(.25f),a+" vs "+b+": warm human racket, cool rival racket");
            }
        }

        [UnityTest] public IEnumerator Figure_StaysWithinTheMobileBudget_AndKeepsItsFifteenParts()
        {
            yield return null;
            foreach(var (label,figure) in EveryKit())
            {
                Assert.That(figure.transform.childCount,Is.EqualTo(ReplayBuffer.Parts),label+": the replay copies the same parts");
                int triangles=figure.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3);
                Assert.That(triangles,Is.LessThan(5500),label+": per-athlete triangle budget (ZAthleteModelTests)");
                TestContext.WriteLine(label+" "+triangles+" triangles");
            }
        }
    }
}
