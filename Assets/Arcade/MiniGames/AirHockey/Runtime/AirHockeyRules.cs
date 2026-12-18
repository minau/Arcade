using System;

namespace Arcade.AirHockey
{
    public enum Side { Lower = -1, Upper = 1 }
    public enum MatchState { Loading, Ready, Countdown, Playing, GoalScored, Paused, MatchFinished }

    public sealed class AirHockeyRules
    {
        readonly AirHockeyConfiguration config;
        MatchState beforePause;
        public MatchState State { get; private set; }
        public int Lower { get; private set; }
        public int Upper { get; private set; }
        public float TimeLeft { get; private set; }
        public float Duration { get; private set; }
        public Side Server { get; private set; }
        public bool FirstServe => Lower + Upper == 0;
        public Side Winner => Lower > Upper ? Side.Lower : Side.Upper;
        public bool Decided => Math.Max(Lower, Upper) >= config.winningScore;

        public AirHockeyRules(AirHockeyConfiguration config) => this.config = config;

        internal void Mirror(MatchState state, int mine, int other, Side server, float remaining, float duration)
        {
            State = state;
            Lower = mine;
            Upper = other;
            Server = server;
            TimeLeft = remaining;
            Duration = duration;
        }

        public void Ready()
        {
            Lower = Upper = 0;
            Duration = TimeLeft = 0;
            Server = Side.Lower;
            State = MatchState.Ready;
        }

        public void Start()
        {
            if (State != MatchState.Ready) return;
            State = MatchState.Countdown;
            TimeLeft = config.countdown;
        }

        public bool Goal(Side conceded)
        {
            if (State != MatchState.Playing || Decided) return false;
            Server = conceded;
            if (conceded == Side.Upper) Lower++;
            else Upper++;
            State = MatchState.GoalScored;
            TimeLeft = config.goalDelay;
            return true;
        }

        public void Tick(float dt)
        {
            if (State == MatchState.Playing) Duration += dt;
            else if (State == MatchState.Countdown || State == MatchState.GoalScored)
            {
                TimeLeft = Math.Max(0, TimeLeft - dt);
                if (TimeLeft > 0) return;
                if (State == MatchState.Countdown) State = MatchState.Playing;
                else if (Decided) State = MatchState.MatchFinished;
                else
                {
                    State = MatchState.Countdown;
                    TimeLeft = config.serveDelay;
                }
            }
        }

        public void Pause()
        {
            if (State != MatchState.Playing && State != MatchState.Countdown && State != MatchState.GoalScored) return;
            beforePause = State;
            State = MatchState.Paused;
        }

        public void Resume()
        {
            if (State == MatchState.Paused) State = beforePause;
        }
    }
}
