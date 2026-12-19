using System;
using System.IO;
using Arcade.Persistence;
using Arcade.Room;
using Arcade.UI;
using Arcade.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Editor
{
    // Use a real graphics device in batch mode. Render into Logs, never into Assets.
    public static class RoomPreview
    {
        public static void GenerateAndRender()
        {
            RoomGenerator.Batch();
            Batch();
        }

        public static void Batch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException();
            EditorSceneManager.OpenScene(RoomGenerator.ScenePath);
            int quality = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(0, true);
            var camera = Camera.main;
            var rig = camera.GetComponent<RoomCamera>();
            var hud = Object.FindAnyObjectByType<RoomHud>();
            hud.Build(new Preferences(), () => { }, () => { }, () => { });
            var canvas = hud.GetComponentInChildren<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            var machines = Object.FindObjectsByType<ArcadeMachine>();
            Directory.CreateDirectory("Logs/Previews");

            void Render(string name, int width, int height, ArcadeMachine machine = null, bool settings = false)
            {
                Capture(camera, name, width, height, () =>
                {
                    rig.Initialize(camera);
                    rig.Frame(machine, true);
                    foreach (var m in machines) m.SetSelected(m == machine);
                    hud.Resize(width, height, new Rect(0, height * .038f, width, height * .907f));
                    hud.ShowMachine(machine ? machine.definition : null, true);
                    hud.ShowSettings(settings);
                    if (name is "PinballRules" or "ReflexRules" or "SlideRules") hud.OpenRules();
                    if (name == "Multiplayer") hud.PreviewLan();
                    if (name == "NetworkModes") hud.PreviewChallenges();
                });
            }
            Render("Portrait", 900, 1950);
            foreach (var m in machines) Render(m.definition.id, 780, 1688, m);
            foreach (var m in machines)
                if (m.definition.id == "Pinball") Render("PinballRules", 780, 1688, m);
            foreach (var m in machines)
                if (m.definition.id == "NeonReflex") Render("ReflexRules", 750, 1334, m);
            foreach (var m in machines)
                if (m.definition.id == "SausageSlide") Render("SlideRules", 750, 1334, m);
            Render("Settings", 750, 1334, null, true);
            Render("Compact", 750, 1334);
            foreach (var m in machines) Render(m.definition.id + "Compact", 750, 1334, m);
            Render("WideFocus", 1280, 720, machines[0]);
            Render("Landscape", 1280, 720);
            QualitySettings.SetQualityLevel(1, true);
            Render("Editor", 900, 1950);
            QualitySettings.SetQualityLevel(0, true);
            Render("Multiplayer", 780, 1688);
            Render("NetworkModes", 780, 1688);
            QualitySettings.SetQualityLevel(quality, true);
        }

        internal static void Capture(Camera camera, string name, int width, int height, Action layout)
        {
            var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGBHalf);
            var previous = RenderTexture.active;
            camera.targetTexture = rt;
            camera.aspect = (float)width / height;
            layout();
            Canvas.ForceUpdateCanvases();
            camera.Render();
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var ldr = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(rt, ldr);
            RenderTexture.active = ldr;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes("Logs/Previews/" + name + ".png", image.EncodeToPNG());
            Object.DestroyImmediate(image);
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(ldr);
            RenderTexture.ReleaseTemporary(rt);
            Debug.Log("Arcade: rendered " + name);
        }
    }
}
