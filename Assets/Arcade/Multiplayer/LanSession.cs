using System;
using UnityEngine;

namespace Arcade.Multiplayer
{
    public enum Duel { Hockey, TimeTrial, Endless, Pinball, ReflexTime, ReflexSurvival }
    public enum LinkState { Offline, Connecting, Hosting, Room, Offered, Loading, Scheduled, Playing, Finished }
    public enum Op { Welcome, Away, Present, Invite, Accept, Decline, Cancel, Load, Ready, Start,
        Input, Snapshot, Change, Pause, Resume, Result, Again, Return, Close, Impact, Focus, PlayEvent, Progress }

    // Fixed-size payload. Only the transport knows about NGO and the connection id.
    public struct Packet
    {
        public Op op;
        public int round, seq, ack, stage, a, b;
        public double time;
        public float remaining, duration;
        public Vector2 lower, upper, puck, velocity;
        public bool Stream => op == Op.Input || op == Op.Snapshot || op == Op.Impact;
    }

    public interface ILanLink : IDisposable
    {
        event Action<Packet> Received;
        event Action<string> Lost;
        event Action<string> Connected;
        double Clock { get; }
        ulong Ping { get; }
        void Send(Packet p);
    }

    public sealed class LanSession
    {
        public const int Version = 6;
        public const int RoomRevision = 2; // Neon Reflex added to the shared room.
        public const int Frequency = 60;

        public static string CheckJoin(string hello, bool occupied, out string nickname)
        {
            nickname = null;
            string prefix = Version + "|";
            if (hello == null || !hello.StartsWith(prefix, StringComparison.Ordinal)) return LanText.Version;
            if (occupied) return LanText.Full;
            nickname = LanHub.Clean(hello.Substring(prefix.Length));
            return null;
        }

        public readonly bool Host;
        public LinkState State { get; private set; }
        public bool Paused { get; private set; }
        public bool Away { get; private set; }
        public bool PeerAway { get; private set; }
        public bool Voted { get; private set; }
        public bool PeerVoted { get; private set; }
        public bool InGame => State >= LinkState.Loading;
        public int Focus { get; private set; }
        public void Select(int machine)
        {
            if (!Host || State != LinkState.Room || machine < 0 || machine > 4 || Focus == machine) return;
            Focus = machine;
            link.Send(new Packet { op = Op.Focus, a = machine });
        }

        public Duel Contest { get; private set; }
        public string Scene => Contest switch
        {
            Duel.Hockey => "AirHockey",
            Duel.Pinball => "Pinball",
            Duel.ReflexTime or Duel.ReflexSurvival => "NeonReflex",
            _ => "Basketball"
        };

        public void Invite(Duel contest)
        {
            if (!Host || State != LinkState.Room || Away || PeerAway || (uint)contest > (uint)Duel.ReflexSurvival) return;
            Contest = contest;
            Round++;
            State = LinkState.Offered;
            deadline = link.Clock + 30;
            Send(Op.Invite);
            Changed?.Invoke(Op.Invite);
        }

        public int Seed { get; private set; }
        public int Round { get; private set; }
        public double StartsAt { get; private set; }
        public event Action<Packet> Game;
        public event Action<Op> Changed;
        readonly ILanLink link;
        bool ready, peerReady;
        double deadline;

        public LanSession(ILanLink connection, bool host)
        {
            link = connection;
            Host = host;
            State = host ? LinkState.Hosting : LinkState.Connecting;
            link.Received += Receive;
        }

        public void Join()
        {
            if (State != LinkState.Hosting && State != LinkState.Connecting) return;
            State = LinkState.Room;
            Changed?.Invoke(Op.Welcome);
        }

        public void Tick()
        {
            if (State == LinkState.Scheduled && link.Clock >= StartsAt)
            {
                State = LinkState.Playing;
                Changed?.Invoke(Op.Start);
            }
            if (Host && State == LinkState.Offered && link.Clock > deadline) Act(Op.Cancel);
            if (Host && State == LinkState.Loading && link.Clock > deadline) Act(Op.Return);
        }

        void Send(Op op) => link.Send(new Packet { op = op, round = Round, time = StartsAt, stage = (int)Contest });

        public void Act(Op op)
        {
            switch (op)
            {
                case Op.Invite: Invite(Duel.Hockey); return;
                case Op.Accept:
                    if (Host || State != LinkState.Offered) return;
                    Send(op);
                    return;
                case Op.Cancel:
                case Op.Decline:
                    if (State != LinkState.Offered || Host != (op == Op.Cancel)) return;
                    State = LinkState.Room;
                    break;
                case Op.Away:
                case Op.Present:
                    if (State != LinkState.Room) return;
                    Away = op == Op.Away;
                    break;
                case Op.Ready:
                    if (State != LinkState.Loading || ready) return;
                    ready = true;
                    if (!Host) Send(op);
                    Schedule();
                    return;
                case Op.Again:
                    if (State != LinkState.Finished || Voted) return;
                    Voted = true;
                    Send(op);
                    Changed?.Invoke(op);
                    if (Host && PeerVoted) Load();
                    return;
                case Op.Return:
                    if (!InGame) return;
                    if (!Host) { Send(op); return; }
                    State = LinkState.Room;
                    Focus = 0;
                    Paused = false;
                    break;
                case Op.Pause:
                case Op.Resume:
                    if (State != LinkState.Playing) return;
                    if (!Host) { Send(op); return; }
                    Paused = op == Op.Pause;
                    break;
                default: return;
            }
            Send(op);
            Changed?.Invoke(op);
        }

