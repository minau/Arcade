using System;
using Arcade.Core;
using Arcade.Multiplayer;
using Arcade.Persistence;
using Arcade.Room;
using Arcade.Sound;
using Arcade.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Cue = Arcade.Basketball.BasketballAudio.Sound;

namespace Arcade.Basketball
{
    public sealed class BasketballGameController : MonoBehaviour, IMiniGame
    {
        public BasketballConfiguration config;
        public BasketballStatistics Stats { get; private set; }
        public string StatisticsKey { get; set; } = BasketballStatistics.Key;
        public BasketballRules Match { get; private set; }
        public BasketballPhysics Court { get; private set; }
        public BasketballUI Hud { get; private set; }
        public Challenge Mode { get; private set; }
        public Difficulty Level => Mode == Challenge.Endless ? Difficulty.Easy : Difficulty.Hard;
        public Camera Lens => view.lens;
        public bool Local { get; private set; }
        public bool Practice { get; private set; }
        public RoundResult? First { get; private set; }
        public int Record => (Local ? Stats.local : Stats.solo).For(Mode).best;
        public event Action ReturnRequested;
        GameSession session;
        public DuelPanel Network { get; private set; }
        ArcadeAudio bus;
        BasketballAudio audioFx;
        BasketballThrow gesture;
        BasketballView view;
        bool leaving;
        Rect bounds;
        int width, height, count, seconds;
        float accumulator;

        void OnEnable() => EnhancedTouchSupport.Enable();
        void OnDisable() => EnhancedTouchSupport.Disable();

        void Awake()
        {
            Application.targetFrameRate = 60;
            Stats = LocalData.Load<BasketballStatistics>(StatisticsKey);
            bus = GetComponent<ArcadeAudio>();
            bus.Initialize(Preferences.Load(), Array.Empty<ArcadeMachine>());
            audioFx = new BasketballAudio(bus, config);
            Match = new BasketballRules(config);
            Court = new BasketballPhysics(config, Match);
            gesture = new BasketballThrow(config);
            view = GetComponent<BasketballView>();
            view.Setup(config, Match, Court);
            view.Reduced = Stats.reduced;
            view.ResetCourt(Difficulty.Normal);
            Court.Hit += Contact;
            Court.Scored += Score;
            Match.Award += Award;
            Hud = GetComponent<BasketballUI>();
            Hud.Build(this);
            Show(ScreenPage.Menu);
            var hub = LanHub.Instance;
            if (hub && hub.State == LinkState.Loading && hub.Session.Scene == "Basketball")
            {
                Network = Hud.NetworkPanel();
                Match.Resolved += OnResolved;
                Network.Connect(hub, () =>
                {
                    Begin(hub.Session.Contest == Duel.Endless ? Challenge.Endless : Challenge.TimeTrial);
                    return hub.Host ? new BasketballJudge(config, Mode) : null;
                }, gesture.Cancel, () => !string.IsNullOrEmpty(StatisticsKey));
            }
        }

        void OnResolved(int id, Outcome outcome) => Network.Match.Send(PlayAction.Resolve, id, (int)outcome);

        public void Resize(int w, int h, Rect area)
        {
            width = w;
            height = h;
            bounds = area;
            Hud.Layout(w, h, area);
            view.Frame(w, h, area, Hud.Canvas.scaleFactor, Hud.Preview);
        }

        public void Show(ScreenPage page)
        {
            gesture.Cancel();
            Hud.Display(page);
            Resize(Screen.width, Screen.height, Screen.safeArea);
        }

        public void Click() => bus.Cue();
        public void Select(bool local)
        {
            Local = local;
            Show(ScreenPage.Modes);
        }

        public void Begin(Challenge mode, bool training = false)
        {
            session?.Dispose();
            Mode = mode;
            Practice = !Network && (training || !Stats.trained);
            First = null;
            session = new GameSession(this, ReturnToRoom);
            session.Start();
        }

        public void StartChallenge()
        {
            Stats.trained = true;
            Stats.Save(StatisticsKey);
            Practice = false;
            Prepare();
        }

        public void ToggleEffects()
        {
            view.Reduced = Stats.reduced = !Stats.reduced;
            Stats.Save(StatisticsKey);
            Hud.EffectsLabel();
        }

        void IMiniGame.Initialize() => gesture.Cancel();
        void IMiniGame.StartGame() => Prepare();

        public void Prepare()
        {
            Match.Start(Practice, Mode);
            Court.Reset(Level);
            view.ResetCourt(Level);
            accumulator = 0;
            count = seconds = -1;
            Hud.StartRound();
            Show(ScreenPage.Game);
            Refresh(0);
        }

        public bool Launch(Vector3 velocity)
        {
            if (Network && !Network.Active || !Court.Launch(velocity)) return false;
            if (Network) Network.Match.Send(PlayAction.Launch);
            view.Launch();
            audioFx.Play(Cue.Throw, .72f, .24f);
            return true;
        }

        void Contact(Surface kind, Vector3 p, float speed)
        {
            view.Impact(kind, p, speed);
            audioFx.Impact(kind, speed);
        }

        void Score(Outcome kind)
        {
            view.Scored(kind);
            audioFx.Play(Cue.Net, .74f);
        }

