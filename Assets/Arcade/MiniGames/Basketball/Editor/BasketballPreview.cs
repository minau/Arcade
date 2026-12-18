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

            bool movie = Array.IndexOf(Environment.GetCommandLineArgs(), "-gameplayVideo") >= 0;
            if (movie) Directory.CreateDirectory("Logs/Previews/Basketball/Frames");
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
                        bool direct = game.Match.Score.shots < 6;
                        float aim = game.config.Center(game.Level, game.Match.Elapsed + game.config.flightTime).x;
                        float dx = aim / (game.config.horizontal * game.config.hard.sensitivity);
                        if (!direct) dx += (float)(random.NextDouble() - .5) * .232f;
                        float dy = direct ? .34f : .223f + (float)random.NextDouble() * .28f;
                        swipe.Begin(1, new Vector2(.5f, .14f), 0);
                        double duration = Mathf.Sqrt(dx * dx + dy * dy) / game.config.neutralSpeed;
                        if (swipe.Release(1, new Vector2(.5f + dx, .14f + dy), duration, game.Level, out var velocity))
                            game.Launch(velocity);
                        next = i + random.Next(68, 109);
                    }
                    var before = game.Match.Score;
                    game.Advance(1f / 60);
                    var current = game.Match.Score;
                    if (seed != 1) continue;
                    if (movie && i < 660 && (i & 1) == 0) Shot($"Frames/{i / 2:D4}", 540, 1170);
                    if (i == 92) Shot("Flight");
                    if (i == 1864) { Shot("Playing"); Shot("Compact", 750, 1334); game.PauseMatch(); Shot("Pause"); game.ResumeMatch(); }
                    if (i == 3360) Shot("Bonus");
                    if (before.baskets == current.baskets) continue;
                    bool clean = current.swishes > before.swishes;
                    if (game.Match.Streak == 3 && !combo) { Shot("Combo"); combo = true; }
                    else if (clean && !swish) { Shot("Swish"); swish = true; }
                    else if (!clean && !regular && game.Match.Streak != 5) { Shot("Basket"); regular = true; }
                }
            }

            Shot("Menu");
            Shot("MenuCompact", 750, 1334);
            game.Select(false);
            game.Begin(Challenge.TimeTrial);
            game.Advance(.22f);
            Shot("Tutorial");
            game.StartChallenge();
            Shot("Countdown");
            Round(1);
            Shot("Results");
            game.Select(true);
            game.Begin(Challenge.TimeTrial);
            game.Advance(game.config.countdown + 1);
            Shot("Moving");
            Round(2);
            Shot("Pass");
            game.Prepare();
            Round(3);
            Shot("Local");
            game.Select(false);
            game.Begin(Challenge.Endless);
            if (movie) Directory.CreateDirectory("Logs/Previews/Basketball/Streak");
            bool tier = false;
            for (int i = 0; i < 16 * 60 && game.Hud.Current == ScreenPage.Game; i++)
            {
                if (game.Court.Ready)
                {
                    float dx = game.Match.Score.points < 10 ? 0 : game.Match.Score.points == 10 ? .17f : -.31f;
                    swipe.Begin(1, new Vector2(.5f, .14f), 0);
                    if (swipe.Release(1, new Vector2(.5f + dx, .48f), .22, game.Level, out var velocity))
                        game.Launch(velocity);
                }
                game.Advance(1f / 60);
                if (i == 212) Shot("Endless");
                if (!tier && game.Court.AngularSpeed > 0 && game.Court.Center.x > .1f && game.Match.Score.shots == 11)
                {
                    Shot("Tier");
                    tier = true;
                }
                if (movie && (i & 1) == 0) Shot($"Streak/{i / 2:D4}", 540, 1170);
            }
            if (!tier || game.Hud.Current != ScreenPage.Results) throw new InvalidOperationException("Streak preview failed");
            game.Advance(4);
            Shot("EndlessResults");
            game.Show(ScreenPage.Stats);
            Shot("Statistics");
            game.Select(false);
            Shot("Modes");
            if (!regular || !swish || !combo || game.Stats.solo.games != 2 || game.Stats.local.games != 1)
                throw new InvalidOperationException("Basketball preview simulation incomplete");
            game.Begin(Challenge.TimeTrial);
            game.Advance(2);
            var duel = game.Hud.NetworkPanel();
            duel.Preview(Multiplayer.Duel.TimeTrial, 0, 13, false);
            Shot("Duel", 750, 1334);
            duel.Preview(Multiplayer.Duel.TimeTrial, 46, 38, true);
            Shot("DuelResults");
        }
    }
}
