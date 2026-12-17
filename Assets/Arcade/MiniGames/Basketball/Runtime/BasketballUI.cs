using System;
using Arcade.Shared;
using Arcade.UI;
using UnityEngine;
using UnityEngine.UI;
using Shape = Arcade.UI.ArcadeGraphic.Shape;

namespace Arcade.Basketball
{
    public enum ScreenPage { Menu, Levels, Stats, Game, Pause, Quit, Restart, Pass, Results }

    public sealed class BasketballUI : ArcadeHud
    {
        static readonly Color32 Rose = new(255, 104, 170, 255);
        static readonly string[] Names = { Copy.Easy, Copy.Normal, Copy.Hard };
        readonly RectTransform[] pages = new RectTransform[9];
        readonly Text[] players = new Text[2], records = new Text[3], stats = new Text[8], best = new Text[3], avg = new Text[3];
        readonly Text[,] results = new Text[2, 6];
        BasketballGameController game;
        RectTransform safe, shade, counter, instruction, gesture, series, feedback;
        Text title, caption, timer, high, score, label, streak, factor, peak, points, count, status;
        Text winner, newRecord, passScore, passDetails, effects, mode;
        Text soloTab, localTab;
        RectTransform stars;
        string bonus;
        int previousScore, previousSecond, previousRun, previousCount, previousBest;
        float animation, age;
        bool statsLocal;
        public Canvas Canvas { get; private set; }
        public ScreenPage Current { get; private set; }
        public bool Preview => Current == ScreenPage.Menu || Current == ScreenPage.Levels || Current == ScreenPage.Stats;
        RectTransform Layer(ScreenPage page) => pages[(int)page];

        RectTransform Plate(Transform parent, Vector2 anchor, float x, float y, float w, float h)
        {
            var p = Rect(parent, "Panel", anchor, x, y, w, h);
            Art(p, Edge, 25);
            Art(Rect(p, "Face", Middle, 0, 0, w - 3, h - 3), Panel, 24);
            return p;
        }

        RectTransform Card(ScreenPage page, float height) => Plate(Layer(page), Middle, 0, 0, 384, height);

        Text Button(Transform parent, string text, float y, Action action, bool primary = false, float x = 0, float w = 308, int size = 18)
        {
            var b = ButtonAt(parent, Middle, x, y, w, () => { game.Click(); action(); }, primary);
            b.name = text;
            return Label(b, text, 0, 1, w - 8, 36, size, White);
        }

        public void Build(BasketballGameController owner)
        {
            game = owner;
            bonus = string.Format(Copy.Bonus, owner.config.bonus);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = Rect(transform, "Basketball HUD", Middle, 0, 0, 0, 0);
            Canvas = root.gameObject.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 12;
            root.gameObject.AddComponent<GraphicRaycaster>();
            shade = Rect(root, "Dimmer", Middle, 0, 0, 0, 0);
            Stretch(shade);
            Art(shade, new Color(.023f, .015f, .075f, .69f), ray: true);
            safe = Rect(root, "Safe Area", Middle, 0, 0, 0, 0);
            for (int i = 0; i < pages.Length; i++)
            {
                var page = pages[i] = Rect(safe, ((ScreenPage)i).ToString(), Middle, 0, 0, 0, 0);
                Stretch(page);
                page.gameObject.SetActive(false);
            }
            Menu();
            Play();
            Modals();
            Statistics();
            Results();
        }

