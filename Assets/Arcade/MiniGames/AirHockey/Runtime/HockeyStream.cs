using Arcade.Multiplayer;
using UnityEngine;

namespace Arcade.AirHockey
{
    // One monotonically increasing stream per direction, independent of reliable transitions.
    public sealed class HockeyStream : IMalletSource
    {
        public int Latest { get; private set; }
        public int Missing { get; private set; }
        public int Received { get; private set; }
        public float Rate { get; private set; }
        public float Correction { get; private set; }
        public float Loss => Latest == 0 ? 0 : Missing * 100f / Latest;
        public const float Buffer = .025f;
        const float Horizon = .33f;
        const float MalletHorizon = .16f;
        readonly AirHockeyPhysics preview;
        readonly AirHockeyConfiguration c;
        readonly Packet[] samples = new Packet[24];
        readonly Command[] pending = new Command[64];
        readonly float[] intervals = new float[64];
        Command target;
        int cursor, count, sent, boundary, window;
        double last, first;
        double clockOffset, render;
        bool started;
        float extraBuffer;
        Vector2 reconciled, previousPoint, residual, previousOther, otherResidual;

        public HockeyStream(AirHockeyConfiguration config)
        {
            c = config;
            preview = new AirHockeyPhysics(c);
        }

        bool Accept(int seq, double now)
        {
            if (seq <= Latest || (long)seq - Latest > 4096) return false;
            Missing += seq - Latest - 1;
            Latest = seq;
            Received++;
            if (window == 0) first = now;
            window++;
            if (now - first >= 1)
            {
                Rate = (float)((window - 1) / (now - first));
                first = now;
                window = 1;
            }
            last = now;
            return true;
        }

        public bool Input(Packet p, AirHockeyPhysics table, double now)
        {
            if (!float.IsFinite(p.lower.x) || !float.IsFinite(p.lower.y) ||
                !float.IsFinite(p.remaining) || p.remaining < 0 || p.remaining > c.malletSpeed ||
                !Accept(p.seq, now)) return false;
            target = new Command(table.Limit(-p.lower, Side.Upper), p.remaining);
            return true;
        }

        public Command Read(AirHockeyPhysics table, Side side, float dt)
            => Time.unscaledTimeAsDouble - last > .22 ? new Command(table.Upper, 0) : target;

        public void ResetMotion()
        {
            count = 0;
            boundary = sent;
            Correction = 0;
            target = default;
            started = false;
            residual = otherResidual = default;
            extraBuffer = 0;
        }

        public Packet Queue(Command command, float dt)
        {
            int index = ++sent % pending.Length;
            pending[index] = command;
            intervals[index] = dt;
            return new Packet { op = Op.Input, seq = sent, lower = command.Target, remaining = command.Speed };
        }

        public bool Snapshot(Packet p, AirHockeyPhysics table, double now)
        {
            double interval = now - last;
            if (!Finite(p.puck) || !Finite(p.velocity) || !Finite(p.upper) || !Finite(p.lower) ||
                p.ack < 0 || p.ack > sent || !float.IsFinite(p.duration) || p.duration < 0 ||
                (count > 0 && p.duration < samples[Previous(cursor)].duration) || !Accept(p.seq, now)) return false;

            // Duration is the host's fixed-step clock within a rally. Multiple snapshots can
            // arrive in one Update. Only the fastest deliveries should set the clock offset.
            double offset = now - p.duration;
            if (count == 0) clockOffset = offset;
            else
            {
                double elapsed = p.duration - samples[Previous(cursor)].duration;
                clockOffset = System.Math.Min(offset, clockOffset + .002 * elapsed);
                // Keep a small reserve during repeated radio gaps. Remove it on a stable link.
                extraBuffer = interval > .12 ? .035f : Mathf.Max(0, extraBuffer - .015f * (float)elapsed);
            }
            samples[cursor] = p;
            cursor = (cursor + 1) % samples.Length;
            count = Mathf.Min(samples.Length, count + 1);
            // Reconcile the local handle using only unacknowledged movement.
            var expected = -p.upper;
            for (int i = FirstPending(p); i <= sent; i++)
            {
                int slot = i % pending.Length;
                var cmd = pending[slot];
                expected = Vector2.MoveTowards(expected, cmd.Target, cmd.Speed * intervals[slot]);
            }
            reconciled = expected;
            Correction = (expected - table.Lower).magnitude;
            return true;
        }

        int Previous(int index) => (index + samples.Length - 1) % samples.Length;

        static bool Finite(Vector2 v) => float.IsFinite(v.x) && float.IsFinite(v.y);

