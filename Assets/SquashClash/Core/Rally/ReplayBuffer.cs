using System;
using UnityEngine;

namespace SquashClash.Core.Rally
{
    // Ring buffer of what was drawn each frame, for the best-point replay (spec 2026-12-04-repeticion-mejor-punto, §2). Pure data:
    // struct-of-arrays storage reserved once, nothing allocated afterwards. Frame time is the sum of dt since the first frame still held.
    public enum ReplayEventKind { Contact, HumanStroke, RivalSwing, PointEnd }

    public sealed class ReplayPose
    {
        public Vector3 Ball;
        public bool BallHidden;
        public readonly Vector3[] RootPos=new Vector3[ReplayBuffer.Figures];
        public readonly Quaternion[] RootRot=new Quaternion[ReplayBuffer.Figures];
        public readonly Vector3[] PartPos=new Vector3[ReplayBuffer.Figures*ReplayBuffer.Parts];
        public readonly Quaternion[] PartRot=new Quaternion[ReplayBuffer.Figures*ReplayBuffer.Parts];
        public readonly Vector3[] PartScale=new Vector3[ReplayBuffer.Figures*ReplayBuffer.Parts];
        public readonly bool[] TrailOn=new bool[ReplayBuffer.Figures];
        public readonly float[] TrailAlpha=new float[ReplayBuffer.Figures];
        public readonly Vector3[] TrailPoints=new Vector3[ReplayBuffer.Figures*ReplayBuffer.TrailPoints];
    }

    // The recorder calls Append for the new frame, then Set* to fill that frame (every field, because slots are reused) and Add* for events.
    public sealed class ReplayBuffer
    {
        public const int Figures=2,Parts=15,TrailPoints=8;
        public const int StrokePerfect=1,StrokeVolley=2,StrokeBoast=4;
        private readonly float[] time;
        private readonly Vector3[] ball;
        private readonly bool[] ballHidden;
        private readonly Vector3[] rootPos,standing;
        private readonly Quaternion[] rootRot;
        private readonly Vector3[] partPos;
        private readonly Quaternion[] partRot;
        private readonly Vector3[] partScale;
        private readonly bool[] trailOn;
        private readonly float[] trailAlpha;
        private readonly Vector3[] trailPts;
        private readonly ReplayEventKind[] evKind;
        private readonly float[] evTime,evSpeed;
        private readonly int[] evSurface,evFlags;
        private int head,evHead,evCount;
        private float clock;
        public ReplayBuffer(int capacityFrames,float maxSeconds,int eventCapacity)
        {
            if(capacityFrames<2)throw new ArgumentOutOfRangeException(nameof(capacityFrames));
            if(!(maxSeconds>0f))throw new ArgumentOutOfRangeException(nameof(maxSeconds));
            if(eventCapacity<1)throw new ArgumentOutOfRangeException(nameof(eventCapacity));
            Capacity=capacityFrames;MaxSeconds=maxSeconds;
            time=new float[capacityFrames];ball=new Vector3[capacityFrames];ballHidden=new bool[capacityFrames];
            rootPos=new Vector3[capacityFrames*Figures];standing=new Vector3[capacityFrames*Figures];rootRot=new Quaternion[capacityFrames*Figures];
            partPos=new Vector3[capacityFrames*Figures*Parts];partRot=new Quaternion[capacityFrames*Figures*Parts];partScale=new Vector3[capacityFrames*Figures*Parts];
            trailOn=new bool[capacityFrames*Figures];trailAlpha=new float[capacityFrames*Figures];trailPts=new Vector3[capacityFrames*Figures*TrailPoints];
            evKind=new ReplayEventKind[eventCapacity];evTime=new float[eventCapacity];evSpeed=new float[eventCapacity];
            evSurface=new int[eventCapacity];evFlags=new int[eventCapacity];
        }
        public int Capacity {get;}
        public float MaxSeconds {get;}
        public int Count {get;private set;}
        public int EventCount=>evCount;
        // Seconds between the oldest and the newest frame held.
        public float Duration=>Count==0?0f:time[Slot(Count-1)]-time[head];
        public void Clear(){head=0;Count=0;evHead=0;evCount=0;clock=0f;}

        private int Slot(int logical)=>(head+logical)%Capacity;
        private int Last=>Slot(Count-1);

        // Seconds from the oldest frame held to this frame: the axis of Sample and of EventTime.
        public float FrameTime(int frame)
        {
            if((uint)frame>=Count)throw new ArgumentOutOfRangeException(nameof(frame));
            return time[Slot(frame)]-time[head];
        }

        // Read only the three centres for composing a replay. Walking the stored frames keeps
        // even a single-frame side-wall contact, without sampling rotations or allocating a pose.
        public void ReadPositions(int frame, out Vector3? visibleBall, out Vector3 human, out Vector3 rival)
        {
            if ((uint)frame >= Count) throw new ArgumentOutOfRangeException(nameof(frame));
            int slot = Slot(frame);
            visibleBall = ballHidden[slot] ? (Vector3?)null : ball[slot];
            human = standing[slot * Figures];
            rival = standing[slot * Figures + 1];
        }

