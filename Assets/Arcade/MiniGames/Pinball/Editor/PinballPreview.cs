using System;
using System.IO;
using Arcade.Pinball;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Editor
{
    public static class PinballPreview
    {
        public static void Batch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException();
            EditorSceneManager.OpenScene(RoomGenerator.PinScene);
            var prior = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(0, true);
            var camera = Camera.main;
            var game = Object.FindAnyObjectByType<PinballGameController>();
            game.StatisticsKey = null;
            game.Setup(new PinballStatistics());
            Canvas canvas = game.Hud.Canvas;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            Directory.CreateDirectory("Logs/Previews/Pinball");

            void Shot(string name, int w = 900, int h = 1950)
            {
                RoomPreview.Capture(camera, "Pinball/" + name, w, h, () =>
                    game.Resize(w, h, new Rect(0, h * .038f, w, h * .907f)));
            }

            bool movie = Array.IndexOf(Environment.GetCommandLineArgs(), "-gameplayVideo") >= 0;
            if (movie) Directory.CreateDirectory("Logs/Previews/Pinball/Frames");
            Shot("Table");
            Shot("Compact", 750, 1334);
            bool playing = false, combo = false, mission = false;
            for (int round = 0; round < 2; round++)
            {
                if (round > 0) game.Begin();
                var random = new System.Random(3);
                int l = 0, r = 0;
                for (int f = 0; f < 600 * 60 && game.Match.State != BallState.Finished; f++)
                {
                    if (game.Match.State == BallState.Ready) game.Launch((float)random.NextDouble());
                    var p = game.Table.Position;
                    if (f % 4 == 0 && p.y < 2.16f && game.Table.Velocity.y < 0 && random.NextDouble() > .31)
                    {
                        if (p.x < 0) l = 7; else r = 7;
                    }
                    var score = game.Match.Score;
                    int old = score.Missions;
                    game.Advance(1f / 60, l-- > 0, r-- > 0);
                    if (movie && round == 0 && f < 900 && (f & 1) == 0)
                        Shot($"Frames/{f / 2:D4}", 540, 1170);
                    if (round > 0 || game.Match.State != BallState.Running) continue;
                    if (!combo && score.Combo >= 3 && score.Missions == 0) { Shot("Combo"); combo = true; }
                    if (!mission && score.Missions > old) { Shot("Mission"); mission = true; }
                    if (!playing && game.Match.Seconds > 6 && (l > 1 || r > 1) && Mathf.Abs(p.x) < 1.8f)
                    {
                        Shot("Playing");
                        game.PauseMatch();
                        Shot("Pause");
                        game.ResumeMatch();
                        playing = true;
                    }
                }
                if (game.Match.Result == null) throw new InvalidOperationException("Preview timed out");
                Shot(game.Match.Result.NewRecord ? "Record" : "Results");
            }
            if (!playing || !combo || !mission) throw new InvalidOperationException("Preview events incomplete");
            Measure(game, camera);
            game.Begin();
            var duel = game.Hud.NetworkPanel();
            duel.Preview(Multiplayer.Duel.Pinball, 0, 14750, false);
            Shot("Duel", 750, 1334);
            duel.Preview(Multiplayer.Duel.Pinball, 23500, 14750, true);
            Shot("DuelResults");
            QualitySettings.SetQualityLevel(prior, true);
        }

        // Editor diagnostic only. The one-pixel readback waits for the GPU on each frame.
        static void Measure(PinballGameController game, Camera camera)
        {
            const int w = 900, h = 1950, frames = 60;
            var target = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGBHalf);
            var prior = RenderTexture.active;
            var pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            var timer = new System.Diagnostics.Stopwatch();
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)w / h;
                game.Resize(w, h, new Rect(0, h * .038f, w, h * .907f));
                game.Begin();
                game.Launch(.73f);
                for (int i = -8; i < frames; i++)
                {
                    if (i == 0) timer.Start();
                    game.Advance(1f / 60, false, false);
                    Canvas.ForceUpdateCanvases();
                    camera.Render();
                    RenderTexture.active = target;
                    pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
                }
                timer.Stop();
                Debug.Log($"Arcade: {QualitySettings.names[QualitySettings.GetQualityLevel()]} " +
                    $"{SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName}, {frames} frames " +
                    $"{w}x{h} including readback, {timer.Elapsed.TotalMilliseconds / frames:F2} ms/frame");
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = prior;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixel);
            }
        }
    }
}
