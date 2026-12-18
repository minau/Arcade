using System;
using Arcade.Shared;
using Arcade.Multiplayer;
using Arcade.UI;
using UnityEngine;
using UnityEngine.UI;
using Shape = Arcade.UI.ArcadeGraphic.Shape;

namespace Arcade.AirHockey
{
    public enum Page { Menu, Levels, Scores, Game, Pause, Quit, Restart, Result }

    public sealed class AirHockeyUI : ArcadeHud
    {
        static readonly Color32 Rose = new(255, 87, 159, 255);
        readonly RectTransform[] pages = new RectTransform[8];
        readonly Text[] values = new Text[12];
        RectTransform safe, notice, upperPlate, lowerPlate;
        RectTransform backdrop;
        Text lower, upper, lowerLabel, upperLabel, banner, result, score, time, record;
        bool twoPlayers;
        Text networkStats, replay, diagnostics;
        RectTransform restart, debugToggle;
        float refresh;
        float pulse;
        Side scoring;
        AirHockeyGameController game;
        public RectTransform PauseButton { get; private set; }
        public Canvas Canvas { get; private set; }
        public Page Current { get; private set; }
        public bool Preview => Current == Page.Menu || Current == Page.Levels || Current == Page.Scores;

        RectTransform PanelAt(Transform parent, Vector2 anchor, float y, float w, float h)
        {
            var p = Rect(parent, "Panel", anchor, 0, y, w, h);
            Art(p, Edge, 28, ray: true);
            Art(Rect(p, "Inset", Middle, 0, 0, w - 3, h - 3), Panel, 27);
            return p;
        }

        Text Button(Transform parent, string label, float y, Action action, bool primary = false)
        {
            var btn = ButtonAt(parent, Middle, 0, y, 304, () => { game.Click(); action(); }, primary);
            btn.name = label;
            return Label(btn, label, 0, 1, 290, 38, 18, White);
        }

        RectTransform Card(Page page, float height)
        {
            var layer = pages[(int)page];

            return PanelAt(layer, Middle, 0, 376, height);
        }

