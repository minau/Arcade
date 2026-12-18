using System;
using Arcade.Core;
using Arcade.Shared;
using Arcade.UI;
using UnityEngine;
using UnityEngine.UI;
using Shape = Arcade.UI.ArcadeGraphic.Shape;

namespace Arcade.Pinball
{
    public enum PinPage { Play, Pause, Restart, Leave, Summary }

    public sealed class PinballUI : ArcadeHud
    {
        static readonly Color32 Rose = new(255, 99, 174, 255);
        static readonly Color32[] Tints = { Cyan, Rose, Gold };
        static readonly string[] Groups = { Copy.Pops, Copy.Targets, Copy.Lanes };
        readonly RectTransform[] pages = new RectTransform[5];
        readonly ArcadeGraphic[] progress = new ArcadeGraphic[9];
        readonly Text[] values = new Text[6];
        PinballGameController game;
        RectTransform safe, dim, objectives, notice, charge, power;
        Text scoreTitle, rivalTitle, high, total, balls, multiple, left, right, message, points, effects, clicks, record, heading;
        ArcadeGraphic leftPad, rightPad;
        int previous, oldBalls, oldFactor, seconds, lastCombo;
        float timer, pulse, age;
        bool priority;
        public Canvas Canvas { get; private set; }
        public PinPage Page { get; private set; }
        public RectTransform SummaryPanel { get; private set; }
        public RectTransform PauseButton { get; private set; }

        RectTransform Plate(Transform parent, Vector2 anchor, float x, float y, float w, float h)
        {
            var p = Rect(parent, "Panel", anchor, x, y, w, h);
            Art(p, Edge, 23);
            Art(Rect(p, "Fill", Middle, 0, 0, w - 3, h - 3), Panel, 22);
            return p;
        }

        Text Button(Transform parent, string label, float y, Action action, bool primary = false)
        {
            var button = ButtonAt(parent, Middle, 0, y, 305, () => { game.Click(); action(); }, primary);
            button.name = label;
            return Label(button, label, 0, 1, 295, 36, 18, White);
        }

        public void Build(PinballGameController owner)
        {
            game = owner;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = Rect(transform, "Pinball HUD", Middle, 0, 0, 0, 0);
            Canvas = root.gameObject.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 12;
            root.gameObject.AddComponent<GraphicRaycaster>();
            dim = Rect(root, "Shade", Middle, 0, 0, 0, 0);
            Stretch(dim);
            Art(dim, new Color(.028f, .013f, .083f, .69f), ray: true);
            safe = Rect(root, "Safe Area", Middle, 0, 0, 0, 0);
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i] = Rect(safe, ((PinPage)i).ToString(), Middle, 0, 0, 0, 0);
                Stretch(pages[i]);
            }
            var hud = pages[0];
            var top = Plate(hud, Top, -30, -35, 340, 66);
            scoreTitle = Label(top, Copy.Score, -100, 15, 123, 24, 14, Dim);
            total = Label(top, "", -100, -11, 138, 36, 24, Gold);
            rivalTitle = Label(top, Copy.High, 28, 15, 113, 24, 14, Dim);
            high = Label(top, "", 28, -10, 124, 32, 20, White);
            Label(top, Copy.Orbs, 124, 15, 66, 24, 14, Dim);
            balls = Label(top, "", 124, -10, 66, 34, 24, Cyan);
            PauseButton = ButtonAt(hud, Top, 170, -35, 54, () => { game.Click(); game.PauseMatch(); });
            PauseButton.name = Copy.Pause;
            for (int s = -1; s <= 1; s += 2) Art(Rect(PauseButton, "Bar", Middle, s * 5, 1, 5, 20), White, 2);

            objectives = Rect(hud, "Missions", Top, -25, -94, 346, 42);
            for (int g = 0; g < 3; g++)
            {
                float x = 113 * (g - 1);
                Label(objectives, Groups[g], x, 9, 112, 23, 15, White);
                for (int i = 0; i < 3; i++)
                    progress[3 * g + i] = Art(Rect(objectives, "Light", Middle, x + (i - 1) * 23, -10, 17, 7), Edge, 3.5f);
            }
            multiple = Label(Plate(hud, Top, 174, -94, 54, 41), "", 0, 0, 52, 33, 22, Gold);
            notice = Rect(hud, "Event", Top, -26, -94, 343, 47);
            message = Label(notice, "", -43, 0, 247, 41, 18, Cyan);
            points = Label(notice, "", 118, 0, 111, 40, 20, Gold);

