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

namespace Arcade.Pinball
{
    public sealed class PinballGameController : MonoBehaviour, IMiniGame
    {
        public PinballConfiguration config;
        public PinballTheme theme;
        public PinballStatistics Stats { get; private set; }
        public PinballRules Match { get; private set; }
        public PinballPhysics Table { get; private set; }
        public PinballUI Hud { get; private set; }
        public string StatisticsKey { get; set; } = PinballStatistics.Key;
        public event Action ReturnRequested;
        public event Action<GameResult> Completed;

        PinballInput input;
        PinballView view;
        ArcadeAudio bus;
        PinballAudio sounds;
        GameSession session;
        public DuelPanel Network { get; private set; }
        bool leaving, lastLeft, lastRight;
        double remainder;
        int width, height;
        Rect bounds;

        void OnEnable() => EnhancedTouchSupport.Enable();
        void OnDisable() => EnhancedTouchSupport.Disable();

        void Awake()
        {
            Application.targetFrameRate = 60;
            bus = GetComponent<ArcadeAudio>();
            bus.Initialize(Preferences.Load(), Array.Empty<ArcadeMachine>(), theme.ambience ? Instantiate(theme.ambience) : PinballAudio.Ambience());
            sounds = new PinballAudio(bus, config, theme);
            Setup(PinballStatistics.Load());
            var hub = LanHub.Instance;
            if (hub && hub.State == LinkState.Loading && hub.Session.Contest == Duel.Pinball)
            {
                Network = Hud.NetworkPanel();
                Network.Connect(hub, () =>
                {
                    Begin();
                    return hub.Host ? new PinballJudge(config) : null;
                }, input.Clear, () => !string.IsNullOrEmpty(StatisticsKey));
            }
        }

        public void Setup(PinballStatistics stats)
        {
            Stats = stats;
            var map = new PinballLayout();
            Table = new PinballPhysics(config, map);
            Table.Impact += Contact;
            input = new PinballInput(config);
            view = GetComponent<PinballView>();
            view.Setup(config, theme, map);
            Hud = GetComponent<PinballUI>();
            Hud.Build(this);
            ApplyOptions();
            Resize(Screen.width, Screen.height, Screen.safeArea);
            Begin();
        }

        public void Begin()
        {
            session?.Dispose();
            session = new GameSession(this, ReturnToRoom);
            session.Start();
        }

        void IMiniGame.Initialize()
        {
            Match = new PinballRules(config);
            Match.Score.Awarded += Award;
            view.Clear();
            Prepare();
        }

        void IMiniGame.StartGame()
        {
            Hud.StartRound();
            Refresh(0);
        }

        void Prepare()
        {
            Table.Prepare();
            input.Clear();
            lastLeft = lastRight = false;
            remainder = 0;
        }

        void ApplyOptions()
        {
            view.Reduced = Stats.reducedEffects;
            if (sounds != null) sounds.Quiet = Stats.quietBats;
            Hud.Options(Stats);
        }

        public void Toggle(bool effects)
        {
            if (effects) Stats.reducedEffects = !Stats.reducedEffects;
            else Stats.quietBats = !Stats.quietBats;
            ApplyOptions();
            Stats.Save(StatisticsKey);
        }

        public void Resize(int w, int h, Rect area)
        {
            width = w;
            height = h;
            bounds = area;
            Hud.Layout(w, h, area);
            view.Frame(w, h, area, Hud.Canvas.scaleFactor);
        }

        public void Click() => bus?.Cue();

        public void Launch(float power)
        {
            if (Network && !Network.Active || !Match.Launch()) return;
            if (Network) Network.Match.Send(PlayAction.Launch);
            Table.Launch(power);
            sounds?.Play(Chime.Launch, .86f, .52f, 1 + .26f * power);
            view.Burst(PinballLayout.Start, 7);
        }

        void Contact(ContactKind kind, int id, Vector2 p, float speed)
        {
            Match.Hit(kind, id);
            if (Network && PinballJudge.Scoring(kind, id))
                Network.Match.Send(PlayAction.Contact, (int)kind, id);
            view.Contact(kind, id, p, speed);
            if (sounds == null) return;
            float amount = Mathf.Clamp01(speed / 15);
            switch (kind)
            {
                case ContactKind.Bumper: sounds.Play(Chime.Pop, .78f, .58f, .94f + id * .125f); break;
                case ContactKind.Target: sounds.Play(Chime.Pad, .71f, .38f, 1 + id % 3 * .104f); break;
                case ContactKind.Lane: sounds.Play(Chime.Lane, .61f, .24f); break;
                case ContactKind.Sling: sounds.Play(Chime.Sling, .72f, .43f); break;
                default: if (amount > .18f) sounds.Play(Chime.Metal, amount * .42f, 0, .85f + amount * .25f); break;
            }
        }

