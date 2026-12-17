using UnityEngine;

namespace Arcade.Basketball
{
    public sealed class BasketballBall : MonoBehaviour
    {
        public Rigidbody Body { get; internal set; }
        public bool Active => gameObject.activeSelf;
        public long Id { get; internal set; }
        internal BasketballPhysics world;
        internal ScoreDetector detector;
        internal Vector3 before, anchor;
        internal float age, still;
        internal bool settled;
        public bool HitRim { get; private set; }
        public bool HitBoard { get; private set; }

        internal void Fire(long id, Vector3 start, Vector3 velocity, float spin)
        {
            Id = id;
            age = still = 0;
            detector = default;
            HitBoard = HitRim = settled = false;
            anchor = start;
            transform.SetPositionAndRotation(start, Quaternion.Euler(12, 21, -19));
            gameObject.SetActive(true);
            Body.position = start;
            Body.linearVelocity = velocity;
            Body.angularVelocity = Vector3.left * spin;
            Body.WakeUp();
        }

        void OnCollisionEnter(Collision collision)
        {
            Surface surface = world.Identify(collision.collider);
            HitBoard |= surface == Surface.Board;
            HitRim |= surface == Surface.Rim;
            detector.Contact = HitBoard || HitRim;
            if (surface == Surface.Ramp && transform.position.y < .65f) settled = true;
            if (collision.contactCount != 0)
                world.Impact(surface, collision.GetContact(0).point, collision.relativeVelocity.magnitude);
        }
    }
}
