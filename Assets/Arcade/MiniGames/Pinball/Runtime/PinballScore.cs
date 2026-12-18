using System;
using UnityEngine;

namespace Arcade.Pinball
{
    public enum Mission { None, Bumpers, Targets, Lanes }
    public readonly struct Award
    {
        public readonly int points;
        public readonly Mission mission;
        public readonly bool multiplied;
        public Award(int points, Mission mission, bool multiplied)
        {
            this.points = points;
            this.mission = mission;
            this.multiplied = multiplied;
        }
    }

    public sealed class PinballScore
    {
        readonly PinballConfiguration c;
        readonly int[] lit = new int[4];
        float remaining;
        public int Points { get; private set; }
        public int Hits { get; private set; }
        public int Missions { get; private set; }
        public int Factor { get; private set; } = 1;
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public event Action<Award> Awarded;

        public PinballScore(PinballConfiguration config) => c = config;
        public bool Lit(Mission group, int id) => (lit[(int)group] & (1 << id)) != 0;
        public int Count(Mission group)
        {
            int n = 0;
            for (int bits = lit[(int)group]; bits != 0; bits &= bits - 1) n++;
            return n;
        }

        internal void Tick(float dt)
        {
            remaining -= dt;
            if (remaining <= 0) Combo = 0;
        }

        internal void EndBall(bool saved)
        {
            Combo = 0;
            if (!saved) Factor = 1;
        }

        internal void Add(ContactKind kind, int id)
        {
            int value;
            Mission group;
            switch (kind)
            {
                case ContactKind.Bumper: value = c.bumper; group = Mission.Bumpers; break;
                case ContactKind.Target: value = c.target; group = Mission.Targets; id %= 3; break;
                case ContactKind.Lane: value = c.lane; group = Mission.Lanes; break;
                case ContactKind.Sling: value = c.sling; group = Mission.None; break;
                default: return;
            }
            Hits++;
            Combo++;
            BestCombo = Math.Max(Combo, BestCombo);
            remaining = c.comboWindow;
            int reward = (value + Mathf.Min(Combo - 1, c.comboCap - 1) * c.comboStep) * Factor;
            Mission completed = Mission.None;
            bool increased = false;
            if (group != Mission.None)
            {
                lit[(int)group] |= 1 << id;
                if (Count(group) >= 3)
                {
                    completed = group;
                    lit[(int)group] = 0;
                    Missions++;
                    reward += c.mission;
                    increased = Factor < c.maxFactor;
                    if (increased) Factor++;
                }
            }
            Points += reward;
            Awarded?.Invoke(new Award(reward, completed, increased));
        }
    }
}
