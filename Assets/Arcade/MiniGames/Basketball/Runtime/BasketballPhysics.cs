using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Arcade.Basketball.BasketballConfiguration;
using Object = UnityEngine.Object;

namespace Arcade.Basketball
{
    public enum Surface { Wall, Board, Rim, Ramp, Ball }

    // Only physical bodies live in this local scene. No changes to global gravity or time scale.
    public sealed class BasketballPhysics : IDisposable
    {
        readonly BasketballConfiguration c;
        readonly BasketballRules rules;
        readonly Scene scene;
        readonly PhysicsScene simulation;
        readonly PhysicsMaterial[] materials = new PhysicsMaterial[5];
        readonly Rigidbody hoop;
        readonly CapsuleCollider[] ring = new CapsuleCollider[Segments];
        readonly BoxCollider board, ramp;
        readonly GameObject walls;
        Difficulty level;
        float cooldown, phase, speed, targetSpeed, previousSpeed, transition;
        public float AngularSpeed => speed;
        public BasketballBall[] Balls { get; }
        public int Active { get; private set; }
        public int Recoveries { get; private set; }
        public int Returns { get; private set; }
        public Vector3 Center => hoop.position;
        public bool Ready => (!rules.Endless || rules.CanShoot && transition <= 0) && cooldown <= 0 && Active < Mathf.Min(Balls.Length, c.activeLimit);
        public event Action<Surface, Vector3, float> Hit;
        public event Action<Outcome> Scored;

        public BasketballPhysics(BasketballConfiguration config, BasketballRules match)
        {
            c = config;
            rules = match;
            scene = SceneManager.CreateScene("Basketball physics " + Guid.NewGuid().ToString("N"), new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            simulation = scene.GetPhysicsScene();
            Material(Surface.Wall, c.wallBounce);
            Material(Surface.Board, c.boardBounce);
            Material(Surface.Rim, c.rimBounce);
            Material(Surface.Ramp, c.floorBounce);
            Material(Surface.Ball, .32f);
            walls = Root("Enclosure");
            for (int i = -1; i <= 1; i += 2)
                Box(walls, new Vector3(i * (HalfWidth + .05f), 1.5f, 1.2f), new Vector3(.1f, 5, 4.4f), Surface.Wall);
            Box(walls, new Vector3(0, 1.5f, 3.17f), new Vector3(2.4f, 5, .1f), Surface.Wall);
            Box(walls, new Vector3(0, 1.5f, -.85f), new Vector3(2.4f, 5, .1f), Surface.Wall);
            Box(walls, new Vector3(0, 3.85f, 1.2f), new Vector3(2.4f, .1f, 4.4f), Surface.Wall);
            var slope = Root("Return");
            slope.transform.SetPositionAndRotation(new Vector3(0, RampOrigin, 0), Quaternion.Euler(-Mathf.Atan(Slope) * Mathf.Rad2Deg, 0, 0));
            ramp = Box(slope, new Vector3(0, -.07f, 1.2f), new Vector3(2.4f, .14f, 4.6f), Surface.Ramp);

            hoop = Root("Moving hoop").AddComponent<Rigidbody>();
            hoop.isKinematic = true;
            board = Box(hoop.gameObject, new Vector3(0, BoardY, BoardZ + .05f),
                new Vector3(BoardWidth, BoardHeight, .1f), Surface.Board);
            for (int i = 0; i < Segments; i++)
            {
                var part = new GameObject("Arc");
                part.transform.SetParent(hoop.transform, false);
                var capsule = ring[i] = part.AddComponent<CapsuleCollider>();
                capsule.direction = 2;
                capsule.radius = c.rimTube;
                capsule.sharedMaterial = materials[(int)Surface.Rim];
                capsule.contactOffset = .002f;
            }
            Balls = new BasketballBall[c.balls];
            for (int i = 0; i < Balls.Length; i++)
            {
                var go = Root("Shot " + i);
                go.SetActive(false);
                var ball = Balls[i] = go.AddComponent<BasketballBall>();
                ball.world = this;
                var collider = go.AddComponent<SphereCollider>();
                collider.radius = c.radius;
                collider.contactOffset = .002f;
                collider.sharedMaterial = materials[(int)Surface.Ball];
                var body = ball.Body = go.AddComponent<Rigidbody>();
                body.mass = c.mass;
                body.useGravity = false;
                body.linearDamping = c.damping;
                body.angularDamping = .14f;
                body.maxLinearVelocity = c.speedLimit;
                body.maxAngularVelocity = 35;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }
            Reset(Difficulty.Normal);
        }

        GameObject Root(string name)
        {
            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, scene);
            return root;
        }

        void Material(Surface kind, float restitution)
        {
            materials[(int)kind] = new PhysicsMaterial(kind.ToString())
            {
                bounciness = restitution, dynamicFriction = c.friction, staticFriction = c.friction,
                bounceCombine = PhysicsMaterialCombine.Maximum
            };
        }

        BoxCollider Box(GameObject root, Vector3 center, Vector3 size, Surface surface)
        {
            var box = root.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            box.contactOffset = .002f;
            box.sharedMaterial = materials[(int)surface];
            return box;
        }

