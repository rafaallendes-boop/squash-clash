using System;
using NUnit.Framework;
using SquashClash.Core.Rally;
using Unity.Profiling;
using UnityEngine;
namespace SquashClash.Core.Tests.Rally
{
    // Replay PR 6 (spec 2026-12-07-repeticion-pr6-camara-lenta-automatica, sections 3, 5.1 and 6): where the automatic slow motion starts and ends.
    // Synthetic buffers: one frame every 0.25 s (exact in a float), so the time of frame k is k/4 and events are stamped with the time of the newest frame.
    // a1, a2, a3 are new behavior (N): RED by assertion. a4 and a5 are guards (G): a4 passes with the neutral body, a5 only means something after GREEN.
    public sealed class ReplaySlowWindowTests
    {
        private const float Dt=.25f,Before=.5f,MaxAfter=2f;
        private enum K {Stroke,Rival,End,Contact}
        // frames: number of frames; events: (frame index, kind) in the order they are added (several on one frame share its time).
        private static ReplayBuffer Make(int frames,params (int frame,K kind)[] events)
        {
            var b=new ReplayBuffer(frames+4,40f,64);int e=0;
            for(int k=0;k<frames;k++)
            {
                b.Append(Dt,new Vector3(k,0,0),false);
                for(int f=0;f<ReplayBuffer.Figures;f++)
                {
                    b.SetRoot(f,new Vector3(k,f,0),Quaternion.identity);
                    for(int p=0;p<ReplayBuffer.Parts;p++)b.SetPart(f,p,new Vector3(k,p,0),Quaternion.identity,Vector3.one);
                    b.SetTrail(f,false,0f);for(int i=0;i<ReplayBuffer.TrailPoints;i++)b.SetTrailPoint(f,i,new Vector3(k,i,0));
                }
                while(e<events.Length&&events[e].frame==k)
                {
                    switch(events[e].kind)
                    {
                        case K.Stroke:b.AddHumanStroke(true,false,false);break;
                        case K.Rival:b.AddRivalSwing();break;
                        case K.End:b.AddPointEnd();break;
                        default:b.AddContact(0,6f);break;
                    }
                    e++;
                }
            }
            Assert.That(e,Is.EqualTo(events.Length),"fixture: every event sits on a frame that exists");
            return b;
        }
        private static void AssertWindow(ReplayBuffer b,float from,float to,string why)
        {
            bool found=ReplaySlowWindow.Find(b,Before,MaxAfter,out float f,out float t);
            Assert.That(found,Is.True,why+": a window is found");
            Assert.That(f,Is.EqualTo(from).Within(1e-4f),why+": from");Assert.That(t,Is.EqualTo(to).Within(1e-4f),why+": to");
        }

        // a1 (N). The anchor is the last human stroke BEFORE the point end by index, even though a rival swing comes after it.
        [Test] public void Anchor_IsTheLastHumanStrokeBeforeThePointEnd_EvenWithARivalSwingAfterIt()
        {
            // 41 frames, Duration 10 s. Strokes at 2.0 and 5.0, rival swings at 3.0 and 5.5, point end at 6.0.
            var b=Make(41,(8,K.Stroke),(12,K.Rival),(20,K.Stroke),(22,K.Rival),(24,K.End));
            Assert.That(b.Duration,Is.EqualTo(10f).Within(1e-4f),"fixture: 10 s");
            AssertWindow(b,5f-Before,6f,"anchor at 5.0 s, not the stroke at 2.0 s and not the rival swing at 5.5 s");
        }

        // a2 (N). Index order, not time: a stroke stamped like the point end is the anchor only if it was added before it.
        [Test] public void Order_IsByIndex_WhenTheTimesAreEqual()
        {
            // The earlier stroke (2.5 s) is the anchor: the one with the same time as the end but a bigger index is not.
            var after=Make(41,(10,K.Stroke),(16,K.End),(16,K.Stroke));
            Assert.That(after.EventTime(1),Is.EqualTo(after.EventTime(2)).Within(0f),"fixture: the end and the later stroke share their time");
            AssertWindow(after,2.5f-Before,4f,"a stroke after the end by index is not the anchor");
            // The same time, the stroke first: it is the anchor.
            var before=Make(41,(10,K.Stroke),(16,K.Stroke),(16,K.End));
            AssertWindow(before,4f-Before,4f,"a stroke before the end by index, with the same time, is the anchor");
        }