        void Load()
        {
            if (Host && State == LinkState.Finished) Round++;
            ready = peerReady = Paused = Voted = PeerVoted = false;
            State = LinkState.Loading;
            deadline = link.Clock + 25;
            if (Host)
            {
                Seed = unchecked(Environment.TickCount ^ Round * 16777619);
                link.Send(new Packet { op = Op.Load, round = Round, stage = (int)Contest, b = Seed });
            }
            Changed?.Invoke(Op.Load);
        }

        void Schedule()
        {
            if (!Host || !ready || !peerReady) return;
            StartsAt = link.Clock + Math.Max(.45, link.Ping * .002);
            State = LinkState.Scheduled;
            Send(Op.Start);
        }

        public void Publish(Packet p)
        {
            if (State != LinkState.Playing) return;
            if (Contest == Duel.Hockey)
            {
                if (Host ? p.op is not (Op.Change or Op.Snapshot or Op.Impact or Op.Result) : p.op != Op.Input) return;
            }
            else if (Host ? p.op is not (Op.Progress or Op.Result) : p.op != Op.PlayEvent) return;
            p.round = Round;
            link.Send(p);
            if (p.op == Op.Result) Finish();
        }

        void Finish()
        {
            State = LinkState.Finished;
            Paused = false;
            Changed?.Invoke(Op.Result);
        }

        void Receive(Packet p)
        {
            if (State < LinkState.Room) return;
            if (p.op == Op.Focus && !Host && State == LinkState.Room && p.a >= 0 && p.a <= 4)
            {
                Focus = p.a;
                Changed?.Invoke(Op.Focus);
                return;
            }
            if (p.op == Op.Invite && !Host && State == LinkState.Room && p.round > Round)
            {
                if ((uint)p.stage > (uint)Duel.ReflexSurvival) return;
                Contest = (Duel)p.stage;
                Round = p.round;
                if (Away) { Send(Op.Decline); return; }
                State = LinkState.Offered;
                Changed?.Invoke(Op.Invite);
                return;
            }
            if (p.op == Op.Load && !Host && p.stage == (int)Contest &&
                (State == LinkState.Offered && p.round == Round ||
                 State == LinkState.Finished && Voted && p.round == Round + 1))
            {
                Round = p.round;
                Seed = p.b;
                Load();
                return;
            }
            if (p.op == Op.Present || p.op == Op.Away)
            {
                PeerAway = p.op == Op.Away;
                if (Host && PeerAway && State == LinkState.Offered) Act(Op.Cancel);
                Changed?.Invoke(p.op);
                return;
            }
            if (p.round != Round) return;
            switch (p.op)
            {
                case Op.Accept when Host && State == LinkState.Offered: Load(); return;
                case Op.Cancel when !Host && State == LinkState.Offered:
                case Op.Decline when Host && State == LinkState.Offered:
                    State = LinkState.Room;
                    break;
                case Op.Ready when Host && State == LinkState.Loading:
                    peerReady = true;
                    Schedule();
                    return;
                case Op.Start when !Host && ready && State == LinkState.Loading:
                    StartsAt = p.time;
                    State = LinkState.Scheduled;
                    return;
                case Op.Again when State == LinkState.Finished:
                    PeerVoted = true;
                    if (Host && Voted) { Load(); return; }
                    break;
                case Op.Return when InGame:
                    if (Host) { Act(Op.Return); return; }
                    State = LinkState.Room;
                    Focus = 0;
                    Paused = false;
                    break;
                case Op.Pause when State == LinkState.Playing:
                case Op.Resume when State == LinkState.Playing:
                    if (Host) { Act(p.op); return; }
                    Paused = p.op == Op.Pause;
                    break;
                case Op.PlayEvent when Host && Contest != Duel.Hockey:
                case Op.Progress when !Host && Contest != Duel.Hockey:
                    // Reliable actions already in flight at a pause must still be accounted for.
                    if (State == LinkState.Playing || State == LinkState.Scheduled) Game?.Invoke(p);
                    return;
                case Op.Input when Host:
                case Op.Change when !Host:
                case Op.Snapshot when !Host:
                case Op.Impact when !Host:
                case Op.Result when !Host:
                    if (Contest != Duel.Hockey && p.op != Op.Result) return;
                    if (State == LinkState.Scheduled && !Host && p.op == Op.Change)
                    {
                        State = LinkState.Playing;
                        Changed?.Invoke(Op.Start);
                    }
                    if (State != LinkState.Playing || Paused) return;
                    Game?.Invoke(p);
                    if (p.op == Op.Result) Finish();
                    return;
                default: return;
            }
            Changed?.Invoke(p.op);
        }
    }
}
