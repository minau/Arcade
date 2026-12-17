using System;
using System.IO;
using System.Linq;
using Arcade.AirHockey;
using Arcade.Room;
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
        public const string HockeyOutput = "Assets/Arcade/MiniGames/AirHockey/Generated";
        public const string HockeyScene = HockeyOutput + "/AirHockey.unity";
        public const string Tuning = "Assets/Arcade/MiniGames/AirHockey/Settings.asset";

        [MenuItem("Tools/Arcade/Generate Air Hockey")]
        static void GenerateHockey()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorUtility.DisplayDialog("Air Hockey",
                "Remplacer la scène et les modèles générés d’Air Hockey et activer sa fiche dans la salle ? Les réglages de Settings.asset sont conservés.",
                "Générer", "Annuler")) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildHockey();
        }

        public static void HockeyBatch()
        {
            if (!Application.isBatchMode || !Environment.GetCommandLineArgs().Contains("-replaceHockey"))
                throw new InvalidOperationException("Explicit replacement requires -replaceHockey.");
            BuildHockey();
        }

        static void BuildHockey()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var def = AssetDatabase.LoadAssetAtPath<MachineDefinition>(DefaultOutput + "/AirHockey.asset");
            if (!def) throw new InvalidOperationException("Generate Arcade Room first.");
            var config = AssetDatabase.LoadAssetAtPath<AirHockeyConfiguration>(Tuning);
            if (!config)
            {
                config = ScriptableObject.CreateInstance<AirHockeyConfiguration>();
                AssetDatabase.CreateAsset(config, Tuning);
            }
            if (!AssetDatabase.IsValidFolder(HockeyOutput))
                AssetDatabase.CreateFolder("Assets/Arcade/MiniGames/AirHockey", "Generated");
            new RoomGenerator(HockeyOutput).CreateMatch(config);
            if (!EditorSceneManager.SaveScene(scene, HockeyScene)) throw new IOException(HockeyScene);
            def.available = true;
            def.gameScene = HockeyScene;
            EditorUtility.SetDirty(def);
            var prior = EditorBuildSettings.scenes.Where(s => s.path != HockeyScene).ToList();
            prior.Add(new EditorBuildSettingsScene(HockeyScene, true));
            EditorBuildSettings.scenes = prior.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Arcade: saved " + HockeyScene);
        }

        void CreateMatch(AirHockeyConfiguration c)
        {
            MaterialFor("Night");
            MaterialFor("Enamel");
            MaterialFor("Veil");
            var surface = MaterialFor("Rink");
            surface.SetVector("_Size", new Vector4(c.X, c.Z, c.Mouth, 0));
            EditorUtility.SetDirty(surface);

            var rig = SetupView();
            var camera = rig.GetComponent<Camera>();
            Object.DestroyImmediate(rig);
            camera.name = "Match Camera";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(output + "/Bloom.asset");
            profile.TryGet(out Bloom bloom);
            bloom.intensity.Override(.29f);
            bloom.threshold.Override(1.09f);
            EditorUtility.SetDirty(bloom);
            var system = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            system.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var root = new GameObject("Air Hockey", typeof(ArcadeAudio), typeof(AirHockeyUI), typeof(AirHockeyView));
            var view = root.GetComponent<AirHockeyView>();
            view.lens = camera;
            var game = root.AddComponent<AirHockeyGameController>();
            game.config = c;
            Court(root, view, c);
            Pieces(root, view, c);
            view.SetupCameraInEditor(c);
        }

        void Court(GameObject root, AirHockeyView view, AirHockeyConfiguration c)
        {
            var baseplate = new Sculpt();
            baseplate.Box(-Y * .43f, V(c.width + .83f, .72f, c.length + .85f), Ink, .32f);
            baseplate.Box(-Y * .39f, V(c.width + .85f, .081f, c.length + .87f), Lilac, .04f, 1.8f);
            baseplate.Box(-Y * .16f, V(c.width + .77f, .3f, c.length + .8f), Blue, .134f);
            baseplate.Box(-Y * .06f, V(c.width + .68f, .108f, c.length + .76f), Shell, .05f);
            var surface = new Sculpt();
            surface.Face(V(-c.X, 0, -c.Z), V(-c.X, 0, c.Z), V(c.X, 0, c.Z), V(c.X, 0, -c.Z), Milk);
            Part(root, "Ice", surface, "Rink");
            baseplate.Star(Y * .006f, Z * .63f, X * .63f, Lilac, .12f, 4);
            baseplate.Star(Y * .009f, Z * .36f, X * .36f, Milk, .06f, 4);

            for (int i = -1; i <= 1; i += 2)
            {
                int team = i == 1 ? Pink : Ice;
                int trim = i == 1 ? 0xD72A74 : 0x1762CC;
                float z = i * c.Z;
                // The goal opening and back rail are distinct from the reflecting end walls.
                baseplate.Box(V(0, .01f, z + .14f * i), V(c.goalWidth + .14f, .06f, .34f), Ink, .025f);
                for (int k = -5; k <= 5; k++)
                    baseplate.Box(V(k * c.Mouth / 5.6f, .054f, z + .117f * i), V(.047f, .018f, .207f), trim, 0, .4f);
                var light = new Sculpt { phase = i + 1.25f };
                light.Box(Vector3.zero, V(c.goalWidth, .088f, .094f), team, .039f, 2.1f);
                var gate = Part(root, i == 1 ? "North" : "South", light).transform;
                gate.localPosition = V(0, .12f, z + .27f * i);
                if (i == 1) view.upperGoal = gate;
                else view.lowerGoal = gate;

                for (int j = -1; j <= 1; j += 2)
                {
                    float x = j * c.X;
                    float length = c.X - c.Mouth;
                    baseplate.Box(V(x + j * .18f, .035f, z / 2), V(.36f, .25f, c.Z + .054f), Shell, .074f);
                    baseplate.Box(V(x + j * .057f, .162f, z / 2), V(.069f, .033f, c.Z), team, .016f, 1.49f);
                    baseplate.Box(V(x + j * .315f, .134f, z / 2), V(.037f, .052f, c.Z - .23f), trim, .016f, .8f);
                    baseplate.Box(V(j * (c.Mouth + length / 2), .068f, z + .155f * i), V(length, .224f, .31f), trim, .109f);
                    baseplate.Box(V(j * (c.Mouth + length / 2), .188f, z + .132f * i), V(length - .08f, .041f, .097f), team, .02f, 1.24f);
                    var post = V(j * (c.Mouth + c.postRadius), 0, i * (c.Z + c.postRadius));
                    baseplate.Rod(post, post + Y * .23f, c.postRadius, Ink, 0, 20);
                    baseplate.Rod(post + Y * .23f, post + Y * .246f, c.postRadius * .61f, Gold, 1.14f, 20);
                    var cross = V(j * (c.X - c.corner / 2 + .065f), .12f, i * (c.Z - c.corner / 2 + .065f));
                    baseplate.Box(cross, V(c.corner * 1.52f + .18f, .26f, .22f), trim, .08f, .13f, Q(0, 45 * i * j, 0));
                    baseplate.Box(cross + Y * .14f, V(c.corner * 1.43f, .037f, .073f), team, .017f, 1.4f, Q(0, 45 * i * j, 0));
                    for (int k = 0; k < 12; k++)
                    {
                        baseplate.phase = k * .53f + .1f;
                        baseplate.Box(V(x + j * .203f, .171f, i * (.34f + k * (c.Z - .75f) / 12)), V(.098f, .029f, .186f),
                            k % 4 == 0 ? Gold : team, .014f, .52f, Q(0, 23 * i * j, 0));
                    }
                    baseplate.phase = 0;
                    baseplate.Box(V(x + .173f * j, .159f, 0), V(.33f, .081f, .268f), Lilac, .039f, .25f);
                }
            }
            Part(root, "Cabinet", baseplate);
        }

        void Pieces(GameObject root, AirHockeyView view, AirHockeyConfiguration c)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultOutput + "/AirHockey.prefab");
            Transform Piece(string name, float scale)
            {
                var original = source.transform.Find(name);
                var copy = Object.Instantiate(original, root.transform, false);
                copy.name = name;
                copy.localScale = R(scale);
                var contact = new Sculpt();
                float radius = name == "Puck" ? .128f : .22f;
                contact.Pool(V(.12f * radius, -.006f, -.21f * radius), radius * 1.48f, radius * 1.42f, Ink, 195);
                Part(copy.gameObject, "Shadow", contact, "Veil");
                return copy;
            }

            for (int i = -1; i <= 1; i += 2)
            {
                int team = i == 1 ? Pink : Ice;
                var mallet = Piece(i == 1 ? "Striker Red" : "Striker Blue", c.malletRadius / .22f);
                mallet.localPosition = V(0, .025f, i * c.Z * c.startFraction);
                var glow = new Sculpt { phase = i + 2 };
                glow.Ring(Y * .113f, X * .184f, Z * .184f, .014f, team, 1.44f, 36);
                glow.Ball(Y * .299f, V(.091f, .035f, .091f), team, .46f, 24);
                glow.Ring(Y * .315f, X * .069f, Z * .069f, .006f, Milk, 1.05f);
                glow.Star(Y * .335f, Z * .044f * i, X * .044f * i, Milk, .53f, 4);
                var pulse = Part(mallet.gameObject, "Energy", glow).transform;
                if (i == 1) { view.pink = mallet; view.pinkPulse = pulse; }
                else { view.cyan = mallet; view.cyanPulse = pulse; }
            }
            view.puck = Piece("Puck", c.puckRadius / .128f);
            view.puck.localPosition = V(.74f, .025f, -.79f);
            var disc = new Sculpt();
            disc.Rod(Y * .074f, Y * .085f, .129f, Ink, 0, 36);
            disc.Ring(Y * .087f, X * .092f, Z * .092f, .008f, Gold, .91f, 32);
            disc.Star(Y * .09f, Z * .043f, X * .043f, Gold, .46f, 4);
            Part(view.puck.gameObject, "Crown", disc);
            var spark = new Sculpt();
            spark.Star(Vector3.zero, Z, X, 0xFFDE87, 2.31f, 4);
            view.fleck = Part(root, "Spark", spark);
            view.fleck.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            view.fleck.SetActive(false);
        }
    }
}