        // a3 (N). from never below 0; to is the smallest of the point end, anchor + 2.0 and Duration, one case each.
        // Round 3 (finding 5), a limit of the Duration case: through ReplayBuffer's own API an event is stamped with the time of the newest frame, so a PointEnd can never be later than Duration
        // (PointEnd <= Duration is an invariant of the buffer). That case therefore ties the end with Duration on the last frame: it checks the value, but it cannot tell the Duration clamp
        // from the point-end clamp, and the clamp in Find that uses Duration is not discriminated in isolation by any test.
        [Test] public void From_NeverBelowZero()
        {
            var b=Make(41,(1,K.Stroke),(4,K.End));  // anchor 0.25 s: 0.25 - 0.5 < 0
            AssertWindow(b,0f,1f,"from is clamped to 0");
        }
        [Test] public void To_IsThePointEnd_WhenItComesFirst()
        {
            var b=Make(41,(8,K.Stroke),(12,K.End));  // anchor 2.0, end 3.0, cap 4.0
            AssertWindow(b,1.5f,3f,"the end is before the cap");
        }
        [Test] public void To_IsTheCap_WhenThePointEndComesLater()
        {
            var b=Make(41,(8,K.Stroke),(30,K.End));  // anchor 2.0, end 7.5, cap 4.0
            AssertWindow(b,1.5f,4f,"the cap (anchor + 2.0 s) is before the end");
        }
        [Test] public void To_IsDuration_WhenThePointEndIsOnTheLastFrameAndTheCapIsBeyond()
        {
            var b=Make(41,(36,K.Stroke),(40,K.End)); // anchor 9.0, cap 11.0 > Duration 10.0 = the end (the end can never be past Duration)
            Assert.That(b.Duration,Is.EqualTo(10f).Within(1e-4f));
            AssertWindow(b,8.5f,b.Duration,"Duration, which is also the time of the end on the last frame");
        }

        // a4 (G with the neutral body). No window: no throw, false.
        [Test] public void NoWindow_Cases()
        {
            float f,t;
            Assert.That(ReplaySlowWindow.Find(Make(41,(8,K.Rival),(12,K.Rival),(16,K.End)),Before,MaxAfter,out f,out t),Is.False,"(i) only rival swings before the end");
            Assert.That(ReplaySlowWindow.Find(Make(41,(16,K.End)),Before,MaxAfter,out f,out t),Is.False,"(ii) no stroke at all");
            Assert.That(ReplaySlowWindow.Find(Make(41,(8,K.Stroke),(12,K.Contact)),Before,MaxAfter,out f,out t),Is.False,"(iii) a stroke and no point end");
            Assert.That(ReplaySlowWindow.Find(Make(41,(8,K.End),(12,K.Stroke)),Before,MaxAfter,out f,out t),Is.False,"(iv) a stroke only after the end");
            Assert.That(ReplaySlowWindow.Find(Make(41,(0,K.Stroke),(0,K.End)),Before,MaxAfter,out f,out t),Is.False,"(v) the anchor and the end at instant 0: w = 0");
            Assert.That(ReplaySlowWindow.Find(null,Before,MaxAfter,out f,out t),Is.False,"no buffer");
            Assert.That(ReplaySlowWindow.Find(new ReplayBuffer(8,40f,4),Before,MaxAfter,out f,out t),Is.False,"an empty buffer");
        }

        // a5 (G). Count allocation samples on this thread so a collection cannot hide them.
        // The event ring is full (512 events, the recorder's capacity) and has wrapped: the worst case of the scan.
        // Round 3 (finding 5): the measured loop must walk the branch that DOES find a window (the one that reads the anchor and clamps), so it also returns how many calls found one.
        private static int MeasureAllocations(bool allocate, out int found)
        {
            var b=new ReplayBuffer(1500,40f,512);
            for(int k=0;k<1400;k++)
            {
                b.Append(.01f,new Vector3(k,0,0),false);
                if(k%3==0)b.AddContact(0,6f);if(k%7==0)b.AddHumanStroke(true,false,false);if(k%11==0)b.AddRivalSwing();if(k==1399)b.AddPointEnd();
            }
            for(int i=0;i<10;i++)ReplaySlowWindow.Find(b,Before,MaxAfter,out _,out _);
            found = 0;
            using var recorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "GC.Alloc", 64,
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            for(int i=0;i<20000;i++)
            {
                if(ReplaySlowWindow.Find(b,Before,MaxAfter,out float f,out float t)&&t>f)found++;
                if (allocate && i == 10000)
                    GC.KeepAlive(new byte[4 * 1024 * 1024]);
            }
            recorder.Stop();
            Assert.That(recorder.Valid, Is.True, "GC.Alloc recorder must be available");
            return recorder.Count;
        }
        [Test] public void Find_AllocatesNothing()
        {
            int allocations = MeasureAllocations(false, out int found);
            Assert.That(found,Is.EqualTo(20000),"not vacuous: every measured call went through the branch that finds a window");
            Assert.That(allocations, Is.Zero, "Find allocates nothing once warm");
        }
        [Test] public void AllocationCounter_SeesADeliberateAllocation_PositiveControl()
        {
            Assert.That(MeasureAllocations(true, out int found), Is.GreaterThan(0), "the same window records a deliberate allocation");
            Assert.That(found, Is.EqualTo(20000));
        }
    }
}
