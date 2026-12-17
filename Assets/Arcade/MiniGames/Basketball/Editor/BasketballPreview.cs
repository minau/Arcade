using System;
using System.IO;
using Arcade.Basketball;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Editor
{
    // Real Play Mode is required for PhysX contacts and swish attribution.
    [InitializeOnLoad]
    public static class BasketballPreview
    {
        const string Key = "Arcade.BasketballPreview";
        static BasketballPreview()
        {
            if (Application.isBatchMode) EditorApplication.update += Update;
        }

        public static void Batch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException();
            EditorSceneManager.OpenScene(RoomGenerator.BasketballScene);
            SessionState.SetBool(Key, true);
            EditorApplication.delayCall += EditorApplication.EnterPlaymode;
        }

        static void Update()
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || Time.frameCount < 2) return;
            SessionState.EraseBool(Key);
            try { Render(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Render()
        {
            QualitySettings.SetQualityLevel(0, true);
            var camera = Camera.main;
            var game = Object.FindAnyObjectByType<BasketballGameController>();
            game.StatisticsKey = null;
            game.Stats.trained = false;
            game.Stats.solo = new BasketballStatistics.Totals();
            game.Stats.local = new BasketballStatistics.Totals();
            var canvas = game.Hud.Canvas;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            Directory.CreateDirectory("Logs/Previews/Basketball");
            void Shot(string name, int w = 900, int h = 1950)
            {
                RoomPreview.Capture(camera, "Basketball/" + name, w, h, () =>
                    game.Resize(w, h, new Rect(0, h * .038f, w, h * .907f)));
            }

            var swipe = new BasketballThrow(game.config);
            bool swish = false, regular = false, combo = false;
            void Round(int seed)
            {
                var random = new System.Random(seed);
                int next = 0;
                for (int i = 0; i < 9000 && game.Hud.Current == ScreenPage.Game; i++)
                {
                    if (game.Match.State == RoundState.Playing && i >= next && game.Court.Ready)
                    {
                        bool direct = game.Match.Score.shots < 4;
                        float dx = direct ? 0 : (float)(random.NextDouble() - .5) * .241f;
                        float dy = direct ? .34f : .223f + (float)random.NextDouble() * .28f;
                        swipe.Begin(1, new Vector2(.5f, .14f), 0);
                        if (swipe.Release(1, new Vector2(.5f + dx, .14f + dy), .2, game.Level, out var velocity))
                            game.Launch(velocity);
                        next = i + random.Next(68, 109);
                    }
                    var before = game.Match.Score;
                    game.Advance(1f / 60);
                    var current = game.Match.Score;
                    if (seed != 1) continue;
                    if (i == 191) Shot("Flight");
                    if (i == 1864) { Shot("Playing"); Shot("Compact", 750, 1334); game.PauseMatch(); Shot("Pause"); game.ResumeMatch(); }
                    if (i == 3360) Shot("Bonus");
                    if (before.baskets == current.baskets) continue;
                    bool clean = current.swishes > before.swishes;
                    for (int j = 0; j < 7; j++) game.Advance(1f / 60);
                    if (game.Match.Streak == 3 && !combo) { Shot("Combo"); combo = true; }
                    else if (clean && !swish) { Shot("Swish"); swish = true; }
                    else if (!clean && !regular && game.Match.Streak != 5) { Shot("Basket"); regular = true; }
                }
            }

            Shot("Menu");
            Shot("MenuCompact", 750, 1334);
            game.Select(false);
            game.Begin(Difficulty.Normal);
            game.Advance(.22f);
            Shot("Tutorial");
            game.StartTimed();
            Shot("Countdown");
            Round(1);
            Shot("Results");
            game.Select(true);
            game.Begin(Difficulty.Hard);
            game.Advance(game.config.countdown + 1);
            Shot("Moving");
            Round(2);
            Shot("Pass");
            game.Prepare();
            Round(3);
            Shot("Local");
            game.Show(ScreenPage.Stats);
            Shot("Statistics");
            game.Select(false);
            Shot("Difficulty");
            if (!regular || !swish || !combo || game.Stats.solo.games != 1 || game.Stats.local.games != 1)
                throw new InvalidOperationException("Basketball preview simulation incomplete");
        }
    }
}