        // Starts a new frame; dt is the time since the previous one (ignored for the first). Drops the oldest frames over capacity or MaxSeconds.
        public void Append(float dt,Vector3 ballPos,bool hidden)
        {
            if(Count==0)clock=0f;else clock+=dt>0f?dt:0f;
            if(Count==Capacity){head=(head+1)%Capacity;Count--;}
            int slot=Slot(Count);Count++;
            time[slot]=clock;ball[slot]=ballPos;ballHidden[slot]=hidden;
            while(Count>1&&clock-time[head]>MaxSeconds){head=(head+1)%Capacity;Count--;}
            float start=time[head];
            while(evCount>0&&evTime[evHead]<start){evHead=(evHead+1)%evKind.Length;evCount--;}
        }
        private static void CheckFigure(int figure){if((uint)figure>=Figures)throw new ArgumentOutOfRangeException(nameof(figure));}
        public void SetRoot(int figure,Vector3 pos,Quaternion rot)
        {
            if(Count==0)return;
            CheckFigure(figure);
            int i=Last*Figures+figure;rootPos[i]=standing[i]=pos;rootRot[i]=rot;
        }
        // Between two points a player is drawn on its way, away from its root: that is where a replay has to look for it.
        public void SetStanding(int figure,Vector3 pos)
        {
            if(Count==0)return;
            CheckFigure(figure);standing[Last*Figures+figure]=pos;
        }
        public void SetPart(int figure,int part,Vector3 pos,Quaternion rot,Vector3 scale)
        {
            if(Count==0)return;
            CheckFigure(figure);if((uint)part>=Parts)throw new ArgumentOutOfRangeException(nameof(part));
            int i=(Last*Figures+figure)*Parts+part;partPos[i]=pos;partRot[i]=rot;partScale[i]=scale;
        }
        public void SetTrail(int figure,bool on,float alpha)
        {
            if(Count==0)return;
            CheckFigure(figure);
            int i=Last*Figures+figure;trailOn[i]=on;trailAlpha[i]=alpha;
        }
        public void SetTrailPoint(int figure,int index,Vector3 pos)
        {
            if(Count==0)return;
            CheckFigure(figure);if((uint)index>=TrailPoints)throw new ArgumentOutOfRangeException(nameof(index));
            trailPts[(Last*Figures+figure)*TrailPoints+index]=pos;
        }

        // Events are stamped with the time of the newest frame.
        public void AddContact(int surface,float speed)=>Add(ReplayEventKind.Contact,surface,speed,0);
        public void AddHumanStroke(bool perfect,bool volley,bool boast)
            =>Add(ReplayEventKind.HumanStroke,0,0f,(perfect?StrokePerfect:0)|(volley?StrokeVolley:0)|(boast?StrokeBoast:0));
        public void AddRivalSwing()=>Add(ReplayEventKind.RivalSwing,0,0f,0);
        public void AddPointEnd()=>Add(ReplayEventKind.PointEnd,0,0f,0);
        private void Add(ReplayEventKind kind,int surface,float speed,int flags)
        {
            if(evKind.Length==0)return;
            if(evCount==evKind.Length){evHead=(evHead+1)%evKind.Length;evCount--;}
            int e=(evHead+evCount)%evKind.Length;evCount++;
            evKind[e]=kind;evTime[e]=clock;evSurface[e]=surface;evSpeed[e]=speed;evFlags[e]=flags;
        }
        private int Ev(int i)=>(evHead+i)%evKind.Length;
        public ReplayEventKind EventKind(int i)=>evKind[Ev(i)];
        // Seconds from the oldest frame held, the same axis as Sample.
        public float EventTime(int i)=>Count==0?0f:evTime[Ev(i)]-time[head];
        public int EventSurface(int i)=>evSurface[Ev(i)];
        public float EventSpeed(int i)=>evSpeed[Ev(i)];
        public int EventFlags(int i)=>evFlags[Ev(i)];

        // Fills pose at time seconds from the oldest frame (clamped to 0..Duration): lerp for positions, scales and alpha, slerp for
        // rotations, the nearest frame for flags. False, and pose untouched, when the buffer is empty.
        public bool Sample(float t,ReplayPose pose)
        {
            if(Count==0)return false;
            float duration=Duration;
            int a,b;float f;
            if(t<=0f||Count==1){a=b=Slot(0);f=0f;}
            else if(t>=duration){a=b=Last;f=0f;}
            else
            {
                float abs=time[head]+t;
                int lo=0,hi=Count-2; // largest logical index whose time is <= abs; t<duration, so never the newest frame
                while(lo<hi){int mid=(lo+hi+1)>>1;if(time[Slot(mid)]<=abs)lo=mid;else hi=mid-1;}
                a=Slot(lo);b=Slot(lo+1);
                float span=time[b]-time[a];
                f=span>0f?(abs-time[a])/span:0f;
            }
            int n=f<0.5f?a:b;
            pose.Ball=Vector3.Lerp(ball[a],ball[b],f);pose.BallHidden=ballHidden[n];
            for(int fig=0;fig<Figures;fig++)
            {
                int ra=a*Figures+fig,rb=b*Figures+fig,rn=n*Figures+fig;
                pose.RootPos[fig]=Vector3.Lerp(rootPos[ra],rootPos[rb],f);pose.RootRot[fig]=Quaternion.Slerp(rootRot[ra],rootRot[rb],f);
                pose.TrailOn[fig]=trailOn[rn];pose.TrailAlpha[fig]=Mathf.Lerp(trailAlpha[ra],trailAlpha[rb],f);
                for(int p=0;p<Parts;p++)
                {
                    int pa=ra*Parts+p,pb=rb*Parts+p,po=fig*Parts+p;
                    pose.PartPos[po]=Vector3.Lerp(partPos[pa],partPos[pb],f);pose.PartRot[po]=Quaternion.Slerp(partRot[pa],partRot[pb],f);
                    pose.PartScale[po]=Vector3.Lerp(partScale[pa],partScale[pb],f);
                }
                for(int i=0;i<TrailPoints;i++)
                    pose.TrailPoints[fig*TrailPoints+i]=Vector3.Lerp(trailPts[ra*TrailPoints+i],trailPts[rb*TrailPoints+i],f);
            }
            return true;
        }
    }
}
