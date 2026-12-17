using UnityEngine;
using UnityEngine.InputSystem;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace Arcade.AirHockey
{
    public sealed class AirHockeyInputController : IMalletSource
    {
        sealed class Contact
        {
            public int? id;
            public Vector2 point;
            public bool grabbing;
        }
        readonly Contact lower = new(), upper = new();
        readonly AirHockeyConfiguration c;
        readonly Camera camera;
        readonly Plane rink = new(Vector3.up, Vector3.zero);

        public AirHockeyInputController(AirHockeyConfiguration config, Camera camera)
        {
            c = config;
            this.camera = camera;
        }

        public void Clear() => lower.id = upper.id = null;
        public void Reacquire() => lower.grabbing = upper.grabbing = true;
        public void Begin(int id, Vector2 point, bool local)
        {
            if (lower.id == id || upper.id == id) return;
            var slot = point.y <= 0 ? lower : upper;
            if (slot.id.HasValue || slot == upper && !local) return;
            slot.id = id;
            slot.point = point;
            slot.grabbing = true;
        }

        public void Move(int id, Vector2 point)
        {
            if (lower.id == id) lower.point = point;
            if (upper.id == id) upper.point = point;
        }

        public void Release(int id)
        {
            if (lower.id == id) lower.id = null;
            if (upper.id == id) upper.id = null;
        }

        Vector2 Project(Vector2 pixel)
        {
            var ray = camera.ScreenPointToRay(pixel);
            rink.Raycast(ray, out float distance);
            var point = ray.GetPoint(distance);
            return new Vector2(point.x, point.z);
        }

        public void Poll(bool local, RectTransform pauseButton)
        {
            var touches = Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++)
            {
                var t = touches[i];
                if (t.phase == Phase.Ended || t.phase == Phase.Canceled) Release(t.touchId);
                else if (t.phase == Phase.Began)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint(pauseButton, t.screenPosition))
                        Begin(t.touchId, Project(t.screenPosition), local);
                }
                else Move(t.touchId, Project(t.screenPosition));
            }
            var mouse = Mouse.current;
            if (mouse == null) return;
            var p = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame && !RectTransformUtility.RectangleContainsScreenPoint(pauseButton, p))
                Begin(-1, Project(p), local);
            if (mouse.leftButton.isPressed) Move(-1, Project(p));
            else Release(-1);
        }

        public Command Read(AirHockeyPhysics table, Side side, float dt)
        {
            var slot = side == Side.Lower ? lower : upper;
            Vector2 current = side == Side.Lower ? table.Lower : table.Upper;
            if (!slot.id.HasValue) return new Command(current, 0);
            Vector2 target = table.Limit(slot.point, side);
            if ((current - target).sqrMagnitude < c.malletRadius * c.malletRadius) slot.grabbing = false;
            return new Command(target, slot.grabbing ? c.grabSpeed : c.malletSpeed);
        }
    }
}
