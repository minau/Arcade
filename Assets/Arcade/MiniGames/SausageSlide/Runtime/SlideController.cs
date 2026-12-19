using System;
using Arcade.Core;
using Arcade.Persistence;
using Arcade.Sound;
using Arcade.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

namespace Arcade.SausageSlide
{
    public sealed class SlideController : MonoBehaviour, IMiniGame
    {
        public SlideCamera CameraRig { get; private set; }
        public SlideHud Hud { get; private set; }
        public SlideRun Run { get; private set; }
        public SlideStats Stats { get; private set; }
        public bool SaveRecords { get; set; } = true;
        public bool Playing => session?.State == Phase.Running;
        public bool Paused => session?.State == Phase.Paused;
        public bool Record { get; private set; }
        public event Action ReturnRequested;
        public int Tutorial { get; private set; }
        public SlideConfiguration Config => CameraRig.config;
        readonly SlideInput input = new();
        SlideAudio sound;
        SnowSpray spray;
        GameSession session;
        int blocked, width, height, round;
        float age, after;
        double budget;
        bool leaving;
        Rect safe;

        void OnEnable() => EnhancedTouchSupport.Enable();
        void OnDisable() => EnhancedTouchSupport.Disable();

        void Awake()
        {
            Application.targetFrameRate = 60;
            sound = new SlideAudio(GetComponent<ArcadeAudio>());
            Setup(LocalData.Load<SlideStats>(SlideStats.Key));
        }

        public void Setup(SlideStats stats)
        {
            Stats = stats;
            CameraRig = GetComponent<SlideCamera>();
            CameraRig.world.Build();
            spray = new SnowSpray(CameraRig);
            Run = new SlideRun(Config.tuning);
            Run.Score.Feedback += Feedback;
            Run.Score.Pickup += Treat;
            Hud = GetComponent<SlideHud>();
            Hud.Build(this);
            Menu();
            Resize(Screen.width,Screen.height,Screen.safeArea);
        }

        public void Resize(int w, int h, Rect area)
        {
            safe = area;
            width = w;
            height = h;
            Hud.Layout(w,h,safe);
        }

        public void Menu()
        {
            session?.Dispose();
            session = null;
            Record = false;
            Run.Reset(42);
            spray.Reset();
            CameraRig.world.Refresh(Run,true);
            CameraRig.Draw(Run,0,age,true,false,0);
            Hud.Home();
        }

        public void Begin()
        {
            int seed = Config.fixedSeed == 0 ? unchecked(Environment.TickCount ^ ++round * 19349663) : Config.fixedSeed;
            BeginSeed(seed);
        }

        public void BeginSeed(int seed)
        {
            session?.Dispose();
            Run.Reset(seed);
            age = after = 0;
            budget = 0;
            Record = false;
            Tutorial = Stats.trained ? 0 : 1;
            session = new GameSession(this,ReturnToRoom);
            session.Start();
        }

        void IMiniGame.Initialize()
        {
            spray.Reset();
            CameraRig.world.Refresh(Run,true);
            CameraRig.ResetShot();
            DiscardInput();
        }

        void IMiniGame.StartGame()
        {
            Hud.StartRun();
            CameraRig.Draw(Run,0,age,false,false,0);
        }

        void IMiniGame.Pause()
        {
            DiscardInput();
            sound?.Update(Run,false);
            Hud.ShowPause();
        }

        void IMiniGame.Resume() { DiscardInput(); Hud.Resume(); }
        void IMiniGame.EndGame() => sound?.Update(Run,false);
        void IMiniGame.Cleanup() => DiscardInput();
        void DiscardInput() { input.Clear(); blocked = Time.frameCount; }
        public void Click() => sound?.Click();

        public void TogglePause()
        {
            if (Playing) session.Pause();
            else if (Paused) session.Resume();
        }

        public void Leave()
        {
            if (session == null) ReturnToRoom();
            else ReturnRequested?.Invoke();
        }

        void ReturnToRoom()
        {
            leaving = true;
            SceneTransition.Load("ArcadeRoom");
        }

        void Update()
        {
            if (leaving) return;
            if (Screen.width != width || Screen.height != height || Screen.safeArea != safe)
                Resize(Screen.width,Screen.height,Screen.safeArea);
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (Playing || Paused) TogglePause();
                else if (Hud.AtHome) Leave();
                else Menu();
                return;
            }
            float steer = Playing && blocked != Time.frameCount ? input.Read(safe,Config.tuning) : 0;
            if (Playing && blocked != Time.frameCount && input.DuckRequested && Tutorial != 1)
                Run.Duck();
            Advance(Mathf.Min(Time.unscaledDeltaTime,.12f),steer);
        }

        public void Advance(float dt, float steer)
        {
            if (Paused) return;
            age += dt;
            if (Playing)
            {
                if (Tutorial == 1 && Mathf.Abs(steer) > .17f)
                {
                    Tutorial = 2;
                    Hud.Instruction(2);
                }
                else if (Tutorial == 2 && (Mathf.Abs(steer) < .07f || Run.Seconds >= .63f))
                {
                    Tutorial = 0;
                    Stats.trained = true;
                    if (SaveRecords) LocalData.Save(SlideStats.Key,Stats);
                    Hud.Instruction(0);
                }
                if (Tutorial != 1)
                {
                    budget += dt * SlideRun.Hz * (Tutorial == 2 ? .39f : 1);
                    while (budget >= 1 && !Run.Finished)
                    {
                        Run.Step(steer);
                        budget--;
                    }
                }
                if (Run.Finished)
                {
                    session.End();
                    Record = Run.Score.Points > Stats.bestScore || (int)Run.Distance > Stats.bestDistance;
                    Stats.Add(Run);
                    if (SaveRecords) LocalData.Save(SlideStats.Key,Stats);
                    Hud.HideDuringLoss();
                }
            }
            else if (Run.Finished)
            {
                float old = after;
                after += dt;
                if (old < SlideCamera.LossDuration && after >= SlideCamera.LossDuration)
                    Hud.Finish(Record);
                const float celebrate = SlideCamera.LossDuration + .94f;
                if (Record && old < celebrate && after >= celebrate) { sound?.Record(); spray.Burst(true,true); }
            }
            CameraRig.Draw(Run,dt,age,session == null,Record,after);
            spray.Draw(Run,dt,Playing && Tutorial != 1);
            sound?.Update(Run,Playing && Tutorial != 1);
            Hud.Refresh(dt,age);
        }

        void Treat(int gain, int inRow, bool complete)
        {
            sound?.Treat(inRow,complete);
            Hud.Treat(gain,complete);
            CameraRig.Reward(complete);
            if (complete) spray.Burst(true,false);
        }

        void Feedback(SlideEvent action, int amount)
        {
            sound?.Cue(action,Run.Score.Chain);
            if (action is SlideEvent.Jump or SlideEvent.Land or SlideEvent.SoftLand or SlideEvent.Crash or SlideEvent.Near)
                spray.Burst(action == SlideEvent.Near,action == SlideEvent.Crash && !Run.Falling);
            if (action == SlideEvent.Scrape && Run.Spinning) spray.Burst(false,false);
            Hud.Award(action,amount);
        }

        void OnApplicationFocus(bool focused) { if (!focused && Playing) session.Pause(); }
        void OnApplicationPause(bool paused) { if (paused && Playing) session.Pause(); }
        void OnDestroy()
        {
            session?.Dispose();
            if (Run != null)
            {
                Run.Score.Feedback -= Feedback;
                Run.Score.Pickup -= Treat;
            }
            sound?.Dispose();
            if (Application.isPlaying) spray?.Dispose();
        }
    }
}
