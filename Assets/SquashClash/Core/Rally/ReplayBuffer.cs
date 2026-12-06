using UnityEngine;

namespace SquashClash.Core.Rally
{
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

    public sealed class ReplayBuffer
    {
        public const int Figures=2,Parts=15,TrailPoints=8;
        public const int StrokePerfect=1,StrokeVolley=2,StrokeBoast=4;
        public ReplayBuffer(int capacityFrames,float maxSeconds,int eventCapacity){}
        public int Capacity {get;private set;}
        public float MaxSeconds {get;private set;}
        public int Count {get;private set;}
        public float Duration {get;private set;}
        public int EventCount {get;private set;}
        public void Clear(){}
        public void Append(float dt,Vector3 ballPos,bool ballHidden){}
        public void SetRoot(int figure,Vector3 pos,Quaternion rot){}
        public void SetPart(int figure,int part,Vector3 pos,Quaternion rot,Vector3 scale){}
        public void SetTrail(int figure,bool on,float alpha){}
        public void SetTrailPoint(int figure,int index,Vector3 pos){}
        public void AddContact(int surface,float speed){}
        public void AddHumanStroke(bool perfect,bool volley,bool boast){}
        public void AddRivalSwing(){}
        public void AddPointEnd(){}
        public ReplayEventKind EventKind(int i)=>ReplayEventKind.Contact;
        public float EventTime(int i)=>0f;
        public int EventSurface(int i)=>0;
        public float EventSpeed(int i)=>0f;
        public int EventFlags(int i)=>0;
        public bool Sample(float time,ReplayPose pose)=>false;
    }
}
