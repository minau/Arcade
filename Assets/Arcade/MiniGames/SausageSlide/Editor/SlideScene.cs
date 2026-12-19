using System;
using System.IO;
using System.Linq;
using Arcade.Mascot;
using Arcade.Room;
using Arcade.SausageSlide;
using Arcade.Shared;
using Arcade.Sound;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Arcade.Editor
{
    public sealed partial class RoomGenerator
    {
        const string SlidePath = "Assets/Arcade/MiniGames/SausageSlide";
        const string SlideOutput = SlidePath + "/Generated";
        const string SlideTuningPath = SlidePath + "/Settings.asset";
        public const string SlideScene = SlideOutput + "/SausageSlide.unity";

        [MenuItem("Tools/Arcade/Generate Sausage Slide")]
        static void GenerateSlide()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorUtility.DisplayDialog(Copy.Slide,
                "Remplacer la scène et la borne Sausage Slide en conservant la mascotte et les réglages ?",
                "Générer", "Annuler") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildSlide();
        }

        public static void SlideBatch()
        {
            if (!Application.isBatchMode || !Environment.GetCommandLineArgs().Contains("-replaceSlide"))
                throw new InvalidOperationException("Explicit replacement requires -replaceSlide.");
            BuildSlide();
        }

        static void BuildSlide()
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(MascotPrefab)) GenerateMoka();
            var room = EditorSceneManager.OpenScene(ScenePath);
            foreach (var m in Object.FindObjectsByType<ArcadeMachine>())
                if (m.definition.id == "SausageSlide") Object.DestroyImmediate(m.gameObject);
            new RoomGenerator(DefaultOutput).CreateSlideCabinet();
            if (!EditorSceneManager.SaveScene(room)) throw new IOException(ScenePath);
            if (!AssetDatabase.IsValidFolder(SlideOutput)) AssetDatabase.CreateFolder(SlidePath, "Generated");
            var config = AssetDatabase.LoadAssetAtPath<SlideConfiguration>(SlideTuningPath);
            if (!config)
            {
                config = ScriptableObject.CreateInstance<SlideConfiguration>();
                AssetDatabase.CreateAsset(config, SlideTuningPath);
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new RoomGenerator(SlideOutput).BuildDescent(config);
            if (!EditorSceneManager.SaveScene(scene, SlideScene)) throw new IOException(SlideScene);
            var prior = EditorBuildSettings.scenes.Where(s => s.path != SlideScene).ToList();
            prior.Add(new EditorBuildSettingsScene(SlideScene, true));
            EditorBuildSettings.scenes = prior.ToArray();
            AssetDatabase.SaveAssets();
        }

        static DachshundRig PlaceMoka(Transform parent, Vector3 pos, float scale, float yaw)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MascotPrefab);
            var dog = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            dog.transform.localScale = R(scale);
            dog.transform.localPosition = pos;
            dog.transform.localRotation = Q(0,yaw,0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(dog.transform);
            return dog.GetComponent<DachshundRig>();
        }

        void BuildDescent(SlideConfiguration config)
        {
            MaterialFor("Apricot");
            var material = MaterialFor("Toffee");
            var camera = new GameObject("Downhill",typeof(Camera),typeof(AudioListener));
            camera.tag = "MainCamera";
            var lens = camera.GetComponent<Camera>();
            lens.nearClipPlane = .08f;
            lens.farClipPlane = 185;
            lens.allowHDR = false;
            lens.backgroundColor = Sculpt.ColorOf(Melt);
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var sky = new Sculpt();
            sky.Face(V(-1,-1,0),V(-1,1,0),V(1,1,0),V(1,-1,0),Snow);
            Part(camera,"Apricot",sky,"Apricot").transform.localPosition = Z * 120;
            var system = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            system.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var root = new GameObject("Sausage Slide", typeof(ArcadeAudio), typeof(SlideHud), typeof(SnowWorld), typeof(SlideCamera));
            var world = root.GetComponent<SnowWorld>();
            var cookie = new Sculpt();
            cookie.Biscuit();
            world.biscuit = Store("Biscuit.asset",cookie.Bake());
            BuildCrossings(world);
            world.finish = material;
            world.powder = MaterialFor("Powder");
            world.models = new Mesh[11];
            string[] names = { "Spruce", "Granite", "Timber", "Drift", "Fence", "Ramp", "Marker", "Grove", "Peaks", "Balloon", "Shadow" };
            for (int i = 0; i < names.Length; i++) world.models[i] = Store(names[i] + ".asset",SnowProp(i).Bake());
            var rig = root.GetComponent<SlideCamera>();
            rig.lens = lens;
            rig.world = world;
            rig.config = config;
            rig.sled = Part(root,"Comet",Sled(),"Toffee").transform;
            rig.dog = PlaceMoka(rig.sled, Y*.356f, 1, 0);
            lens.transform.position = V(2.48f,1.93f,3.54f);
            lens.transform.LookAt(Y*.88f);
            root.AddComponent<SlideController>();
        }

        void CreateSlideCabinet()
        {
            Machine("SausageSlide",Copy.Slide,Copy.SlideInfo,0xFF914D,988,V(-1.11f,0,3.43f),
                V(2.17f,2.38f,2.28f),V(0,1.49f,0),V(29,-19,0),3.49f,root =>
            {
                var body = new Sculpt();
                body.Box(Y*.193f,V(2.08f,.361f,2.08f),Ink,.14f);
                body.Box(Y*.23f,V(2.1f,.075f,2.1f),Ice,.031f,2.1f);
                body.Box(Y*.66f,V(1.91f,.86f,1.95f),Blue,.14f);
                body.Box(Y*1.03f,V(2.17f,.26f,2.17f),Poppy,.13f);
                body.Box(Y*1.148f,V(2.216f,.212f,2.22f),Snow,.102f,.19f);
                body.Box(V(0,1.93f,.91f),V(2.149f,1.94f,.307f),0x226CA6,.132f);
                body.Box(V(0,2.552f,.71f),V(2.28f,.811f,.228f),Ink,.105f);
                body.Box(V(0,2.97f,.707f),V(2.33f,.105f,.32f),Snow,.046f,.89f);
                body.Letters("SAUSAGE",V(0,2.71f,.575f),.043f,Gold,1.36f);
                body.Letters("SLIDE",V(0,2.348f,.575f),.043f,Ice,1.65f);
                body.Box(V(0,.697f,-.986f),V(1.72f,.474f,.069f),Ink,.033f);
                body.Letters("MOKA",V(0,.697f,-1.03f),.049f,Gold,1.28f);
                for (int s = -1; s <= 1; s += 2)
                {
                    body.Box(V(s*1.045f,1.99f,.729f),V(.059f,1.51f,.133f),Ice,.029f,1.9f);
                    body.Star(V(s*.77f,2.345f,.565f),Y*.119f,X*.119f,Milk,1.3f,4);
                    body.Star(V(s*.707f,.697f,-1.036f),Y*.116f,X*.116f,Ice,2,4);
                    Fir(body,V(s*.809f,1.214f,.449f),.983f,0);
                    for (int j = 0; j < 4; j++)
                        body.Box(V(s*.961f,.65f,.461f-j*.29f),V(.06f,.46f,.079f),Gold,.027f,1.21f,Q(24,0,0));
                }
                Part(root,"Cabin",body);
                var sled = Part(root,"Sled",Sled()).transform;
                sled.localPosition = V(.039f,1.25f,-.137f);
                sled.localScale = R(.75f);
                sled.localRotation = Q(4,133,0);
                PlaceMoka(sled,Y*.356f,1,0);
            });
        }
    }
}
