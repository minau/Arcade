using UnityEngine;
using static UnityEngine.Mathf;
using static Arcade.Basketball.BasketballConfiguration;

namespace Arcade.Basketball
{
    public sealed class BasketballView : MonoBehaviour
    {
        public Camera lens;
        public GameObject model, spark, shadow;
        public Transform target, flash;
        public MeshFilter rim, net;
        public Mesh[] rims, nets, digits;
        public MeshFilter[] display;
        struct Particle
        {
            public Transform shape;
            public Vector3 velocity;
            public float remaining, life, radius;
        }
        readonly Particle[] particles = new Particle[56];
        Transform[] leather, contact;
        BasketballConfiguration c;
        BasketballPhysics physics;
        BasketballRules match;
        Vector3 launch;
        float ringRadius, pulse, age, lift, trail;
        int cursor, last = -1;
        public bool Reduced { get; set; }
        float Intensity => c.effects * (Reduced ? .28f : 1);

        public void Setup(BasketballConfiguration config, BasketballRules rules, BasketballPhysics world)
        {
            c = config;
            match = rules;
            physics = world;
            leather = new Transform[c.balls];
            contact = new Transform[c.balls];
            for (int i = 0; i < leather.Length; i++)
            {
                leather[i] = Instantiate(model, transform).transform;
                leather[i].gameObject.SetActive(true);
                contact[i] = Instantiate(shadow, transform).transform;
                contact[i].rotation = Quaternion.Euler(-Atan(Slope) * Rad2Deg, 0, 0);
                contact[i].localScale = Vector3.one * c.radius;
            }
            for (int i = 0; i < particles.Length; i++)
                particles[i].shape = Instantiate(spark, transform).transform;
        }

        public void Frame(int width, int height, Rect safe, float scale, bool preview)
        {
            lens.orthographic = false;
            float offset = (safe.center.y - height * .5f) / height;
            if (preview)
            {
                float room = Max(.2f, (safe.height - 408 * scale) / height);
                lens.transform.position = new Vector3(-3.48f, 3.32f, -5.3f);
                lens.transform.LookAt(new Vector3(0, .98f, 1));
                float half = Max(.271f * height / safe.width, .314f / room);
                lens.fieldOfView = 2 * Rad2Deg * Atan(half);
                lens.transform.Rotate(Atan(2 * half * (offset + 78 * scale / height)) * Rad2Deg, 0, 0);
            }
            else
            {
                lens.transform.position = new Vector3(0, 2.14f, -1.94f);
                float half = Max(.286f * height / safe.width, .527f * height / Max(1, safe.height - 126 * scale));
                lens.fieldOfView = 2 * Atan(half) * Rad2Deg;
                lens.transform.rotation = Quaternion.Euler(19.2f + Atan(offset * 2 * half) * Rad2Deg, 0, 0);
            }
        }

        public void ResetCourt(Difficulty d)
        {
            rim.sharedMesh = rims[(int)d];
            net.sharedMesh = nets[(int)d];
            launch = c.Launch(d);
            ringRadius = c.Profile(d).hoopRadius;
            pulse = age = trail = 0;
            lift = 1;
            for (int i = 0; i < particles.Length; i++)
            {
                particles[i].remaining = 0;
                particles[i].shape.gameObject.SetActive(false);
            }
            Draw(0, false);
        }

        void Emit(Vector3 start, Vector3 velocity, float lifetime, float radius)
        {
            if (Intensity == 0) return;
            ref var p = ref particles[cursor++ % particles.Length];
            p.shape.position = start;
            p.shape.gameObject.SetActive(true);
            p.life = p.remaining = lifetime;
            p.velocity = velocity;
            p.radius = radius * Intensity;
        }

        void Burst(Vector3 point, int count, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.4f, v = speed * (.52f + (i % 5) * .11f);
                Emit(point, new Vector3(Cos(a), Sin(a * 3) + .38f, Sin(a)) * v, .21f + .035f * (i % 6), .013f + i % 4 * .003f);
            }
        }

