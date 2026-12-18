using System;
using System.IO;
using System.Linq;
using Arcade.Pinball;
using Arcade.Room;
using Arcade.Shared;
using Arcade.Sound;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Arcade.Editor
{
    public sealed partial class RoomGenerator
    {
        const string PinRoot = "Assets/Arcade/MiniGames/Pinball";
        public const string PinOutput = PinRoot + "/Generated";
        public const string PinScene = PinOutput + "/Pinball.unity";
        public const string PinSettings = PinRoot + "/Settings.asset";
        public const string GalaxyTheme = PinRoot + "/NeonGalaxy.asset";

        [MenuItem("Tools/Arcade/Generate Pinball")]
        static void GeneratePinball()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorUtility.DisplayDialog("Neon Galaxy", "Remplacer la scène et les modèles générés du flipper, son fronton et sa fiche ? Les réglages et le thème existants sont conservés.", "Générer", "Annuler")
                && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildPinball();
        }

        public static void PinballBatch()
        {
            if (!Application.isBatchMode || !Environment.GetCommandLineArgs().Contains("-replacePinball"))
                throw new InvalidOperationException("Explicit replacement requires -replacePinball");
            BuildPinball();
        }

        static T ExistingOrNew<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void BuildPinball()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var def = AssetDatabase.LoadAssetAtPath<MachineDefinition>(DefaultOutput + "/Pinball.asset");
            if (!def) throw new InvalidOperationException("Generate Arcade Room first.");
            if (!AssetDatabase.IsValidFolder(PinOutput)) AssetDatabase.CreateFolder(PinRoot, "Generated");
            var config = ExistingOrNew<PinballConfiguration>(PinSettings);
            var theme = ExistingOrNew<PinballTheme>(GalaxyTheme);
            var room = new RoomGenerator(DefaultOutput);
            room.Store("Pinball_Cosmos.asset", room.Fronton().Bake());
            new RoomGenerator(PinOutput).CreatePinball(config, theme);
            if (!EditorSceneManager.SaveScene(scene, PinScene)) throw new IOException(PinScene);
            ActivatePinball(def);
            EditorUtility.SetDirty(def);
            var prior = EditorBuildSettings.scenes.Where(s => s.path != PinScene).ToList();
            prior.Add(new EditorBuildSettingsScene(PinScene, true));
            EditorBuildSettings.scenes = prior.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Arcade: saved " + PinScene);
        }

        void CreatePinball(PinballConfiguration config, PinballTheme theme)
        {
            foreach (string shader in new[] { "Night", "Enamel", "Veil", "Chrome", "Galaxy" }) MaterialFor(shader);
            var rig = SetupView();
            var camera = rig.GetComponent<Camera>();
            Object.DestroyImmediate(rig);
            camera.name = "Pinball Camera";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(output + "/Bloom.asset");
            profile.TryGet(out Bloom bloom);
            bloom.intensity.Override(.32f);
            bloom.threshold.Override(1.13f);
            EditorUtility.SetDirty(bloom);
            var events = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var root = new GameObject("Neon Galaxy", typeof(ArcadeAudio), typeof(PinballUI), typeof(PinballView));
            var game = root.AddComponent<PinballGameController>();
            game.config = config;
            game.theme = theme;
            var view = root.GetComponent<PinballView>();
            view.lens = camera;
            var parts = new System.Collections.Generic.List<PinballTheme.Part>();
            void Skin(string name, Sculpt mesh, string shader)
            {
                string key = "pinball.neon-galaxy." + name;
                var entry = new PinballTheme.Part
                {
                    slot = name,
                    id = key,
                    mesh = Store(name + ".asset", mesh.Bake()),
                    material = AssetDatabase.LoadAssetAtPath<Material>(output + "/" + shader + ".mat")
                };
                if (theme.parts != null)
                    foreach (var old in theme.parts)
                        if (old.slot == name && old.mesh && old.material) entry = old;
                parts.Add(entry);
            }
            SculptGalaxy(Skin);
            theme.parts = parts.ToArray();
            if (!theme.cabinet) theme.cabinet = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultOutput + "/Pinball.prefab");
            EditorUtility.SetDirty(theme);
            view.Frame(900, 1950, new Rect(0, 0, 900, 1950), 900f / 420);
        }

        static void ActivatePinball(MachineDefinition def)
        {
            def.available = true;
            def.gameScene = PinScene;
            def.description = Copy.PinballInfo;
            def.rules = Copy.PinRules;
            def.recordKey = PinballStatistics.Key;
        }
    }
}
