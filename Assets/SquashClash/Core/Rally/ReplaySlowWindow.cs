namespace SquashClash.Core.Rally
{
    // Replay PR 6 (spec 2026-12-07-repeticion-pr6-camara-lenta-automatica, sections 3 and 5.1): where the automatic slow motion of a replay runs. Pure: it reads the
    // events of a buffer once, by index (events share the time of their frame, so the index is the order), and allocates nothing.
    //   iEnd    = index of the first PointEnd
    //   iAnchor = the largest index below iEnd of a HumanStroke (an applied stroke of the human: a confirmed contact)
    //   from    = max(0, time(iAnchor) - before)
    //   to      = min(time(iEnd), time(iAnchor) + maxAfter, Duration)
    // No window (false, from and to NaN) without a PointEnd, without an anchor, or when to - from is not positive.
    public static class ReplaySlowWindow
    {
        public static bool Find(ReplayBuffer buffer,float before,float maxAfter,out float from,out float to)
        {
            from=float.NaN;to=float.NaN;
            if(buffer==null||buffer.Count==0)return false;
            int end=-1;
            for(int i=0;i<buffer.EventCount;i++)if(buffer.EventKind(i)==ReplayEventKind.PointEnd){end=i;break;}
            if(end<0)return false;
            int anchor=-1;
            for(int i=0;i<end;i++)if(buffer.EventKind(i)==ReplayEventKind.HumanStroke)anchor=i;
            if(anchor<0)return false;
            float at=buffer.EventTime(anchor);
            float start=at-before>0f?at-before:0f;
            float stop=buffer.EventTime(end);
            if(at+maxAfter<stop)stop=at+maxAfter;
            if(buffer.Duration<stop)stop=buffer.Duration;
            if(!(stop-start>0f))return false;
            from=start;to=stop;
            return true;
        }
    }
}
