using System;
using System.IO;
using Arcade.Core;
using Arcade.NeonReflex;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Editor
{
    public static class ReflexPreview
    {
        public static void Batch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException();
            EditorSceneManager.OpenScene(RoomGenerator.ReflexScene);
            var prior = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(0, true);
            var camera = Camera.main;
            var game = Object.FindAnyObjectByType<ReflexGameController>();
            game.SaveRecords = false;
            game.Setup();
            Canvas canvas = game.Hud.Canvas;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            Directory.CreateDirectory("Logs/Previews/Reflex");
            void Shot(string name, int w = 900, int h = 1950) =>
                RoomPreview.Capture(camera, "Reflex/" + name, w, h, () =>
                    game.Resize(w, h, new Rect(0, h * .038f, w, h * .907f)));

            Shot("Menu");
            Shot("Compact", 750, 1334);
            Shot("Tablet", 1024, 1366);
            game.Begin(ReflexMode.Timed);
            var match = game.Match;
            game.Advance(game.config.rules.countdown);
            for (int i = 0; i < ReflexRules.Count; i++)
                if (match[i].kind == LightKind.Cyan) game.Press(i);
            game.Advance(.06f);
            Shot("Hit");
            game.Advance(.94f);
            Shot("Playing");
            game.TogglePause();
            Shot("Pause");
            game.TogglePause();
            game.Begin(ReflexMode.Survival);
            game.Advance(game.config.rules.countdown + 1);
            Shot("Survival", 1024, 1366);
            game.Advance(10);
            Shot("Result");
            QualitySettings.SetQualityLevel(prior, true);
        }
    }
}
