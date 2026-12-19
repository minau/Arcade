using System;
using System.IO;
using System.Linq;
using Arcade.Core;
using Arcade.NeonReflex;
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
        const string ReflexFolder = "Assets/Arcade/MiniGames/NeonReflex";
        const string ReflexOutput = ReflexFolder + "/Generated";
        const string ReflexTuning = ReflexFolder + "/Settings.asset";
        public const string ReflexScene = ReflexOutput + "/NeonReflex.unity";

        [MenuItem("Tools/Arcade/Generate Neon Reflex")]
        static void GenerateReflex()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorUtility.DisplayDialog(Copy.Reflex,
                "Remplacer la scène et la borne Neon Reflex en conservant Settings.asset ?",
                "Générer", "Annuler") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildReflex();
        }

        public static void ReflexBatch()
        {
            if (!Application.isBatchMode || !Environment.GetCommandLineArgs().Contains("-replaceReflex"))
                throw new InvalidOperationException("Explicit replacement requires -replaceReflex.");
            BuildReflex();
        }

        static void BuildReflex()
        {
            var room = EditorSceneManager.OpenScene(ScenePath);
            foreach (var machine in Object.FindObjectsByType<ArcadeMachine>())
                if (machine.definition.id == "NeonReflex") Object.DestroyImmediate(machine.gameObject);
            new RoomGenerator(DefaultOutput).CreateReflexCabinet();
            if (!EditorSceneManager.SaveScene(room)) throw new IOException(ScenePath);

            var config = AssetDatabase.LoadAssetAtPath<ReflexConfiguration>(ReflexTuning);
            if (!config)
            {
                config = ScriptableObject.CreateInstance<ReflexConfiguration>();
                AssetDatabase.CreateAsset(config, ReflexTuning);
            }
            if (!AssetDatabase.IsValidFolder(ReflexOutput)) AssetDatabase.CreateFolder(ReflexFolder, "Generated");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new RoomGenerator(ReflexOutput).CreateReflexGame(config);
            if (!EditorSceneManager.SaveScene(scene, ReflexScene)) throw new IOException(ReflexScene);
            var prior = EditorBuildSettings.scenes.Where(s => s.path != ReflexScene).ToList();
            prior.Add(new EditorBuildSettingsScene(ReflexScene, true));
            EditorBuildSettings.scenes = prior.ToArray();
            AssetDatabase.SaveAssets();
        }

        void CreateReflexGame(ReflexConfiguration config)
        {
            MaterialFor("Night");
            var material = MaterialFor("Enamel");
            var rig = SetupView();
            var camera = rig.GetComponent<Camera>();
            Object.DestroyImmediate(rig);
            camera.name = "Reflex Camera";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(output + "/Bloom.asset");
            profile.TryGet(out Bloom bloom);
            bloom.intensity.Override(.36f);
            EditorUtility.SetDirty(bloom);
            var system = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            system.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            var root = new GameObject("Neon Reflex", typeof(ArcadeAudio), typeof(ReflexHud), typeof(ReflexView));
            root.AddComponent<ReflexGameController>().config = config;
            var view = root.GetComponent<ReflexView>();
            view.lens = camera;
            view.Frame(420, 844, new Rect(0, 0, 420, 844), 1, false);
            var plate = new Sculpt();
            ReflexDeck(plate);
            Part(root, "Deck", plate);
            view.buttons = new MeshFilter[ReflexRules.Count];
            view.bursts = new MeshFilter[ReflexRules.Count];
            view.pulses = new Transform[ReflexRules.Count];
            view.caps = new Mesh[4];
            view.sparks = new Mesh[4];
            for (int k = 0; k < view.caps.Length; k++)
            {
                var cap = new Sculpt();
                ReflexCap(cap, (LightKind)k);
                view.caps[k] = Store("Cap" + k + ".asset", cap.Bake());
                if (k == 0) continue;
                int color = k == 1 ? Ice : k == 2 ? Gold : Pink;
                var burst = new Sculpt();
                for (int j = 0; j < 10; j++)
                {
                    burst.rotation = Q(0, j * 36, 0);
                    var p = Z * (j % 2 == 0 ? 1 : .82f);
                    burst.Ball(p, V(.045f, .08f, .117f), j % 3 == 0 ? Milk : color, 3.2f, 6);
                }
                view.sparks[k] = Store("Burst" + k + ".asset", burst.Bake());
            }
            var pulse = new Sculpt();
            pulse.Ring(Y * .365f, X * .91f, Z * .91f, .019f, Milk, 1.65f, 48);
            var ring = Store("Pulse.asset", pulse.Bake());
            for (int i = 0; i < ReflexRules.Count; i++)
            {
                view.buttons[i] = Instance("Cap", i, view.caps[0]);
                view.bursts[i] = Instance("Burst", i, view.sparks[1]);
                view.pulses[i] = Instance("Timer", i, ring).transform;
            }
            view.ResetBoard(true);

            MeshFilter Instance(string id, int index, Mesh mesh)
            {
                var piece = new GameObject(id + index, typeof(MeshFilter), typeof(MeshRenderer));
                piece.transform.SetParent(root.transform, false);
                piece.transform.localPosition = ReflexView.Position(index);
                var renderer = piece.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                var filter = piece.GetComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                return filter;
            }
        }

        void CreateReflexCabinet()
        {
            Machine("NeonReflex", Copy.Reflex, Copy.ReflexInfo, Mint, 784, V(-2.01f, 0, -3.49f),
                V(2.03f, 1.5f, 2.26f), V(0, 1.2f, 0), V(48, -15, 0), 3.48f, root =>
                {
                    var body = new Sculpt();
                    body.Box(Y * .16f, V(1.82f, .28f, 2.01f), Ink, .105f);
                    body.Box(Y * .2f, V(1.85f, .065f, 2.045f), Mint, .03f, 1.9f);
                    body.Box(Y * .69f, V(1.74f, 1.02f, 1.92f), Shell, .14f);
                    body.Box(V(0, .66f, -.96f), V(1.47f, .62f, .08f), Plum, .04f);
                    body.Letters("REFLEX", V(0, .64f, -1.006f), .031f, Ice, 1.3f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        body.Box(V(s * .78f, .68f, -.925f), V(.052f, .84f, .06f), Pink, .022f, 1.7f);
                        for (int j = 0; j < 6; j++)
                            body.Box(V(s * .871f, .77f, -.55f + j * .21f), V(.04f, .68f, .074f),
                                j % 2 == 0 ? Mint : Lilac, .018f, 1.35f, Q(21, 0, 0));
                    }
                    Part(root, "Cabinet", body);
                    var deck = new Sculpt();
                    ReflexDeck(deck);
                    for (int i = 0; i < ReflexRules.Count; i++)
                    {
                        deck.origin = ReflexView.Position(i);
                        ReflexCap(deck, i == 4 ? LightKind.Gold : i == 2 ? LightKind.Trap :
                            i == 0 || i == 7 ? LightKind.Cyan : LightKind.Off);
                    }
                    var board = Part(root, "Deck", deck).transform;
                    board.localScale = R(.275f);
                    board.localPosition = Y * 1.28f;
                    board.localRotation = Q(-10, 0, 0);
                });
        }

        static void ReflexDeck(Sculpt m)
        {
            m.Box(-Y * .48f, V(7.21f, 1.04f, 8.29f), Ink, .42f);
            m.Box(-Y * .29f, V(7.25f, .103f, 8.32f), Lilac, .05f, 2);
            m.Box(-Y * .15f, V(7.17f, .28f, 8.21f), 0x59479D, .135f);
            m.Box(-Y * .036f, V(6.97f, .14f, 8.03f), Shell, .068f);
            m.Box(V(0, .02f, -.43f), V(6.45f, .07f, 6.46f), 0x161832, .033f);
            m.Box(V(0, .05f, 3.31f), V(6.41f, .16f, .94f), Ink, .078f);
            m.rotation = Q(90, 0, 0);
            m.Letters("NEON", V(-1.38f, 3.31f, -.16f), .071f, Pink, 1.19f);
            m.Letters("REFLEX", V(.97f, 3.31f, -.16f), .071f, Mint, 1.52f);
            m.rotation = Quaternion.identity;
            for (int s = -1; s <= 1; s += 2)
            {
                int tint = s < 0 ? Pink : Mint;
                m.Star(V(s * 2.68f, .145f, 3.31f), Z * .29f, X * .23f, Gold, 2, 4);
                for (int j = 0; j < 3; j++)
                {
                    m.Box(V(s * 3.33f, .056f, 1.66f - j * 2.08f), V(.055f, .052f, 1.74f), tint, .022f, 1.65f);
                    m.Box(V(s * (2.48f + j * .17f), .063f, -3.82f), V(.071f, .038f, .19f),
                        tint, .014f, 1.52f, Q(0, s * 31, 0));
                }
                foreach (float z in new[] { 3.83f, -3.82f })
                {
                    var p = V(s * 3.29f, .058f, z);
                    m.Rod(p, p + Y * .042f, .077f, Steel, 0, 12);
                    m.Box(p + Y * .045f, V(.09f, .009f, .019f), Ink, tilt: Q(0, 40, 0));
                }
            }
            for (int j = -5; j <= 5; j++)
                m.Box(V(.198f * j, .041f, -3.82f), V(.137f, .036f, .085f), Lilac, .015f, 1.3f);
            for (int i = 0; i < ReflexRules.Count; i++)
            {
                var p = ReflexView.Position(i);
                m.Rod(p, p + Y * .09f, .99f, 0x473F83, 0, 44);
                m.Rod(p + Y * .09f, p + Y * .13f, .91f, Ink, 0, 44);
                m.Ring(p + Y * .117f, X * .945f, Z * .945f, .021f, Lilac, .55f, 36);
            }
        }

        static void ReflexCap(Sculpt m, LightKind kind)
        {
            bool idle = kind == LightKind.Off;
            int color = kind switch { LightKind.Cyan => Ice, LightKind.Gold => Gold, LightKind.Trap => Pink, _ => 0x494477 };
            int face = kind switch { LightKind.Cyan => 0x008ECF, LightKind.Gold => 0xF39716,
                LightKind.Trap => 0xE62968, _ => 0x302959 };
            m.Rod(-Y * .07f, Y * .29f, .789f, color, idle ? 0 : .72f, 40);
            m.Rod(Y * .29f, Y * .36f, .79f, face, idle ? 0 : .56f, 40, .72f);
            m.Ring(Y * .318f, X * .748f, Z * .748f, .052f, color, idle ? .1f : 2.5f, 40);
            m.Ring(Y * .364f, X * .60f, Z * .60f, .012f, idle ? 0x645597 : Milk, idle ? 0 : .78f, 36);
            var p = Y * .385f;
            if (idle) m.Rod(Y * .36f, p, .085f, 0x655994, .1f, 18);
            else if (kind == LightKind.Gold) m.Star(p, Z * .458f, X * .458f, Milk, 2.1f);
            else if (kind == LightKind.Cyan)
            {
                m.Ring(p, X * .316f, Z * .316f, .061f, Milk, 1.82f);
                m.Rod(p, p + Y * .01f, .106f, Milk, 2, 24);
            }
            else for (int s = -1; s <= 1; s += 2)
                m.Box(p, V(.84f, .05f, .128f), Milk, .022f, 1.84f, Q(0, s * 45, 0));
        }
    }
}
