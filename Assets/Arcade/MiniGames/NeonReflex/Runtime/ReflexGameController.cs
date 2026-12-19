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
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Arcade.NeonReflex
{
    public sealed class ReflexGameController : MonoBehaviour, IMiniGame
    {
        public ReflexConfiguration config;
        public ReflexRules Match { get; private set; }
        public DuelPanel Network { get; private set; }
        public ReflexHud Hud { get; private set; }
        public ReflexView Board { get; private set; }
        public bool SaveRecords { get; set; } = true;
        public event Action ReturnRequested;
        public bool Active => session?.State == Phase.Running && (!Network || Network.Active);
        GameSession session;
        ArcadeAudio bus;
        AudioClip bell, buzz;
        Rect bounds;
        int width, height, blockedFrame;
        double balance;
        bool leaving;

        void OnEnable() => EnhancedTouchSupport.Enable();
        void OnDisable() => EnhancedTouchSupport.Disable();

        void Awake()
        {
            Application.targetFrameRate = 60;
            bus = GetComponent<ArcadeAudio>();
            bus.Initialize(Preferences.Load(), Array.Empty<ArcadeMachine>());
            bell = Tone(true);
            buzz = Tone(false);
            Setup();
            var hub = LanHub.Instance;
            if (hub && hub.State == LinkState.Loading && hub.Session.Scene == "NeonReflex")
            {
                Network = Hud.NetworkPanel();
                Network.Connect(hub, () =>
                {
                    var mode = hub.Session.Contest == Duel.ReflexSurvival ? ReflexMode.Survival : ReflexMode.Timed;
                    Begin(mode);
                    return hub.Host ? new ReflexJudge(config.rules, mode, hub.Session.Seed) : null;
                }, BlockInput, () => SaveRecords);
            }
        }

        public void Setup()
        {
            Board = GetComponent<ReflexView>();
            Hud = GetComponent<ReflexHud>();
            Hud.Build(this);
            Menu();
        }

        public void Resize(int w, int h, Rect area)
        {
            width = w;
            height = h;
            bounds = area;
            Hud.Layout(w, h, area);
            Board.Frame(w, h, area, Hud.Canvas.scaleFactor, Match == null);
        }

        public void Menu()
        {
            session?.Dispose();
            session = null;
            Match = null;
            Board.ResetBoard(true);
            Hud.Menu();
            Resize(Screen.width, Screen.height, Screen.safeArea);
        }

        public void Click() => bus?.Cue();
        public void Begin(ReflexMode mode)
        {
            session?.Dispose();
            int seed = Network ? LanHub.Instance.Session.Seed : Environment.TickCount;
            Match = new ReflexRules(config.rules, mode, seed);
            session = new GameSession(this, ReturnToRoom);
            session.Start();
        }

        void IMiniGame.Initialize()
        {
            balance = 0;
            Match.Feedback += Feedback;
            Board.ResetBoard(false);
            BlockInput();
        }

        void IMiniGame.StartGame()
        {
            Hud.StartRound();
            Resize(Screen.width, Screen.height, Screen.safeArea);
        }

        void IMiniGame.Pause() => Hud.Paused();
        void IMiniGame.Resume() { BlockInput(); Hud.Resume(); }
        void IMiniGame.EndGame() => Match.Feedback -= Feedback;
        void IMiniGame.Cleanup() { }

        void BlockInput() => blockedFrame = Time.frameCount;

        void Update()
        {
            if (leaving) return;
            if (Screen.width != width || Screen.height != height || Screen.safeArea != bounds)
                Resize(Screen.width, Screen.height, Screen.safeArea);
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (Network) Network.Back();
                else if (Active || session?.State == Phase.Paused) TogglePause();
                else if (Hud.InMenu) Leave();
                else Menu();
                return;
            }
            if (!Active) return;
            if (Time.frameCount != blockedFrame && Match.Countdown == 0)
            {
                var touches = Touch.activeTouches;
                for (int i = 0; i < touches.Count; i++)
                    if (touches[i].phase == UnityEngine.InputSystem.TouchPhase.Began) Tap(touches[i].screenPosition);
                if (touches.Count == 0 && Mouse.current?.leftButton.wasPressedThisFrame == true)
                    Tap(Mouse.current.position.ReadValue());
            }
            Advance(Time.unscaledDeltaTime);
        }

        void Tap(Vector2 point) => Press(Board.Pick(point, config.touchRadius));

        public void Press(int index)
        {
            if (!Active || !Match.Press(index)) return;
            if (Network) Network.Match.Send(PlayAction.Tap, index);
        }

        public void Advance(float seconds)
        {
            if (!Active) return;
            // Keep fractional time across frames. No physics or network round trip on the touch path.
            balance += seconds * ReflexRules.Hz;
            int steps = 0;
            while (balance >= 1 && !Match.Finished)
            {
                balance--;
                Match.Step();
                if (Network) Network.Match.Step();
                if (++steps == ReflexRules.Hz && Network && !Match.Finished)
                {
                    Sync();
                    steps = 0;
                }
            }
            Board.Draw(Match, seconds, config.travel);
            Hud.Refresh(Match, seconds);
            if (Network) Sync();
            if (!Match.Finished) return;
            session.End();
            if (Network) return;
            string key = ReflexStats.Key(Match.Mode);
            var stats = SaveRecords ? LocalData.Load<ReflexStats>(key) : new ReflexStats();
            bool record = Match.Timed ? Match.Score > stats.bestScore : Match.Ticks > stats.bestTicks;
            stats.Add(Match);
            if (SaveRecords) LocalData.Save(key, stats);
            Hud.Result(Match, stats, record);
        }

        void Sync() => Network.Match.UpdateLocal(Match.Score, Match.Lives, Match.Finished, Match.Ticks);

        void Feedback(int index, LightKind kind, int gain, bool missed)
        {
            Board.Feedback(index, kind, missed);
            if (gain > 0) Hud.Gain(index, gain, kind == LightKind.Gold);
            if (!bus) return;
            float pitch = 1 + .036f * Mathf.Min(Match.Combo, 16) + (kind == LightKind.Gold ? .22f : 0);
            bus.Effect(gain > 0 ? bell : buzz, missed ? .36f : .76f, gain > 0 ? pitch : 1);
            if (!missed) bus.Pulse(config.haptic * (gain > 0 ? 1 : 1.45f));
        }

        static AudioClip Tone(bool bright)
        {
            const int rate = 22050;
            var samples = new float[rate / 4];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float phase = 2 * Mathf.PI * t * (bright ? 523.25f : 168 - 240 * t);
                float body = Mathf.Sin(phase) + .36f * Mathf.Sin(1.5f * phase) + .18f * Mathf.Sin(3 * phase);
                samples[i] = .30f * body * Mathf.Min(1, t * 560) * Mathf.Exp(-23 * t);
            }
            var clip = AudioClip.Create(bright ? "Pop" : "Fault", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void TogglePause()
        {
            if (Network) Network.Back();
            else if (Active) session.Pause();
            else if (session?.State == Phase.Paused) session.Resume();
        }

        public void Leave()
        {
            if (Network) { LanHub.Instance.Session.Act(Op.Return); return; }
            if (session == null) ReturnToRoom();
            else ReturnRequested?.Invoke();
        }

        void ReturnToRoom()
        {
            leaving = true;
            SceneTransition.Load("ArcadeRoom");
        }

        void OnApplicationFocus(bool focused) { if (!focused && Active && !Network) session.Pause(); }
        void OnApplicationPause(bool paused) { if (paused && Active && !Network) session.Pause(); }

        void OnDestroy()
        {
            session?.Dispose();
            if (bell) Destroy(bell);
            if (buzz) Destroy(buzz);
        }
    }
}
