using System;
using NUnit.Framework;
using SquashClash.Core.Rally;
using Unity.Profiling;
using UnityEngine;
namespace SquashClash.Core.Tests.Rally
{
    // Replay ring buffer (spec 2026-12-04-repeticion-mejor-punto, §2 and §5 item 2): last N frames, 40 s cap, interpolated sampling, no GC.
    public sealed class ReplayBufferTests
    {
        private const float Cap=40f;
        // Frame k: ball x = k, one figure marker so interpolation of every field can be read back.
        private static void Frame(ReplayBuffer b,float dt,float x,bool hidden=false)
        {
            b.Append(dt,new Vector3(x,0,0),hidden);
            for(int f=0;f<ReplayBuffer.Figures;f++)
            {
                b.SetRoot(f,new Vector3(x,f,0),Quaternion.identity);
                for(int p=0;p<ReplayBuffer.Parts;p++)b.SetPart(f,p,new Vector3(x,p,0),Quaternion.identity,Vector3.one);
                b.SetTrail(f,false,0f);
                for(int i=0;i<ReplayBuffer.TrailPoints;i++)b.SetTrailPoint(f,i,new Vector3(x,i,0));
            }
        }

        // A replay looks for a player where it is drawn: on its root, unless the recorder says otherwise for that frame.
        [Test] public void ReadPositions_GivesWhereThePlayerStands()
        {
            var b=new ReplayBuffer(4,40f,8);
            for(int i=0;i<6;i++)
            {
                b.Append(1f/60,Vector3.zero,false);
                for(int f=0;f<2;f++)b.SetRoot(f,new Vector3(i,f,0),Quaternion.identity);
                if(i==4)b.SetStanding(1,new Vector3(9,1,3));
            }
            b.ReadPositions(2,out _,out var human,out var rival);
            Assert.That(human,Is.EqualTo(new Vector3(4,0,0)));Assert.That(rival,Is.EqualTo(new Vector3(9,1,3)),"told for this frame");
            b.ReadPositions(3,out _,out human,out rival);
            Assert.That(rival,Is.EqualTo(new Vector3(5,1,0)),"and back on its root in the next one");
            var pose=new ReplayPose();b.Sample(b.FrameTime(2),pose);Assert.That(pose.RootPos[1],Is.EqualTo(new Vector3(4,1,0)),"what is played back does not change");
        }

        [Test] public void NewBuffer_IsEmpty()
        {
            var b=new ReplayBuffer(8,Cap,4);
            Assert.That(b.Capacity,Is.EqualTo(8));Assert.That(b.MaxSeconds,Is.EqualTo(Cap));
            Assert.That(b.Count,Is.EqualTo(0));Assert.That(b.Duration,Is.EqualTo(0f));Assert.That(b.EventCount,Is.EqualTo(0));
            Assert.That(b.Sample(0f,new ReplayPose()),Is.False);
        }

        [Test] public void Ring_KeepsTheLastNFrames()
        {
            var b=new ReplayBuffer(5,Cap,4);var pose=new ReplayPose();
            for(int i=0;i<8;i++)Frame(b,0.1f,i);
            Assert.That(b.Count,Is.EqualTo(5));
            Assert.That(b.Sample(0f,pose),Is.True);Assert.That(pose.Ball.x,Is.EqualTo(3f));
            b.Sample(b.Duration,pose);Assert.That(pose.Ball.x,Is.EqualTo(7f));
            Assert.That(b.Duration,Is.EqualTo(0.4f).Within(1e-5f),"4 steps between 5 frames");
        }
        [Test] public void Ring_KeepsEveryFrameInOrderAfterManyWraps()
        {
            var b=new ReplayBuffer(7,Cap,4);var pose=new ReplayPose();
            for(int i=0;i<100;i++)Frame(b,0.5f,i);
            for(int k=0;k<7;k++){b.Sample(k*0.5f,pose);Assert.That(pose.Ball.x,Is.EqualTo(93f+k).Within(1e-4f),"frame "+k);}
        }