        void Menu()
        {
            var home = Layer(ScreenPage.Menu);
            Art(Rect(home, "Title", Top, 0, -47, 364, 58), White, 0, Shape.Logo).logoText = Copy.BasketballTitle;
            var subtitle = Rect(home, "Caption", Top, 0, -91, 337, 32);
            Label(subtitle, string.Format(Copy.Challenge, game.config.duration), 0, 0, 285, 28, 17, Dim);
            Icon(subtitle, -139, 0, Gold, Shape.Spark);
            Icon(subtitle, 139, 0, Gold, Shape.Spark);
            var menu = Rect(home, "Modes", Bottom, 0, 142, 344, 270);
            Button(menu, Copy.Solo, 93, () => game.Select(false), true, 0, 330);
            Button(menu, Copy.Local, 31, () => game.Select(true), false, 0, 330);
            Button(menu, Copy.Stats, -31, () => { statsLocal = false; game.Show(ScreenPage.Stats); }, false, -85, 160, 16);
            Button(menu, Copy.Tutorial, -31, () => { game.Select(false); game.Begin(Difficulty.Normal, true); }, false, 85, 160, 16);
            Button(menu, Copy.Back, -93, () => game.Leave(), false, 0, 330);

            var levels = Card(ScreenPage.Levels, 494);
            title = Label(levels, "", 0, 188, 360, 46, 29, White);
            caption = Label(levels, "", 0, 146, 350, 28, 17, Gold);
            string[] descriptions = { Copy.Short, Copy.Standard, Copy.Moving };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                int y = 93 - i * 101;
                var b = ButtonAt(levels, Middle, 0, y, 332, () => { game.Click(); game.Begin((Difficulty)index); }, i == 1);
                Label(b, Names[i], -63, 1, 154, 36, 20, White, true, TextAnchor.MiddleLeft);
                records[i] = Label(b, "", 66, 1, 151, 34, 16, i == 1 ? White : Gold, true, TextAnchor.MiddleRight);
                Label(levels, descriptions[i], 0, y - 43, 350, 28, 16, Dim, false);
            }
            Button(levels, Copy.Back, -201, () => game.Show(ScreenPage.Menu));
        }

