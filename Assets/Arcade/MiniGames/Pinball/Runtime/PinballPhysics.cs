using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Arcade.Pinball.PinballLayout;

namespace Arcade.Pinball
{
    // One ball on an inclined plane. X and Y in the solver become X and Z on the mesh.
    public sealed class PinballPhysics
    {
        readonly PinballConfiguration c;
        readonly PinballLayout map;
        readonly double[] cooldown;
        readonly bool[] occupied;
        double time;
        float still;
        int pushes;
        Vector2 anchor, p, v;
        bool entered;
        public float Left { get; private set; }
        public float Right { get; private set; }
        public Vector2 Position => p;
        public Vector2 Velocity => v;
        public bool GateClosed => entered;
        public int Recoveries { get; private set; }
        public int Reserves { get; private set; }
        public event Action<ContactKind, int, Vector2, float> Impact;

        public PinballPhysics(PinballConfiguration config, PinballLayout layout)
        {
            c = config;
            map = layout;
            cooldown = new double[map.parts.Length];
            occupied = new bool[map.lanes.Length];
            Prepare();
        }

        public void Prepare()
        {
            Left = Right = c.resting * Deg2Rad;
            Array.Clear(cooldown, 0, cooldown.Length);
            Array.Clear(occupied, 0, occupied.Length);
            SetBall(Start, default, false);
        }

        public void Launch(float pull)
        {
            float speed = Lerp(c.launchMin, c.launchMax, Clamp01(pull));
            SetBall(Start, Vector2.up * speed, false);
        }

        internal void SetBall(Vector2 position, Vector2 velocity, bool inPlay)
        {
            p = anchor = position;
            v = Vector2.ClampMagnitude(velocity, c.speedLimit);
            entered = inPlay;
            still = 0;
            pushes = 0;
        }

        float Angle(float previous, bool pressed)
        {
            float travel = (c.raised - c.resting) * Deg2Rad;
            return MoveTowards(previous, (pressed ? c.raised : c.resting) * Deg2Rad,
                travel * c.Step / (pressed ? c.upTime : c.downTime));
        }

        public void AtRest(bool left, bool right)
        {
            Left = Angle(Left, left);
            Right = Angle(Right, right);
        }

        public bool Step(bool left, bool right)
        {
            float dt = c.Step;
            float a = Left, b = Right;
            AtRest(left, right);
            float dl = Left - a, dr = Right - b;
            // Bound relative motion, including a rising tip, to less than half a ball radius.
            float travel = c.speedLimit * dt + Max(Abs(dl), Abs(dr)) * BatLength;
            int samples = Max(1, CeilToInt(travel / (.49f * c.radius)));
            float slice = dt / samples;
            float drag = Exp(-c.rollingDrag * slice);
            float gravity = c.Acceleration * slice;
            for (int j = 1; j <= samples; j++)
            {
                time += slice;
                v.y -= gravity;
                v = Vector2.ClampMagnitude(v * drag, c.speedLimit);
                p += v * slice;
                if (p.y > 9.75f || p.x < 3) entered = true;
                if (p.y < Drain && Abs(p.x) < 3.08f) return true;
                if (!entered && p.y < ServeY && v.y < 0)
                {
                    // A weak launch returning to the spring is relaunched without a drain.
                    v.y = c.launchMax;
                }
                float f = (float)j / samples;
                for (int pass = 0; pass < 3; pass++)
                {
                    bool hit = Rails();
                    if (p.y < 2.8f)
                    {
                        hit |= Bat(-1, a + dl * f, dl / dt);
                        hit |= Bat(1, b + dr * f, dr / dt);
                    }
                    if (!hit) break;
                }
                Rollovers();
            }
            Recover(left || right, dt);
            return false;
        }