        [Test] public void Sample_InterpolatesPositionsScalesAndAlpha_AndSlerpsRotations()
        {
            var b=new ReplayBuffer(8,Cap,4);var pose=new ReplayPose();
            b.Append(1f,new Vector3(0,0,0),false);
            b.SetRoot(1,new Vector3(0,0,0),Quaternion.identity);
            b.SetPart(1,3,new Vector3(0,0,0),Quaternion.identity,new Vector3(1,1,1));
            b.SetTrail(1,true,0f);b.SetTrailPoint(1,2,new Vector3(0,0,0));
            b.Append(1f,new Vector3(10,0,0),false);
            b.SetRoot(1,new Vector3(4,0,0),Quaternion.Euler(0,90,0));
            b.SetPart(1,3,new Vector3(0,8,0),Quaternion.Euler(90,0,0),new Vector3(3,3,3));
            b.SetTrail(1,true,1f);b.SetTrailPoint(1,2,new Vector3(0,0,6));
            Assert.That(b.Sample(0.5f,pose),Is.True);
            Assert.That(pose.Ball.x,Is.EqualTo(5f).Within(1e-4f));
            Assert.That(pose.RootPos[1].x,Is.EqualTo(2f).Within(1e-4f));
            Assert.That(Quaternion.Angle(pose.RootRot[1],Quaternion.Euler(0,45,0)),Is.LessThan(0.01f));
            int part=1*ReplayBuffer.Parts+3;
            Assert.That(pose.PartPos[part].y,Is.EqualTo(4f).Within(1e-4f));
            Assert.That(Quaternion.Angle(pose.PartRot[part],Quaternion.Euler(45,0,0)),Is.LessThan(0.01f));
            Assert.That(pose.PartScale[part].x,Is.EqualTo(2f).Within(1e-4f));
            Assert.That(pose.TrailAlpha[1],Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(pose.TrailPoints[1*ReplayBuffer.TrailPoints+2].z,Is.EqualTo(3f).Within(1e-4f));
        }
        [Test] public void Sample_InterpolatesBetweenUnevenSteps()
        {
            var b=new ReplayBuffer(8,Cap,4);var pose=new ReplayPose();
            Frame(b,0f,0);Frame(b,0.1f,10);Frame(b,0.3f,50);
            b.Sample(0.1f,pose);Assert.That(pose.Ball.x,Is.EqualTo(10f).Within(1e-3f));
            b.Sample(0.25f,pose);Assert.That(pose.Ball.x,Is.EqualTo(30f).Within(1e-3f),"halfway through the 0.3 s step");
        }
        [Test] public void Sample_FlagsTakeTheNearestFrame()
        {
            var b=new ReplayBuffer(8,Cap,4);var pose=new ReplayPose();
            Frame(b,1f,0,false);Frame(b,1f,1,true);
            b.SetTrail(0,true,1f);
            b.Sample(0.4f,pose);Assert.That(pose.BallHidden,Is.False);Assert.That(pose.TrailOn[0],Is.False);
            b.Sample(0.6f,pose);Assert.That(pose.BallHidden,Is.True);Assert.That(pose.TrailOn[0],Is.True);
        }
        [Test] public void Sample_ClampsAtBothEnds()
        {
            var b=new ReplayBuffer(8,Cap,4);var pose=new ReplayPose();
            Frame(b,0.5f,2);Frame(b,0.5f,4);
            b.Sample(-10f,pose);Assert.That(pose.Ball.x,Is.EqualTo(2f));
            b.Sample(99f,pose);Assert.That(pose.Ball.x,Is.EqualTo(4f));
        }
        [Test] public void Sample_OfASingleFrameReturnsIt()
        {
            var b=new ReplayBuffer(8,Cap,4);var pose=new ReplayPose();
            Frame(b,0.5f,7);
            Assert.That(b.Sample(3f,pose),Is.True);Assert.That(pose.Ball.x,Is.EqualTo(7f));Assert.That(b.Duration,Is.EqualTo(0f));
        }

        [Test] public void DurationCap_DropsTheOldestFrames()
        {
            var b=new ReplayBuffer(100,1f,4);var pose=new ReplayPose();
            for(int i=0;i<10;i++)Frame(b,0.25f,i);
            Assert.That(b.Count,Is.EqualTo(5),"span of exactly the cap is kept");
            Assert.That(b.Duration,Is.EqualTo(1f).Within(1e-5f));
            b.Sample(0f,pose);Assert.That(pose.Ball.x,Is.EqualTo(5f));
            b.Sample(b.Duration,pose);Assert.That(pose.Ball.x,Is.EqualTo(9f));
        }
        [Test] public void DurationCap_DropsSeveralFramesAtOnceAfterALongStep()
        {
            var b=new ReplayBuffer(100,1f,4);var pose=new ReplayPose();
            for(int i=0;i<4;i++)Frame(b,0.25f,i);
            Frame(b,0.9f,4);
            Assert.That(b.Duration,Is.LessThanOrEqualTo(1f+1e-5f));
            b.Sample(b.Duration,pose);Assert.That(pose.Ball.x,Is.EqualTo(4f));
            b.Sample(0f,pose);Assert.That(pose.Ball.x,Is.EqualTo(3f),"frames 0-2 fell out: frame 2 is 1.15 s back, frame 3 is 0.9 s");
        }
        [Test] public void DurationCap_NeverEmptiesTheBuffer()
        {
            var b=new ReplayBuffer(10,0.1f,4);
            Frame(b,0f,1);Frame(b,5f,2);
            Assert.That(b.Count,Is.EqualTo(1));
        }
        [Test] public void DefaultSizing_FortySecondsAt60Fps_KeepsTheWholeSpan()
        {
            var b=new ReplayBuffer(60*40+8,Cap,64);
            for(int i=0;i<60*50;i++)Frame(b,1f/60f,i);
            Assert.That(b.Duration,Is.LessThanOrEqualTo(Cap+1e-3f));
            Assert.That(b.Duration,Is.GreaterThan(Cap-0.05f));
        }

        [Test] public void Events_AreStampedWithTheCurrentTimeAndReadBack()
        {
            var b=new ReplayBuffer(16,Cap,8);
            Frame(b,0.1f,0);Frame(b,0.2f,1);
            b.AddContact(3,12.5f);
            Frame(b,0.2f,2);
            b.AddHumanStroke(true,false,true);
            b.AddRivalSwing();
            b.AddPointEnd();
            Assert.That(b.EventCount,Is.EqualTo(4));
            Assert.That(b.EventKind(0),Is.EqualTo(ReplayEventKind.Contact));
            Assert.That(b.EventSurface(0),Is.EqualTo(3));Assert.That(b.EventSpeed(0),Is.EqualTo(12.5f));
            Assert.That(b.EventTime(0),Is.EqualTo(0.2f).Within(1e-5f),"relative to the oldest frame");
            Assert.That(b.EventKind(1),Is.EqualTo(ReplayEventKind.HumanStroke));
            Assert.That(b.EventFlags(1),Is.EqualTo(ReplayBuffer.StrokePerfect|ReplayBuffer.StrokeBoast));
            Assert.That(b.EventTime(1),Is.EqualTo(0.4f).Within(1e-5f));
            Assert.That(b.EventKind(2),Is.EqualTo(ReplayEventKind.RivalSwing));
            Assert.That(b.EventKind(3),Is.EqualTo(ReplayEventKind.PointEnd));
        }
        [Test] public void Events_FollowTheTrimmingOfFrames()
        {
            var b=new ReplayBuffer(100,1f,16);
            for(int i=0;i<10;i++){Frame(b,0.25f,i);b.AddContact(i,i);}
            Assert.That(b.EventCount,Is.EqualTo(5),"events older than the oldest kept frame are gone");
            Assert.That(b.EventSurface(0),Is.EqualTo(5));Assert.That(b.EventTime(0),Is.EqualTo(0f).Within(1e-5f));
            Assert.That(b.EventSurface(4),Is.EqualTo(9));Assert.That(b.EventTime(4),Is.EqualTo(1f).Within(1e-5f));
        }
        [Test] public void Events_RingKeepsTheLastOnes()
        {
            var b=new ReplayBuffer(100,Cap,3);
            Frame(b,0.1f,0);
            for(int i=0;i<5;i++)b.AddContact(i,i);
            Assert.That(b.EventCount,Is.EqualTo(3));
            Assert.That(b.EventSurface(0),Is.EqualTo(2));Assert.That(b.EventSurface(2),Is.EqualTo(4));
        }

        [Test] public void Clear_EmptiesFramesAndEventsAndRestartsTime()
        {
            var b=new ReplayBuffer(8,Cap,4);var pose=new ReplayPose();
            for(int i=0;i<12;i++){Frame(b,0.1f,i);b.AddContact(0,1f);}
            b.Clear();
            Assert.That(b.Count,Is.EqualTo(0));Assert.That(b.Duration,Is.EqualTo(0f));Assert.That(b.EventCount,Is.EqualTo(0));
            Assert.That(b.Sample(0f,pose),Is.False);
            Frame(b,0.3f,42);b.AddContact(1,1f);
            Assert.That(b.Count,Is.EqualTo(1));
            Assert.That(b.EventTime(0),Is.EqualTo(0f),"time restarted");
            b.Sample(0f,pose);Assert.That(pose.Ball.x,Is.EqualTo(42f));
        }

        // Record allocations on this thread so a collection cannot hide them.
        private static int MeasureAllocations(bool allocate)
        {
            var b=new ReplayBuffer(200,Cap,32);var pose=new ReplayPose();
            for(int i=0;i<500;i++){Frame(b,1f/60f,i);b.AddContact(1,2f);b.AddHumanStroke(true,true,true);}
            b.Sample(1f,pose);
            using var recorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "GC.Alloc", 64,
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            for(int i=0;i<20000;i++)
            {
                Frame(b,1f/60f,i);
                if(i%7==0)b.AddContact(i&3,3f);
                if(i%11==0)b.AddHumanStroke(true,false,true);
                if(i%13==0)b.AddRivalSwing();
                if(i%17==0)b.AddPointEnd();
                b.Sample((i%100)*0.01f,pose);
                if (allocate && i == 10000)
                    GC.KeepAlive(new byte[4 * 1024 * 1024]);
            }
            recorder.Stop();
            Assert.That(recorder.Valid, Is.True, "GC.Alloc recorder must be available");
            return recorder.Count;
        }
        [Test] public void Append_AllocatesNothing_InSteadyState()
        {
            Assert.That(MeasureAllocations(false), Is.Zero, "Append, Set*, Add* and Sample allocate nothing once warm");
        }
        [Test] public void AllocationCounter_SeesADeliberateAllocation_PositiveControl()
        {
            Assert.That(MeasureAllocations(true), Is.GreaterThan(0), "the same window records a deliberate allocation");
        }

        [Test] public void Constructor_RejectsOutOfRangeArguments()
        {
            Assert.Throws<ArgumentOutOfRangeException>(()=>new ReplayBuffer(1,Cap,4));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new ReplayBuffer(0,Cap,4));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new ReplayBuffer(8,0f,4));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new ReplayBuffer(8,-1f,4));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new ReplayBuffer(8,Cap,0));
            Assert.DoesNotThrow(()=>new ReplayBuffer(2,0.1f,1));
        }
        [Test] public void Setters_RejectIndicesOutOfRange()
        {
            var b=new ReplayBuffer(4,Cap,4);
            Frame(b,0.1f,0);
            var v=Vector3.zero;var q=Quaternion.identity;
            foreach(int f in new[]{-1,ReplayBuffer.Figures})
            {
                Assert.Throws<ArgumentOutOfRangeException>(()=>b.SetRoot(f,v,q),"root "+f);
                Assert.Throws<ArgumentOutOfRangeException>(()=>b.SetPart(f,0,v,q,v),"part figure "+f);
                Assert.Throws<ArgumentOutOfRangeException>(()=>b.SetTrail(f,true,1f),"trail "+f);
                Assert.Throws<ArgumentOutOfRangeException>(()=>b.SetTrailPoint(f,0,v),"trail point figure "+f);
            }
            foreach(int p in new[]{-1,ReplayBuffer.Parts})Assert.Throws<ArgumentOutOfRangeException>(()=>b.SetPart(0,p,v,q,v),"part "+p);
            foreach(int i in new[]{-1,ReplayBuffer.TrailPoints})Assert.Throws<ArgumentOutOfRangeException>(()=>b.SetTrailPoint(0,i,v),"point "+i);
            Assert.DoesNotThrow(()=>b.SetPart(ReplayBuffer.Figures-1,ReplayBuffer.Parts-1,v,q,v));
            Assert.DoesNotThrow(()=>b.SetTrailPoint(ReplayBuffer.Figures-1,ReplayBuffer.TrailPoints-1,v));
        }
        [Test] public void Setters_NeverTouchANeighbouringFrame_AtTheEdgeIndices()
        {
            var b=new ReplayBuffer(4,Cap,4);var pose=new ReplayPose();
            Frame(b,1f,1);Frame(b,1f,2);
            b.SetPart(ReplayBuffer.Figures-1,ReplayBuffer.Parts-1,new Vector3(99,0,0),Quaternion.identity,Vector3.one);
            b.Sample(0f,pose);
            Assert.That(pose.PartPos[ReplayBuffer.Figures*ReplayBuffer.Parts-1].x,Is.EqualTo(1f),"the first frame keeps its own value");
            b.Sample(1f,pose);
            Assert.That(pose.PartPos[ReplayBuffer.Figures*ReplayBuffer.Parts-1].x,Is.EqualTo(99f));
        }
        [Test] public void EventTime_OnAnEmptyBuffer_IsZero()
        {
            var b=new ReplayBuffer(8,Cap,4);
            Frame(b,0.5f,0);Frame(b,0.5f,1);b.AddContact(1,1f);
            Assert.That(b.EventTime(0),Is.EqualTo(0.5f).Within(1e-5f));
            b.Clear();
            Assert.That(b.EventTime(0),Is.EqualTo(0f),"no stale frame time is read");
        }
        [Test] public void Sample_NearTheNewestFrame_NeverReadsPastTheHeldFrames()
        {
            // A full ring that has wrapped: reading one past the newest would hit the oldest slot's data.
            var b=new ReplayBuffer(4,Cap,4);var pose=new ReplayPose();
            for(int i=0;i<9;i++)Frame(b,1f,i);
            b.Sample(2.999f,pose);
            Assert.That(pose.Ball.x,Is.EqualTo(8f).Within(0.01f));
            Assert.That(pose.RootPos[0].x,Is.EqualTo(8f).Within(0.01f));
        }
    }
}
