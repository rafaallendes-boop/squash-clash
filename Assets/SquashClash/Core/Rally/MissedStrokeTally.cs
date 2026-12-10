using SquashClash.Core.Shot;

namespace SquashClash.Core.Rally
{
    // A match-local tally for the practice offer. Attempts are settled at the end of each point,
    // when a missed serve or a system fault can exclude every attempt in that point.
    public sealed class MissedStrokeTally
    {
        private enum Stroke { Unattributed, Volley, Bounce, Boast }

        private PlayerId server;
        private int startingFaults;
        private long lastLaunch;
        private Stroke? lastStroke;
        private int pointVolleyAttempts, pointBounceAttempts, pointExcludedAttempts;

        public int VolleyLosses { get; private set; }
        public int BounceLosses { get; private set; }
        public int BoastLosses { get; private set; }
        public int ServeLosses { get; private set; }
        public int ReceptionLosses { get; private set; }
        public int UnattributedLosses { get; private set; }
        public int VolleyAttempts { get; private set; }
        public int BounceAttempts { get; private set; }
        public int ExcludedAttempts { get; private set; }
        public int TotalAttempts => VolleyAttempts + BounceAttempts + ExcludedAttempts;

        public bool Qualifies => VolleyLosses >= 3 && (BounceAttempts == 0 ||
            (long)VolleyLosses * BounceAttempts > ((long)BounceLosses + BoastLosses) * VolleyAttempts);

        public void Reset()
        {
            VolleyLosses = BounceLosses = BoastLosses = ServeLosses = ReceptionLosses = UnattributedLosses = 0;
            VolleyAttempts = BounceAttempts = ExcludedAttempts = 0;
            BeginPoint(default, 0);
        }

        public void BeginPoint(PlayerId pointServer, int faults)
        {
            server = pointServer;
            startingFaults = faults;
            lastStroke = null;
            pointVolleyAttempts = pointBounceAttempts = pointExcludedAttempts = 0;
        }

        public void Record(ShotRecord record, Opportunity opportunity, bool volleyCommitted, bool boast)
        {
            bool fault = record.Result == nameof(ShotResult.SystemFault);
            bool noOrder = record.Result == nameof(ShotResult.NoOrder);
            bool volley = noOrder ? volleyCommitted : opportunity == Opportunity.Volley;
            if (fault) pointExcludedAttempts++;
            else if (opportunity == Opportunity.Volley || (noOrder && volleyCommitted)) pointVolleyAttempts++;
            else pointBounceAttempts++;

            lastLaunch = record.LaunchId;
            if (fault || record.Result == nameof(ShotResult.NotEvaluable)) lastStroke = Stroke.Unattributed;
            else if (volley) lastStroke = Stroke.Volley;
            else lastStroke = record.Applied && boast ? Stroke.Boast : Stroke.Bounce;
        }

        public void EndPoint(PlayerId? winner, PointEndCause cause, int shots, ReceptionResult? reception, long launch, int faults)
        {
            bool rivalWon = winner == PlayerId.Rival;
            bool fault = faults != startingFaults;
            // Same predicate as the first-match reception offer.
            bool missedServe = !fault && rivalWon && server == PlayerId.Rival && cause == PointEndCause.DoubleBounce &&
                shots == 0 && reception != ReceptionResult.SystemFault;
            ExcludedAttempts += pointExcludedAttempts;
            if (fault || missedServe) ExcludedAttempts += pointVolleyAttempts + pointBounceAttempts;
            else
            {
                VolleyAttempts += pointVolleyAttempts;
                BounceAttempts += pointBounceAttempts;
            }

            if (!rivalWon) return;
            if (fault) UnattributedLosses++;
            else if (server == PlayerId.Human && cause == PointEndCause.ServiceFault) ServeLosses++;
            else if (missedServe) ReceptionLosses++;
            else
            {
                Stroke? terminal = lastLaunch == launch ? lastStroke : null;
                if (cause == PointEndCause.None || cause == PointEndCause.LaunchFault || reception == ReceptionResult.SystemFault ||
                    reception == ReceptionResult.NotEvaluable || terminal == Stroke.Unattributed)
                {
                    UnattributedLosses++;
                    return;
                }

                // When the rival wins by Tin, Out or NotUp, the striker was the human. A rival
                // return starts a new launch, so an earlier human stroke cannot be terminal.
                if (cause != PointEndCause.DoubleBounce && cause != PointEndCause.Tin &&
                    cause != PointEndCause.Out && cause != PointEndCause.NotUp) terminal = null;
                if (terminal == Stroke.Volley) VolleyLosses++;
                else if (terminal == Stroke.Boast) BoastLosses++;
                else BounceLosses++;
            }
        }
    }
}
