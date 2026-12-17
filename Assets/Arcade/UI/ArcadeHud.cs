using System;
using UnityEngine;
using UnityEngine.UI;
using Shape = Arcade.UI.ArcadeGraphic.Shape;

namespace Arcade.UI
{
    public abstract class ArcadeHud : MonoBehaviour
    {
        protected static readonly Color32 White = new(251, 249, 255, 255), Gold = new(255, 209, 102, 255),
            Dim = new(201, 198, 236, 255), Panel = new(31, 27, 62, 254), Edge = new(99, 80, 164, 255),
            Violet = new(115, 74, 236, 255), Cyan = new(54, 217, 255, 255);
        protected static readonly Vector2 Middle = new(.5f, .5f), Top = new(.5f, 1), Bottom = new(.5f, 0);
        protected Font font;

        protected static RectTransform Rect(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        protected static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        protected static ArcadeGraphic Art(RectTransform rect, Color color, float r = 0, Shape shape = Shape.Panel, bool ray = false)
        {
            var a = rect.gameObject.AddComponent<ArcadeGraphic>();
            a.shape = shape;
            a.color = color;
            a.radius = r;
            a.raycastTarget = ray;
            return a;
        }

        protected static ArcadeGraphic Icon(Transform parent, float x, float y, Color color, Shape shape) =>
            Art(Rect(parent, shape.ToString(), Middle, x, y, 32, 32), color, 0, shape);

        protected Text Label(Transform parent, string value, float x, float y, float w, float h, int size, Color color,
            bool bold = true, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var text = Rect(parent, "Label", Middle, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.alignment = align;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        protected RectTransform ButtonAt(Transform parent, Vector2 anchor, float x, float y, float w, Action action, bool primary = false)
        {
            var rect = Rect(parent, "Button", anchor, x, y, w, 50);
            Art(rect, primary ? Violet : Edge, 25, ray: true);
            var face = Art(Rect(rect, "Face", Middle, 0, 1, w - 3, 47), primary ? Violet : Panel, 24);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.onClick.AddListener(() => action());
            return rect;
        }

    }
}
