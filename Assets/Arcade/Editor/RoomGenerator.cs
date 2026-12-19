using System;
using System.IO;
using System.Linq;
using Arcade.Controls;
using Arcade.Room;
using Arcade.Shared;
using Arcade.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Arcade.Editor
{
    public sealed partial class RoomGenerator
    {
        public const string DefaultOutput = "Assets/Arcade/Generated";
        public const string ScenePath = DefaultOutput + "/ArcadeRoom.unity";
        readonly string output;

        RoomGenerator(string output) => this.output = output;

        const int Ink = 0x101426, Shell = 0x29214C, Lilac = 0x8055FF, Pink = 0xFF4FA3, Ice = 0x36D9FF,
            Gold = 0xFFD166, Milk = 0xFFF2DE, Plum = 0x501D78, Blue = 0x2839AE, Mint = 0x46FFCC, Steel = 0x9FB1E2;
        static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Vector3 R(float r) => Vector3.one * r;
        static Quaternion Q(float x, float y, float z) => Quaternion.Euler(x, y, z);

        [MenuItem("Tools/Arcade/Generate Arcade Room")]
        static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (Directory.Exists(DefaultOutput) && !EditorUtility.DisplayDialog("Arcade",
                "Reconstruire les fichiers générés dans " + DefaultOutput + " ? Les retouches de ces fichiers seront remplacées. " +
                "La scène sera placée en tête du build et l’orientation réglée sur Portrait.", "Reconstruire", "Annuler")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Rebuild();
        }

        public static void Batch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use the menu in the editor.");
            if (Directory.Exists(DefaultOutput) && !Environment.GetCommandLineArgs().Contains("-replaceArcade"))
                throw new InvalidOperationException("Existing output. Pass -replaceArcade to explicitly replace it.");
            Rebuild();
        }

        static void Rebuild()
        {
            if (!AssetDatabase.IsValidFolder(DefaultOutput)) AssetDatabase.CreateFolder("Assets/Arcade", "Generated");
            new RoomGenerator(DefaultOutput).BuildScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single));
            var prior = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            prior.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = prior.ToArray();
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            AssetDatabase.SaveAssets();
            Debug.Log("Arcade: saved " + ScenePath);
        }

        // EditMode tests exercise the real generator without touching open scenes or the build list.
        internal static void BuildFixture(string folder)
        {
            if (!folder.StartsWith("Assets/ArcadeTest-", StringComparison.Ordinal) || !AssetDatabase.IsValidFolder(folder))
                throw new ArgumentException(nameof(folder));
            var previous = SceneManager.GetActiveScene();
            var temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(temp);
                new RoomGenerator(folder).BuildScene(temp);
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(temp, true);
            }
        }

        void BuildScene(Scene scene)
        {
            MaterialFor("Enamel");
            MaterialFor("Veil");
            MaterialFor("Night");

            var environment = new GameObject("Arcade • Room");
            Interior(environment);
            Machine("AirHockey", Copy.Hockey, Copy.HockeyInfo, Ice, 660, V(1.25f, 0, -2.36f), V(2.68f, 1.54f, 4.2f),
                V(0, .82f, 0), V(49, -29, 0), 5.45f, Hockey);
            Machine("Basketball", Copy.Hoops, Copy.HoopsInfo, Gold, 440, V(1.88f, 0, 3.02f), V(2.58f, 1.55f, 4.08f),
                V(0, 1.95f, .48f), V(24, -23, 0), 5.5f, Basketball);
            Machine("Pinball", Copy.Pinball, Copy.PinballInfo, Pink, 880, V(-2.22f, 0, .03f), V(1.96f, 1.67f, 3.48f),
                V(0, 1.42f, 0), V(40, -21, 0), 4.56f, Pinball);
            CreateReflexCabinet();
            CreateSlideCabinet();
            var view = SetupView();

            var system = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            system.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            var app = new GameObject("Arcade", typeof(RoomInput), typeof(Sound.ArcadeAudio), typeof(UI.RoomHud), typeof(RoomController));
            app.GetComponent<RoomController>().view = view;
            AssetDatabase.SaveAssets();
            string path = output + "/ArcadeRoom.unity";
            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException(path);
        }

        T Store<T>(string name, T fresh) where T : Object
        {
            string path = output + "/" + name;
            fresh.name = Path.GetFileNameWithoutExtension(name);
            var previous = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!previous)
            {
                AssetDatabase.CreateAsset(fresh, path);
                return fresh;
            }
            if (previous is Mesh mesh) mesh.Clear(false);
            EditorUtility.CopySerialized(fresh, previous);
            if (previous is Mesh updated) updated.UploadMeshData(false);
            EditorUtility.SetDirty(previous);
            Object.DestroyImmediate(fresh);
            return previous;
        }

        Material MaterialFor(string name)
        {
            var shader = Shader.Find("Arcade/" + name);
            if (!shader) throw new InvalidOperationException(name);
            return Store(name + ".mat", new Material(shader));
        }

        GameObject Part(GameObject root, string name, Sculpt mesh, string material = "Enamel")
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root.transform, false);
            var baked = mesh.Bake();
            go.GetComponent<MeshFilter>().sharedMesh = Store(root.name + "_" + name + ".asset", baked);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(output + "/" + material + ".mat");
            if (material != "Enamel") renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        void Machine(string id, string title, string info, int color, int hz, Vector3 position, Vector3 size,
            Vector3 target, Vector3 angles, float width, Action<GameObject> model)
        {
            var def = ScriptableObject.CreateInstance<MachineDefinition>();
            def.id = id;
            if (id == "AirHockey" || id == "Basketball")
            {
                def.available = true;
                def.gameScene = id == "AirHockey" ? HockeyScene : BasketballScene;
            }
            if (id == "Pinball") ActivatePinball(def);
            if (id == "NeonReflex")
            {
                def.available = true;
                def.gameScene = ReflexScene;
                var tuning = AssetDatabase.LoadAssetAtPath<NeonReflex.ReflexConfiguration>(ReflexTuning);
                var rules = tuning ? tuning.rules : new Core.ReflexSettings();
                def.rules = string.Format(Copy.ReflexGuide, rules.cyan, rules.gold, rules.comboStep,
                    rules.maxMultiplier, rules.seconds, rules.lives);
                def.recordKey = Core.ReflexStats.Key(Core.ReflexMode.Timed);
            }
            if (id == "SausageSlide")
            {
                def.available = true;
                def.gameScene = SlideScene;
                var slide = AssetDatabase.LoadAssetAtPath<SausageSlide.SlideConfiguration>(SlideTuningPath);
                var tuning = slide ? slide.tuning : new Core.SlideTuning();
                def.rules = string.Format(Copy.SlideRules, tuning.biscuitPoints, tuning.fullRowBonus);
                def.recordKey = Core.SlideStats.Key;
            }
            def.title = title;
            def.description = info;
            def.accent = Sculpt.ColorOf(color);
            def.chimeHz = hz;
            var root = new GameObject(id, typeof(ArcadeMachine));
            var machine = root.GetComponent<ArcadeMachine>();
            machine.definition = Store(id + ".asset", def);
            machine.localTarget = target;
            machine.viewAngles = angles;
            machine.frameWidth = width;
            Collider(root, Y * size.y / 2, size);
            model(root);
            var shadow = new Sculpt();
            shadow.Pool(Y * .023f, size.x * .81f, size.z * .77f, 0x080319, 245);
            shadow.Pool(Y * .024f, size.x * .69f, size.z * .65f, 0x07031B, 245);
            Part(root, "Contact", shadow, "Veil");
            var halo = new Sculpt();
            halo.phase = 1;
            halo.Ring(Y * .055f, X * size.x * .76f, Z * size.z * .64f, .038f, color, 3, 56);
            halo.Ring(Y * .056f, X * size.x * .81f, Z * size.z * .67f, .013f, Milk, 1.6f, 56);
            machine.highlight = Part(root, "Selection", halo);
            machine.SetSelected(false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, output + "/" + id + ".prefab");
            if (!prefab) throw new IOException(id);
            Object.DestroyImmediate(root);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        }

        void Collider(GameObject root, Vector3 center, Vector3 size)
        {
            var box = root.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        RoomCamera SetupView()
        {
            var key = new GameObject("Warm softbox", typeof(Light)).GetComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Q(57, -28, 0);
            key.color = new Color(1, .86f, .79f);
            key.intensity = 1.12f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = .79f;
            key.shadowBias = .28f;
            key.shadowNormalBias = .35f;
            RenderSettings.sun = key;
            var volume = new GameObject("Bloom", typeof(Volume)).GetComponent<Volume>();
            volume.isGlobal = true;
            string path = output + "/Bloom.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!profile) profile = Store("Bloom.asset", ScriptableObject.CreateInstance<VolumeProfile>());
            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>();
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            bloom.active = true;
            bloom.threshold.Override(1.02f);
            bloom.intensity.Override(.61f);
            bloom.scatter.Override(.67f);
            bloom.highQualityFiltering.Override(false);
            bloom.maxIterations.Override(4);
            EditorUtility.SetDirty(bloom);
            EditorUtility.SetDirty(profile);
            volume.sharedProfile = profile;

            var camera = new GameObject("Room Camera", typeof(Camera), typeof(AudioListener), typeof(RoomCamera));
            camera.tag = "MainCamera";
            var lens = camera.GetComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Sculpt.ColorOf(Ink);
            lens.nearClipPlane = .1f;
            lens.farClipPlane = 70;
            lens.allowHDR = true;
            var data = lens.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            camera.GetComponent<RoomCamera>().Initialize(lens);
            lens.orthographicSize = 15.8f;
            var backdrop = new Sculpt();
            backdrop.Face(V(-1, -1, 0), V(-1, 1, 0), V(1, 1, 0), V(1, -1, 0), Ink);
            var sky = Part(camera, "Sky", backdrop, "Night");
            sky.transform.localPosition = Z * 60;
            return camera.GetComponent<RoomCamera>();
        }
    }
}
