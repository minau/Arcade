using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Arcade.Pinball.PinballLayout;

namespace Arcade.Pinball
{
    public sealed class PinballView : MonoBehaviour
    {
        public Camera lens;
        readonly Dictionary<string, PinballTheme.Part> skins = new();
        PinballTheme theme;
        PinballConfiguration config;
        Transform left, right, ball, shade, spring, gate;
        struct Lamp
        {
            public Transform part, halo;
            public Mission group;
            public int index;
            public float flash, radius;
            public Vector3 origin;
        }
        struct Spark
        {
            public Transform t;
            public Vector3 velocity;
            public float life, left, radius;
        }
        readonly Lamp[] lamps = new Lamp[14];
        readonly Spark[] pool = new Spark[52];
        float shimmer, trail;
        int cursor;
        public bool Reduced { get; set; }
        static Vector3 Position(Vector2 p, float h) => new(p.x, h, p.y);

        public void Frame(int w, int h, Rect safe, float scale)
        {
            lens.orthographic = true;
            lens.transform.rotation = Quaternion.Euler(82, 0, 0);
            float pixels = Max(.001f, Min((safe.width - scale * 8) / 7.55f, (safe.height - scale * 192) / 12.32f));
            lens.orthographicSize = h / (2 * pixels);
            var offset = safe.center - new Vector2(w / 2f, h / 2f) - Vector2.up * (scale * 23);
            lens.transform.position = new Vector3(.39f, .08f, 5.94f) - lens.transform.forward * 22
                - (lens.transform.right * offset.x + lens.transform.up * offset.y) / pixels;
        }

        Transform Model(string key, Vector3 pos)
        {
            var part = skins[key];
            var go = new GameObject(key, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.GetComponent<MeshFilter>().sharedMesh = part.mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = part.material;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        public void Setup(PinballConfiguration c, PinballTheme skin, PinballLayout map)
        {
            theme = skin;
            config = c;
            foreach (var item in theme.parts) skins[item.slot] = item;
            if (RenderSettings.sun) RenderSettings.sun.color = skin.lightColor;
            foreach (var key in new[] { "nebula", "frame", "rails", "lights", "inserts", "logo" })
                Model(key, Vector3.zero);
            left = Model("left", Position(Hinge(-1), .154f));
            right = Model("right", Position(Hinge(1), .154f));
            ball = Model("ball", Vector3.zero);
            ball.localScale = Vector3.one * c.radius;
            shade = Model("shadow", Vector3.zero);
            shade.localScale = Vector3.one * c.radius * 1.78f;
            spring = Model("spring", Vector3.zero);
            gate = Model("gate", new Vector3(Shooter, .143f, 9.36f));
            void Insert(int slot, Mission group, int index, Vector2 p, float radius, string name)
            {
                ref var l = ref lamps[slot];
                l.group = group;
                l.index = index;
                l.radius = radius;
                l.origin = Position(p, .017f);
                if (name != null) l.part = Model(name, l.origin);
                l.halo = Model("halo", Position(p, .064f));
                if (group == Mission.Targets) l.halo.position += Vector3.right * (-Sign(p.x) * .241f);
            }
            foreach (var s in map.parts)
            {
                if (s.kind == ContactKind.Bumper) Insert(s.id, Mission.Bumpers, s.id, s.a, .575f, "bumper" + s.id);
                if (s.kind == ContactKind.Target) Insert(3 + s.id, Mission.Targets, s.id % 3, (s.a + s.b) / 2, .085f, "target" + s.id % 3);
            }
            for (int i = 0; i < map.lanes.Length; i++) Insert(9 + i, Mission.Lanes, i, map.lanes[i], .306f, null);
            for (int i = 0; i < pool.Length; i++) pool[i].t = Model("spark", Vector3.zero);
        }

        public void Clear()
        {
            for (int i = 0; i < lamps.Length; i++) lamps[i].flash = 0;
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i].left = 0;
                pool[i].t.gameObject.SetActive(false);
            }
            trail = 0;
        }

        public void Contact(ContactKind kind, int id, Vector2 point, float speed)
        {
            int index = kind switch
            {
                ContactKind.Bumper => id, ContactKind.Target => 3 + id, ContactKind.Lane => 9 + id, _ => -1
            };
            if (index >= 0) lamps[index].flash = 1;
            if (speed > 2 || index >= 0) Burst(point, index >= 0 ? 9 : kind == ContactKind.Sling ? 6 : 2);
        }

        public void Burst(Vector2 point, int count)
        {
            if (Reduced) count /= 3;
            for (int i = 0; i < count; i++)
            {
                float t = i * 2.4f + shimmer;
                Emit(point, new Vector2(Cos(t), Sin(t)) * (1.3f + i % 6 * .59f), .22f + .023f * (i % 5), .05f + .017f * (i % 4));
            }
        }

        void Emit(Vector2 p, Vector2 v, float seconds, float r)
        {
            if (theme.particles <= 0) return;
            ref var s = ref pool[cursor++ % pool.Length];
            s.t.position = Position(p, .41f);
            s.t.gameObject.SetActive(true);
            s.velocity = Position(v, 0);
            s.life = s.left = seconds;
            s.radius = r * theme.particles;
        }

        public void Draw(PinballRules rules, PinballPhysics sim, float pull, float dt)
        {
            shimmer += dt;
            left.localRotation = Quaternion.Euler(0, -sim.Left * Rad2Deg, 0);
            right.localRotation = Quaternion.Euler(0, 180 + sim.Right * Rad2Deg, 0);
            var pos = sim.Position;
            bool visible = rules.State != BallState.Finished && rules.State != BallState.Returning;
            ball.gameObject.SetActive(visible);
            shade.gameObject.SetActive(visible);
            ball.position = Position(pos, config.radius + .033f);
            shade.position = Position(pos + new Vector2(.04f, -.062f), .043f);
            spring.position = new Vector3(Shooter, .19f, ServeY - config.radius - pull * .63f);
            gate.gameObject.SetActive(sim.GateClosed);
            if (rules.State == BallState.Running && !Reduced && rules.Score.Combo >= 3 && (trail -= dt) <= 0)
            {
                trail = .026f;
                Emit(pos, Vector2.zero, .118f, .081f);
            }
            for (int i = 0; i < lamps.Length; i++)
            {
                ref var l = ref lamps[i];
                l.flash = Max(0, l.flash - dt * 3);
                float pulse = theme.pulse.Evaluate(l.flash);
                if (l.part) l.part.position = l.origin + Vector3.up * (.084f * pulse);
                l.halo.gameObject.SetActive(l.flash > 0 || rules.Score.Lit(l.group, l.index));
                l.halo.localScale = Vector3.one * (l.radius * (1 + .21f * pulse + .06f * Sin(shimmer * 6)));
            }
            for (int i = 0; i < pool.Length; i++)
            {
                ref var s = ref pool[i];
                if (s.left <= 0) continue;
                s.left -= dt;
                if (s.left <= 0) { s.t.gameObject.SetActive(false); continue; }
                s.t.position += s.velocity * dt;
                s.t.localScale = Vector3.one * (s.radius * s.left / s.life);
            }
        }
    }
}
