using System;
using Arcade.Core;
using Arcade.Persistence;
using Arcade.Shared;
using Arcade.UI;
using UnityEngine;
using UnityEngine.UI;
using Shape = Arcade.UI.ArcadeGraphic.Shape;

namespace Arcade.NeonReflex
{
    public sealed class ReflexHud : ArcadeHud
    {
        static readonly Color32 Rose = new(255, 104, 170, 255);
        readonly Text[] gains = new Text[ReflexRules.Count];
        readonly float[] ages = new float[ReflexRules.Count];
        readonly Text[] records = new Text[2], details = new Text[2];
        ReflexGameController game;
        RectTransform safe, menu, play, shade, pause, stats, result, comboChip;
        Text mine, other, score, rival, timer, mode, combo, countdown, title, total, summary, high;
        int lastScore, lastClock, lastCount, lastCombo, lastLives;
        float pop;
        public Canvas Canvas { get; private set; }
        public bool InMenu => menu.gameObject.activeSelf;

        RectTransform Layer(string name)
        {
            var layer = Rect(safe, name, Middle, 0, 0, 0, 0);
            Stretch(layer);
            return layer;
        }

        RectTransform Plate(Transform parent, Vector2 anchor, float x, float y, float w, float h)
        {
            var rect = Rect(parent, "Panel", anchor, x, y, w, h);
            Art(rect, Edge, 22);
            Art(Rect(rect, "Face", Middle, 0, 0, w - 3, h - 3), Panel, 21);
            return rect;
        }

        RectTransform Button(Transform parent, string text, float x, float y, float w, Action action,
            bool primary = false, Vector2? anchor = null)
        {
            var b = ButtonAt(parent, anchor ?? Middle, x, y, w, () => { game.Click(); action(); }, primary);
            b.name = text;
            Label(b, text, 0, 1, w - 10, 34, 17, White);
            return b;
        }

        public void Build(ReflexGameController owner)
        {
            game = owner;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = Rect(transform, "Reflex HUD", Middle, 0, 0, 0, 0);
            Canvas = root.gameObject.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 12;
            root.gameObject.AddComponent<GraphicRaycaster>();
            safe = Rect(root, "Safe Area", Middle, 0, 0, 0, 0);
            menu = Layer("Menu");
            play = Layer("Game");
            Home();
            Game();
            shade = Layer("Dimmer");
            Art(shade, new Color(.027f, .014f, .082f, .76f), ray: true);
            pause = Plate(shade, Middle, 0, 0, 366, 294);
            Label(pause, Copy.Pause, 0, 94, 330, 48, 29, White);
            Button(pause, Copy.Resume, 0, 25, 300, game.TogglePause, true);
            Button(pause, Copy.ChooseMode, 0, -36, 300, game.Menu);
            Button(pause, Copy.Leave, 0, -97, 300, game.Leave);
            result = Plate(shade, Middle, 0, 0, 366, 434);
            title = Label(result, "", 0, 167, 340, 46, 26, Gold);
            total = Label(result, "", 0, 107, 332, 60, 38, White);
            high = Label(result, "", 0, 54, 334, 36, 19, Cyan);
            summary = Label(result, "", 0, 7, 330, 48, 17, Dim);
            Button(result, Copy.Replay, 0, -51, 300, () => game.Begin(game.Match.Mode), true);
            Button(result, Copy.ChooseMode, 0, -112, 300, game.Menu);
            Button(result, Copy.Leave, 0, -173, 300, game.Leave);
            stats = Plate(shade, Middle, 0, 0, 376, 508);
            Label(stats, Copy.Stats, 0, 204, 330, 42, 26, White);
            for (int i = 0; i < 2; i++)
            {
                var panel = Rect(stats, "Mode", Middle, 0, 87 - 175 * i, 332, 160);
                Art(panel, new Color(.216f, .184f, .41f), 18);
                Label(panel, i == 0 ? Copy.TimeTrial : Copy.Survival, 0, 54, 308, 33, 20, i == 0 ? Cyan : Gold);
                details[i] = Label(panel, "", 0, -17, 308, 107, 16, White);
            }
            Button(stats, Copy.Back, 0, -207, 308, game.Menu);
        }