        void Award(Outcome kind, int points)
        {
            if (kind == Outcome.Miss) return;
            bool combo = !Match.Endless && (Match.Streak == config.firstThreshold || Match.Streak == config.secondThreshold);
            bool clean = kind == Outcome.Swish;
            Hud.Award(clean, combo, points);
            audioFx.Play(combo ? Cue.Combo : clean ? Cue.Swish : Cue.Basket, .85f,
                combo ? 1 : clean ? .85f : .65f, .97f + Match.Factor * .06f);
        }

        void Update()
        {
            if (leaving) return;
            if (Screen.width != width || Screen.height != height || Screen.safeArea != bounds)
                Resize(Screen.width, Screen.height, Screen.safeArea);
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) { if (Network) Network.Back(); else Back(); return; }
            if (Network && !Network.Active) return;
            if (Hud.Current != ScreenPage.Game && Hud.Current != ScreenPage.Results) return;
            if (Hud.Current == ScreenPage.Game && Match.CanShoot)
            {
                if (gesture.Poll(bounds, Court.Ready, Level, out var velocity)) Launch(velocity);
            }
            Advance(Mathf.Min(.08f, Time.unscaledDeltaTime));
        }

        public void Advance(float dt)
        {
            if (Network && !Network.Active) return;
            if (Hud.Current == ScreenPage.Results) { view.Draw(dt, false); Hud.Celebrate(dt); return; }
            if (Hud.Current != ScreenPage.Game || Match.State == RoundState.Paused) return;
            accumulator += dt;
            while (accumulator >= config.Step)
            {
                accumulator -= config.Step;
                Court.Step();
                if (Network) Network.Match.Step();
                if (Match.State == RoundState.MatchFinished) { Complete(); break; }
            }
            if (Network) Network.Match.UpdateLocal(Match.Score.points, 0, Match.State == RoundState.MatchFinished);
            Refresh(dt);
        }

        void Refresh(float dt)
        {
            view.Draw(dt, gesture.Held);
            if (Hud.Current != ScreenPage.Game) return;
            if (Match.State == RoundState.Countdown)
            {
                int number = Mathf.CeilToInt(Match.Countdown);
                if (number != count) audioFx.Play(Cue.Count, .73f);
                count = number;
            }
            else if (count > 0) { count = 0; audioFx.Play(Cue.Count, 1, .32f, 1.6f); }
            int remaining = Mathf.CeilToInt(Match.TimeLeft);
            if (!Match.Endless && remaining != seconds && !Practice && Match.TimeLeft <= config.finalWindow)
                audioFx.Play(remaining == 0 ? Cue.Horn : Cue.Warning, remaining == 0 ? .78f : .54f);
            seconds = remaining;
            Hud.Refresh(dt, count, remaining);
        }

        void Complete()
        {
            if (Network)
            {
                session.End();
                audioFx.Play(Cue.Horn, .56f);
                return;
            }
            if (Local && !First.HasValue)
            {
                First = Match.Score;
                Hud.Summary(false, true);
                Show(ScreenPage.Pass);
            }
            else
            {
                session.End();
                bool record = Stats.Record(Mode, Match.Score, First, StatisticsKey);
                Hud.Summary(record, false);
                Show(ScreenPage.Results);
                if (record) { view.Celebrate(); audioFx.Play(Cue.Record, 1, 1); }
            }
            if (seconds > 0) audioFx.Play(Cue.Horn, .56f);
        }

        public void PauseMatch()
        {
            if (Network) { LanHub.Instance?.Session?.Act(Op.Pause); return; }
            if (Hud.Current == ScreenPage.Game && session?.State == Phase.Running) session.Pause();
        }

        public void ResumeMatch()
        {
            if (Network) { LanHub.Instance?.Session?.Act(Op.Resume); return; }
            if (session?.State == Phase.Paused) session.Resume();
        }

        void IMiniGame.Pause() { Match.Pause(); Show(ScreenPage.Pause); }
        void IMiniGame.Resume() { Match.Resume(); Show(ScreenPage.Game); }
        void IMiniGame.EndGame() => gesture.Cancel();
        void IMiniGame.Cleanup() => gesture.Cancel();

        public void ConfirmExit() => Show(ScreenPage.Quit);
        public void CancelExit() => Show(Match.State == RoundState.MatchFinished ? ScreenPage.Pass : ScreenPage.Pause);
        void Back()
        {
            switch (Hud.Current)
            {
                case ScreenPage.Modes:
                case ScreenPage.Stats: Show(ScreenPage.Menu); break;
                case ScreenPage.Game: PauseMatch(); break;
                case ScreenPage.Pause: ResumeMatch(); break;
                case ScreenPage.Pass: ConfirmExit(); break;
                case ScreenPage.Restart:
                case ScreenPage.Quit: CancelExit(); break;
                default: Leave(); break;
            }
        }

        public void Leave()
        {
            if (Network) { LanHub.Instance?.Session?.Act(Op.Return); return; }
            if (leaving) return;
            if (session == null) ReturnToRoom();
            else ReturnRequested?.Invoke();
        }

        void ReturnToRoom()
        {
            leaving = true;
            SceneTransition.Load("ArcadeRoom");
        }

        void OnApplicationFocus(bool focused) { if (!focused) PauseMatch(); }
        void OnApplicationPause(bool paused) { if (paused) PauseMatch(); }

        void OnDestroy()
        {
            session?.Dispose();
            if (Court != null)
            {
                Court.Hit -= Contact;
                Court.Scored -= Score;
                Match.Award -= Award;
                Match.Resolved -= OnResolved;
                Court.Dispose();
            }
            audioFx?.Dispose();
        }
    }
}
