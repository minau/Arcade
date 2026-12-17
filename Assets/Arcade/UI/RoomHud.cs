using System;
using Arcade.Persistence;
using Arcade.Room;
using Arcade.Shared;
using UnityEngine;
using UnityEngine.UI;
using Shape = Arcade.UI.ArcadeGraphic.Shape;

namespace Arcade.UI
{
    public sealed class RoomHud : MonoBehaviour
    {
        static readonly Color32 White = new(251, 249, 255, 255), Gold = new(255, 209, 102, 255),
            Dim = new(201, 198, 236, 255), Panel = new(31, 27, 62, 254), Edge = new(99, 80, 164, 255),
            Violet = new(115, 74, 236, 255), Cyan = new(54, 217, 255, 255);
        static readonly Vector2 Middle = new(.5f, .5f), Top = new(.5f, 1), Bottom = new(.5f, 0);
        RectTransform safe, sheet, home, modal;
        Text title, description, status;
        ArcadeGraphic accent;
        Canvas canvas;
        Font font;
        Rect lastSafe;
        Vector2Int lastScreen;
        float slide;

        static RectTransform Rect(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static ArcadeGraphic Art(RectTransform rect, Color color, float r = 0, Shape shape = Shape.Panel, bool ray = false)
        {
            var a = rect.gameObject.AddComponent<ArcadeGraphic>();
            a.shape = shape;
            a.color = color;
            a.radius = r;
            a.raycastTarget = ray;
            return a;
        }

        static ArcadeGraphic Icon(Transform parent, float x, float y, Color color, Shape shape) =>
            Art(Rect(parent, shape.ToString(), Middle, x, y, 32, 32), color, 0, shape);

        Text Label(Transform parent, string value, float x, float y, float w, float h, int size, Color color,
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

        RectTransform ButtonAt(Transform parent, Vector2 anchor, float x, float y, float w, Action action, bool primary = false)
        {
            var rect = Rect(parent, "Button", anchor, x, y, w, 50);
            Art(rect, primary ? Violet : Edge, 25, ray: true);
            var face = Art(Rect(rect, "Face", Middle, 0, 1, w - 3, 47), primary ? Violet : Panel, 24);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.onClick.AddListener(() => action());
            return rect;
        }

        public void Build(Preferences prefs, Action back, Action settings, Action apply)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = Rect(transform, "HUD", Middle, 0, 0, 0, 0);
            canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            root.gameObject.AddComponent<GraphicRaycaster>();
            safe = Rect(root, "Safe Area", Middle, 0, 0, 0, 0);
            Resize(Screen.width, Screen.height, Screen.safeArea);

            home = Rect(safe, "Overview", Middle, 0, 0, 0, 0);
            Stretch(home);
            Art(Rect(home, "ARCADE", Top, 0, -66, 270, 60), White, 0, Shape.Logo);
            Icon(ButtonAt(home, new Vector2(1, 1), -37, -62, 50, settings), 0, 1, White, Shape.Gear);
            Label(home, Copy.Select, 0, 0, 290, 32, 21, White).rectTransform.SetAnchored(Bottom, 0, 132);
            Icon(home, -125, 0, Gold, Shape.Spark).rectTransform.SetAnchored(Bottom, -126, 131);
            Icon(home, 125, 0, Gold, Shape.Spark).rectTransform.SetAnchored(Bottom, 126, 131);
            var center = ButtonAt(home, Bottom, 0, 65, 161, back);
            Icon(center, -51, 1, Cyan, Shape.Focus);
            Label(center, Copy.Center, 15, 1, 112, 32, 16, White);

            sheet = Rect(safe, "Machine", Bottom, 0, 138, 378, 234);
            Art(sheet, Edge, 28, ray: true);
            Art(Rect(sheet, "Card", Middle, 0, 0, 375, 231), Panel, 27);
            accent = Art(Rect(sheet, "Accent", Middle, 0, 115, 93, 4), Gold, 2);
            title = Label(sheet, "", 0, 75, 336, 43, 29, White);
            description = Label(sheet, "", 0, 27, 323, 49, 17, Dim, false);
            status = Label(sheet, "", 0, -18, 336, 30, 16, Gold);
            var exit = ButtonAt(sheet, Middle, 0, -71, 175, back, true);
            Icon(exit, -47, 0, White, Shape.Arrow);
            Label(exit, Copy.Back, 12, 1, 102, 32, 17, White);
            sheet.gameObject.SetActive(false);

            modal = Rect(root, "Settings overlay", Middle, 0, 0, 0, 0);
            Stretch(modal);
            Art(modal, new Color(.022f, .016f, .08f, .81f), ray: true);
            var card = Rect(modal, "Settings", Middle, 0, 0, 366, 455);
            Art(card, Edge, 28, ray: true);
            Art(Rect(card, "Card", Middle, 0, 0, 363, 452), Panel, 27);
            Label(card, Copy.Settings, 0, 174, 320, 43, 28, White);
            Volume(card, Copy.Master, 101, prefs.master, v => { prefs.master = v; apply(); });
            Volume(card, Copy.Music, 25, prefs.music, v => { prefs.music = v; apply(); });
            Volume(card, Copy.Effects, -51, prefs.effects, v => { prefs.effects = v; apply(); });
            Label(card, Copy.Haptics, 0, -105, 296, 38, 17, White, true, TextAnchor.MiddleLeft);
            var toggle = Rect(card, "Vibrations", Middle, 120, -105, 62, 46);
            var track = Art(Rect(toggle, "Track", Middle, 0, 0, 55, 31), Cyan, 16);
            var thumb = Art(Rect(track.transform, "Thumb", Middle, 0, 0, 23, 23), White, 12);
            void Refresh()
            {
                track.color = prefs.haptics ? Cyan : Edge;
                thumb.rectTransform.anchoredPosition = new Vector2(prefs.haptics ? 12 : -12, 0);
            }
            Refresh();
            Art(toggle, Color.clear, ray: true);
            var toggleButton = toggle.gameObject.AddComponent<Button>();
            toggleButton.targetGraphic = track;
            toggleButton.onClick.AddListener(() => { prefs.haptics = !prefs.haptics; Refresh(); });
            Label(ButtonAt(card, Middle, 0, -174, 296, back, true), Copy.Done, 0, 1, 260, 32, 17, White);
            modal.gameObject.SetActive(false);
            LayoutCard();
        }

        void Volume(Transform parent, string name, float y, float initial, Action<float> apply)
        {
            Label(parent, name, 0, y + 15, 296, 26, 17, White, true, TextAnchor.MiddleLeft);
            var value = Label(parent, "", 0, y + 15, 296, 26, 15, Cyan, true, TextAnchor.MiddleRight);
            var area = Rect(parent, name, Middle, 0, y - 14, 310, 44);
            Art(area, Color.clear, ray: true);
            var track = Rect(area, "Track", Middle, 0, 0, 288, 7);
            Art(track, Edge, 4);
            var fill = Art(Rect(track, "Fill", Middle, 0, 0, 0, 0), Cyan, 4);
            var handle = Art(Rect(track, "Handle", Middle, 0, 0, 23, 16), White, 12);
            var slider = area.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.SetValueWithoutNotify(initial);
            value.text = Mathf.RoundToInt(initial * 100) + " %";
            slider.onValueChanged.AddListener(v => { apply(v); value.text = Mathf.RoundToInt(v * 100) + " %"; });
        }

        public void ShowMachine(MachineDefinition def, bool instant = false)
        {
            home.gameObject.SetActive(!def);
            sheet.gameObject.SetActive(def);
            if (!def) return;
            title.text = def.title;
            description.text = def.description;
            status.text = def.available ? Copy.Available : Copy.Soon;
            accent.color = status.color = def.accent;
            slide = instant ? 1 : 0;
            PositionSheet();
        }

        public void ShowSettings(bool visible)
        {
            modal.gameObject.SetActive(visible);
            home.gameObject.SetActive(!visible && !sheet.gameObject.activeSelf);
        }

        public void Resize(int width, int height, Rect bounds)
        {
            lastScreen = new Vector2Int(width, height);
            lastSafe = bounds;
            canvas.scaleFactor = Mathf.Max(.1f, Mathf.Min(bounds.width / 420, bounds.height / 714));
            safe.anchorMin = new Vector2(bounds.xMin / width, bounds.yMin / height);
            safe.anchorMax = new Vector2(bounds.xMax / width, bounds.yMax / height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            if (modal) LayoutCard();
        }

        void LayoutCard()
        {
            ((RectTransform)modal.GetChild(0)).anchoredPosition =
                (lastSafe.center - (Vector2)lastScreen * .5f) / canvas.scaleFactor;
        }

        void PositionSheet() => sheet.anchoredPosition = new Vector2(0, Mathf.Lerp(-126, 138, 1 - Mathf.Pow(1 - slide, 3)));

        void Update()
        {
            if (!canvas) return;
            if (lastScreen.x != Screen.width || lastScreen.y != Screen.height || lastSafe != Screen.safeArea)
                Resize(Screen.width, Screen.height, Screen.safeArea);
            if (sheet.gameObject.activeSelf && slide < 1)
            {
                slide = Mathf.Min(1, slide + Time.unscaledDeltaTime * 3);
                PositionSheet();
            }
        }
    }

    static class HudAnchor
    {
        public static void SetAnchored(this RectTransform rect, Vector2 anchor, float x, float y)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = new Vector2(x, y);
        }
    }
}
