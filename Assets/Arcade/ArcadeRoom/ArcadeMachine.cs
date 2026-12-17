using UnityEngine;

namespace Arcade.Room
{
    public sealed class ArcadeMachine : MonoBehaviour
    {
        public MachineDefinition definition;
        public Vector3 localTarget;
        public Vector3 viewAngles;
        [Min(1)] public float frameWidth;
        public GameObject highlight;

        public Vector3 Target => transform.TransformPoint(localTarget);
        public Quaternion Rotation => transform.rotation * Quaternion.Euler(viewAngles);

        public void SetSelected(bool value)
        {
            if (highlight) highlight.SetActive(value);
        }
    }
}