        void Award(Award award)
        {
            Hud.Award(award, Match.Score);
            if (award.mission != Mission.None)
            {
                view.Burst(Table.Position, 31);
                sounds?.Play(Chime.Mission, .95f, .92f);
                if (award.multiplied) sounds?.Play(Chime.Multiply, .52f);
            }
            else if (Match.Score.Combo >= 3 && Match.Score.Combo % 3 == 0)
                sounds?.Play(Chime.Combo, .56f, .44f);
        }

        void Update()
        {
            if (leaving) return;
            if (Screen.width != width || Screen.height != height || Screen.safeArea != bounds)
                Resize(Screen.width, Screen.height, Screen.safeArea);
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) { if (Network) Network.Back(); else Hud.Back(); return; }
            if (Network && !Network.Active) return;
            if (Match.State == BallState.Paused) return;
            float dt = Mathf.Min(.075f, Time.unscaledDeltaTime);
            if (Match.State == BallState.Running || Match.State == BallState.Ready)
            {
                float shot = input.Read(bounds, Hud.PauseButton, Match.State == BallState.Ready, dt);
                if (shot >= 0) Launch(shot);
            }
            Advance(dt, input.Left, input.Right);
        }

        public void Advance(float dt, bool left, bool right)
        {
            if (Network && !Network.Active) return;
            if (Match.State == BallState.Paused) return;
            if (Match.State == BallState.Finished) { Refresh(dt); return; }
            if (Match.State == BallState.Running && (left && !lastLeft || right && !lastRight))
                sounds?.Play(Chime.Flipper, .72f, .19f);
            lastLeft = left;
            lastRight = right;
            remainder += dt;
            while (remainder >= config.Step)
            {
                remainder -= config.Step;
                var state = Match.State;
                Match.Tick(config.Step);
                if (Network) Network.Match.Step();
                if (state == BallState.Returning && Match.State == BallState.Ready) { Prepare(); break; }
                if (state == BallState.Ready) Table.AtRest(left, right);
                if (state == BallState.Running && Table.Step(left, right))
                {
                    Match.Drain(Stats.bestScore);
                    if (Network) Network.Match.Send(PlayAction.Drain);
                    input.Clear();
                    sounds?.Play(Match.Saved ? Chime.Saved : Chime.Drain, .9f, .6f);
                    if (Match.State == BallState.Finished) Finish();
                    break;
                }
            }
            if (Network) Network.Match.UpdateLocal(Match.Score.Points, Match.Balls, Match.State == BallState.Finished);
            Refresh(dt);
        }

        void Refresh(float dt)
        {
            view.Draw(Match, Table, input.Pull, dt);
            Hud.Refresh(Match, input.Pull, input.Left, input.Right, dt);
        }

        void Finish()
        {
            session.End();
            if (Network) { sounds?.Play(Chime.End, .76f); return; }
            var result = Match.Result;
            Stats.Record(result, StatisticsKey);
            Hud.Finish(result, Stats);
            sounds?.Play(Chime.End, .76f);
            if (result.NewRecord)
            {
                view.Burst(new Vector2(0, 9.84f), 44);
                sounds?.Play(Chime.Record, .92f, 1);
            }
            Completed?.Invoke(result);
        }

        public void PauseMatch()
        {
            if (Network) { LanHub.Instance?.Session?.Act(Op.Pause); return; }
            if (session?.State == Phase.Running) session.Pause();
        }

        public void ResumeMatch()
        {
            if (Network) { LanHub.Instance?.Session?.Act(Op.Resume); return; }
            if (session?.State == Phase.Paused) session.Resume();
        }

        void IMiniGame.Pause()
        {
            input.Clear();
            Match.Pause();
            Hud.Display(PinPage.Pause);
        }
        void IMiniGame.Resume() { Match.Resume(); Hud.Display(PinPage.Play); }
        void IMiniGame.EndGame() => input.Clear();
        void IMiniGame.Cleanup() => Match.Score.Awarded -= Award;

        public void Leave()
        {
            if (Network) LanHub.Instance?.Session?.Act(Op.Return);
            else ReturnRequested?.Invoke();
        }

        void ReturnToRoom()
        {
            leaving = true;
            SceneTransition.Load("ArcadeRoom");
        }

        void OnApplicationPause(bool paused) { if (paused) PauseMatch(); }
        void OnApplicationFocus(bool focused) { if (!focused) PauseMatch(); }
        void OnDestroy()
        {
            if (Table != null) Table.Impact -= Contact;
            session?.Dispose();
            sounds?.Dispose();
        }
    }
}
