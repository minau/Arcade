using System;
using System.IO;
using System.Linq;
using Arcade.Basketball;
using Arcade.Room;
using Arcade.Sound;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static Arcade.Basketball.BasketballConfiguration;
using Object = UnityEngine.Object;

namespace Arcade.Editor
{
    public sealed partial class RoomGenerator
    {
        const string BasketballFolder = "Assets/Arcade/MiniGames/Basketball";
        public const string BasketballOutput = BasketballFolder + "/Generated";
        public const string BasketballScene = BasketballOutput + "/Basketball.unity";
        public const string BasketballSettings = BasketballFolder + "/Settings.asset";

        [MenuItem("Tools/Arcade/Generate Basketball")]
        static void GenerateBasketball()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorUtility.DisplayDialog("Basketball", "Remplacer la scène et les modèles générés du Basketball, activer sa fiche et inscrire la scène au build ? Les réglages de Settings.asset sont conservés.", "Générer", "Annuler")
                && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildBasketball();
        }

        public static void BasketballBatch()
        {
            if (!Application.isBatchMode || !Environment.GetCommandLineArgs().Contains("-replaceBasketball"))
                throw new InvalidOperationException("Explicit replacement requires -replaceBasketball");
            BuildBasketball();
        }

        static void BuildBasketball()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var def = AssetDatabase.LoadAssetAtPath<MachineDefinition>(DefaultOutput + "/Basketball.asset");
            if (!def) throw new InvalidOperationException("Generate Arcade Room first.");
            var config = AssetDatabase.LoadAssetAtPath<BasketballConfiguration>(BasketballSettings);
            if (!config)
            {
                config = ScriptableObject.CreateInstance<BasketballConfiguration>();
                AssetDatabase.CreateAsset(config, BasketballSettings);
            }
            if (!AssetDatabase.IsValidFolder(BasketballOutput)) AssetDatabase.CreateFolder(BasketballFolder, "Generated");
            new RoomGenerator(BasketballOutput).CreateCourt(config);
            if (!EditorSceneManager.SaveScene(scene, BasketballScene)) throw new IOException(BasketballScene);
            def.available = true;
            def.gameScene = BasketballScene;
            EditorUtility.SetDirty(def);
            var prior = EditorBuildSettings.scenes.Where(s => s.path != BasketballScene).ToList();
            prior.Add(new EditorBuildSettingsScene(BasketballScene, true));
            EditorBuildSettings.scenes = prior.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Arcade: saved " + BasketballScene);
        }

        void CreateCourt(BasketballConfiguration c)
        {
            MaterialFor("Night");
            MaterialFor("Enamel");
            MaterialFor("Veil");
            var rig = SetupView();
            var camera = rig.GetComponent<Camera>();
            Object.DestroyImmediate(rig);
            camera.name = "Free throw camera";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(output + "/Bloom.asset");
            profile.TryGet(out Bloom bloom);
            bloom.intensity.Override(.35f);
            bloom.threshold.Override(1.05f);
            EditorUtility.SetDirty(bloom);
            var events = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            var root = new GameObject("Basketball", typeof(ArcadeAudio), typeof(BasketballUI), typeof(BasketballView));
            root.AddComponent<BasketballGameController>().config = c;
            var view = root.GetComponent<BasketballView>();
            view.lens = camera;
            Cabinet(root, view);
            Target(root, view, c);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultOutput + "/Basketball.prefab");
            view.model = Object.Instantiate(prefab.transform.Find("Ball 0").gameObject, root.transform);
            view.model.name = "Leather";
            view.model.SetActive(false);
            var spark = new Sculpt();
            spark.Ball(Vector3.zero, R(1), Milk, 2.2f, 6);
            view.spark = Part(root, "Spark", spark);
            view.spark.SetActive(false);
            var shadow = new Sculpt();
            shadow.Pool(Vector3.zero, 1, 1, Ink, 180);
            view.shadow = Part(root, "Shadow", shadow, "Veil");
            view.shadow.SetActive(false);
            view.Frame(900, 1950, new Rect(0, 0, 900, 1950), 900f / 420, false);
        }

        void Cabinet(GameObject root, BasketballView view)
        {
            var frame = new Sculpt();
            frame.Box(V(0, -.54f, 1.24f), V(2.42f, .57f, 3.99f), Shell, .1f);
            frame.Box(V(0, -.51f, 1.24f), V(2.45f, .065f, 4), Orange, .03f, .9f);
            frame.Box(V(0, 1.24f, 3.23f), V(2.44f, 2.9f, .22f), Ink, .09f);
            frame.Box(V(0, 1.26f, 3.12f), V(2.28f, 2.61f, .052f), 0x321D63, .024f);
            for (int i = -10; i <= 10; i++)
                frame.Box(V(i * .109f, 1.24f, 3.084f), V(.021f, 2.39f, .02f), Shell);
            frame.Box(V(0, 2.46f, 3.055f), V(2.31f, .51f, .19f), Red, .092f, .25f);
            frame.Box(V(0, 2.46f, 2.976f), V(2.19f, .436f, .13f), Gold, .06f, .83f);
            frame.Box(V(0, 2.46f, 2.946f), V(2.145f, .39f, .112f), Ink, .054f);
            for (int i = -1; i <= 1; i += 2)
            {
                frame.Star(V(i * .69f, 2.46f, 2.881f), Y * .134f, X * .134f, Gold, 1.45f);
                for (int j = -1; j <= 1; j++)
                    frame.Box(V(i * .91f, 2.46f + j * .06f, 2.875f), V(.13f - Abs(j) * .045f, .018f, .015f), Orange, 0, 1.5f);
            }
            view.digits = new Mesh[10];
            for (int i = 0; i < 10; i++)
            {
                var digit = new Sculpt();
                digit.Letters(i.ToString(), Vector3.zero, .038f, Gold, 1.5f);
                view.digits[i] = Store("Digit" + i + ".asset", digit.Bake());
            }
            view.display = new MeshFilter[4];
            for (int i = 0; i < view.display.Length; i++)
            {
                var number = new GameObject("LED " + i, typeof(MeshFilter), typeof(MeshRenderer));
                number.transform.SetParent(root.transform, false);
                number.transform.localPosition = V((i - 1.5f) * .254f, 2.46f, 2.875f);
                number.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(output + "/Enamel.mat");
                view.display[i] = number.GetComponent<MeshFilter>();
                view.display[i].sharedMesh = view.digits[0];
            }
            // Lacquered return lane. Its local Y=0 coincides with the ramp collider.
            var lane = new Sculpt { origin = Y * RampOrigin, rotation = Q(-Atan(Slope) * Rad2Deg, 0, 0) };
            lane.Box(V(0, -.12f, 1.22f), V(2.31f, .23f, 4.12f), Ink, .055f);
            int[] tones = { 0x523093, 0x492986, 0x4A2D8C, 0x503095 };
            for (int i = -6; i <= 6; i++)
            {
                lane.Box(V(.174f * i, -.01f, 1.21f), V(.172f, .02f, 4.06f), tones[(i + 6) % 4], .002f, .09f);
                for (int j = 0; j < 3; j++)
                    lane.Box(V(.174f * i, .001f, .11f + j * 1.12f + .35f * (i % 3)), V(.172f, .002f, .006f), Shell);
            }
            var crest = V(0, .006f, 1.28f);
            lane.Ring(crest, X * .386f, Z * .386f, .014f, Lilac, 1, 52);
            lane.Ring(crest, X * .332f, Z * .332f, .006f, Milk, .24f, 48);
            lane.Star(crest, Z * .277f, X * .277f, Gold, .75f);
            lane.Star(crest + Y * .003f, Z * .194f, X * .194f, Plum, .09f);
            lane.Ring(V(0, .005f, 2.8f), X * .85f, -Z * .85f, .013f, Orange, 1, 36, 180);
            for (int i = -1; i <= 1; i += 2)
            {
                float x = i * 1.155f;
                int neon = i < 0 ? Ice : Pink;
                lane.Box(V(x, .031f, 1.22f), V(.124f, .197f, 4.1f), Red, .052f, .3f);
                lane.Box(V(x * .951f, .12f, 1.22f), V(.033f, .037f, 4.02f), Gold, .016f, 1.47f);
                lane.Box(V(i * .974f, .007f, 1.23f), V(.039f, .009f, 4), neon, 0, .92f);
                lane.Box(V(i * .916f, .007f, 1.23f), V(.01f, .009f, 4), Milk, 0, .4f);
                for (int j = 0; j < 6; j++)
                {
                    float z = .15f + j * .268f;
                    lane.phase = j * .47f;
                    lane.Box(V(i * .641f, .009f, z), V(.104f, .012f, .033f), neon, 0, 1.05f, Q(0, i * 32, 0));
                    lane.Box(V(i * .728f, .009f, z), V(.104f, .012f, .033f), neon, 0, 1.05f, Q(0, -i * 32, 0));
                }
                frame.Box(V(x, 1.28f, 3.02f), V(.14f, 2.83f, .24f), Orange, .065f, .42f);
                frame.Box(V(x, 1.36f, 2.889f), V(.042f, 2.58f, .042f), Gold, .02f, 1.69f);
                frame.Tube(.042f, Shell, .2f, V(x, -.1f, -.65f), V(x, .54f, -.65f), V(x, 2.38f, 2.08f), V(x, 2.38f, 3));
                frame.Tube(.018f, neon, 1.85f, V(x * .97f, .54f, -.65f), V(x * .97f, 2.38f, 2.08f), V(x * .97f, 2.38f, 3));
                for (int j = 0; j < 21; j++)
                {
                    float z = -.59f + j * .179f;
                    frame.Rod(V(x, RampOrigin + z * Slope, z), V(x, Min(2.38f, .54f + .674f * (z + .65f)), z),
                        .009f, j % 4 == 0 ? neon : Steel, j % 4 == 0 ? .43f : 0, 5);
                }
                for (int j = 0; j < 14; j++)
                {
                    float y = .044f + j * .17f;
                    frame.Rod(V(x, y, Max(-.65f, (y - .54f) / .674f - .65f)), V(x, y, 3.02f), .008f, Steel, 0, 5);
                }
                for (int j = 0; j < 4; j++)
                    frame.Box(V(i * (.75f + j * .082f), .7f, 3.043f), V(.049f, .31f, .024f), neon, 0, .89f, Q(0, 0, -i * 21));
            }
            frame.Box(V(0, -.17f, -.67f), V(2.44f, .33f, .22f), Red, .09f);
            frame.Box(V(0, .003f, -.65f), V(2.37f, .036f, .16f), Gold, .016f, 1.3f);
            Part(root, "Cabinet", frame);
            Part(root, "Return lane", lane);
        }

        void Target(GameObject root, BasketballView view, BasketballConfiguration c)
        {
            var panel = new Sculpt { origin = Z * .03f };
            panel.Box(V(0, BoardY, BoardZ + .035f), V(BoardWidth, BoardHeight, .07f), Ink, .035f);
            panel.Box(V(0, BoardY, BoardZ + .012f), V(1.206f, .77f, .042f), Pink, .02f, 1.39f);
            panel.Box(V(0, BoardY, BoardZ), V(1.153f, .72f, .03f), 0xF9DFFF, .014f, .36f);
            panel.Box(V(0, BoardY, BoardZ - .011f), V(1.047f, .626f, .018f), 0x482176, .009f, .15f);
            panel.Box(V(0, .211f, BoardZ - .019f), V(.579f, .43f, .014f), Gold, .006f, 1.07f);
            panel.Box(V(0, .211f, BoardZ - .024f), V(.511f, .362f, .012f), Plum, .006f, .24f);
            panel.Box(V(0, -.026f, .34f), V(.186f, .09f, .2f), Red, .027f, .34f);
            for (int i = -1; i <= 1; i += 2)
                panel.Star(V(i * .4f, .252f, BoardZ - .029f), Y * .079f, X * .079f, Milk, .52f);
            view.target = Part(root, "Backboard", panel).transform;
            view.target.position = c.Center(Difficulty.Normal, 0);
            view.rims = new Mesh[3];
            view.nets = new Mesh[3];
            for (int k = 0; k < 3; k++)
            {
                float r = c.Profile((Difficulty)k).hoopRadius;
                var rim = new Sculpt();
                rim.Ring(Vector3.zero, X * r, Z * r, c.rimTube, 0xFF420F, 1.18f, Segments);
                view.rims[k] = Store("Rim" + k + ".asset", rim.Bake());
                var net = new Sculpt();
                for (int i = 0; i < 14; i++)
                {
                    float angle = 2 * PI * i / 14;
                    Vector3 Knot(int depth, int direction)
                    {
                        float a = angle + direction * depth * PI / 14;
                        float size = Lerp(r, c.radius * 1.22f, 1 - Pow(1 - depth / 6f, 2));
                        return V(Cos(a) * size, -.082f * depth, Sin(a) * size);
                    }
                    for (int j = 0; j < 6; j++)
                        for (int s = -1; s <= 1; s += 2)
                            net.Rod(Knot(j, s), Knot(j + 1, s), .0056f, j < 1 ? Gold : Milk, .7f, 5);
                }
                net.Ring(-Y * .492f, X * c.radius * 1.22f, Z * c.radius * 1.22f, .008f, Milk, .83f);
                view.nets[k] = Store("Net" + k + ".asset", net.Bake());
            }
            MeshFilter Child(string name, Mesh mesh)
            {
                var o = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                o.transform.SetParent(view.target, false);
                o.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(output + "/Enamel.mat");
                var f = o.GetComponent<MeshFilter>();
                f.sharedMesh = mesh;
                return f;
            }
            view.rim = Child("Rim", view.rims[1]);
            view.net = Child("Net", view.nets[1]);
            var glow = new Sculpt();
            glow.Ring(Vector3.zero, X, Z, .074f, Gold, 2.4f, Segments);
            view.flash = Part(root, "Flash", glow).transform;
            view.flash.gameObject.SetActive(false);
        }
    }
}