        public void Build(AirHockeyGameController owner)
        {
            game = owner;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = Rect(transform, "Hockey HUD", Middle, 0, 0, 0, 0);
            Canvas = root.gameObject.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 12;
            root.gameObject.AddComponent<GraphicRaycaster>();
            backdrop = Rect(root, "Dimmer", Middle, 0, 0, 0, 0);
            Stretch(backdrop);
            Art(backdrop, new Color(.023f, .015f, .075f, .69f), ray: true);
            safe = Rect(root, "Safe Area", Middle, 0, 0, 0, 0);
            for (int i = 0; i < pages.Length; i++)
            {
                var layer = pages[i] = Rect(safe, ((Page)i).ToString(), Middle, 0, 0, 0, 0);
                Stretch(layer);
                layer.gameObject.SetActive(false);
            }
            var home = pages[(int)Page.Menu];
            var logo = Art(Rect(home, "Title", Top, 0, -52, 350, 56), White, 0, Shape.Logo);
            logo.logoText = Copy.HockeyTitle;
            var caption = Rect(home, "Mode", Top, 0, -100, 300, 30);
            Label(caption, string.Format(Copy.FirstTo, owner.config.winningScore), 0, 0, 250, 27, 17, Dim);
            Icon(caption, -98, 1, Gold, Shape.Spark);
            Icon(caption, 98, 1, Gold, Shape.Spark);
            var menu = Rect(home, "Modes", Bottom, 0, 146, 340, 270);
            Button(menu, Copy.Solo, 96, () => game.Show(Page.Levels), true);
            Button(menu, Copy.Local, 34, () => game.Begin(Mode.Local));
            Button(menu, Copy.Stats, -28, () => game.Show(Page.Scores));
            Button(menu, Copy.Back, -90, game.Leave);
            Button(menu, LanText.Network, 158, game.OpenNetwork);

            var levels = pages[(int)Page.Levels];
            var title = Rect(levels, "Title", Top, 0, -66, 384, 55);
            Label(title, Copy.Level, 0, 0, 314, 50, 31, White);
            Icon(title, -133, 0, Gold, Shape.Spark);
            Icon(title, 133, 0, Gold, Shape.Spark);
            var options = Rect(levels, "Options", Bottom, 0, 146, 340, 270);
            Button(options, Copy.Easy, 96, () => game.Begin(Mode.Easy));
            Button(options, Copy.Normal, 34, () => game.Begin(Mode.Normal), true);
            Button(options, Copy.Hard, -28, () => game.Begin(Mode.Hard));
            Button(options, Copy.Back, -90, () => game.Show(Page.Menu));

            var hud = pages[(int)Page.Game];
            upperPlate = Plate(hud, Top, -32, Rose, out upper, out upperLabel);
            lowerPlate = Plate(hud, Bottom, 32, Cyan, out lower, out lowerLabel);
            PauseButton = ButtonAt(hud, Vector2.one, -36, -32, 52, () => { game.Click(); game.PauseMatch(); });
            PauseButton.name = Copy.Pause;
            for (int i = -1; i <= 1; i += 2) Art(Rect(PauseButton, "Bar", Middle, i * 5, 1, 5, 21), White, 2);
            notice = PanelAt(hud, Middle, 0, 244, 95);
            banner = Label(notice, "", 0, 2, 235, 77, 43, Gold);
            notice.gameObject.SetActive(false);

            var pause = Card(Page.Pause, 325);
            Label(pause, Copy.Pause, 0, 105, 300, 52, 34, White);
            Button(pause, Copy.Resume, 32, game.ResumeMatch, true);
            restart = (RectTransform)Button(pause, Copy.Restart, -33, () => game.Show(Page.Restart)).transform.parent;
            Button(pause, Copy.Leave, -98, () => game.Show(Page.Quit));
            foreach (var kind in new[] { Page.Restart, Page.Quit })
            {
                var confirm = Card(kind, 303);
                Label(confirm, Copy.Abandon, 0, 97, 320, 49, 28, White);
                Label(confirm, Copy.LostProgress, 0, 42, 292, 55, 17, Dim, false);
                Button(confirm, kind == Page.Quit ? Copy.Leave : Copy.Restart, -27, () =>
                {
                    if (kind == Page.Quit) game.Leave(); else game.Begin(game.Mode);
                }, true);
                Button(confirm, Copy.Cancel, -91, () => game.Show(Page.Pause));
            }

            var end = Card(Page.Result, 391);
            result = Label(end, "", 0, 137, 360, 55, 31, Gold);
            score = Label(end, "", 0, 74, 330, 75, 51, White);
            time = Label(end, "", 0, 16, 320, 33, 19, Dim);
            record = Label(end, Copy.Record, 0, -18, 350, 34, 16, Gold);
            replay = Button(end, Copy.Replay, -76, game.Replay, true);
            Button(end, Copy.Leave, -139, game.Leave);

            var stats = Card(Page.Scores, 655);
            Label(stats, Copy.Stats, 0, 275, 330, 44, 31, White);
            string[] names = { Copy.Games, Copy.SoloGames, Copy.WinLoss, Copy.WinRate, Copy.Goals, Copy.Easy, Copy.Normal, Copy.Hard, Copy.Series, Copy.Fastest, Copy.LocalGames, Copy.LocalGoals };
            for (int i = 0; i < names.Length; i++)
            {
                float y = 216 - i * 31 - (i >= 5 ? 38 : 0) - (i >= 10 ? 14 : 0);
                Color color = i >= 10 ? Rose : i >= 5 && i <= 7 ? Gold : Cyan;
                Label(stats, names[i], 0, y, 320, 31, 16, Dim, false, TextAnchor.MiddleLeft);
                values[i] = Label(stats, "", 0, y, 320, 31, 17, color, true, TextAnchor.MiddleRight);
            }
            Label(stats, Copy.WinByMode, 0, 42, 320, 32, 16, White, true, TextAnchor.MiddleLeft);
            Button(stats, Copy.Back, -271, () => game.Show(Page.Menu), true);
            networkStats = Label(stats, "", 0, -215, 345, 32, 14, Gold);
            networkStats.resizeTextForBestFit = true;
            networkStats.resizeTextMinSize = 11;
            networkStats.resizeTextMaxSize = 14;
            if (!Debug.isDebugBuild) return;
            debugToggle = ButtonAt(hud, new Vector2(0, 1), 35, -32, 54, () =>
                diagnostics.transform.parent.gameObject.SetActive(!diagnostics.transform.parent.gameObject.activeSelf));
            Label(debugToggle, "ms", 0, 0, 48, 34, 15, Cyan);
            diagnostics = Label(PanelAt(hud, Top, -96, 358, 60), "", 0, 0, 344, 55, 15, White);
            diagnostics.transform.parent.gameObject.SetActive(false);
            debugToggle.gameObject.SetActive(false);
        }