            var controls = Rect(hud, "Controls", Bottom, 0, 34, 395, 57);
            var pad = Rect(controls, "Left", Middle, -101, 0, 192, 54);
            leftPad = Art(pad, Panel, 26);
            left = Label(pad, "", 0, 1, 188, 45, 16, Cyan);
            var pad2 = Rect(controls, "Right", Middle, 101, 0, 192, 54);
            rightPad = Art(pad2, Panel, 26);
            right = Label(pad2, "", 0, 1, 188, 45, 16, Rose);
            charge = Rect(pad2, "Charge", Middle, 0, -16, 136, 5);
            Art(charge, Edge, 2);
            power = Rect(charge, "Power", new Vector2(0, .5f), 0, 0, 1, 5);
            power.pivot = new Vector2(0, .5f);
            Art(power, Gold, 2);
            BuildMenus();
        }

        void BuildMenus()
        {
            var pause = Plate(pages[(int)PinPage.Pause], Middle, 0, 0, 377, 460);
            Label(pause, Copy.Pause, 0, 176, 340, 55, 33, White);
            Button(pause, Copy.Resume, 105, game.ResumeMatch, true);
            Button(pause, Copy.Restart, 42, () => Display(PinPage.Restart));
            effects = Button(pause, "", -21, () => game.Toggle(true));
            clicks = Button(pause, "", -84, () => game.Toggle(false));
            Button(pause, Copy.Leave, -147, () => Display(PinPage.Leave));
            foreach (var page in new[] { PinPage.Restart, PinPage.Leave })
            {
                var confirm = Plate(pages[(int)page], Middle, 0, 0, 376, 310);
                Label(confirm, Copy.Abandon, 0, 96, 352, 46, 28, Gold);
                Label(confirm, Copy.LostProgress, 0, 36, 303, 58, 18, Dim, false);
                Button(confirm, Copy.Cancel, -30, () => Display(PinPage.Pause), true);
                bool restart = page == PinPage.Restart;
                Button(confirm, restart ? Copy.Restart : Copy.Leave, -94, () => { if (restart) game.Begin(); else game.Leave(); });
            }
            var card = SummaryPanel = Plate(pages[(int)PinPage.Summary], Middle, 0, 0, 380, 547);
            heading = Label(card, Copy.Final, 0, 215, 360, 48, 30, Gold);
            record = Label(card, "", 0, 167, 352, 39, 20, Cyan);
            string[] names = { Copy.Score, Copy.High, Copy.Missions, Copy.BestCombo, Copy.Hits, Copy.Duration };
            for (int i = 0; i < names.Length; i++)
            {
                float y = 110 - i * 39;
                Label(card, names[i], -74, y, 174, 36, 18, Dim, false, TextAnchor.MiddleLeft);
                values[i] = Label(card, "", 85, y, 150, 37, i == 0 ? 24 : 19, i == 0 ? Gold : White, true, TextAnchor.MiddleRight);
            }
            Button(card, Copy.Replay, -157, game.Begin, true);
            Button(card, Copy.Leave, -219, game.Leave);
        }

        public void Options(PinballStatistics stats)
        {
            effects.text = stats.reducedEffects ? Copy.LowFx : Copy.FullFx;
            clicks.text = stats.quietBats ? Copy.Quiet : Copy.Loud;
        }

        public void Back()
        {
            switch (Page)
            {
                case PinPage.Play: game.PauseMatch(); break;
                case PinPage.Pause: game.ResumeMatch(); break;
                case PinPage.Summary: game.Leave(); break;
                default: Display(PinPage.Pause); break;
            }
        }

        public void Display(PinPage page)
        {
            Page = page;
            dim.gameObject.SetActive(page != PinPage.Play);
            for (int i = 0; i < pages.Length; i++) pages[i].gameObject.SetActive(i == (int)page);
        }

        public void Layout(int w, int h, Rect area)
        {
            Canvas.scaleFactor = Mathf.Max(.08f, Mathf.Min(area.width / 420, area.height / 714));
            safe.anchorMin = new Vector2(area.xMin / w, area.yMin / h);
            safe.anchorMax = new Vector2(area.xMax / w, area.yMax / h);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
        }

        public DuelPanel NetworkPanel() => DuelPanel.Create(safe, scoreTitle, rivalTitle, high);

        public void StartRound()
        {
            high.text = game.Stats.bestScore.ToString("N0");
            previous = oldFactor = oldBalls = lastCombo = seconds = -1;
            timer = pulse = age = 0;
            priority = false;
            Display(PinPage.Play);
        }

        public void Award(Award award, PinballScore score)
        {
            pulse = .19f;
            if (priority && timer > 0 && award.mission == Mission.None) return;
            priority = award.mission != Mission.None;
            if (!priority && score.Combo < 3) return;
            timer = priority ? 1.18f : .52f;
            message.color = priority ? Gold : Cyan;
            message.text = priority ? string.Format(Copy.MissionWon, Groups[(int)award.mission - 1]) : Copy.Combo + "  " + score.Combo;
            points.text = "+" + award.points.ToString("N0");
        }

        public void Refresh(PinballRules match, float pull, bool a, bool b, float dt)
        {
            age += dt;
            if (Page == PinPage.Summary)
            {
                record.transform.localScale = Vector3.one * (1 + (game.Stats.reducedEffects ? 0 : .05f * Mathf.Sin(age * 5)));
                return;
            }
            timer -= dt;
            pulse = Mathf.Max(0, pulse - dt);
            var s = match.Score;
            if (previous != s.Points)
            {
                previous = s.Points;
                total.text = previous.ToString("N0");
                for (int j = 0; j < 9; j++)
                    progress[j].color = s.Count((Mission)(1 + j / 3)) > j % 3 ? Tints[j / 3] : Edge;
            }
            total.transform.localScale = Vector3.one * (1 + (game.Stats.reducedEffects ? 0 : pulse * .53f));
            if (oldFactor != s.Factor) multiple.text = "×" + (oldFactor = s.Factor);
            if (oldBalls != match.Balls) balls.text = (oldBalls = match.Balls).ToString();
            bool ready = match.State == BallState.Ready;
            bool returning = match.State == BallState.Returning;
            bool banner = timer > 0 && !ready && !returning;
            notice.gameObject.SetActive(banner);
            objectives.gameObject.SetActive(!banner);
            charge.gameObject.SetActive(ready);
            if (ready) power.sizeDelta = new Vector2(136 * pull, 5);
            leftPad.color = a ? Violet : Panel;
            rightPad.color = b || ready ? Violet : Panel;
            right.color = b || ready ? White : Rose;
            if (ready)
            {
                left.text = Copy.LeftBat;
                right.text = pull > 0 ? Copy.Release : Copy.Pull;
            }
            else if (returning)
            {
                left.text = match.Saved ? Copy.Saved : Copy.LostBall;
                right.text = Copy.NextBall;
                seconds = lastCombo = -1;
            }
            else
            {
                int remaining = Mathf.CeilToInt(match.Shield);
                if (remaining != seconds || lastCombo != s.Combo)
                {
                    left.text = remaining > 0 ? Copy.Shield + "  " + remaining + " s" :
                        s.Combo > 1 ? Copy.Combo + "  " + s.Combo : Copy.LeftBat;
                    lastCombo = s.Combo;
                    seconds = remaining;
                }
                right.text = Copy.RightBat;
            }
        }

        public void Finish(GameResult result, PinballStatistics stats)
        {
            heading.text = Copy.Final;
            record.text = result.NewRecord ? Copy.NewHigh : Copy.Galaxy;
            values[0].text = result.Score.ToString("N0");
            values[1].text = stats.bestScore.ToString("N0");
            values[2].text = result.Missions.ToString();
            values[3].text = result.BestCombo.ToString();
            values[4].text = result.Hits.ToString();
            int time = Mathf.FloorToInt(result.Seconds);
            values[5].text = $"{time / 60:00}:{time % 60:00}";
            Display(PinPage.Summary);
        }
    }
}
