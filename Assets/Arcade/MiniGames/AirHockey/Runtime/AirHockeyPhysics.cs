using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.AirHockey
{
    public readonly struct Command
    {
        public readonly Vector2 Target;
        public readonly float Speed;
        public Command(Vector2 target, float speed) { Target = target; Speed = speed; }
    }

    public interface IMalletSource
    {
        Command Read(AirHockeyPhysics table, Side side, float dt);
    }

    // X and Z on the 3D table map to x and y in the solver. All contacts use time of impact.
    public sealed class AirHockeyPhysics
    {
        const float Skin = .0001f;
        const int ContactLimit = 10;
        readonly AirHockeyConfiguration c;
        readonly Mallet lower = new(), upper = new();
        float stalled, horizontal, trapped;
        Vector2 anchor;
        int recoveries;
        Side? scored;
        public Vector2 Puck { get; private set; }
        public Vector2 Velocity { get; private set; }
        public Vector2 Lower => lower.point;
        public Vector2 Upper => upper.point;
        public int Recoveries => recoveries;
        public event Action<Vector2, float, Side?> Impact;

        sealed class Mallet
        {
            public Vector2 point, velocity, origin;
            public float travel;
        }

        public AirHockeyPhysics(AirHockeyConfiguration config)
        {
            c = config;
            Reset(Side.Lower);
        }

        // Set presentation poses without producing a collision, a goal or an audio event.
        internal void DisplayRemote(Vector2 mine, Vector2 other, Vector2 point, Vector2 velocity)
        {
            lower.point = Limit(mine, Side.Lower);
            upper.point = Limit(other, Side.Upper);
            Puck = point;
            Velocity = velocity;
        }

        public void Reset(Side server)
        {
            lower.point = Vector2.down * c.Z * c.startFraction;
            upper.point = -lower.point;
            SetPuck(Vector2.up * (int)server * c.Z * .22f, Vector2.zero);
        }

        public void Serve(Side server) => SetPuck(Puck, Vector2.up * (int)server * c.serveSpeed);

        public void SetPuck(Vector2 point, Vector2 velocity)
        {
            Puck = point;
            Velocity = Vector2.ClampMagnitude(velocity, c.puckSpeed);
            stalled = horizontal = trapped = 0;
            anchor = Puck;
            scored = null;
        }

        public Vector2 Limit(Vector2 p, Side side)
        {
            float r = c.malletRadius;
            p.y = Clamp(p.y * (int)side, r, c.Z - r) * (int)side;
            float limit = Min(c.X - r, c.X + c.Z - c.corner - Abs(p.y) - r * Sqrt(2));
            p.x = Clamp(p.x, -limit, limit);
            return p;
        }

        void Plan(Mallet m, Command cmd, Side side, float dt)
        {
            float speed = Clamp(cmd.Speed, 0, c.malletSpeed);
            m.origin = m.point;
            m.travel = speed * dt;
            Vector2 next = Vector2.MoveTowards(m.point, Limit(cmd.Target, side), m.travel);
            m.velocity = (next - m.point) / dt;
        }

        public Side? Step(Command bottom, Command top, float dt)
        {
            if (scored.HasValue || dt <= 0) return scored;
            Plan(lower, bottom, Side.Lower, dt);
            Plan(upper, top, Side.Upper, dt);
            // If both strikers would close the same gap around the disc, stop the
            // inward part of each command. Tangential motion can still clear the jam.
            float gap = c.puckRadius + c.malletRadius + Skin;
            if ((lower.point + lower.velocity * dt - Puck).sqrMagnitude < gap * gap &&
                (upper.point + upper.velocity * dt - Puck).sqrMagnitude < gap * gap)
            {
                BlockInward(lower);
                BlockInward(upper);
            }
            Velocity *= Exp(-c.damping * dt);
            float left = dt;
            for (int i = 0; i < ContactLimit && left > 0; i++)
            {
                Hit hit = new Hit { time = left };
                Rails(ref hit);
                Circle(ref hit, lower.point + lower.velocity * (dt - left), lower.velocity, c.puckRadius + c.malletRadius, Side.Lower);
                Circle(ref hit, upper.point + upper.velocity * (dt - left), upper.velocity, c.puckRadius + c.malletRadius, Side.Upper);
                Puck += Velocity * hit.time;
                left -= hit.time;
                if (hit.goal.HasValue) { scored = hit.goal; break; }
                if (hit.normal == Vector2.zero) break;

                Puck += hit.normal * (hit.depth + Skin);
                float approach = -Vector2.Dot(Velocity - hit.velocity, hit.normal);
                if (approach <= 0) continue;
                float gain = hit.side.HasValue ? (1 + c.strikeRestitution) * c.malletMass / (c.mass + c.malletMass) : 1 + c.restitution;
                Vector2 tangent = Velocity - hit.velocity + hit.normal * approach;
                Velocity = Vector2.ClampMagnitude(Velocity + hit.normal * (approach * gain) - tangent * c.friction, c.puckSpeed);
                if (approach > .55f) Impact?.Invoke(Puck - hit.normal * c.puckRadius, approach, hit.side);
            }

            lower.point = Limit(lower.point + lower.velocity * dt, Side.Lower);
            upper.point = Limit(upper.point + upper.velocity * dt, Side.Upper);
            if (scored.HasValue) { Velocity = Vector2.zero; return scored; }
            // In a squeeze the rail wins. Yield the striker instead of pushing the disc through it.
            Puck = Constrain(Puck);
            Yield(lower, Side.Lower);
            Yield(upper, Side.Upper);
            Recover(dt);
            return null;
        }

        struct Hit
        {
            public float time, depth;
            public Vector2 normal, velocity;
            public Side? side, goal;
        }

        void Plane(ref Hit hit, Vector2 inward, float distance)
        {
            float speed = Vector2.Dot(Velocity, inward);
            if (speed >= -Skin && distance >= 0) return;
            float t = distance < 0 ? 0 : -distance / speed;
            if (t <= hit.time) hit = new Hit { time = t, normal = inward, depth = Max(0, -distance) };
        }

        void Circle(ref Hit hit, Vector2 center, Vector2 velocity, float radius, Side? side = null)
        {
            Vector2 offset = Puck - center, relative = Velocity - velocity;
            float gap = offset.sqrMagnitude - radius * radius;
            float dot = Vector2.Dot(offset, relative);
            float speed = relative.sqrMagnitude;
            float t = 0;
            if (gap >= 0)
            {
                if (dot >= 0 || speed < 1e-8f) return;
                float discriminant = dot * dot - gap * speed;
                if (discriminant < 0) return;
                t = gap / (-dot + Sqrt(discriminant));
                if (t > hit.time) return;
            }
            var normal = (offset + relative * t).normalized;
            if (normal == Vector2.zero) normal = side == Side.Upper ? Vector2.down : Vector2.up;
            hit = new Hit
            {
                time = t,
                normal = normal,
                velocity = velocity,
                side = side,
                depth = gap < 0 ? radius - offset.magnitude : 0
            };
        }

        void Rails(ref Hit hit)
        {
            float r = c.puckRadius, post = c.Mouth + c.postRadius;
            for (int s = -1; s <= 1; s += 2)
            {
                Plane(ref hit, new Vector2(-s, 0), c.X - r - Puck.x * s);
                float speed = s * Velocity.y;
                float distance = c.Z - r - Puck.y * s;
                if (speed > 0)
                {
                    float t = Max(0, distance / speed);
                    if (Abs(Puck.x + Velocity.x * t) >= post)
                        Plane(ref hit, new Vector2(0, -s), distance);
                    float goalTime = (c.Z - Puck.y * s) / speed;
                    if (goalTime >= 0 && goalTime <= hit.time && Abs(Puck.x + Velocity.x * goalTime) <= c.Mouth)
                        hit = new Hit { time = goalTime, goal = (Side)s };
                }
                for (int j = -1; j <= 1; j += 2)
                {
                    var n = new Vector2(-j, -s) * .70710678f;
                    Plane(ref hit, n, (c.X + c.Z - c.corner - j * Puck.x - s * Puck.y) * .70710678f - r);
                    Circle(ref hit, new Vector2(j * post, s * (c.Z + c.postRadius)), default, r + c.postRadius);
                }
            }
        }

        internal Vector2 Constrain(Vector2 p)
        {
            float r = c.puckRadius;
            p.x = Clamp(p.x, -c.X + r, c.X - r);
            float cap = c.Z;
            float dx = c.Mouth + c.postRadius - Abs(p.x);
            if (dx <= 0) cap -= r;
            else if (dx < r + c.postRadius) cap -= Max(0, Sqrt(Pow(r + c.postRadius, 2) - dx * dx) - c.postRadius);
            cap = Min(cap, c.X + c.Z - c.corner - Abs(p.x) - r * Sqrt(2));
            p.y = Clamp(p.y, -cap, cap);
            return p;
        }

        void BlockInward(Mallet m)
        {
            Vector2 outward = (m.point - Puck).normalized;
            m.velocity -= outward * Min(0, Vector2.Dot(m.velocity, outward));
        }

        void Yield(Mallet m, Side side)
        {
            float sum = c.malletRadius + c.puckRadius;
            var diff = m.point - Puck;
            if (diff.sqrMagnitude >= sum * sum) return;
            m.point = Vector2.MoveTowards(m.origin, Limit(Puck + diff.normalized * sum, side), m.travel);
        }

        // Only intervene after sustained near-rest or many seconds of purely lateral travel.
        void Recover(float dt)
        {
            stalled = Velocity.sqrMagnitude < c.stuckSpeed * c.stuckSpeed ? stalled + dt : 0;
            horizontal = Abs(Velocity.y) < .045f ? horizontal + dt : 0;
            trapped += dt;
            if ((Puck - anchor).sqrMagnitude > 4 * c.puckRadius * c.puckRadius)
            {
                anchor = Puck;
                trapped = 0;
            }
            if (stalled < c.stuckSeconds && horizontal < c.stuckSeconds * 3 && trapped < c.stuckSeconds * 1.2f) return;
            var direction = new Vector2(-Sign(Puck.x) * .59f, -Sign(Puck.y));
            if (Abs(Puck.y) < c.puckRadius && (lower.point - upper.point).magnitude < 2) direction = Vector2.right;
            var away = Puck - (Puck.y > 0 ? upper : lower).point;
            if (away.magnitude < c.malletRadius + c.puckRadius + .12f)
                direction = new Vector2(-away.y, away.x) * Sign(away.y * Puck.x - away.x * Puck.y);
            Velocity = direction.normalized * Min(c.releaseSpeed, c.puckSpeed);
            stalled = horizontal = trapped = 0;
            anchor = Puck;
            recoveries++;
        }
    }
}
