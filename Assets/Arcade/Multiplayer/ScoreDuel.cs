using System;
using Arcade.Persistence;
using Arcade.Core;

namespace Arcade.Multiplayer
{
    public enum PlayAction { Clock, Launch, Resolve, Contact, Drain, Tap, End }

    // Only the active device runs its presentation and physics. The host replays
    // ordered events against the game's scoring rules, one fixed tick at a time.
    public abstract class ScoreJudge
    {
        int sequence;
        protected int Tick { get; private set; }
        public bool Confirmed { get; private set; }
        public abstract int Points { get; }
        public virtual int Elapsed => 0;
        public virtual int Balls => 0;
        protected abstract bool Finished { get; }
        protected abstract void Step();
        protected abstract bool Apply(PlayAction action, int a, int b);

        public bool Accept(Packet p)
        {
            if (Confirmed || p.seq != sequence + 1 || p.ack < Tick || p.ack - Tick > 360 ||
                (uint)p.stage > (uint)PlayAction.End) return false;
            while (Tick < p.ack) { Step(); Tick++; }
            sequence++;
            var action = (PlayAction)p.stage;
            if (action == PlayAction.End)
                return Confirmed = Finished && Points == p.a;
            return !Finished && (action == PlayAction.Clock || Apply(action, p.a, p.b));
        }
    }

    [Serializable]
    public sealed class DuelRecord
    {
        public int wins, draws, losses, best, bestTicks;

        public void Add(int mine, int other, int ticks = 0, int rivalTicks = 0)
        {
            int result = Compare(mine, other, ticks, rivalTicks);
            if (result > 0) wins++;
            else if (result < 0) losses++;
            else draws++;
            bestTicks = Math.Max(bestTicks, ticks);
            best = Math.Max(best, mine);
        }

        public static int Compare(int mine, int other, int ticks, int rivalTicks) =>
            ticks == rivalTicks ? mine.CompareTo(other) : ticks.CompareTo(rivalTicks);

        public static string Key(Duel contest) => "arcade.lan.stats." + contest;
    }

    public sealed class ScoreDuel : IDisposable
    {
        readonly LanSession session;
        readonly ScoreJudge judge;
        int tick, seq, lastTick;
        Packet previous;
        bool sent;
        public int Mine { get; private set; }
        public int Other { get; private set; }
        public int MyTicks { get; private set; }
        public int OtherTicks { get; private set; }
        public int Outcome => DuelRecord.Compare(Mine, Other, MyTicks, OtherTicks);
        public int OtherBalls { get; private set; }
        public bool Done { get; private set; }
        public bool OtherDone { get; private set; }
        public bool Invalid { get; private set; }
        public bool Active => !Invalid && !Done && session.State == LinkState.Playing && !session.Paused;
        public DuelRecord Record { get; private set; }

        public ScoreDuel(LanSession link, ScoreJudge referee)
        {
            session = link;
            judge = referee;
            session.Game += Receive;
        }

        public void Dispose() => session.Game -= Receive;
        public void Step() => tick++;

        public void Send(PlayAction action, int a = 0, int b = 0)
        {
            if (session.Host || !Active) return;
            lastTick = tick;
            session.Publish(new Packet { op = Op.PlayEvent, seq = ++seq, ack = tick, stage = (int)action, a = a, b = b });
        }

        public void UpdateLocal(int points, int balls, bool done, int elapsed = 0)
        {
            if (!Active) return;
            Mine = points;
            if (session.Contest == Duel.ReflexSurvival) MyTicks = elapsed;
            localBalls = balls;
            if (done) Send(PlayAction.End, points);
            else if (tick - lastTick >= 120) Send(PlayAction.Clock);
            Done = done;
        }

        int localBalls;

        void Receive(Packet p)
        {
            if (Invalid) return;
            if (session.Host)
            {
                if (p.op == Op.PlayEvent && !judge.Accept(p)) Invalid = true;
                return;
            }
            if (p.op != Op.Progress && p.op != Op.Result) return;
            if (p.a < Other || p.b < 0 || p.op == Op.Result && (!Done || p.b != Mine))
            {
                Invalid = true;
                return;
            }
            Other = p.a;
            if (session.Contest == Duel.ReflexSurvival) OtherTicks = p.seq;
            OtherBalls = p.ack;
            OtherDone = p.stage != 0;
        }

        // Keep pumping after the local player finishes. The other player can
        // finish later, including just as a shared pause takes effect.
        public void Pump()
        {
            if (!session.Host || session.State != LinkState.Playing || session.Paused || Invalid) return;
            Other = judge.Points;
            if (session.Contest == Duel.ReflexSurvival) OtherTicks = judge.Elapsed;
            OtherBalls = judge.Balls;
            OtherDone = judge.Confirmed;
            bool final = Done && OtherDone;
            if (!final && sent && previous.a == Mine && previous.b == Other &&
                previous.ack == localBalls && (previous.stage != 0) == Done &&
                previous.seq / ReflexRules.Hz == MyTicks / ReflexRules.Hz) return;
            sent = true;
            previous = new Packet { op = final ? Op.Result : Op.Progress, a = Mine, b = Other,
                stage = Done ? 1 : 0, ack = localBalls, seq = MyTicks };
            session.Publish(previous);
        }

        public void Commit(bool save)
        {
            if (Record != null || Invalid || session.State != LinkState.Finished || !Done || !OtherDone) return;
            string key = DuelRecord.Key(session.Contest);
            Record = save ? LocalData.Load<DuelRecord>(key) : new DuelRecord();
            Record.Add(Mine, Other, MyTicks, OtherTicks);
            if (save) LocalData.Save(key, Record);
        }
    }
}
