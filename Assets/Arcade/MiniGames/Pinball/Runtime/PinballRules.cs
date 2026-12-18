using System;
using Arcade.Core;
using UnityEngine;

namespace Arcade.Pinball
{
    public enum BallState { Ready, Running, Returning, Paused, Finished }

    public sealed class PinballRules
    {
        readonly PinballConfiguration c;
        readonly Guid id = Guid.NewGuid();
        BallState prior;
        float delay;
        bool usedSave;
        public BallState State { get; private set; } = BallState.Ready;
        public int Balls { get; private set; }
        public float Seconds { get; private set; }
        public float Shield { get; private set; }
        public bool Saved { get; private set; }
        public PinballScore Score { get; }
        public GameResult Result { get; private set; }

        public PinballRules(PinballConfiguration config)
        {
            c = config;
            Score = new PinballScore(c);
            Balls = c.balls;
        }

        public bool Launch()
        {
            if (State != BallState.Ready) return false;
            Shield = usedSave ? 0 : c.protection;
            Saved = false;
            State = BallState.Running;
            return true;
        }

        public void Tick(float dt)
        {
            if (State == BallState.Running)
            {
                Seconds += dt;
                Score.Tick(dt);
                Shield = Mathf.Max(0, Shield - dt);
            }
            else if (State == BallState.Returning && (delay -= dt) <= 0) State = BallState.Ready;
        }

        public void Hit(ContactKind kind, int id)
        {
            if (State == BallState.Running) Score.Add(kind, id);
        }

        public void Drain(int previousBest)
        {
            if (State != BallState.Running) return;
            Saved = Shield > 0;
            usedSave = Saved;
            if (!Saved) Balls--;
            Shield = 0;
            Score.EndBall(Saved);
            delay = c.serveDelay;
            State = Balls > 0 ? BallState.Returning : BallState.Finished;
            if (State == BallState.Finished)
                Result = new GameResult(id, "Pinball", Score.Points, Seconds, Score.Points > previousBest,
                    Score.Missions, Score.BestCombo, Score.Hits, true);
        }

        public void Pause()
        {
            if (State == BallState.Paused || State == BallState.Finished) return;
            prior = State;
            State = BallState.Paused;
        }

        public void Resume()
        {
            if (State == BallState.Paused) State = prior;
        }
    }
}
