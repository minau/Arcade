using UnityEngine;

namespace Arcade.Controls
{
    // Reject the whole sequence after UI contact, cancellation or a second finger.
    public sealed class Gesture
    {
        Vector2 start, previous;
        float thresholdSquared;
        bool active, blocked, dragged;

        public void Begin(Vector2 p, float threshold, bool overUI)
        {
            start = previous = p;
            thresholdSquared = threshold * threshold;
            active = true;
            dragged = false;
            blocked = overUI;
        }

        public Vector2 Move(Vector2 p)
        {
            if (blocked || !active) return default;
            dragged |= (p - start).sqrMagnitude >= thresholdSquared;
            var delta = p - previous;
            previous = p;
            return dragged ? delta : default;
        }

        public bool End(Vector2 p, bool overUI)
        {
            Move(p);
            bool tap = active && !dragged && !blocked && !overUI;
            active = false;
            return tap;
        }

        public void Cancel() => blocked = true;
    }
}
