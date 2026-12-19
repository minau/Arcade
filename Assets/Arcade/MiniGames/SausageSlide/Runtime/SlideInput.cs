using Arcade.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Arcade.SausageSlide
{
    public sealed class SlideInput
    {
        int finger = -1;
        float start, top;
        public bool DuckRequested { get; private set; }
        bool mouse;

        public void Clear() { finger = -1; mouse = DuckRequested = false; }

        public float Read(Rect safe, SlideTuning tuning)
        {
            var keys = Keyboard.current;
            DuckRequested = keys != null && keys.downArrowKey.wasPressedThisFrame;
            if (keys != null && keys.leftArrowKey.isPressed) return -1;
            if (keys != null && keys.rightArrowKey.isPressed) return 1;
            var touches = Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++)
            {
                var t = touches[i];
                if (t.ended)
                {
                    if (t.touchId == finger && t.phase == UnityEngine.InputSystem.TouchPhase.Ended)
                        Swipe(t.screenPosition.y,safe.height,tuning);
                    continue;
                }
                if (finger == -1 && t.began && t.screenPosition.y < safe.yMax - safe.height * .14f)
                {
                    start = t.screenPosition.x;
                    top = t.screenPosition.y;
                    finger = t.touchId;
                    mouse = false;
                }
                if (finger == t.touchId)
                {
                    Swipe(t.screenPosition.y,safe.height,tuning);
                    return Axis(t.screenPosition.x, safe.width, tuning);
                }
            }
            finger = -1;
            var pointer = Mouse.current;
            if (touches.Count == 0 && pointer != null && pointer.leftButton.isPressed)
            {
                var pos = pointer.position.ReadValue();
                if (pointer.leftButton.wasPressedThisFrame && pos.y < safe.yMax - safe.height * .14f)
                {
                    start = pos.x;
                    top = pos.y;
                    mouse = true;
                }
                if (mouse)
                {
                    Swipe(pos.y,safe.height,tuning);
                    return Axis(pos.x, safe.width, tuning);
                }
            }
            else mouse = false;
            return 0;
        }

        void Swipe(float y, float height, SlideTuning tuning)
        {
            top = Mathf.Max(top,y);
            if (top - y < height * tuning.swipeThreshold) return;
            DuckRequested = true;
            top = y;
        }

        float Axis(float x, float width, SlideTuning tuning)
        {
            float extent = width * tuning.fullSteer;
            start = Mathf.Clamp(start, x - extent, x + extent);
            float dx = (x - start) / width;
            float amount = Mathf.InverseLerp(tuning.deadZone, tuning.fullSteer, Mathf.Abs(dx));
            return Mathf.Sign(dx) * amount * (.76f + .24f * amount);
        }
    }
}