        int FirstPending(Packet p) => Mathf.Max(Mathf.Max(boundary, p.ack) + 1, sent - pending.Length + 1);

        // Rebuild a disposable prediction from the latest authoritative sample. This
        // table has no event subscribers, rules, score or persistence. In particular,
        // never turn a predicted crossing of the goal line into a goal.
        void Project(Packet sample, int index, float gap, out Vector2 point, out Vector2 other, out Vector2 velocity)
        {
            preview.DisplayRemote(-sample.upper, -sample.lower, -sample.puck, -sample.velocity);
            preview.SetPuck(-sample.puck, -sample.velocity);
            Vector2 opponentSpeed = default;
            if (count > 1)
            {
                var before = samples[Previous(index)];
                float span = sample.duration - before.duration;
                if (span > .001f)
                    opponentSpeed = Vector2.ClampMagnitude((before.lower - sample.lower) / span, c.malletSpeed);
            }

            int input = FirstPending(sample);
            float inputEnd = 0;
            Command mine = default;
            float limit = Mathf.Min(Horizon, gap);
            for (float time = 0; time < limit - .000001f; time += c.Step)
            {
                float step = Mathf.Min(c.Step, limit - time);
                while (input <= sent && inputEnd <= time + .000001f)
                {
                    int slot = input++ % pending.Length;
                    mine = pending[slot];
                    inputEnd += intervals[slot];
                }
                if (inputEnd + .22f < time) mine = default;
                float age = Mathf.Min(time + step, MalletHorizon);
                float travel = age * (1 - .5f * age / MalletHorizon);
                var opponent = new Command(-sample.lower + opponentSpeed * travel, c.malletSpeed);
                if (preview.Step(mine, opponent, step).HasValue) break;
            }
            point = preview.Puck;
            other = preview.Upper;
            velocity = preview.Velocity;
        }

        // Preserve ordinary motion, including reversals. When a new observation revises
        // the trajectory, spread just that correction over several presentation frames.
        static Vector2 Follow(Vector2 current, Vector2 targetPoint, ref Vector2 previous, ref Vector2 error,
            float speed, float cap, float dt, bool continuing)
        {
            if (continuing)
            {
                var delta = targetPoint - previous;
                var step = Vector2.ClampMagnitude(delta, (speed * 1.12f + .12f) * dt);
                error += step - delta;
            }
            previous = targetPoint;
            error *= Mathf.Exp(-18 * dt);
            var position = Vector2.MoveTowards(current, targetPoint + error, cap * dt);
            error = position - targetPoint;
            return position;
        }

        public void Draw(AirHockeyPhysics table, Command command, float dt, double now)
        {
            // Do not drag a live touch back towards an older acknowledgement.
            var mine = Vector2.MoveTowards(table.Lower, command.Target, command.Speed * dt);
            if (count == 0)
            {
                table.DisplayRemote(mine, table.Upper, table.Puck, table.Velocity);
                return;
            }
            if (command.Speed == 0)
                mine += Vector2.ClampMagnitude((reconciled - mine) * (1 - Mathf.Exp(-18 * dt)), c.malletSpeed * dt * .5f);

            // Stay monotonic even if a faster packet changes the estimated host clock.
            float frame = Mathf.Min(dt, 1f / 30);
            double desired = now - clockOffset - Buffer - extraBuffer;
            render = started ? render + frame + Mathf.Clamp((float)(desired - render - frame), -.08f * frame, .1f * frame) : desired;
            int right = Previous(cursor), left = right;
            for (int i = 1; i < count && samples[left].duration > render; i++)
            {
                right = left;
                left = Previous(left);
            }
            var a = samples[left];
            var b = samples[right];
            float gap = (float)(render - b.duration);
            Vector2 point, other, velocity;
            if (gap > 0) Project(b, right, gap, out point, out other, out velocity);
            else
            {
                float t = Mathf.InverseLerp(a.duration, b.duration, (float)render);
                point = -Vector2.Lerp(a.puck, b.puck, t);
                other = -Vector2.Lerp(a.lower, b.lower, t);
                velocity = -b.velocity;
            }

            float speed = Mathf.Max(table.Velocity.magnitude, velocity.magnitude);
            point = Follow(table.Puck, point, ref previousPoint, ref residual, speed, c.puckSpeed * 1.12f, frame, started);
            other = Follow(table.Upper, other, ref previousOther, ref otherResidual, c.malletSpeed, c.malletSpeed * 1.1f, frame, started);
            started = true;
            table.DisplayRemote(mine, other, table.Constrain(point), velocity);
        }
    }
}
