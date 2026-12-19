using System;
using Arcade.Persistence;
using Arcade.Room;
using Arcade.Shared;
using UnityEngine;
using UnityEngine.UI;
using Shape = Arcade.UI.ArcadeGraphic.Shape;

namespace Arcade.UI
{
    public sealed partial class RoomHud : ArcadeHud
    {
        RectTransform safe, sheet, home, modal;
        Text title, description, status;
        ArcadeGraphic accent;
        Canvas canvas;
        RectTransform play, exit, actions, guide, guideCard;
        Text guideTitle, guideText;
        public bool ReadingRules => guide && guide.gameObject.activeSelf;
        public void OpenRules() => guide.gameObject.SetActive(true);
        public bool CloseRules()
        {
            if (!ReadingRules) return false;
            guide.gameObject.SetActive(false);
            return true;
        }
        Rect lastSafe;
        Vector2Int lastScreen;
        float slide;

        public void Build(Preferences prefs, Action back, Action settings, Action apply, Action launch = null)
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
            var center = ButtonAt(home, Bottom, -101, 65, 158, back);
            BuildLan();
            Icon(center, -51, 1, Cyan, Shape.Focus);
            Label(center, Copy.Center, 15, 1, 112, 32, 16, White);

            sheet = Rect(safe, "Machine", Bottom, 0, 138, 378, 234);
            Art(sheet, Edge, 28, ray: true);
            Art(Rect(sheet, "Card", Middle, 0, 0, 375, 231), Panel, 27);
            accent = Art(Rect(sheet, "Accent", Middle, 0, 115, 93, 4), Gold, 2);
            title = Label(sheet, "", 0, 75, 336, 43, 29, White);
            description = Label(sheet, "", 0, 27, 323, 49, 17, Dim, false);
            status = Label(sheet, "", 0, -18, 336, 30, 16, Gold);
            play = ButtonAt(sheet, Middle, 86, -71, 160, () => launch?.Invoke(), true);
            playCaption = Label(play, Copy.Play, 0, 1, 150, 32, 18, White);
            exit = ButtonAt(sheet, Middle, 0, -71, 175, back, true);
            Icon(exit, -47, 0, White, Shape.Arrow);
            Label(exit, Copy.Back, 12, 1, 102, 32, 17, White);
            actions = Rect(sheet, "Actions", Middle, 0, -71, 350, 50);
            Label(ButtonAt(actions, Middle, -116, 0, 108, back), Copy.Back, 0, 1, 106, 34, 17, White);
            alternatePlay = Label(ButtonAt(actions, Middle, 116, 0, 108, () => launch?.Invoke(), true), Copy.Play, 0, 1, 106, 34, 17, White);
            var rules = ButtonAt(actions, Middle, 0, 0, 108, OpenRules);
            Label(rules, Copy.Rules, 0, 1, 105, 32, 17, White);
            sheet.gameObject.SetActive(false);

            guide = Rect(root, "Rules overlay", Middle, 0, 0, 0, 0);
            Stretch(guide);
            Art(guide, new Color(.022f, .016f, .08f, .81f), ray: true);
            guideCard = Rect(guide, "Rules", Middle, 0, 0, 372, 584);
            Art(guideCard, Panel, 27, ray: true);
            guideTitle = Label(guideCard, "", 0, 236, 335, 46, 28, Gold);
            guideText = Label(guideCard, "", 0, 21, 309, 370, 18, White, false, TextAnchor.MiddleLeft);
            Label(ButtonAt(guideCard, Middle, 0, -229, 300, back, true), Copy.Done, 0, 0, 280, 36, 18, White);
            guide.gameObject.SetActive(false);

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
            CloseRules();
            selectedId = def ? def.id : null;
            home.gameObject.SetActive(!def);
            sheet.gameObject.SetActive(def);
            if (!def) return;
            title.text = def.title;
            description.text = machineInfo = def.description;
            exit.anchoredPosition = new Vector2(def.available ? -86 : 0, -71);
            status.gameObject.SetActive(!def.available);
            status.text = Copy.Soon;
            description.rectTransform.anchoredPosition = new Vector2(0, def.available ? 10 : 27);
            bool details = !string.IsNullOrEmpty(def.rules);
            actions.gameObject.SetActive(details);
            exit.gameObject.SetActive(!details);
            play.gameObject.SetActive(!details && def.available);
            if (details)
            {
                description.rectTransform.anchoredPosition = new Vector2(0, 27);
                guideText.text = def.rules;
                guideTitle.text = def.title + " · " + Copy.Rules;
                status.gameObject.SetActive(true);
                int best = LocalData.Load<MachineRecord>(def.recordKey).bestScore;
                string points = Mathf.Max(0, best).ToString("N0");
                status.text = machineRecord = def.id == "SausageSlide"
                    ? string.Format(Copy.SlideRecords, LocalData.Load<Core.SlideStats>(def.recordKey).bestDistance, best)
                    : def.id == "NeonReflex"
                    ? string.Format(Copy.ReflexRecords, points, Copy.ReflexTime(
                        LocalData.Load<Core.ReflexStats>(Core.ReflexStats.Key(Core.ReflexMode.Survival)).bestTicks))
                    : string.Format(Copy.RecordPoints, points);
            }
            RefreshLan();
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
            guideCard.anchoredPosition = ((RectTransform)modal.GetChild(0)).anchoredPosition =
                (lastSafe.center - (Vector2)lastScreen * .5f) / canvas.scaleFactor;
        }

        void PositionSheet() => sheet.anchoredPosition = new Vector2(0, Mathf.Lerp(-126, 138, 1 - Mathf.Pow(1 - slide, 3)));

        void Update()
        {
            UpdateLan();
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
