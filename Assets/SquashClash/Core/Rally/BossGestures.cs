using System;

namespace SquashClash.Core.Rally
{
    // Boss gestures (spec 2026-12-22-jefes-personalidad, §3): who has gestures of his own and the curves of the one he makes while he waits
    // for the human's serve. View data only: nothing in the rally reads it. Santi Tongoy is the first; the others keep the common gestures.
    public static class BossGestures
    {
        // Off, every figure looks as it does without this file.
        public static bool Enabled { get; set; } = true;
        // Inside the 3 s pause of the human's serve: after the point's reaction and before the pause runs out.
        public const double WaitFrom = 1.1, WaitUntil = 2.3;
        // He usually reaches the T about a second after the point: the gesture waits for him this long, and is still whole.
        public const double LatestStart = 1.35;
        // Pauses of the human's serve that pass between two gestures.
        public const int PausesBetween = 2;
        private const double RiseSeconds = .22, FallSeconds = .24, TapSeconds = .24;

        public static bool Has(RivalPersonaId id) => Enabled && id == RivalPersonaId.OwnsTheT;
        public static bool Has(CareerStage stage) => Has(RivalPersona.For(stage)?.Id ?? RivalPersonaId.None);

        // How far the pose is in, for a gesture that began at `start`: 0 outside its window, 1 while he points.
        public static float Wait(double elapsed, double start) => MatchIntroTimeline.Ramp(elapsed, start, start + RiseSeconds) *
            (1 - MatchIntroTimeline.Ramp(elapsed, WaitUntil - FallSeconds, WaitUntil));
        // Two taps toward the floor, once the racket points at it.
        public static float Tap(double elapsed, double start) => Taps(elapsed - start - RiseSeconds);
        public static float Taps(double since) => since <= 0 || since >= 2 * TapSeconds ? 0 : (float)(.5 - .5 * Math.Cos(2 * Math.PI * since / TapSeconds));
    }

    // One frame of the pause between points, as the waiting gesture needs it. Point and Game are those of the point to come.
    public struct BossWaitFrame
    {
        public RivalPersonaId Persona;
        public MatchScore Match;
        public int Point, Game;
        public bool HumanServePause, Still, ClockRunning;
        public double Elapsed;
    }

    // When the waiting gesture plays: in the first pause of the human's serve of each game that finds the rival standing still in time. Serving,
    // pausing or moving cuts it at once, and a cut gesture does not come back.
    public sealed class BossWaitGesture
    {
        public float Weight { get; private set; }
        public float Tap { get; private set; }
        private MatchScore match;
        private double start;
        private int point = -1, shownGame, pausesSince;
        private bool decided, cut, playing;

        public void Update(in BossWaitFrame frame)
        {
            Weight = Tap = 0;
            if (!frame.HumanServePause || !BossGestures.Has(frame.Persona)) return;
            if (!ReferenceEquals(frame.Match, match)) { match = frame.Match; point = -1; shownGame = 0; pausesSince = BossGestures.PausesBetween; }
            if (frame.Point != point)
            {
                if (point >= 0) pausesSince++;
                point = frame.Point; decided = cut = playing = false;
            }
            if (!frame.ClockRunning) cut = true;
            if (cut) return;
            if (!decided && frame.Elapsed >= BossGestures.WaitFrom && (frame.Still || frame.Elapsed > BossGestures.LatestStart))
            {
                decided = true;
                playing = frame.Elapsed <= BossGestures.LatestStart && frame.Game != shownGame && pausesSince >= BossGestures.PausesBetween;
                if (playing) { start = frame.Elapsed; shownGame = frame.Game; pausesSince = -1; }
            }
            if (!playing) return;
            if (!frame.Still) { cut = true; return; }
            Weight = BossGestures.Wait(frame.Elapsed, start);
            Tap = BossGestures.Tap(frame.Elapsed, start);
        }
    }
}
