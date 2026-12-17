using UnityEngine;

namespace Arcade.Shared
{
    public sealed class FloatProp : MonoBehaviour
    {
        public float speed = 30;
        public float height = .08f;
        Vector3 home;
        void Awake() => home = transform.localPosition;
        void Update()
        {
            transform.localPosition = home + Vector3.up * (height * Mathf.Sin(Time.time * 2));
            transform.localRotation = Quaternion.Euler(0, speed * Time.time, 0);
        }
    }
}
