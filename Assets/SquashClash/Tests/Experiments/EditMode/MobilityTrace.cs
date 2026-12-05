using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using UnityEngine;

namespace SquashClash.Experiments.EditMode
{
    // RallySim creates its authoritative ball first. Other factory requests are predictions.
    internal sealed class MobilityTrace : IBallSimulationFactory, IDisposable
    {
        private readonly AnalyticBallSimulationFactory factory = new AnalyticBallSimulationFactory(Physics.bounceThreshold);
        private readonly MemoryStream data = new MemoryStream();
        private readonly BinaryWriter writer;
        private bool attached;
        internal RallySim Match { get; set; }
        internal long Samples { get; private set; }
        public string Name => factory.Name;
        public int LiveInstances => factory.LiveInstances;

        internal MobilityTrace() { writer = new BinaryWriter(data); }

        public IBallSimulation Create(PhysicsParams physics, CourtDimensions court)
        {
            var ball = factory.Create(physics, court);
            if (attached) return ball;
            attached = true;
            return new ObservedBall(ball, this);
        }

        private void Write(Vector3 v) { writer.Write(v.x); writer.Write(v.y); writer.Write(v.z); }

        private void State(bool reset, BallState state)
        {
            writer.Write(reset);
            writer.Write(state.Step);
            Write(state.Position);
            Write(state.Velocity);
        }

        private void Body(PlayerBody body, FatigueState energy)
        {
            writer.Write(body.Position.x);
            writer.Write(body.Position.y);
            writer.Write(body.Velocity.x);
            writer.Write(body.Velocity.y);
            writer.Write(energy.Energy);
        }

        internal string Finish(MatchOutcome match)
        {
            // The last step precedes recovery. Include closed points and the racket contact decisions as well.
            foreach (var point in match.Points)
            {
                writer.Write((int)point.End);
                writer.Write((int)point.Cause);
                writer.Write(point.Winner.HasValue ? (int)point.Winner.Value : -1);
                writer.Write(point.Shots);
                writer.Write(point.Steps);
                writer.Write(point.HumanFatigue.AfterRecovery);
                writer.Write(point.RivalFatigue.AfterRecovery);
                writer.Write(point.Receptions.Count);
                foreach (var r in point.Receptions)
                {
                    writer.Write((int)r.Who);
                    writer.Write((int)r.Result);
                    writer.Write(r.ContactStep);
                    Write(r.ContactPoint);
                    writer.Write(r.SlackS);
                }
            }
            writer.Flush();
            data.Position = 0;
            using var hash = SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }

        public void Dispose() => writer.Dispose();

        private sealed class ObservedBall : IBallSimulation
        {
            private readonly IBallSimulation ball;
            private readonly MobilityTrace trace;
            internal ObservedBall(IBallSimulation ball, MobilityTrace trace) { this.ball = ball; this.trace = trace; }
            public BackendCapabilities Capabilities => ball.Capabilities;
            public BallState State => ball.State;
            public void Reset(in BallState initial) { ball.Reset(initial); trace.State(true, ball.State); }
            public void Step(List<ContactEvent> contacts)
            {
                ball.Step(contacts);
                trace.State(false, ball.State);
                trace.Body(trace.Match.Human, trace.Match.HumanEnergy);
                trace.Body(trace.Match.Rival, trace.Match.RivalEnergy);
                trace.writer.Write(contacts.Count);
                foreach (var contact in contacts)
                {
                    trace.writer.Write((int)contact.Surface);
                    trace.writer.Write(contact.Step);
                    trace.writer.Write(contact.TimeInStep);
                    trace.Write(contact.Point);
                }
                trace.Samples++;
            }
            public void Dispose() => ball.Dispose();
        }
    }
}
