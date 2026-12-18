using Arcade.Multiplayer;
using UnityEngine;

namespace Arcade.AirHockey
{
    public sealed partial class AirHockeyGameController
    {
        LanHub hub;
        LanSession network;
        HockeyStream remote;
        int sequence;
        Vector2 goalPoint;
        float sendElapsed, inputElapsed;
        public HockeyStream Stream => remote;

        public void OpenNetwork()
        {
            LanHub.Ensure().OpenMenu = true;
            Leave();
        }

        public void Replay()
        {
            if (network == null) Begin(Mode);
            else network.Act(Op.Again);
        }

        void AttachNetwork()
        {
            hub = LanHub.Instance;
            if (!hub || hub.State != LinkState.Loading) return;
            network = hub.Session;
            network.Game += Receive;
            hub.Changed += SessionChanged;
            PrepareNetwork();
        }

        void DetachNetwork()
        {
            if (network != null) network.Game -= Receive;
            if (hub) hub.Changed -= SessionChanged;
        }

        void PrepareNetwork()
        {
            sequence = 0;
            sendElapsed = inputElapsed = 0;
            remote = new HockeyStream(config);
            Begin(Mode.Network);
            Hud.NetworkNames(hub.Name, hub.Peer);
            Hud.Announce(LanText.Sync, Color.white, 21);
            network.Act(Op.Ready);
        }

        void SessionChanged(Op op)
        {
            if (op == Op.Load) PrepareNetwork();
            if (op == Op.Return || op == Op.Close) leaving = true;
            if (op == Op.Start)
            {
                previousCount = 0;
                Countdown();
                if (hub.Host) Broadcast(Op.Change);
            }
            if (op == Op.Pause && Hud.Current == Page.Game) session.Pause();
            if (op == Op.Resume && Match.State == MatchState.Paused)
            {
                remote.ResetMotion();
                session.Resume();
            }
            if (op == Op.Again) Hud.Votes(network.Voted, network.PeerVoted);
        }

        void Broadcast(Op op)
        {
            network.Publish(new Packet
            {
                op = op, stage = (int)Match.State, a = Match.Lower, b = Match.Upper,
                seq = op == Op.Snapshot ? ++sequence : sequence, ack = remote.Latest,
                remaining = Match.TimeLeft, duration = Match.Duration, time = (int)Match.Server,
                lower = Table.Lower, upper = Table.Upper, puck = Table.Puck, velocity = Table.Velocity
            });
        }

        bool SameServe(Packet p) => p.stage == (int)Match.State &&
            (hub.Host ? p.a == Match.Lower && p.b == Match.Upper : p.a == Match.Upper && p.b == Match.Lower);

        void Receive(Packet p)
        {
            if (leaving) return;
            if (p.op == Op.Input)
            {
                if (SameServe(p)) remote.Input(p, Table, Time.unscaledTimeAsDouble);
                return;
            }
            if (p.op == Op.Impact)
            {
                OnImpact(-p.puck, p.remaining, p.a == 0 ? null : (Side?)(-p.a));
                return;
            }
            if (p.op == Op.Snapshot)
            {
                if (!SameServe(p) || !remote.Snapshot(p, Table, Time.unscaledTimeAsDouble)) return;
                Match.Mirror(Match.State, Match.Lower, Match.Upper, Match.Server, p.remaining, p.duration);
                if (Match.State == MatchState.Countdown && Match.FirstServe) Countdown();
                return;
            }
            var state = (MatchState)p.stage;
            Match.Mirror(state, p.b, p.a, (Side)(-(int)p.time), p.remaining, p.duration);
            if (state == MatchState.GoalScored) goalPoint = -p.puck;
            else Table.DisplayRemote(-p.upper, -p.lower, -p.puck, -p.velocity);
            remote.ResetMotion();
            if (state == MatchState.Countdown)
            {
                input.Reacquire();
                view.ResetLights();
                if (Match.FirstServe) Countdown();
                else Hud.Serve(Match.Server, false);
            }
            else if (state == MatchState.Playing)
            {
                Hud.Count(null);
                sounds?.Tick(true);
            }
            else if (state == MatchState.GoalScored)
            {
                input.Clear();
                Hud.Goal(Match);
                sounds?.Goal();
                view.Goal(Match.Server);
            }
            else if (state == MatchState.MatchFinished && p.op == Op.Result && Match.Decided)
            {
                session.End();
                Stats.Record(Match, Mode.Network, StatisticsKey);
                Hud.Finish(Match, false, false);
                view.Finish(Match.Winner == Side.Lower);
                sounds?.Finish(Match.Winner == Side.Lower);
            }
        }

        void NetworkUpdate()
        {
            Hud.Diagnostics(hub.Ping, remote);
            if (network.State == LinkState.Finished)
            {
                Hud.Animate(Time.unscaledDeltaTime);
                view.Draw(Table, Time.unscaledDeltaTime);
                return;
            }
            if (network.State != LinkState.Playing || network.Paused) return;
            float dt = Mathf.Min(.075f, Time.unscaledDeltaTime);
            input.Poll(false, Hud.PauseButton);
            sendElapsed += dt;
            inputElapsed += dt;
            bool due = sendElapsed + .00001f >= 1f / LanSession.Frequency;
            if (hub.Host)
            {
                var old = Match.State;
                Advance(dt);
                if (old != Match.State)
                {
                    remote.ResetMotion();
                    Broadcast(Match.State == MatchState.MatchFinished ? Op.Result : Op.Change);
                }
                else if (due) Broadcast(Op.Snapshot);
            }
            else
            {
                var cmd = input.Read(Table, Side.Lower, dt);
                if (due)
                {
                    var p = remote.Queue(cmd, inputElapsed);
                    p.stage = (int)Match.State;
                    p.a = Match.Upper;
                    p.b = Match.Lower;
                    network.Publish(p);
                }
                if (Match.State == MatchState.Playing) remote.Draw(Table, cmd, dt, Time.unscaledTimeAsDouble);
                else if (Match.State == MatchState.GoalScored)
                {
                    // The reliable goal can arrive ahead of the last moving snapshot.
                    var point = Vector2.MoveTowards(Table.Puck, goalPoint, config.puckSpeed * Mathf.Min(dt, 1f / 30));
                    Table.DisplayRemote(Table.Lower, Table.Upper, point, Vector2.zero);
                }
                Hud.Animate(dt);
                view.Draw(Table, dt);
            }
            if (due)
            {
                sendElapsed = Mathf.Clamp(sendElapsed - 1f / LanSession.Frequency, 0, 1f / LanSession.Frequency);
                inputElapsed = 0;
            }
        }
    }
}
