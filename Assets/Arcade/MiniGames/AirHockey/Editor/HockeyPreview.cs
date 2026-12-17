using System;
using System.IO;
using Arcade.AirHockey;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Editor
{
    public static class HockeyPreview
    {
        public static void Generate()
        {
            RoomGenerator.HockeyBatch();
            Batch();
        }

        public static void Batch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException();
            EditorSceneManager.OpenScene(RoomGenerator.HockeyScene);
            var prior = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(0, true);
            var camera = Camera.main;
            var game = Object.FindAnyObjectByType<AirHockeyGameController>();
            game.StatisticsKey = null;
            game.Setup(new AirHockeyStatistics());
            Canvas canvas = game.Hud.Canvas;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            Directory.CreateDirectory("Logs/Previews/Hockey");

            void Shot(string name, int w = 900, int h = 1950)
            {
                RoomPreview.Capture(camera, "Hockey/" + name, w, h, () =>
                    game.Resize(w, h, new Rect(0, h * .038f, w, h * .907f)));
            }

            Shot("Menu");
            Shot("MenuCompact", 750, 1334);
            game.Show(Page.Levels);
            Shot("Difficulty");
            // Run real seeded matches in memory, without modifying PlayerPrefs.
            bool playing = false, goal = false, victory = false;
            for (int seed = 1; seed <= 12 && !victory; seed++)
            {
                game.Begin(Mode.Normal, new AirHockeyAIController(game.config, Mode.Hard, 71 * seed), seed);
                if (seed == 1) Shot("Countdown");
                for (int frame = 0; frame < 60 * 360 && game.Match.State != MatchState.MatchFinished; frame++)
                {
                    game.Advance(1f / 60);
                    if (!playing && game.Match.State == MatchState.Playing && game.Match.Lower + game.Match.Upper >= 2
                        && game.Table.Velocity.magnitude > game.config.puckSpeed * .57f &&
                        Mathf.Abs(game.Table.Puck.x) < 1.9f && Mathf.Abs(game.Table.Puck.y) > .9f && Mathf.Abs(game.Table.Puck.y) < 2.8f)
                    {
                        Shot("Playing");
                        Shot("Compact", 750, 1334);
                        game.PauseMatch();
                        Shot("Pause");
                        game.ResumeMatch();
                        playing = true;
                    }
                    if (!goal && game.Match.State == MatchState.GoalScored && game.Match.Lower + game.Match.Upper > 3 &&
                        game.Match.TimeLeft < game.config.goalDelay - .115f)
                    {
                        Shot("Goal");
                        goal = true;
                    }
                }
                victory = game.Match.State == MatchState.MatchFinished && game.Match.Winner == Side.Lower;
            }
            if (!playing || !goal || !victory) throw new InvalidOperationException("Preview simulation incomplete");
            game.Advance(.24f);
            Shot("Victory");
            game.Begin(Mode.Local);
            game.Advance(game.config.countdown);
            Shot("Local");
            game.Show(Page.Scores);
            Shot("Statistics");
            Shot("StatisticsCompact", 750, 1334);
            QualitySettings.SetQualityLevel(prior, true);
        }
    }
}
