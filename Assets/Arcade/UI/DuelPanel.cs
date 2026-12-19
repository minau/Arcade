using System;
using Arcade.Multiplayer;
using Arcade.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace Arcade.UI
{
    // One score card for both independent playfields. The live scores use the
    // existing HUD slots so the overlay never covers a shot or a flipper.
    public sealed class DuelPanel : ArcadeHud
    {
        public ScoreDuel Match { get; private set; }
        public bool Active => Match?.Active == true && hub && hub.Session == session;
        public static string Title(Duel contest) => contest switch
        {
            Duel.ReflexSurvival => Copy.Survival,
            Duel.TimeTrial or Duel.ReflexTime => Copy.TimeTrial,
            Duel.Endless => Copy.Endless,
            Duel.Pinball => LanText.ThreeBalls,
            _ => LanText.Network
        };

        LanHub hub;
        LanSession session;
        Func<ScoreJudge> prepare;
        Func<bool> save;
        Action cancelInput;
        Text myName, theirName, theirScore, headline, subtitle, myPoints, rivalPoints, detail, primary;
        RectTransform backdrop, firstButton;
        int previousScore = -1, previousBalls = -1, previousSecond = -1;
        bool otherFinished, confirm, dirty;

        static void Fit(Text label, int size)
        {
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = size;
        }

        public static DuelPanel Create(RectTransform area, Text mine, Text other, Text points)
        {
            var root = Rect(area, "Wi-Fi", Middle, 0, 0, 0, 0);
            Stretch(root);
            var view = root.gameObject.AddComponent<DuelPanel>();
            view.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            view.myName = mine;
            view.theirName = other;
            view.theirScore = points;
            Fit(mine, 14);
            Fit(other, 14);
            Fit(points, 21);
            points.color = Cyan;
            view.Build();
            return view;
        }

        void Build()
        {
            backdrop = Rect(transform, "Duel", Middle, 0, 0, 0, 0);
            Stretch(backdrop);
            Art(backdrop, new Color(.022f, .016f, .08f, .8f), ray: true);
            var card = Rect(backdrop, "Scores", Middle, 0, 0, 378, 448);
            Art(card, Edge, 26);
            Art(Rect(card, "Panel", Middle, 0, 0, 375, 445), Panel, 25);
            subtitle = Label(card, "", 0, 180, 328, 30, 17, Dim);
            headline = Label(card, "", 0, 127, 350, 60, 33, Gold);
            Fit(headline, 33);
            myPoints = Line(56, Gold);
            rivalPoints = Line(3, Cyan);
            detail = Label(card, "", 0, -53, 338, 52, 16, Dim);
            Fit(detail, 16);
            firstButton = ButtonAt(card, Middle, 0, -116, 316, Primary, true);
            primary = Label(firstButton, "", 0, 0, 300, 38, 18, White);
            Label(ButtonAt(card, Middle, 0, -178, 316, Secondary), Copy.Leave, 0, 0, 300, 38, 18, White);

            Text Line(float y, Color tint)
            {
                var row = Rect(card, "Score", Middle, 0, y, 317, 48);
                Art(row, new Color(.24f, .20f, .43f), 13);
                var value = Label(row, "", 0, 0, 288, 41, 22, tint);
                Fit(value, 22);
                return value;
            }
        }

        public void Connect(LanHub owner, Func<ScoreJudge> restart, Action clearInput, Func<bool> allowSave)
        {
            hub = owner;
            session = hub.Session;
            prepare = restart;
            cancelInput = clearInput;
            save = allowSave;
            hub.Changed += Changed;
            ResetDuel();
        }

        void ResetDuel()
        {
            Match?.Dispose();
            var judge = prepare();
            Match = new ScoreDuel(session, judge);
            previousScore = previousBalls = -1;
            confirm = false;
            myName.text = hub.Name == hub.Peer ? Copy.You : hub.Name;
            dirty = true;
            session.Act(Op.Ready);
            Render();
        }

        void Changed(Op op)
        {
            if (op == Op.Load) { ResetDuel(); return; }
            if (op == Op.Pause || op == Op.Resume || op == Op.Return || op == Op.Close)
            {
                cancelInput();
                confirm = false;
            }
            if (op == Op.Result) Match.Commit(save());
            dirty = true;
        }

        void LateUpdate()
        {
            if (!hub || hub.Session != session || session == null || !session.InGame) return;
            if (Match.Invalid) { hub.Close(LanText.InvalidPlay); return; }
            Match.Pump();
            Render();
        }

        void Render()
        {
            if (previousScore != Match.Other || previousBalls != Match.OtherBalls || otherFinished != Match.OtherDone)
            {
                previousScore = Match.Other;
                previousBalls = Match.OtherBalls;
                otherFinished = Match.OtherDone;
                theirName.text = hub.Peer + (otherFinished ? "  ✓" : "");
                theirScore.text = previousScore.ToString("N0");
                dirty = true;
            }
            bool visible = !Active;
            if (visible && previousSecond != Match.OtherTicks / Core.ReflexRules.Hz)
            {
                previousSecond = Match.OtherTicks / Core.ReflexRules.Hz;
                dirty = true;
            }
            if (!dirty && visible == backdrop.gameObject.activeSelf) return;
            dirty = false;
            backdrop.gameObject.SetActive(visible);
            if (!visible) return;

            bool final = session.State == LinkState.Finished;
            bool waiting = session.State == LinkState.Playing && !session.Paused;
            string title = confirm ? Copy.Abandon : final ? Outcome(Match.Outcome, 0) :
                session.Paused ? Copy.Pause : waiting ? LanText.Playing : LanText.Sync;
            string info = confirm ? Copy.LostProgress : final && Match.Record != null ? Balance(Match.Record) :
                waiting && session.Contest == Duel.Pinball ? Copy.Orbs + "  ·  " + Match.OtherBalls :
                waiting ? LanText.Confirming : LanText.Together;
            if (final && session.PeerVoted && !session.Voted) info = LanText.Rematch;
            bool survival = session.Contest == Duel.ReflexSurvival;
            string Player(string name, int ticks) => survival ? name + "   " + Copy.ReflexTime(ticks) : name;
            ShowCard(Title(session.Contest), title, Player(myName.text, Match.MyTicks), Player(hub.Peer, Match.OtherTicks),
                Match.Mine, Match.Other, info,
                confirm ? Copy.Cancel : final ? (session.Voted ? LanText.Voted : Copy.Replay) :
                session.Paused ? Copy.Resume : null);
            firstButton.GetComponent<Button>().interactable = !final || !session.Voted;
        }

        static string Outcome(int mine, int other) => mine == other ? LanText.Draw : mine > other ? Copy.Victory : Copy.Defeat;
        static string Balance(DuelRecord r) => string.Format(LanText.Balance, r.wins, r.draws, r.losses) +
            "\n" + string.Format(LanText.Best, r.best) + (r.bestTicks > 0 ? "   ·   " + Copy.ReflexTime(r.bestTicks) : "");

        void ShowCard(string mode, string title, string name, string peer, int mine, int other, string info, string action)
        {
            subtitle.text = mode;
            headline.text = title;
            myPoints.text = name + "     " + mine.ToString("N0");
            rivalPoints.text = peer + "     " + other.ToString("N0");
            detail.text = info;
            firstButton.gameObject.SetActive(action != null);
            primary.text = action;
        }

        void Primary()
        {
            if (confirm) { confirm = false; dirty = true; return; }
            if (session.Paused) session.Act(Op.Resume);
            else if (session.State == LinkState.Finished) session.Act(Op.Again);
        }

        void Secondary()
        {
            if (session.State == LinkState.Finished || confirm) { session.Act(Op.Return); return; }
            confirm = dirty = true;
        }

        public void Back()
        {
            if (confirm || session.Paused) Primary();
            else if (Active) session.Act(Op.Pause);
            else Secondary();
        }

        void OnDestroy()
        {
            if (hub) hub.Changed -= Changed;
            Match?.Dispose();
        }

#if UNITY_EDITOR
        public void Preview(Duel duel, int mine, int other, bool final)
        {
            myName.text = "Alex";
            theirName.text = "Camille";
            theirScore.text = other.ToString("N0");
            backdrop.gameObject.SetActive(final);
            ShowCard(Title(duel), Outcome(mine, other), myName.text, theirName.text, mine, other,
                Balance(new DuelRecord { wins = 3, draws = 1, losses = 2, best = mine }), Copy.Replay);
        }
#endif
    }
}