        internal Surface Identify(Collider other)
        {
            if (other == board) return Surface.Board;
            if (other == ramp) return Surface.Ramp;
            if (other.gameObject == walls) return Surface.Wall;
            return other is CapsuleCollider ? Surface.Rim : Surface.Ball;
        }

        internal void Impact(Surface surface, Vector3 point, float speed)
        {
            if (speed > .7f) Hit?.Invoke(surface, point, speed);
        }

        public void Reset(Difficulty difficulty)
        {
            level = difficulty;
            foreach (var b in Balls) b.gameObject.SetActive(false);
            Active = Returns = Recoveries = 0;
            cooldown = phase = speed = targetSpeed = previousSpeed = transition = 0;
            float radius = c.Profile(level).hoopRadius;
            float half = Mathf.PI / Segments;
            hoop.position = c.Center(level, 0);
            for (int i = 0; i < Segments; i++)
            {
                float angle = (2 * i + 1) * half;
                var arc = ring[i];
                arc.transform.localRotation = Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0);
                arc.transform.localPosition = arc.transform.localRotation * Vector3.right * (radius * Mathf.Cos(half));
                arc.height = 2 * (radius * Mathf.Sin(half) + c.rimTube);
            }
            Physics.SyncTransforms();
        }

        public bool Launch(Vector3 velocity)
        {
            if (!Ready || !rules.CanShoot || !(velocity.sqrMagnitude > 0) || float.IsInfinity(velocity.sqrMagnitude)) return false;
            foreach (var b in Balls)
            {
                if (b.Active) continue;
                long id = rules.Shoot();
                if (id == 0) return false;
                b.Fire(id, c.Launch(level), Vector3.ClampMagnitude(velocity, c.speedLimit), c.backspin);
                cooldown = c.reload;
                Active++;
                return true;
            }
            return false;
        }

        Vector3 NextCenter(float dt)
        {
            if (!rules.Endless) return c.Center(level, rules.Elapsed + dt);
            // Change frequency only between shots. Integrating phase keeps the rim continuous.
            float requested = c.EndlessSpeed(rules.Score.baskets);
            if (requested != targetSpeed)
            {
                previousSpeed = speed;
                targetSpeed = requested;
                transition = c.transitionTime;
            }
            if (transition > 0)
            {
                transition = Mathf.Max(0, transition - dt);
                speed = Mathf.SmoothStep(previousSpeed, targetSpeed, 1 - transition / c.transitionTime);
            }
            phase = Mathf.Repeat(phase + speed * dt, 2 * Mathf.PI);
            return new Vector3(c.endlessTravel * Mathf.Sin(phase), RimY, RimZ);
        }

        public void Step()
        {
            float dt = c.Step;
            if (!rules.Active) { rules.Tick(dt); return; }
            cooldown -= dt;
            Vector3 old = hoop.position;
            hoop.MovePosition(NextCenter(dt));
            foreach (var b in Balls)
            {
                if (!b.Active) continue;
                b.before = b.Body.position;
                b.Body.AddForce(Vector3.down * c.gravity, ForceMode.Acceleration);
            }
            simulation.Simulate(dt);
            foreach (var b in Balls)
            {
                if (!b.Active) continue;
                var p = b.Body.position;
                b.age += dt;
                var outcome = b.detector.Cross(b.before - old, p - hoop.position,
                    c.Profile(level).hoopRadius - c.rimTube - c.radius + .012f);
                if (outcome != Outcome.Open && rules.Resolve(b.Id, outcome))
                {
                    if (rules.Endless && c.EndlessSpeed(rules.Score.baskets) != targetSpeed)
                        transition = c.transitionTime;
                    Scored?.Invoke(outcome);
                    // Nets absorb horizontal momentum only after a validated crossing.
                    var v = b.Body.linearVelocity;
                    b.Body.linearVelocity = new Vector3(v.x * .21f, v.y * .73f, v.z * .21f);
                }
                if (b.settled) rules.Resolve(b.Id, Outcome.Miss);
                if (p.z < -.41f && p.y < .32f)
                {
                    Collect(b);
                    continue;
                }
                if ((p - b.anchor).sqrMagnitude > .025f) { b.anchor = p; b.still = 0; }
                b.still = b.Body.linearVelocity.sqrMagnitude > .04f ? 0 : b.still + dt;
                if (b.still > c.stuckTime && (b.settled || b.age >= c.shotLimit))
                {
                    // A release impulse may never turn an unresolved shot into a basket.
                    rules.Resolve(b.Id, Outcome.Miss);
                    b.Body.linearVelocity = new Vector3(-p.x * .75f, .6f, -1.6f);
                    b.still = 0;
                    Recoveries++;
                }
                // Safety net for escaped bodies or a stalled return chute.
                if (p.y < -1 || p.sqrMagnitude > 36 || (b.age > 9 && p.y < .6f))
                {
                    Recoveries++;
                    Collect(b);
                }
            }
            rules.Tick(dt);
        }

        void Collect(BasketballBall ball)
        {
            rules.Resolve(ball.Id, Outcome.Miss);
            ball.gameObject.SetActive(false);
            Active--;
            Returns++;
        }

        public void Dispose()
        {
            if (scene.IsValid() && scene.isLoaded) SceneManager.UnloadSceneAsync(scene);
            foreach (var material in materials) Object.Destroy(material);
        }
    }
}
