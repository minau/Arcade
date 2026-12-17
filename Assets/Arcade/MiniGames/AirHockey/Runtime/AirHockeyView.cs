using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.AirHockey
{
    public sealed class AirHockeyView : MonoBehaviour
    {
        public Camera lens;
        public Transform cyan, pink, puck, cyanPulse, pinkPulse, lowerGoal, upperGoal;
        public GameObject fleck;
        AirHockeyConfiguration config;
        struct Particle
        {
            public Transform shape;
            public Vector3 speed;
            public float remaining, size, life;
        }
        readonly Particle[] pool = new Particle[64];
        int cursor;
        float pulseA, pulseB, flash, trail;
        Side lit;
        Vector3 last;
        bool first = true;
        readonly System.Random random = new(4123);

        public void SetupCameraInEditor(AirHockeyConfiguration c)
        {
            config = c;
            Frame(900, 1950, new Rect(0, 0, 900, 1950), 900f / 420, false);
        }

        public void Setup(AirHockeyConfiguration c)
        {
            config = c;
            for (int i = 0; i < pool.Length; i++)
                pool[i].shape = Instantiate(fleck, transform).transform;
        }

        public void Frame(int width, int height, Rect safe, float scale, bool preview)
        {
            var c = config;
            var rotation = preview ? Quaternion.Euler(55, -23, 0) : Quaternion.Euler(90, 0, 0);
            float area = preview ? safe.height - 422 * scale : safe.height - 134 * scale;
            float pixels = Min((safe.width - 10 * scale) / (preview ? c.width * .94f + c.length * .41f + 1 : c.width + .88f),
                Max(1, area) / (preview ? c.length * .79f + c.width * .33f + 1 : c.length + .92f));
            float offset = safe.center.y - height * .5f + (preview ? 75 * scale : 0);
            lens.transform.rotation = rotation;
            lens.orthographicSize = height / (2 * pixels);
            lens.transform.position = -lens.transform.forward * 30 - lens.transform.up * (offset / pixels);
        }

        public void ResetLights()
        {
            first = true;
            pulseA = pulseB = flash = trail = 0;
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i].remaining = 0;
                pool[i].shape.gameObject.SetActive(false);
            }
        }

        static Vector3 Position(Vector2 p, float y = .025f) => new(p.x, y, p.y);

        void Spawn(Vector3 point, Vector3 velocity, float size, float life)
        {
            if (config.effects <= 0) return;
            ref var part = ref pool[cursor++ % pool.Length];
            part.shape.gameObject.SetActive(true);
            part.shape.position = point;
            part.speed = velocity;
            part.size = size * config.effects;
            part.shape.localScale = Vector3.one * part.size;
            part.remaining = part.life = life;
        }

        void Burst(Vector2 point, int count, float speed, float life)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (float)random.NextDouble() * PI * 2;
                Vector3 v = new(Cos(a), 0, Sin(a));
                Spawn(Position(point, .55f), v * (speed * (.44f + (float)random.NextDouble() * .56f)),
                    .035f + .055f * (float)random.NextDouble(), life);
            }
        }

        public void Hit(Vector2 point, float speed, Side? side)
        {
            float power = Clamp01(speed / config.puckSpeed);
            if (side == Side.Lower) pulseA = .45f + power;
            if (side == Side.Upper) pulseB = .45f + power;
            Burst(point, (side.HasValue ? 4 : 2) + RoundToInt(7 * power), 1.6f + power * 3, .11f + power * .11f);
        }

        public void Goal(Side conceded)
        {
            lit = conceded;
            flash = 1;
            Burst(Vector2.up * (int)lit * (config.Z - .1f), 28, 5, .65f);
        }

        public void Finish(bool win)
        {
            if (win)
            {
                Burst(new Vector2(-1, 3.54f), 29, 6, 1.45f);
                Burst(new Vector2(1, -3.54f), 29, 6, 1.45f);
            }
            else { flash = 1; lit = Side.Lower; }
        }

        public void Draw(AirHockeyPhysics table, float dt)
        {
            cyan.position = Position(table.Lower);
            pink.position = Position(table.Upper);
            puck.position = Position(table.Puck);
            if (!first && table.Velocity.magnitude > config.puckSpeed * .46f && dt > 0)
            {
                float distance = Vector3.Distance(last, puck.position);
                trail += distance;
                int count = Min(6, (int)(trail / .085f));
                for (int i = 0; i < count; i++)
                    Spawn(Vector3.Lerp(last, puck.position, (float)i / count), default, .082f, .135f);
                trail %= .085f;
            }
            last = puck.position;
            first = false;
            flash = Max(0, flash - dt * 1.35f);
            pulseA = Max(0, pulseA - 5 * dt);
            pulseB = Max(0, pulseB - 5 * dt);
            cyanPulse.localScale = Vector3.one * (1 + config.effects * pulseA * .14f);
            pinkPulse.localScale = Vector3.one * (1 + config.effects * pulseB * .14f);
            float size = 1 + config.effects * flash * (1 + .58f * Sin(flash * 31));
            lowerGoal.localScale = new Vector3(1, 1, lit == Side.Lower ? size : 1);
            upperGoal.localScale = new Vector3(1, 1, lit == Side.Upper ? size : 1);
            for (int i = 0; i < pool.Length; i++)
            {
                ref var part = ref pool[i];
                if (part.remaining <= 0) continue;
                part.remaining -= dt;
                if (part.remaining <= 0) { part.shape.gameObject.SetActive(false); continue; }
                part.shape.position += part.speed * dt;
                part.shape.Rotate(0, dt * 230, 0);
                part.shape.localScale = Vector3.one * part.size * Sqrt(part.remaining / part.life);
            }
        }
    }
}
