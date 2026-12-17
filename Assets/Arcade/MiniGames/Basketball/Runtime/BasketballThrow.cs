using UnityEngine;
using UnityEngine.InputSystem;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace Arcade.Basketball
{
    // Use device timestamps. Intermediate samples contribute by length, never by frame count.
    public sealed class BasketballThrow
    {
        readonly BasketballConfiguration c;
        Vector2 start, last;
        double began;
        float length;
        int? finger;
        public bool Held => finger.HasValue;

        public BasketballThrow(BasketballConfiguration config) => c = config;
        public void Cancel() => finger = null;

        public bool Begin(int id, Vector2 p, double time)
        {
            if (Held || p.y < 0 || p.y > c.startZone || Mathf.Abs(p.x - .5f) > c.startWidth) return false;
            finger = id;
            start = last = p;
            began = time;
            length = 0;
            return true;
        }

        public void Move(int id, Vector2 p)
        {
            if (finger != id || (last - p).sqrMagnitude < .00004f) return;
            length += (p - last).magnitude;
            last = p;
        }

        public bool Release(int id, Vector2 p, double time, Difficulty level, out Vector3 velocity)
        {
            velocity = default;
            if (finger != id) return false;
            Cancel();
            var delta = p - start;
            if (delta.y < c.minSwipe || Mathf.Abs(delta.x) > delta.y * 2.1f) return false;
            float duration = Mathf.Clamp((float)(time - began), .045f, c.gestureWindow);
            float path = Mathf.Clamp(length + (p - last).magnitude, delta.magnitude, delta.magnitude * 1.06f);
            float speed = Mathf.Min(2, path / duration / c.neutralSpeed);
            float distance = delta.y / c.neutralSwipe;
            float signal = Mathf.Lerp(distance, speed, c.speedWeight);
            var profile = c.Profile(level);
            float power = Mathf.Clamp(1 + c.response.Evaluate(signal) * c.vertical * profile.sensitivity,
                c.minPower, c.maxPower);
            // A longer push produces more loft. A quick flick favours the backboard.
            float t = c.flightTime * (1 + Mathf.Clamp(distance - speed, -.7f, .7f) * .046f);
            float rise = BasketballConfiguration.RimY - c.Launch(level).y;
            float aim = delta.x * c.horizontal * profile.sensitivity * c.neutralSwipe / Mathf.Max(.18f, delta.y);
            float vy = rise / t + c.gravity * (t + c.Step) * .5f;
            velocity = Vector3.ClampMagnitude(new Vector3(aim / t,
                vy * (1 + .34f * (power - 1)), profile.distance / t * power) * (1 + c.damping * t * .5f), c.speedLimit);
            return true;
        }

        public bool Poll(Rect area, bool ready, Difficulty level, out Vector3 velocity)
        {
            velocity = default;
            Vector2 Point(Vector2 pixel) => Rect.PointToNormalized(area, pixel);
            var touches = Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++)
            {
                var t = touches[i];
                var p = Point(t.screenPosition);
                if (t.phase == Phase.Canceled) { if (finger == t.touchId) Cancel(); }
                else if (t.phase == Phase.Ended)
                {
                    if (Release(t.touchId, p, t.time, level, out velocity)) return true;
                }
                else if (t.phase == Phase.Began && ready && area.Contains(t.screenPosition)) Begin(t.touchId, p, t.startTime);
                else Move(t.touchId, p);
            }
            var m = Mouse.current;
            if (m == null) return false;
            var pos = m.position.ReadValue();
            if (ready && m.leftButton.wasPressedThisFrame && area.Contains(pos)) Begin(-1, Point(pos), m.lastUpdateTime);
            if (m.leftButton.isPressed) Move(-1, Point(pos));
            return m.leftButton.wasReleasedThisFrame && Release(-1, Point(pos), m.lastUpdateTime, level, out velocity);
        }
    }
}
