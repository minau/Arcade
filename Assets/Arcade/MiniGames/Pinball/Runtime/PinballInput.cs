using UnityEngine;
using UnityEngine.InputSystem;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace Arcade.Pinball
{
    public sealed class PinballInput
    {
        const int MouseId = -1, SpaceId = -2;
        readonly PinballConfiguration config;
        int? left, right, spring;
        float startY, held, dragged;
        public float Pull { get; private set; }
        public bool Charging => spring.HasValue;
        public bool Left { get; private set; }
        public bool Right { get; private set; }

        public PinballInput(PinballConfiguration c) => config = c;

        public void Clear()
        {
            left = right = spring = null;
            Left = Right = false;
            Pull = held = dragged = 0;
        }

        void Down(int id, Vector2 p, bool ready)
        {
            if (ready && !Charging && (id == SpaceId || p.x >= .5f))
            {
                spring = id;
                startY = p.y;
                held = dragged = Pull = 0;
            }
            else if (p.x < .5f) left ??= id;
            else right ??= id;
        }

        void Up(int id, bool cancel, ref float shot)
        {
            if (id == left) left = null;
            if (id == right) right = null;
            if (id != spring) return;
            if (!cancel) shot = Mathf.Clamp01(Mathf.Max(Pull, dragged / config.dragDistance));
            spring = null;
            Pull = 0;
        }

        public float Read(Rect area, RectTransform pause, bool ready, float dt)
        {
            float shot = -1;
            var touches = Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++)
            {
                var t = touches[i];
                var p = Rect.PointToNormalized(area, t.screenPosition);
                if (t.phase == Phase.Began && !RectTransformUtility.RectangleContainsScreenPoint(pause, t.screenPosition))
                    Down(t.touchId, p, ready);
                if (t.touchId == spring) dragged = Mathf.Max(dragged, startY - p.y);
                if (t.phase == Phase.Ended || t.phase == Phase.Canceled)
                    Up(t.touchId, t.phase == Phase.Canceled, ref shot);
            }
            var m = Mouse.current;
            if (m != null)
            {
                var point = m.position.ReadValue();
                var p = Rect.PointToNormalized(area, point);
                if (m.leftButton.wasPressedThisFrame && !RectTransformUtility.RectangleContainsScreenPoint(pause, point))
                    Down(MouseId, p, ready);
                if (spring == MouseId) dragged = Mathf.Max(dragged, startY - p.y);
                if (m.leftButton.wasReleasedThisFrame) Up(MouseId, false, ref shot);
            }
            var k = Keyboard.current;
            if (k != null && ready && k.spaceKey.wasPressedThisFrame) Down(SpaceId, Vector2.one, true);
            if (k != null && k.spaceKey.wasReleasedThisFrame) Up(SpaceId, false, ref shot);
            Left = left.HasValue || k != null && (k.leftArrowKey.isPressed || k.leftShiftKey.isPressed || k.aKey.isPressed);
            Right = right.HasValue || k != null && (k.rightArrowKey.isPressed || k.rightShiftKey.isPressed || k.dKey.isPressed);
            if (Charging)
            {
                held += dt;
                Pull = Mathf.Clamp01(Mathf.Max(held / config.fullPull, dragged / config.dragDistance));
            }
            return shot;
        }
    }
}