        RectTransform Plate(Transform parent, Vector2 anchor, float y, Color color, out Text number, out Text who)
        {
            var plate = Rect(parent, "Score", anchor, 0, y, 242, 48);
            Art(plate, Panel, 24);
            Art(Rect(plate, "Marker", Middle, -99, 0, 6, 24), color, 3);
            number = Label(plate, "0", 78, 1, 70, 46, 33, color);
            who = Label(plate, "", -17, 1, 145, 35, 17, White);
            return plate;
        }

        public void Layout(int width, int height, Rect bounds)
        {
            Canvas.scaleFactor = Mathf.Max(.08f, Mathf.Min(bounds.width / 420, bounds.height / 714));
            safe.anchorMin = new Vector2(bounds.xMin / width, bounds.yMin / height);
            safe.anchorMax = new Vector2(bounds.xMax / width, bounds.yMax / height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
        }

        static string Clock(float seconds)
        {
            int t = Mathf.CeilToInt(seconds);
            return $"{t / 60:00}:{t % 60:00}";
        }

        public void Display(Page page)
        {
            Current = page;
            backdrop.gameObject.SetActive(page != Page.Game && page != Page.Menu && page != Page.Levels);
            for (int i = 0; i < pages.Length; i++) pages[i].gameObject.SetActive(i == (int)page);
            if (page == Page.Scores)
            {
                var s = game.Stats;
                networkStats.text = $"Wi-Fi · {s.LanGames} matchs · {s.lanWins} V / {s.lanLosses} D · {s.LanRate:0}% · Buts {s.lanScored}/{s.lanConceded}";
                string[] info ={s.Total.ToString(),s.SoloGames.ToString(),$"{s.soloWins} / {s.soloLosses}",
                    $"{s.Rate:0} %",$"{s.scored} / {s.conceded}",s.easyWins.ToString(),s.normalWins.ToString(),
                    s.hardWins.ToString(),s.bestStreak.ToString(),s.fastest>0?Clock(s.fastest):"—",
                    s.localGames.ToString(),$"{s.localLower} / {s.localUpper}"};
                for (int i = 0; i < values.Length; i++) values[i].text = info[i];
            }
        }

        public void ResetScores(Mode mode)
        {
            notice.gameObject.SetActive(false);
            upper.text = lower.text = "0";
            restart.gameObject.SetActive(mode != Mode.Network);
            replay.text = Copy.Replay;
            replay.transform.parent.GetComponent<Button>().interactable = true;
            bool local = twoPlayers = mode == Mode.Local;
            FormatScore(0, 0);
            upperPlate.localRotation = Quaternion.Euler(0, 0, local ? 180 : 0);
            lowerLabel.text = local ? string.Format(Copy.Player, 1) : Copy.You;
            upperLabel.text = local ? string.Format(Copy.Player, 2) : Copy.Bot + " · " + (mode == Mode.Easy ? Copy.Easy : mode == Mode.Normal ? Copy.Normal : Copy.Hard);
            pulse = 0;
            Animate(0);
        }

        public void NetworkNames(string mine, string peer)
        {
            foreach (var label in new[] { lowerLabel, upperLabel })
            {
                label.resizeTextForBestFit = true;
                label.resizeTextMaxSize = 17;
                label.resizeTextMinSize = 11;
            }
            lowerLabel.text = mine;
            upperLabel.text = peer;
            if (debugToggle) debugToggle.gameObject.SetActive(true);
        }

        public void Votes(bool voted, bool peer)
        {
            replay.text = voted ? LanText.Voted : peer ? LanText.Accept : Copy.Replay;
            replay.transform.parent.GetComponent<Button>().interactable = !voted;
            record.gameObject.SetActive(peer);
            record.text = LanText.Rematch;
        }

        public void Diagnostics(ulong ping, HockeyStream stream)
        {
            if (!diagnostics || !diagnostics.isActiveAndEnabled || Time.unscaledTime < refresh) return;
            refresh = Time.unscaledTime + .3f;
            diagnostics.text = $"RTT {ping} ms   ·   Pertes {stream.Loss:0.0}%   ·   {stream.Rate:0} Hz\nCorrection {stream.Correction:0.000} u";
        }

        public void Announce(string message, Color color, int size)
        {
            banner.text = message;
            banner.color = color;
            banner.fontSize = size;
            notice.gameObject.SetActive(message != null);
        }

        public void Count(string text) => Announce(text, Gold, 47);
        public void Serve(Side server, bool local)
        {
            string label = local ? string.Format(Copy.ServePlayer, server == Side.Lower ? 1 : 2) :
                server == Side.Lower ? Copy.Serve : game.Mode == Mode.Network ? LanText.OtherServe : Copy.ServeAI;
            Announce(label, server == Side.Lower ? Cyan : Rose, 23);
        }

        void FormatScore(int a, int b)
        {
            lower.text = twoPlayers ? $"{a}–{b}" : a.ToString();
            upper.text = twoPlayers ? $"{b}–{a}" : b.ToString();
            lower.fontSize = upper.fontSize = twoPlayers ? 23 : 33;
            lower.rectTransform.sizeDelta = upper.rectTransform.sizeDelta = new Vector2(twoPlayers ? 98 : 70, 46);
            lower.rectTransform.anchoredPosition = upper.rectTransform.anchoredPosition = new Vector2(twoPlayers ? 64 : 78, 1);
        }

        public void Goal(AirHockeyRules match)
        {
            scoring = match.Server == Side.Lower ? Side.Upper : Side.Lower;
            pulse = 1;
            FormatScore(match.Lower, match.Upper);
            Announce(Copy.Goal, scoring == Side.Lower ? Cyan : Rose, 44);
        }

        public void Animate(float dt)
        {
            pulse = Mathf.Max(0, pulse - dt * 1.95f);
            float amount = game.config.effects * pulse;
            lowerPlate.localScale = Vector3.one * (1 + (scoring == Side.Lower ? amount * .13f : 0));
            upperPlate.localScale = Vector3.one * (1 + (scoring == Side.Upper ? amount * .13f : 0));
            notice.localScale = Vector3.one * (1 + amount * .23f);
        }

        public void Finish(AirHockeyRules match, bool local, bool newRecord)
        {
            bool won = match.Winner == Side.Lower;
            result.text = local ? string.Format(Copy.Winner, won ? 1 : 2) : won ? Copy.Victory : Copy.Defeat;
            result.color = local || won ? Gold : Rose;
            score.text = $"{match.Lower}  –  {match.Upper}";
            time.text = string.Format(Copy.Time, Clock(match.Duration));
            record.gameObject.SetActive(newRecord);
            Display(Page.Result);
        }
    }
}