        void Home()
        {
            var rules = game.config.rules;
            Art(Rect(menu, "Title", Top, 0, -35, 356, 49), White, 0, Shape.Logo).logoText = Copy.ReflexTitle;
            var legend = Rect(menu, "Legend", Top, 0, -85, 370, 35);
            Label(legend, string.Format(Copy.Gain, rules.cyan), -123, 0, 114, 32, 21, Cyan);
            Label(legend, string.Format(Copy.Gain, rules.gold), 0, 0, 114, 32, 21, Gold);
            Label(legend, Copy.Avoid, 123, 0, 114, 32, 18, Rose);
            for (int i = 0; i < 2; i++)
            {
                bool timed = i == 0;
                var m = timed ? ReflexMode.Timed : ReflexMode.Survival;
                var b = ButtonAt(menu, Bottom, 0, 174 - i * 60, 370, () => { game.Click(); game.Begin(m); }, timed);
                b.name = timed ? Copy.TimeTrial : Copy.Survival;
                Label(b, b.name, -73, 1, 200, 36, 18, White);
                records[i] = Label(b, "", 89, 1, 163, 40, 15, timed ? White : Gold);
            }
            Button(menu, Copy.Back, -95, 46, 179, game.Leave, anchor: Bottom);
            Button(menu, Copy.Stats, 95, 46, 179, Statistics, anchor: Bottom);
        }

        void Game()
        {
            var bar = Plate(play, Top, 0, -55, 386, 87);
            mine = Label(bar, Copy.Score, -121, 17, 126, 28, 14, Dim);
            other = Label(bar, Copy.High, 121, 17, 126, 28, 14, Dim);
            score = Label(bar, "", -121, -11, 126, 41, 25, Gold);
            rival = Label(bar, "", 121, -11, 126, 41, 20, Cyan);
            mode = Label(bar, "", 0, 17, 128, 28, 14, Dim);
            timer = Label(bar, "", 0, -11, 116, 41, 24, White);
            comboChip = Plate(play, Bottom, -85, 47, 201, 50);
            combo = Label(comboChip, "", 0, 0, 185, 35, 18, Gold);
            Button(play, Copy.Pause, 113, 47, 142, game.TogglePause, anchor: Bottom);
            countdown = Label(play, "", 0, 0, 340, 137, 86, White);
            countdown.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -4);
            for (int i = 0; i < gains.Length; i++)
            {
                var value = gains[i] = Label(play, "", 0, 0, 120, 45, 24, Gold);
                var outline = value.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(.08f, .04f, .17f, .95f);
                outline.effectDistance = new Vector2(1.6f, -1.6f);
            }
        }

