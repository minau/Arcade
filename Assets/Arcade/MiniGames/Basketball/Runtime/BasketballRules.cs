using System;
using UnityEngine;

namespace Arcade.Basketball
{
    public enum RoundState { Loading, Ready, Practice, Countdown, Playing, Paused, Finishing, MatchFinished }
    public enum Outcome { Open, Miss, Basket, Swish }

    public struct RoundResult
    {
        public int points, shots, baskets, swishes, best;
        public float seconds;
        public float Accuracy => shots == 0 ? 0 : 100f * baskets / shots;
    }

    // IDs never restart when the phone changes hands or a match is replayed.
    public sealed class BasketballRules
    {
        struct Attempt
        {
            public long id;
            public float deadline;
            public Outcome result;
            public bool late;
        }

        readonly BasketballConfiguration c;
        readonly Attempt[] pending;
        long next, head, first;
        internal event Action<int, Outcome> Resolved;
        RoundState previous;
        RoundResult score;
        float clock;
        public RoundResult Score => score;
        public RoundState State { get; private set; } = RoundState.Loading;
        public int Streak { get; private set; }
        public bool Endless { get; private set; }
        public int Factor => Endless ? 1 : Streak >= c.secondThreshold ? c.secondFactor : Streak >= c.firstThreshold ? c.firstFactor : 1;
        public float TimeLeft => Mathf.Max(0, c.duration - Elapsed);
        double elapsed;
        public float Elapsed => (float)elapsed;
        public float Countdown => clock;
        public bool Active => State == RoundState.Playing || State == RoundState.Practice || State == RoundState.Finishing;
        public bool CanShoot => State == RoundState.Practice ||
            State == RoundState.Playing && (!Endless || head == next);
        public event Action<Outcome, int> Award;

        public BasketballRules(BasketballConfiguration config)
        {
            c = config;
            pending = new Attempt[Mathf.CeilToInt(c.shotLimit / c.reload) + c.balls + 2];
            State = RoundState.Ready;
        }

        public void Start(bool practice, Challenge mode = Challenge.TimeTrial)
        {
            Endless = !practice && mode == Challenge.Endless;
            first = head = next;
            score = default;
            Streak = 0;
            elapsed = 0;
            clock = Endless ? 0 : c.countdown;
            State = practice ? RoundState.Practice : clock > 0 ? RoundState.Countdown : RoundState.Playing;
        }

        public long Shoot()
        {
            if (!CanShoot || next - head == pending.Length) return 0;
            long id = ++next;
            pending[id % pending.Length] = new Attempt { id = id, deadline = Elapsed + c.shotLimit };
            score.shots++;
            return id;
        }

        public bool Resolve(long id, Outcome outcome)
        {
            if (!Active || id <= head || id > next || outcome == Outcome.Open) return false;
            ref var shot = ref pending[id % pending.Length];
            if (shot.id != id || shot.result != Outcome.Open) return false;
            shot.result = outcome;
            Resolved?.Invoke((int)(id - first), outcome);
            shot.late = !Endless && State != RoundState.Practice && c.finalWindow > 0 && TimeLeft <= c.finalWindow;
            Flush(false);
            return true;
        }

        // Freeze the bonus at crossing time, but apply streaks strictly in launch order.
        void Flush(bool force)
        {
            while (head < next)
            {
                ref var shot = ref pending[(head + 1) % pending.Length];
                if (shot.result == Outcome.Open)
                {
                    if (!force && shot.deadline > Elapsed) return;
                    shot.result = Outcome.Miss;
                }
                head++;
                int points = 0;
                if (shot.result == Outcome.Miss)
                {
                    if (Endless) State = RoundState.MatchFinished;
                    else Streak = 0;
                }
                else
                {
                    score.baskets++;
                    Streak++;
                    score.best = Math.Max(score.best, Streak);
                    bool clean = shot.result == Outcome.Swish;
                    if (clean) score.swishes++;
                    points = Endless ? 1 : ((clean ? c.swish : c.basket) + (shot.late ? c.bonus : 0)) * Factor;
                    score.points += points;
                }
                Award?.Invoke(shot.result, points);
            }
        }

        public void Tick(float dt)
        {
            if (State == RoundState.Countdown)
            {
                clock -= dt;
                if (clock <= 0) State = RoundState.Playing;
                return;
            }
            if (!Active) return;
            elapsed += dt;
            score.seconds = Elapsed;
            if (!Endless && State == RoundState.Playing && TimeLeft <= .0001f) State = RoundState.Finishing;
            bool ending = State == RoundState.Finishing;
            Flush(ending && Elapsed >= c.duration + c.resolution);
            if (ending && head == next) State = RoundState.MatchFinished;
        }

        public void Pause()
        {
            if (!Active && State != RoundState.Countdown) return;
            previous = State;
            State = RoundState.Paused;
        }

        public void Resume()
        {
            if (State == RoundState.Paused) State = previous;
        }
    }

    // Test swept crossings in the moving rim's local space, including both gates in a single step.
    public struct ScoreDetector
    {
        bool above, inside, done;
        public bool Contact { get; set; }
        public Outcome Cross(Vector3 from, Vector3 to, float clearance)
        {
            if (done) return Outcome.Open;
            if (from.y > .05f) above = true;
            if (!above || to.y >= from.y) return Outcome.Open;
            if (from.y >= 0 && to.y < 0)
                inside = Within(from, to, 0, clearance);
            if (!inside || from.y < -.055f || to.y > -.055f) return Outcome.Open;
            above = inside = false;
            if (!Within(from, to, -.055f, clearance + .05f)) return Outcome.Open;
            done = true;
            return Contact ? Outcome.Basket : Outcome.Swish;
        }

        static bool Within(Vector3 a, Vector3 b, float height, float radius)
        {
            var p = Vector3.Lerp(a, b, (height - a.y) / (b.y - a.y));
            return p.x * p.x + p.z * p.z <= radius * radius;
        }
    }
}