        public void Impact(Surface kind, Vector3 point, float speed)
        {
            if (kind == Surface.Rim || kind == Surface.Board)
                Burst(point, Min(7, (int)speed + 1), Min(1.2f, speed * .24f));
        }

        public void Scored(Outcome kind)
        {
            pulse = 1;
            Burst(physics.Center, kind == Outcome.Swish ? 26 : 15, 2.27f);
        }

        public void Launch()
        {
            lift = 0;
            Burst(launch - Vector3.up * c.radius, 6, .96f);
        }

        public void Celebrate() => Burst(physics.Center + Vector3.up * .32f, 48, 3.2f);

        public void Draw(float dt, bool held)
        {
            age += dt;
            target.position = physics.Center;
            pulse = Max(0, pulse - dt * 1.72f);
            float wave = Sin((1 - pulse) * PI * 3) * pulse;
            net.transform.localScale = new Vector3(1 + .094f * wave, 1 + .29f * wave, 1 + .095f * wave);
            net.transform.localRotation = Quaternion.Euler(-12 * wave, 0, 4 * wave);
            flash.gameObject.SetActive(pulse > .5f && Intensity > 0);
            flash.position = physics.Center;
            flash.localScale = Vector3.one * (ringRadius + .035f * (1 - pulse) * Intensity);
            if (last != match.Score.points)
            {
                int value = last = match.Score.points;
                for (int i = display.Length - 1; i >= 0; i--)
                {
                    display[i].sharedMesh = digits[value % 10];
                    value /= 10;
                }
            }

            lift = Min(1, lift + dt / c.reload);
            trail -= dt;
            int slot = 0;
            for (int i = 0; i < leather.Length; i++)
            {
                var ball = physics.Balls[i];
                var t = leather[i];
                t.localScale = Vector3.one * (c.radius / .32f);
                if (ball.Active)
                {
                    t.SetPositionAndRotation(ball.Body.position, ball.Body.rotation);
                    if (trail <= 0 && match.Factor > 1 && ball.Body.linearVelocity.y > 1 && t.position.y > .45f)
                        Emit(t.position, Vector3.zero, .135f, .046f);
                }
                else
                {
                    int n = slot++;
                    float x = ((n + 1) / 2) * (2 * c.radius + .019f) * (n % 2 == 0 ? -1 : 1);
                    Vector3 rest = new(x, RampOrigin + c.radius - .02f, -.21f);
                    if (n == 0 && physics.Active < c.activeLimit && (!match.Endless || match.CanShoot))
                    {
                        rest = Vector3.Lerp(rest, launch, SmoothStep(0, 1, lift));
                        rest.y += held ? .065f : .012f * Sin(age * 3.5f);
                        t.localScale *= held ? 1.055f : 1;
                    }
                    // Feed the next ball up from the trough without snapping the reserve sideways.
                    var rotation = Quaternion.Euler(12 + n * 37, 21, -19 + n * 43);
                    if (dt == 0 || n == 0 && lift >= 1) t.SetPositionAndRotation(rest, rotation);
                    else
                    {
                        t.position = Vector3.MoveTowards(t.position, rest, 4.6f * dt);
                        t.rotation = Quaternion.RotateTowards(t.rotation, rotation, 490 * dt);
                    }
                }
                var pos = t.position;
                float floor = RampOrigin + Slope * pos.z;
                contact[i].gameObject.SetActive(pos.y - floor < 1.34f);
                contact[i].position = new Vector3(pos.x, floor + .021f, pos.z);
            }
            if (trail <= 0) trail = .026f;
            for (int i = 0; i < particles.Length; i++)
            {
                ref var p = ref particles[i];
                if (p.remaining <= 0) continue;
                p.remaining -= dt;
                if (p.remaining <= 0) { p.shape.gameObject.SetActive(false); continue; }
                p.velocity.y -= dt * 4.6f;
                p.shape.position += dt * p.velocity;
                p.shape.localScale = Vector3.one * (p.radius * p.remaining / p.life);
            }
        }
    }
}
