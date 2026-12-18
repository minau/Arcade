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

namespace Arcade.AirHockey
{
    public sealed partial class AirHockeyGameController : MonoBehaviour, IMiniGame
    {
        public AirHockeyConfiguration config;
        public Mode Mode { get; private set; }
        public AirHockeyRules Match { get; private set; }
        public AirHockeyPhysics Table { get; private set; }
        public AirHockeyStatistics Stats { get; private set; }
        public AirHockeyUI Hud { get; private set; }
        public event Action ReturnRequested;
        public string StatisticsKey { get; set; } = AirHockeyStatistics.Key;
        GameSession session;
        AirHockeyView view;
        ArcadeAudio audioBus;
        AirHockeyAudio sounds;
        AirHockeyInputController input;
        AirHockeyAIController ai;
        IMalletSource lower, upper;
        float accumulator;
        bool record, leaving;
        int previousCount, seed;
        int screenWidth, screenHeight;
        Rect bounds;

        void OnEnable() => EnhancedTouchSupport.Enable();
        void OnDisable() => EnhancedTouchSupport.Disable();

        void Awake()
        {
            Application.targetFrameRate = 60;
            audioBus = GetComponent<ArcadeAudio>();
            audioBus.Initialize(Preferences.Load(), Array.Empty<ArcadeMachine>());
            sounds = new AirHockeyAudio(audioBus, config);
            Setup(AirHockeyStatistics.Load());
            AttachNetwork();
        }

        public void Setup(AirHockeyStatistics stats)
        {
            seed = Environment.TickCount;
            Stats = stats;
            view = GetComponent<AirHockeyView>();
            view.Setup(config);
            input = new AirHockeyInputController(config, view.lens);
            Table = new AirHockeyPhysics(config);
            Table.SetPuck(new Vector2(.72f, -.82f), default);
            Table.Impact += OnImpact;
            view.Draw(Table, 0);
            Hud = GetComponent<AirHockeyUI>();
            Hud.Build(this);
            Match = new AirHockeyRules(config);
            Match.Ready();
            Resize(Screen.width, Screen.height, Screen.safeArea);
            Show(Page.Menu);
        }

        public void Resize(int width, int height, Rect safe)
        {
            screenWidth = width;
            screenHeight = height;
            bounds = safe;
            Hud.Layout(width, height, safe);
            view.Frame(width, height, safe, Hud.Canvas.scaleFactor, Hud.Preview);
        }

        public void Show(Page page)
        {
            Hud.Display(page);
            Resize(screenWidth, screenHeight, bounds);
        }

        public void Click() => audioBus?.Cue();

        public void Begin(Mode mode, IMalletSource first = null, int? opponentSeed = null)
        {
            if (leaving) return;
            session?.Dispose();
            Mode = mode;
            lower = first ?? input;
            if (opponentSeed.HasValue) seed = opponentSeed.Value - 1;
            session = new GameSession(this, ReturnToRoom);
            session.Start();
        }

        void IMiniGame.Initialize()
        {
            Match = new AirHockeyRules(config);
            Match.Ready();
            ai = Mode == Mode.Local || Mode == Mode.Network ? null : new AirHockeyAIController(config, Mode, ++seed);
            upper = Mode == Mode.Network ? remote : ai != null ? (IMalletSource)ai : input;
            record = false;
            Hud.ResetScores(Mode);
            Show(Page.Game);
        }

        void IMiniGame.StartGame()
        {
            Match.Start();
            ResetServe();
        }

        void ResetServe()
        {
            Table.Reset(Match.Server);
            input.Reacquire();
            ai?.Reset();
            (lower as AirHockeyAIController)?.Reset();
            accumulator = 0;
            view.ResetLights();
            previousCount = 0;
            if (Match.FirstServe) Countdown();
            else Hud.Serve(Match.Server, Mode == Mode.Local);
            view.Draw(Table, 0);
        }

        void Countdown()
        {
            int count = Mathf.CeilToInt(Match.TimeLeft);
            if (count == previousCount || count == 0) return;
            Hud.Count(count.ToString());
            previousCount = count;
            sounds?.Tick(false);
        }

        void OnImpact(Vector2 point, float speed, Side? side)
        {
            if (Mode == Mode.Network && hub.Host)
                network.Publish(new Packet { op = Op.Impact, puck = point, remaining = speed, a = (int?)side ?? 0 });
            view.Hit(point, speed, side);
            sounds?.Impact(speed, side.HasValue);
        }

