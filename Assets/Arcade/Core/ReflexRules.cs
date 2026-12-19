using System;

namespace Arcade.Core
{
    public enum ReflexMode { Timed, Survival }
    public enum LightKind { Off, Cyan, Gold, Trap }

    [Serializable]
    public sealed class ReflexSettings
    {
        public int seconds = 30, lives = 3, countdown = 2;
        public int cyan = 100, gold = 300, comboStep = 3, maxMultiplier = 5;
        public int goldPercent = 13, trapPercent = 18, goldDurationPercent = 72;
        // Intervals and lifetimes are measured in ticks at 120 Hz.
        public int interval = 103, timedInterval = 33, survivalInterval = 19;
        public int lifetime = 149, timedLifetime = 79, survivalLifetime = 54;
        public int survivalRampSeconds = 75;
    }

    public struct ReflexLight
    {
        public LightKind kind;
        public int start, end;
    }

    public sealed class ReflexRules
    {
        public const int Hz = 120, Count = 9;
        readonly ReflexLight[] lights = new ReflexLight[Count];
        readonly ReflexSettings config;
        uint random;
        int next, previous = -1;
        bool lastTrap;
        public ReflexMode Mode { get; }
        public bool Timed => Mode == ReflexMode.Timed;
        public int Countdown { get; private set; }
        public int Ticks { get; private set; }
        public int Limit => config.seconds * Hz;
        public int Lives { get; private set; }
        public int Score { get; private set; }
        public int Hits { get; private set; }
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public int Multiplier => Math.Min(config.maxMultiplier, 1 + Combo / Math.Max(1, config.comboStep));
        public bool Finished => Timed ? Ticks >= Limit : Lives <= 0;
        public ReflexLight this[int index] => lights[index];
        public event Action<int, LightKind, int, bool> Feedback;

        public ReflexRules(ReflexSettings settings, ReflexMode mode, int seed)
        {
            config = settings;
            Mode = mode;
            Lives = config.lives;
            random = seed == 0 ? 1u : unchecked((uint)seed);
            Countdown = config.countdown * Hz;
            if (Countdown == 0) Spawn();
        }

        public void Step()
        {
            if (Finished) return;
            if (Countdown > 0)
            {
                if (--Countdown == 0) Spawn();
                return;
            }
            Ticks++;
            for (int i = 0; i < Count; i++)
            {
                if (lights[i].end != Ticks) continue;
                var kind = lights[i].kind;
                lights[i].kind = LightKind.Off;
                if (kind is LightKind.Cyan or LightKind.Gold) Mistake(i, kind, true);
                if (Finished && !Timed) return;
            }
            if (!Finished && Ticks == next) Spawn();
        }

        public bool Press(int index)
        {
            if ((uint)index >= Count || Countdown > 0 || Finished) return false;
            var kind = lights[index].kind;
            // Keep the reservation until expiry. Neither a hit nor a miss can
            // change a later position, color or spawn tick on either device.
            lights[index].kind = LightKind.Off;
            if (kind == LightKind.Off || kind == LightKind.Trap) Mistake(index, kind, false);
            else
            {
                Hits++;
                BestCombo = Math.Max(BestCombo, ++Combo);
                int gain = (kind == LightKind.Gold ? config.gold : config.cyan) * Multiplier;
                Score += gain;
                Feedback?.Invoke(index, kind, gain, false);
            }
            return true;
        }

        void Mistake(int index, LightKind kind, bool missed)
        {
            Combo = 0;
            if (!Timed) Lives--;
            Feedback?.Invoke(index, kind, 0, missed);
        }

        int Roll(int range)
        {
            random ^= random << 13;
            random ^= random >> 17;
            random ^= random << 5;
            return (int)(random % range);
        }

        void Spawn()
        {
            int ramp = Math.Max(1, Timed ? Limit : config.survivalRampSeconds * Hz);
            int level = Math.Min(Ticks, ramp);
            int Scale(int from, int to) => Math.Max(1, from + (to - from) * level / ramp);
            next = Ticks + Scale(config.interval, Timed ? config.timedInterval : config.survivalInterval);
            int duration = Scale(config.lifetime, Timed ? config.timedLifetime : config.survivalLifetime);
            if (Timed && Ticks + duration > Limit) return;

            int free = 0;
            for (int i = 0; i < Count; i++)
                if (i != previous && lights[i].end <= Ticks) free++;
            if (free == 0) return;
            int pick = Roll(free);
            for (int i = 0; i < Count; i++)
            {
                if (i == previous || lights[i].end > Ticks || pick-- > 0) continue;
                int roll = Roll(100);
                LightKind kind = LightKind.Cyan;
                if (previous >= 0)
                {
                    if (roll < config.goldPercent) kind = LightKind.Gold;
                    else if (!lastTrap && roll < config.goldPercent + config.trapPercent) kind = LightKind.Trap;
                }
                lastTrap = kind == LightKind.Trap;
                previous = i;
                if (kind == LightKind.Gold) duration = Math.Max(1, duration * config.goldDurationPercent / 100);
                lights[i] = new ReflexLight { kind = kind, start = Ticks, end = Ticks + duration };
                return;
            }
        }
    }

    [Serializable]
    public sealed class ReflexStats
    {
        public int rounds, hits, bestScore, bestTicks, bestCombo;
        public static string Key(ReflexMode mode) => "arcade.reflex." + mode;
        public void Add(ReflexRules game)
        {
            if (!game.Finished) return;
            rounds++;
            hits += game.Hits;
            bestScore = Math.Max(bestScore, game.Score);
            bestTicks = Math.Max(bestTicks, game.Ticks);
            bestCombo = Math.Max(bestCombo, game.BestCombo);
        }
    }
}
