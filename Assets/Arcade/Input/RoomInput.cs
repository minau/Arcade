using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace Arcade.Controls
{
    public sealed class RoomInput : MonoBehaviour
    {
        public event Action<Vector2> Tap;
        public event Action<Vector2, float> Navigate;
        public event Action Back;
        readonly Gesture gesture = new();
        readonly List<RaycastResult> hits = new(8);
        PointerEventData pointer;
        bool multi, ui, touching, mouseDown;
        float separation;
        Vector2 midpoint;
        float Threshold => Mathf.Clamp(Screen.width * .018f, 6, 32);

        void OnEnable() => EnhancedTouchSupport.Enable();

        void OnDisable()
        {
            EnhancedTouchSupport.Disable();
            ResetGesture();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) ResetGesture();
        }

        void ResetGesture()
        {
            gesture.Cancel();
            mouseDown = multi = touching = ui = false;
            separation = 0;
        }

        bool OverUI(Vector2 position)
        {
            if (!EventSystem.current) return false;
            pointer ??= new PointerEventData(EventSystem.current);
            pointer.position = position;
            EventSystem.current.RaycastAll(pointer, hits);
            return hits.Count > 0;
        }

        void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Back?.Invoke();
            var contacts = Touch.activeTouches;
            if (contacts.Count > 0)
            {
                touching = true;
                var first = contacts[0];
                Vector2 p = first.screenPosition;
                if (contacts.Count >= 2)
                {
                    gesture.Cancel();
                    Vector2 q = contacts[1].screenPosition;
                    if (!multi) ui |= OverUI(p) || OverUI(q);
                    multi = true;
                    Vector2 center = (p + q) / 2;
                    float distance = Vector2.Distance(p, q);
                    if (!ui && separation > 5 && distance > 5)
                        Navigate?.Invoke(center - midpoint, separation / distance);
                    separation = distance;
                }
                else if (!multi)
                {
                    if (first.phase == Phase.Began)
                    {
                        ui = OverUI(p);
                        gesture.Begin(p, Threshold, ui);
                    }
                    else if (first.phase == Phase.Canceled) gesture.Cancel();
                    else if (first.phase == Phase.Ended) Release(p);
                    else Drag(p);
                }
                return;
            }
            if (touching) ResetGesture();

            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 point = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                mouseDown = true;
                gesture.Begin(point, Threshold, OverUI(point));
            }
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0 && !OverUI(point))
            {
                gesture.Cancel();
                Navigate?.Invoke(default, wheel > 0 ? .87f : 1.15f);
            }
            if (mouseDown && mouse.leftButton.wasReleasedThisFrame)
            {
                Release(point);
                mouseDown = false;
            }
            else if (mouseDown) Drag(point);
        }

        void Drag(Vector2 position)
        {
            var delta = gesture.Move(position);
            if (delta != Vector2.zero) Navigate?.Invoke(delta, 1);
        }

        void Release(Vector2 position)
        {
            if (gesture.End(position, OverUI(position))) Tap?.Invoke(position);
        }
    }
}
