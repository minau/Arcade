using Arcade.Room;
using UnityEngine;

namespace Arcade.View
{
    [RequireComponent(typeof(Camera))]
    public sealed class RoomCamera : MonoBehaviour
    {
        public static readonly Vector3 Center = new(0, 1.93f, 0);
        public static readonly Quaternion Overview = Quaternion.Euler(43, -33, 0);
        public const float RoomWidth = 14.55f;
        public const float MinWidth = 3.65f;
        public const float Distance = 30;

        Camera lens;
        Vector3 target, current;
        Quaternion orientation;
        float width, desiredWidth, lastAspect;
        ArcadeMachine focus;
        public float MaxWidth => Mathf.Max(RoomWidth, 23.8f * lens.aspect);
        public float SmallestWidth => Mathf.Max(MinWidth, 4.9f * lens.aspect);
        public float DesiredWidth => desiredWidth;
        public Vector3 Pivot => target;

        public void Initialize(Camera camera)
        {
            lens = camera;
            lens.orthographic = true;
            lastAspect = lens.aspect;
            Frame(null, true);
        }

        public void Frame(ArcadeMachine machine, bool instant = false)
        {
            focus = machine;
            orientation = machine ? machine.Rotation : Overview;
            desiredWidth = machine ? Mathf.Clamp(Mathf.Max(machine.frameWidth, 11.45f * lens.aspect),
                SmallestWidth, MaxWidth) : MaxWidth;
            // Keep the selected object above the bottom sheet.
            target = machine ? machine.Target - orientation * Vector3.up * (desiredWidth / lens.aspect * Mathf.Lerp(.115f, .174f, Mathf.InverseLerp(.48f, .72f, lens.aspect))) : Center;
            if (!instant) return;
            width = desiredWidth;
            current = target;
            transform.rotation = orientation;
            Apply();
        }

        public void Navigate(Vector2 delta, float zoomRatio)
        {
            if (focus) return;
            desiredWidth = Mathf.Clamp(desiredWidth * zoomRatio, SmallestWidth, MaxWidth);
            Vector3 offset = orientation * (Vector3)delta * (desiredWidth / Mathf.Max(1, lens.pixelWidth));
            offset -= (orientation * Vector3.forward) * (offset.y / (orientation * Vector3.forward).y);
            target -= offset;
            float freedom = Mathf.Lerp(.24f, 1, (MaxWidth - desiredWidth) / (MaxWidth - SmallestWidth));
            target.x = Mathf.Clamp(target.x, -4.25f * freedom, 4.25f * freedom);
            target.z = Mathf.Clamp(target.z, -5.6f * freedom, 5.6f * freedom);
        }

        void LateUpdate()
        {
            if (!lens) return;
            if (!Mathf.Approximately(lens.aspect, lastAspect))
            {
                lastAspect = lens.aspect;
                Frame(focus, true);
            }
            float t = 1 - Mathf.Exp(-8 * Time.unscaledDeltaTime);
            current = Vector3.Lerp(current, target, t);
            width = Mathf.Lerp(width, desiredWidth, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, orientation, t);
            Apply();
        }

        void Apply()
        {
            lens.orthographicSize = width / (2 * lens.aspect);
            transform.position = current - transform.forward * Distance;
        }
    }
}