        void Goal(Side side)
        {
            if (!Match.Goal(side)) return;
            if (Mode != Mode.Network && Match.Decided) record = Stats.Record(Match, Mode, StatisticsKey);
            Hud.Goal(Match);
            sounds?.Goal();
            view.Goal(side);
        }

        void Update()
        {
            if (leaving) return;
            if (Screen.width != screenWidth || Screen.height != screenHeight || bounds != Screen.safeArea)
                Resize(Screen.width, Screen.height, Screen.safeArea);
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) { Back(); return; }
            if (network != null) { NetworkUpdate(); return; }
            if (Hud.Current != Page.Game && Hud.Current != Page.Result) return;
            if (Hud.Current == Page.Game)
                input.Poll(Mode == Mode.Local, Hud.PauseButton);
            Advance(Mathf.Min(.075f, Time.unscaledDeltaTime));
        }

        public void Advance(float dt)
        {
            if (Match.State == MatchState.Paused) return;
            if (Match.State == MatchState.Playing)
            {
                accumulator += dt;
                while (accumulator >= config.Step)
                {
                    accumulator -= config.Step;
                    Match.Tick(config.Step);
                    var conceded = Table.Step(lower.Read(Table, Side.Lower, config.Step),
                        upper.Read(Table, Side.Upper, config.Step), config.Step);
                    if (conceded.HasValue) { Goal(conceded.Value); break; }
                }
            }
            else if (Match.State == MatchState.Countdown || Match.State == MatchState.GoalScored)
            {
                var old = Match.State;
                Match.Tick(dt);
                if (Match.State == MatchState.Playing)
                {
                    Hud.Count(null);
                    sounds?.Tick(true);
                    Table.Serve(Match.Server);
                }
                else if (Match.State == MatchState.Countdown)
                {
                    if (old == MatchState.GoalScored) ResetServe();
                    else if (Match.FirstServe) Countdown();
                }
                else if (Match.State == MatchState.MatchFinished)
                {
                    session.End();
                    if (Mode == Mode.Network) Stats.Record(Match, Mode, StatisticsKey);
                    bool victory = Mode == Mode.Local || Match.Winner == Side.Lower;
                    Hud.Finish(Match, Mode == Mode.Local, record);
                    view.Finish(victory);
                    sounds?.Finish(victory);
                }
            }
            Hud.Animate(dt);
            view.Draw(Table, dt);
        }

        public void PauseMatch()
        {
            if (network != null) { if (!Match.Decided) network.Act(Op.Pause); return; }
            if (session?.State == Phase.Running && !Match.Decided) session.Pause();
        }

        public void ResumeMatch()
        {
            if (network != null) { network.Act(Op.Resume); return; }
            if (session?.State == Phase.Paused) session.Resume();
        }

        void IMiniGame.Pause()
        {
            Match.Pause();
            input.Clear();
            Show(Page.Pause);
        }
        void IMiniGame.Resume()
        {
            Match.Resume();
            Show(Page.Game);
        }
        void IMiniGame.EndGame() => input.Clear();
        void IMiniGame.Cleanup()
        {
            input.Clear();
            ai = null;
            lower = upper = null;
        }

        void Back()
        {
            switch (Hud.Current)
            {
                case Page.Levels:
                case Page.Scores: Show(Page.Menu); break;
                case Page.Quit:
                case Page.Restart: Show(Page.Pause); break;
                case Page.Pause: ResumeMatch(); break;
                case Page.Game: PauseMatch(); break;
                default: Leave(); break;
            }
        }

        public void Leave()
        {
            if (leaving) return;
            if (network != null) { network.Act(Op.Return); return; }
            if (session == null) ReturnToRoom();
            else ReturnRequested?.Invoke();
        }

        void ReturnToRoom()
        {
            leaving = true;
            SceneTransition.Load("ArcadeRoom");
        }

        void OnApplicationPause(bool paused) { if (paused && network == null) PauseMatch(); }
        void OnApplicationFocus(bool focused) { if (!focused && network == null) PauseMatch(); }
        void OnDestroy()
        {
            DetachNetwork();
            if (Table != null) Table.Impact -= OnImpact;
            session?.Dispose();
            sounds?.Dispose();
        }
    }
}