        public void Layout(int width, int height, Rect bounds)
        {
            Canvas.scaleFactor = Mathf.Max(.08f, Mathf.Min(bounds.width / 420, bounds.height / 714));
            safe.anchorMin = new Vector2(bounds.xMin / width, bounds.yMin / height);
            safe.anchorMax = new Vector2(bounds.xMax / width, bounds.yMax / height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
        }

        public DuelPanel NetworkPanel() => DuelPanel.Create(safe, mine, other, rival);

        void Display(RectTransform page)
        {
            menu.gameObject.SetActive(page == menu);
            play.gameObject.SetActive(page == play);
            shade.gameObject.SetActive(page != menu && page != play);
            stats.gameObject.SetActive(page == stats);
            pause.gameObject.SetActive(page == pause);
            result.gameObject.SetActive(page == result);
        }

        static ReflexStats Read(ReflexMode m) => LocalData.Load<ReflexStats>(ReflexStats.Key(m));

        public void Menu()
        {
            Display(menu);
            var rules = game.config.rules;
            records[0].text = string.Format(Copy.ReflexSeconds, rules.seconds) + "   ·   " +
                Read(ReflexMode.Timed).bestScore.ToString("N0");
            records[1].text = string.Format(Copy.ReflexLife, rules.lives) + "   ·   " +
                Copy.ReflexTime(Read(ReflexMode.Survival).bestTicks);
        }

        void Statistics()
        {
            Display(stats);
            for (int i = 0; i < 2; i++)
            {
                var s = Read((ReflexMode)i);
                details[i].text = Copy.Games + "   " + s.rounds + "\n" + Copy.ReflexHits + "   " + s.hits +
                    "\n" + Copy.Best + "   " + s.bestCombo + "\n" + Copy.High + "   " + s.bestScore.ToString("N0") +
                    (i == 1 ? "   ·   " + Copy.ReflexTime(s.bestTicks) : "");
            }
        }

        public void StartRound()
        {
            Display(play);
            foreach (var value in gains) value.gameObject.SetActive(false);
            var m = game.Match;
            if (!game.Network)
            {
                var s = Read(m.Mode);
                rival.text = m.Timed ? s.bestScore.ToString("N0") : Copy.ReflexTime(s.bestTicks);
            }
            lastScore = lastClock = lastLives = lastCombo = lastCount = -1;
            Refresh(m, 0);
        }

        public void Paused() => Display(pause);
        public void Resume() => Display(play);

        public void Result(ReflexRules m, ReflexStats stats, bool record)
        {
            Display(result);
            title.text = record ? Copy.NewHigh : m.Timed ? Copy.RoundOver : Copy.ReflexOver;
            total.text = m.Timed ? m.Score.ToString("N0") : Copy.ReflexTime(m.Ticks);
            high.text = m.Timed ? string.Format(Copy.RecordPoints, stats.bestScore.ToString("N0")) :
                Copy.Score + "   " + m.Score.ToString("N0");
            summary.text = Copy.ReflexHits + "   " + m.Hits + "\n" + Copy.Best + "   " + m.BestCombo;
        }

        public void Gain(int index, int amount, bool gold)
        {
            var value = gains[index];
            ages[index] = 0;
            value.text = string.Format(Copy.Gain, amount);
            value.color = gold ? Gold : Cyan;
            value.gameObject.SetActive(true);
        }

        public void Refresh(ReflexRules match, float dt)
        {
            int count = (match.Countdown + ReflexRules.Hz - 1) / ReflexRules.Hz;
            if (count != lastCount)
            {
                lastCount = count;
                countdown.text = count > 0 ? count.ToString() : "";
            }
            if (lastScore != match.Score) score.text = (lastScore = match.Score).ToString("N0");
            if (lastLives != match.Lives)
            {
                lastLives = match.Lives;
                mode.text = match.Timed ? Copy.Clock : lastLives == 1 ? Copy.LastLife : string.Format(Copy.ReflexLife, lastLives);
                mode.color = match.Timed ? Dim : Rose;
            }
            int seconds = match.Timed ? (match.Limit - match.Ticks + ReflexRules.Hz - 1) / ReflexRules.Hz :
                match.Ticks / ReflexRules.Hz;
            if (lastClock != seconds) timer.text = string.Format(Copy.ReflexSeconds, lastClock = seconds);
            if (lastCombo != match.Combo)
            {
                lastCombo = match.Combo;
                combo.text = Copy.Combo + "  " + match.Combo + "    ×" + match.Multiplier;
                pop = .16f;
            }
            if (pop > 0)
            {
                pop = Mathf.Max(0, pop - dt);
                comboChip.localScale = Vector3.one * (1 + pop * .43f);
            }
            for (int i = 0; i < gains.Length; i++)
            {
                var value = gains[i];
                if (!value.gameObject.activeSelf) continue;
                float t = (ages[i] += dt) / .48f;
                if (t >= 1) { value.gameObject.SetActive(false); continue; }
                Vector2 screen = game.Board.Center(i);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(play, screen, Canvas.worldCamera, out var point);
                value.rectTransform.anchoredPosition = point + Vector2.up * (16 + t * 43);
                value.rectTransform.localScale = Vector3.one * (1.14f - t * .25f);
                var tint = value.color;
                tint.a = Mathf.Clamp01(2 - 2 * t);
                value.color = tint;
            }
        }
    }
}
