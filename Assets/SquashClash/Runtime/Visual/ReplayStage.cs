using System;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using UnityEngine;
namespace SquashClash.Runtime.Visual
{
    // Best-point replay, PR 4 (spec 2026-12-04-repeticion-mejor-punto, section 4): the dummies and the ball the replay draws. VIEW ONLY.
    // The ball is a copy that shares the live ball's mesh, material and halo (as RivalServeRitualView does). Each figure is an Instantiate of the live
    // «Figure» made under an inactive parent, stripped of CharacterView, PointReactionPose and RacketGreetingPose before it is activated, so what is left
    // is the pieces and the racket trail: no colliders, no scripts. Meshes, materials and textures are the live ones, shared: this class creates
    // nothing per instance that it would have to destroy, and Dispose only destroys the objects.
    public sealed class ReplayStage : IDisposable
    {
        private readonly GameObject root;private readonly BallView live;
        private readonly Transform[] figure=new Transform[ReplayBuffer.Figures],shadow=new Transform[ReplayBuffer.Figures];
        private readonly LineRenderer[] trail=new LineRenderer[ReplayBuffer.Figures];
        private readonly Vector3[] trailPoints=new Vector3[ReplayBuffer.TrailPoints];
        private readonly Transform halo;private UnityEngine.Camera view;private bool disposed;
        public Transform Root=>root!=null?root.transform:null;
        public Transform Ball {get;}
        public Transform Figure(int index)=>(uint)index<(uint)figure.Length?figure[index]:null;
        // Where it was drawn on the floor, which between two points is not where its body was: under its shadow.
        public Vector3 Standing(int index)=>shadow[index]!=null?shadow[index].position:figure[index].position;
        public Vector3 BallPosition=>Ball.position;
        public bool BallShown {get;private set;}
        // Null when the live figures are not what the replay needs (the recorder's own check: 15 pieces and a racket trail each).
        public static ReplayStage TryCreate(BallView liveBall,PlaceholderPlayers players)
        {
            if(liveBall==null||players==null||players.Human==null||players.Rival==null)return null;
            var stage=new ReplayStage(liveBall,players);
            if(stage.Ball==null){stage.Dispose();return null;}
            return stage;
        }
        private ReplayStage(BallView liveBall,PlaceholderPlayers players)
        {
            live=liveBall;
            root=new GameObject("Replay stage");root.SetActive(false); // inactive while it is built: nothing wakes up before it is stripped
            var ball=new GameObject("Replay ball",typeof(MeshFilter),typeof(MeshRenderer));ball.transform.SetParent(root.transform,false);
            var source=liveBall.GetComponent<MeshRenderer>();
            ball.GetComponent<MeshFilter>().sharedMesh=liveBall.GetComponent<MeshFilter>().sharedMesh;
            var renderer=ball.GetComponent<MeshRenderer>();renderer.sharedMaterial=source.sharedMaterial;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            var sourceHalo=liveBall.transform.Find("Halo");
            if(sourceHalo!=null)
            {
                var h=VisualKit.Part("Halo",ball.transform,sourceHalo.GetComponent<MeshFilter>().sharedMesh,sourceHalo.GetComponent<MeshRenderer>().sharedMaterial);
                halo=h.transform;halo.localScale=Vector3.one*BallView.OutlineScale;
            }
            for(int f=0;f<ReplayBuffer.Figures;f++)
            {
                var liveView=(f==0?players.Human:players.Rival).GetComponentInChildren<CharacterView>(true);
                if(liveView==null||liveView.transform.childCount!=ReplayBuffer.Parts){Dispose();return;}
                var copy=UnityEngine.Object.Instantiate(liveView.gameObject,root.transform,false);copy.name=f==0?"Replay figure human":"Replay figure rival";
                // The poses first, then the view they pose: none of them has run, because the parent is inactive.
                Strip<PointReactionPose>(copy);Strip<RacketGreetingPose>(copy);Strip<CharacterView>(copy);
                var line=copy.transform.Find("Racket trail")?.GetComponent<LineRenderer>();
                if(line==null||copy.transform.childCount!=ReplayBuffer.Parts){Dispose();return;}
                // The live figure may be hidden (a replay is playing, or was just cut): the copy never inherits that.
                foreach(var r in copy.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=false;
                figure[f]=copy.transform;trail[f]=line;shadow[f]=copy.transform.Find("Contact shadow");
            }
            Ball=ball.transform;root.SetActive(true);
        }
        // Immediate, not deferred: the copy is inactive, none of these has woken up, and it must be gone before the stage is activated in this same frame.
        private static void Strip<T>(GameObject go) where T:Component{var c=go.GetComponent<T>();if(c!=null)UnityEngine.Object.DestroyImmediate(c);}
        private static void Destroy(UnityEngine.Object o){if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);}

        // Draws one sampled frame. Writes only the stage's own transforms and trail lines.
        public void Apply(ReplayPose pose)
        {
            if(disposed)return;
            BallShown=!pose.BallHidden;
            if(Ball.gameObject.activeSelf!=BallShown)Ball.gameObject.SetActive(BallShown);
            Ball.position=pose.Ball;Ball.localScale=live.transform.lossyScale;
            if(halo!=null&&BallShown){if(view==null)view=UnityEngine.Camera.main;if(view!=null)halo.rotation=view.transform.rotation;}
            for(int f=0;f<ReplayBuffer.Figures;f++)
            {
                var fig=figure[f];fig.SetPositionAndRotation(pose.RootPos[f],pose.RootRot[f]);
                for(int p=0;p<ReplayBuffer.Parts;p++)
                {
                    int i=f*ReplayBuffer.Parts+p;var piece=fig.GetChild(p);
                    piece.SetLocalPositionAndRotation(pose.PartPos[i],pose.PartRot[i]);piece.localScale=pose.PartScale[i];
                }
                var line=trail[f];
                for(int t=0;t<ReplayBuffer.TrailPoints;t++)trailPoints[t]=pose.TrailPoints[f*ReplayBuffer.TrailPoints+t];
                line.SetPositions(trailPoints);
                var end=line.endColor;end.a=pose.TrailAlpha[f];line.endColor=end;
                if(line.enabled!=pose.TrailOn[f])line.enabled=pose.TrailOn[f];
            }
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;
            if(root!=null){root.SetActive(false);Destroy(root);}
        }
    }
}