        void Play()
        {
            var hud = Layer(ScreenPage.Game);
            var top = Plate(hud, Top, -29, -38, 333, 70);
            var pause = ButtonAt(hud, Top, 170, -38, 52, () => { game.Click(); game.PauseMatch(); });
            pause.name = Copy.Pause;
            for (int sign = -1; sign <= 1; sign += 2)
                Art(Rect(pause, "Bar", Middle, sign * 5, 1, 5, 21), White, 2);
            label = Label(top, Copy.Score, -107, 17, 103, 23, 14, Dim);
            score = Label(top, "0", -107, -10, 106, 39, 28, Gold);
            Label(top, Copy.Clock, 0, 17, 100, 23, 14, Dim);
            timer = Label(top, "", 0, -10, 108, 39, 28, White);
            high = Label(top, "", 108, -10, 100, 36, 24, Cyan);
            mode = Label(top, Copy.High, 108, 17, 106, 23, 14, Dim);
            series = Plate(hud, Bottom, 0, 35, 356, 57);
            streak = Label(series, "", -108, 0, 131, 35, 16, White);
            factor = Label(series, "", -21, 0, 56, 38, 25, Gold);
            peak = Label(series, "", 83, 0, 166, 35, 15, Cyan);
            counter = Plate(hud, Middle, 0, 0, 188, 88);
            count = Label(counter, "", 0, 0, 170, 78, 47, Gold);
            feedback = Plate(hud, new Vector2(.5f, .505f), 0, 0, 228, 56);
            points = Label(feedback, "", 0, 0, 221, 47, 24, Gold);
            status = Label(Plate(hud, new Vector2(.5f, .425f), 0, 0, 217, 43), "", 0, 0, 207, 32, 16, White);

            instruction = Rect(hud, "Practice", Middle, 0, 0, 0, 0);
            Stretch(instruction);
            var help = Plate(instruction, new Vector2(.5f, .46f), 0, 0, 364, 79);
            Label(help, Copy.Swipe, 0, 13, 356, 34, 18, White);
            Label(help, Copy.Free, 0, -15, 320, 28, 16, Cyan);
            var go = Rect(instruction, "Start", Bottom, 0, 35, 250, 50);
            Button(go, Copy.Start, 0, game.StartTimed, true, 0, 249);
            gesture = Rect(instruction, "Gesture", new Vector2(.5f, .286f), 0, 0, 43, 83);
            Art(Rect(gesture, "Stroke", Middle, 0, -6, 6, 47), Gold, 3);
            Art(Rect(gesture, "Touch", Middle, 0, -29, 22, 22), White, 11);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var arrow = Rect(gesture, "Tip", Middle, 8 * sign, 14, 6, 29);
                arrow.localRotation = Quaternion.Euler(0, 0, sign * 43);
                Art(arrow, Gold, 3);
            }
        }

        void Modals()
        {
            var pause = Card(ScreenPage.Pause, 398);
            Label(pause, Copy.Pause, 0, 143, 326, 50, 33, White);
            Button(pause, Copy.Resume, 73, game.ResumeMatch, true);
            Button(pause, Copy.Restart, 8, () => game.Show(ScreenPage.Restart));
            effects = Button(pause, "", -57, game.ToggleEffects);
            EffectsLabel();
            Button(pause, Copy.Leave, -122, game.ConfirmExit);
            foreach (var page in new[] { ScreenPage.Quit, ScreenPage.Restart })
            {
                bool restart = page == ScreenPage.Restart;
                var panel = Card(page, 306);
                Label(panel, Copy.Abandon, 0, 94, 352, 43, 30, White);
                Label(panel, Copy.LostProgress, 0, 36, 313, 58, 17, Dim, false);
                Button(panel, Copy.Cancel, -30, game.CancelExit, true);
                Button(panel, restart ? Copy.Restart : Copy.Leave, -97, () =>
                {
                    if (restart) game.Begin(game.Level, game.Practice);
                    else game.Leave();
                });
            }
        }

        void Statistics()
        {
            var card = Card(ScreenPage.Stats, 670);
            Label(card, Copy.Stats, 0, 286, 330, 53, 30, White);
            soloTab = Button(card, Copy.Solo, 225, () => { statsLocal = false; Fill(); }, false, -85, 158, 16);
            localTab = Button(card, Copy.Local, 225, () => { statsLocal = true; Fill(); }, false, 85, 158, 16);
            string[] names = { Copy.Total, Copy.Games, Copy.Shots, Copy.Baskets, Copy.Accuracy, Copy.Swishes, Copy.Best, Copy.TopAccuracy };
            for (int i = 0; i < names.Length; i++)
            {
                float y = 170 - i * 34;
                Label(card, names[i], -45, y, 225, 30, 17, Dim, false, TextAnchor.MiddleLeft);
                stats[i] = Label(card, "", 103, y, 112, 31, 18, White, true, TextAnchor.MiddleRight);
            }
            Label(card, Copy.Level, -91, -112, 129, 25, 14, Cyan, true, TextAnchor.MiddleLeft);
            Label(card, Copy.High, 31, -112, 94, 25, 15, Gold);
            Label(card, Copy.Average, 119, -112, 97, 25, 15, Dim);
            for (int i = 0; i < 3; i++)
            {
                int y = -149 - 34 * i;
                Label(card, Names[i], -91, y, 129, 30, 17, White, true, TextAnchor.MiddleLeft);
                best[i] = Label(card, "", 31, y, 93, 30, 18, Gold);
                avg[i] = Label(card, "", 119, y, 96, 30, 17, White);
            }
            Button(card, Copy.Back, -280, () => game.Show(ScreenPage.Menu));
        }

        void Fill()
        {
            var t = statsLocal ? game.Stats.local : game.Stats.solo;
            soloTab.color = statsLocal ? Dim : Cyan;
            localTab.color = statsLocal ? Cyan : Dim;
            stats[0].text = (game.Stats.solo.games + game.Stats.local.games).ToString();
            stats[1].text = t.games.ToString();
            stats[2].text = t.shots.ToString();
            stats[3].text = t.baskets.ToString();
            stats[4].text = $"{t.Accuracy:0.#} %";
            stats[5].text = t.swishes.ToString();
            stats[6].text = t.best.ToString();
            stats[7].text = $"{t.topAccuracy:0.#} %";
            for (int i = 0; i < 3; i++)
            {
                var r = t.For((Difficulty)i);
                best[i].text = r.best.ToString();
                avg[i].text = r.Average.ToString("0.#");
            }
        }

        void Results()
        {
            var pass = Card(ScreenPage.Pass, 374);
            Label(pass, string.Format(Copy.Player, 1), 0, 136, 337, 40, 25, Cyan);
            passScore = Label(pass, "", 0, 84, 337, 59, 43, Gold);
            passDetails = Label(pass, "", 0, 39, 352, 32, 16, Dim);
            Label(pass, Copy.Pass, 0, -9, 365, 46, 19, White);
            Button(pass, Copy.Next, -68, game.Prepare, true);
            Button(pass, Copy.Leave, -131, game.ConfirmExit);
            var card = Card(ScreenPage.Results, 555);
            winner = Label(card, "", 0, 216, 370, 56, 29, Gold);
            newRecord = Label(card, "", 0, 172, 362, 36, 20, Cyan);
            stars = Rect(card, "Record", Middle, 0, 172, 337, 34);
            Icon(stars, -112, 0, Gold, Shape.Spark);
            Icon(stars, 112, 0, Gold, Shape.Spark);
            for (int j = 0; j < 2; j++)
                players[j] = Label(card, string.Format(Copy.PlayerShort, j + 1), 36 + j * 91, 135, 90, 26, 16, j == 0 ? Cyan : White);
            string[] names = { Copy.Score, Copy.Baskets, Copy.Shots, Copy.Accuracy, Copy.Swishes, Copy.Best };
            for (int i = 0; i < names.Length; i++)
            {
                int y = 99 - i * 39;
                Label(card, names[i], -82, y, 163, 40, 18, Dim, false, TextAnchor.MiddleLeft);
                for (int j = 0; j < 2; j++)
                    results[j, i] = Label(card, "", 36 + j * 91, y, 97, 38, i == 0 ? 24 : 18, j == 0 ? Cyan : White);
            }
            Button(card, Copy.Replay, -157, () => game.Begin(game.Level), true);
            Button(card, Copy.Leave, -220, game.Leave);
        }

        public void Summary(bool record, bool pass)
        {
            var current = game.Match.Score;
            if (pass)
            {
                passScore.text = current.points.ToString();
                passDetails.text = $"{current.baskets} / {current.shots}   ·   {current.Accuracy:0.#} %   ·   {current.swishes} {Copy.Swishes}";
                return;
            }
            void FillColumn(int j, RoundResult r)
            {
                results[j, 0].text = r.points.ToString();
                results[j, 1].text = r.baskets.ToString();
                results[j, 2].text = r.shots.ToString();
                results[j, 3].text = $"{r.Accuracy:0.#} %";
                results[j, 4].text = r.swishes.ToString();
                results[j, 5].text = r.best.ToString();
            }
            stars.gameObject.SetActive(record);
            winner.text = Copy.RoundOver;
            newRecord.text = record ? Copy.NewHigh : Names[(int)game.Level];
            foreach (var player in players) player.gameObject.SetActive(game.First.HasValue);
            if (game.First.HasValue)
            {
                var first = game.First.Value;
                winner.text = current.points == first.points ? Copy.Equal : string.Format(Copy.Winner, first.points > current.points ? 1 : 2);
                FillColumn(0, first);
            }
            else for (int i = 0; i < 6; i++) results[0, i].text = "";
            FillColumn(1, current);
        }

        public void Celebrate(float dt)
        {
            age += dt;
            stars.localScale = Vector3.one * (game.Stats.reduced ? 1 : 1 + .095f * Mathf.Sin(age * 5));
        }

        public void EffectsLabel() => effects.text = game.Stats.reduced ? Copy.LowFx : Copy.FullFx;

        public void Display(ScreenPage page)
        {
            Current = page;
            shade.gameObject.SetActive(page != ScreenPage.Game && page != ScreenPage.Menu);
            for (int i = 0; i < pages.Length; i++) pages[i].gameObject.SetActive((int)page == i);
            if (page == ScreenPage.Stats) Fill();
            if (page != ScreenPage.Levels) return;
            title.text = game.Local ? Copy.Local : Copy.Solo;
            caption.text = game.Local ? Copy.Versus : Copy.Level;
            for (int i = 0; i < 3; i++)
                records[i].text = string.Format(Copy.RecordPoints, (game.Local ? game.Stats.local : game.Stats.solo).For((Difficulty)i).best);
        }

        public void Layout(int width, int height, Rect bounds)
        {
            Canvas.scaleFactor = Mathf.Max(.08f, Mathf.Min(bounds.width / 420, bounds.height / 714));
            safe.anchorMin = new Vector2(bounds.xMin / width, bounds.yMin / height);
            safe.anchorMax = new Vector2(bounds.xMax / width, bounds.yMax / height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
        }

        public void StartRound()
        {
            previousScore = previousSecond = previousRun = previousCount = previousBest = -1;
            animation = age = 0;
            label.text = game.Local ? string.Format(Copy.Player, game.First.HasValue ? 2 : 1) : Copy.Score;
            high.text = (game.First?.points ?? game.Record).ToString();
            mode.text = game.First.HasValue ? Copy.Target : Copy.High;
            instruction.gameObject.SetActive(game.Practice);
            series.gameObject.SetActive(!game.Practice);
            feedback.gameObject.SetActive(false);
            status.text = "";
        }

        public void Award(bool swish, bool combo, int value)
        {
            animation = .61f;
            points.text = (combo ? Copy.Combo + " ×" + game.Match.Factor : swish ? Copy.Swish : Copy.Basket) + "   +" + value;
            points.color = combo ? Gold : swish ? Cyan : White;
            feedback.gameObject.SetActive(true);
        }

        public void Refresh(float dt, int number, int seconds)
        {
            age += dt;
            var match = game.Match;
            var r = match.Score;
            if (previousScore != r.points) score.text = (previousScore = r.points).ToString();
            if (previousSecond != seconds)
            {
                previousSecond = seconds;
                timer.text = game.Practice ? "–" : $"{seconds / 60:00}:{seconds % 60:00}";
            }
            bool late = !game.Practice && seconds <= game.config.finalWindow;
            timer.color = late ? Rose : White;
            timer.transform.localScale = Vector3.one * (late ? 1 + .09f * Mathf.Abs(Mathf.Sin(age * 7)) : 1);
            if (previousRun != match.Streak)
            {
                previousRun = match.Streak;
                streak.text = Copy.Streak + "  " + match.Streak;
                factor.text = "×" + match.Factor;
            }
            if (previousBest != r.best) peak.text = Copy.Best + "  " + (previousBest = r.best);
            counter.gameObject.SetActive(number > 0);
            if (number != previousCount) count.text = (previousCount = number).ToString();
            if (game.Practice)
            {
                gesture.gameObject.SetActive(r.shots == 0);
                gesture.anchoredPosition = new Vector2(0, 32 * Mathf.Sin(age * 4));
            }
            status.text = game.Practice ? "" : match.State == RoundState.Finishing ? Copy.Ending :
                game.Court.Active >= Mathf.Min(game.config.balls, game.config.activeLimit) ? Copy.Empty : late && game.config.bonus > 0 ? bonus : "";
            status.transform.parent.gameObject.SetActive(status.text.Length != 0);
            if (animation <= 0) return;
            animation -= dt;
            feedback.gameObject.SetActive(animation > 0);
            feedback.anchoredPosition = new Vector2(0, (1 - animation / .61f) * 12);
            feedback.localScale = Vector3.one * Mathf.Min(1, Mathf.Min(1.17f - animation * .39f, animation * 7));
        }
    }
}
