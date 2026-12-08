using System.Collections.Generic;
using SquashClash.Core.Court;
using SquashClash.Core.Shot;
using UnityEngine;
namespace SquashClash.Runtime.Shot
{
    public sealed class AimReticleView : MonoBehaviour
    {
        // View-only dimensions: >=60 px minor diameter and >=6 px stroke at the
        // approved default camera / iPhone 16 Pro viewport. No tuning keys.
        private const float RadiusMeters=.42f,StrokeMeters=.08f;
        private LineRenderer line;private Material material;
        private IReadOnlyList<LineBand> bands;private float tin,outLine,lineWidth,width;
        private readonly List<LineId> touched=new List<LineId>(2);
        private LineRenderer feasible;
        public bool FeasibleVisible=>feasible!=null&&feasible.enabled;
        // View-only: the best-point replay hides the marker while it plays (SP-56) without touching the object's on/off, which the game keeps deciding.
        public bool Hidden {get;private set;}
        public void SetHidden(bool hidden)
        {
            Hidden=hidden;
            if(line!=null)line.forceRenderingOff=hidden;
            if(feasible!=null)feasible.forceRenderingOff=hidden;
        }
        public Vector2 FeasibleAim {get;private set;}
        public void ShowFeasible(Vector2 target,bool visible)
        {
            FeasibleAim=target;
            if(!visible){if(feasible!=null)feasible.enabled=false;return;}
            if(feasible==null)
            {
                var go=new GameObject("First Shot feasible aim");go.transform.SetParent(transform,false);feasible=go.AddComponent<LineRenderer>();
                feasible.useWorldSpace=true;feasible.loop=false;feasible.positionCount=4;feasible.widthMultiplier=.035f;
                feasible.sharedMaterial=material;feasible.startColor=feasible.endColor=Color.white;
                feasible.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;feasible.receiveShadows=false;feasible.forceRenderingOff=Hidden;
            }
            feasible.enabled=true;
            feasible.SetPosition(0,new Vector3(target.x-.12f,target.y,.035f));feasible.SetPosition(1,new Vector3(target.x+.12f,target.y,.035f));
            feasible.SetPosition(2,new Vector3(target.x,target.y-.12f,.035f));feasible.SetPosition(3,new Vector3(target.x,target.y+.12f,.035f));
        }
        public AimState State {get;private set;}
        public Vector2 Aim {get;private set;}
        public bool IsInvalid {get;private set;}
        public Color Tint {get;private set;}
        // Two-wall shot: the side-wall point of the current aim (default for a front-wall aim).
        public SideAim Side {get;private set;}
        private void EnsureLine()
        {
            if(line!=null)return;
            line=gameObject.AddComponent<LineRenderer>();line.useWorldSpace=false;line.widthMultiplier=StrokeMeters;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;line.forceRenderingOff=Hidden;
            material=new Material(Resources.Load<Shader>("Legibility"));material.SetColor("_BaseColor",Color.white);line.sharedMaterial=material;
        }
        // The frozen ring lies on the side wall at the aimed point; the boast's front-wall point is the feasible cross (ShowFeasible).
        public void SetSideAim(SideAim side,CourtDimensions court)
        {
            EnsureLine();
            Side=side;Aim=side.UV;State=AimState.Frozen;IsInvalid=false;
            float x=side.Wall==SurfaceId.RightWall?.035f:court.Width-.035f;
            transform.SetPositionAndRotation(new Vector3(x,side.Y,side.Z),Quaternion.Euler(0,side.Wall==SurfaceId.RightWall?-90:90,0));
            Tint=Color.yellow;line.startColor=line.endColor=Tint;
            Ring(5);
        }
        private void Ring(int count)
        {
            line.positionCount=count;
            for(int i=0;i<count;i++)
            {
                float angle=i*Mathf.PI*2/(count-1);
                line.SetPosition(i,new Vector3(Mathf.Cos(angle)*RadiusMeters,Mathf.Sin(angle)*RadiusMeters,0));
            }
        }
        public void SetAim(Vector2 aim,AimState state,CourtDimensions court)
        {
            EnsureLine();
            Side=default;transform.rotation=Quaternion.identity;
            Aim=aim;State=state;transform.position=new Vector3(aim.x,aim.y,.035f);
            if(bands==null||tin!=court.TinTop||outLine!=court.FrontOutLower||lineWidth!=court.LineWidth||width!=court.Width)
            {bands=CourtLines.Build(court);tin=court.TinTop;outLine=court.FrontOutLower;lineWidth=court.LineWidth;width=court.Width;}
            LineContactClassifier.Overlapping(bands,SurfaceId.FrontWall,aim,.01f,touched);
            IsInvalid=aim.y<=court.TinTop||aim.y>=court.FrontOutLower||touched.Contains(LineId.Tin)||touched.Contains(LineId.FrontOut);
            Tint=IsInvalid?Color.red:state==AimState.Frozen?Color.yellow:Color.cyan;
            line.startColor=line.endColor=Tint;
            Ring(state==AimState.Frozen?5:33);
        }
        private double flashUntil=double.NegativeInfinity;
        public void FlashLock(double now,double seconds){flashUntil=now+seconds;TickFlash(now);}
        public void TickFlash(double now)
        {
            if(line==null)return;
            bool flash=now<flashUntil;
            line.widthMultiplier=flash?StrokeMeters*1.5f:StrokeMeters;
            line.startColor=line.endColor=flash?Color.white:Tint;
        }
        private void Update()=>TickFlash(Time.realtimeSinceStartupAsDouble);
        private void OnDestroy(){if(material!=null)Destroy(material);}
    }
}