        bool Rails()
        {
            bool hit = false;
            for (int i = 0; i < map.parts.Length; i++)
            {
                ref readonly var part = ref map.parts[i];
                if (p.x < part.low.x || p.x > part.high.x || p.y < part.low.y || p.y > part.high.y) continue;
                if (part.kind == ContactKind.Gate && !entered) continue;
                float t = Clamp01(Vector2.Dot(p - part.a, part.delta) * part.invLength2);
                var axis = part.a + t * part.delta;
                var d = p - axis;
                float extent = c.radius + part.radius;
                if (d.sqrMagnitude >= extent * extent) continue;
                hit = true;
                var normal = d.sqrMagnitude < 1e-10f ? Vector2.up : d.normalized;
                p = axis + normal * (extent + .00008f);
                float incoming = -Vector2.Dot(v, normal);
                if (incoming <= 0) continue;
                bool active = time >= cooldown[i] && incoming > .38f;
                bool steel = part.kind == ContactKind.Rail || part.kind == ContactKind.Gate;
                // More energy is lost when the rubber deforms under a fast impact.
                float restitution = steel ? c.steel : c.rubber;
                float outgoing = incoming * (restitution - .08f * Clamp01(incoming / c.speedLimit));
                if (active && part.kind == ContactKind.Bumper) outgoing = Max(c.bumperKick, outgoing);
                if (active && part.kind == ContactKind.Sling)
                {
                    // A rubber sling is strongest at its centre, not at either post.
                    float stretch = 4 * t * (1 - t);
                    outgoing = Max(c.slingKick * (.78f + .29f * stretch), outgoing);
                }
                Vector2 tangent = v + normal * incoming;
                v = Vector2.ClampMagnitude(normal * outgoing + tangent * (1 - c.friction), c.speedLimit);
                if (!active) continue;
                cooldown[i] = time + (part.kind == ContactKind.Sling ? 1.12 : steel ? .08 : .145);
                Impact?.Invoke(part.kind, part.id, p - normal * c.radius, incoming);
            }
            return hit;
        }

        bool Bat(int side, float angle, float omega)
        {
            var pivot = Hinge(side);
            var axis = Direction(side, angle);
            float t = Clamp(Vector2.Dot(p - pivot, axis), 0, BatLength);
            var d = p - (pivot + t * axis);
            float extent = c.radius + BatRadius;
            if (d.sqrMagnitude >= extent * extent) return false;
            var normal = d.sqrMagnitude < 1e-10f ? Vector2.up : d.normalized;
            p = pivot + t * axis + normal * (extent + .00008f);
            var surface = Vector2.Perpendicular(axis) * (-side * omega * t * c.strength);
            float incoming = Vector2.Dot(surface - v, normal);
            if (incoming > 0)
            {
                v = Vector2.ClampMagnitude(v + normal * ((1 + c.rubber) * incoming), c.speedLimit);
                if (incoming > 1) Impact?.Invoke(ContactKind.Bat, side, p - normal * c.radius, incoming);
            }
            return true;
        }

        void Rollovers()
        {
            for (int i = 0; i < map.lanes.Length; i++)
            {
                var d = p - map.lanes[i];
                bool inside = Abs(d.x) < (i < 3 ? .39f : .285f) && Abs(d.y) < .15f;
                if (!occupied[i] && inside)
                {
                    occupied[i] = true;
                    Impact?.Invoke(ContactKind.Lane, i, map.lanes[i], v.magnitude);
                }
                else if (Abs(d.y) > .43f || Abs(d.x) > .55f) occupied[i] = false;
            }
        }

        void Recover(bool held, float dt)
        {
            if ((p - anchor).sqrMagnitude > .16f || held && p.y < 2.43f && Abs(p.x) < 2)
            {
                anchor = p;
                still = 0;
                pushes = 0;
            }
            else if ((still += dt) >= c.jamDelay)
            {
                still = 0;
                Recoveries++;
                if (++pushes > 2 || !entered) { Rescue(); return; }
                v = new Vector2((p.x > 0 ? -1 : 1) * (2 + pushes), p.y > 9 ? -4 : 5);
            }
            if (!(p.y < 12.1f && p.x > -3.25f && p.x < 4.1f) || p.y < 0) Rescue();
        }

        void Rescue()
        {
            Reserves++;
            Prepare();
            Launch(.62f);
        }
    }
}
