using System.IO;
using Arcade.Mascot;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Editor
{
    public static class MascotPreview
    {
        public static void Batch()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoomGenerator.MascotPrefab);
            var rig = Object.Instantiate(prefab).GetComponent<DachshundRig>();
            var lens = new GameObject("Studio", typeof(Camera)).GetComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(.53f,.84f,.95f);
            lens.fieldOfView = 35;
            Directory.CreateDirectory("Logs/Previews/Moka");
            void Shot(string name, Vector3 pos, DogPose pose, float speed)
            {
                lens.transform.position = pos;
                lens.transform.LookAt(new Vector3(0,.84f,.07f));
                rig.Pose(pose, .67f, speed, .12f, .84f);
                RoomPreview.Capture(lens, "Moka/" + name, 1080, 900, () => { });
            }
            Shot("Face", new Vector3(.26f,1.72f,3.61f), DogPose.Excited, 0);
            Shot("Smile", new Vector3(1.95f,1.58f,3.54f), DogPose.Excited, 0);
            Shot("Side", new Vector3(4.12f,1.64f,.95f), DogPose.Waiting, .25f);
            Shot("Back", new Vector3(-1.73f,2.4f,-3.35f), DogPose.Drive, 1);
            Shot("Jump", new Vector3(-3.31f,1.22f,2.43f), DogPose.Jump, .87f);
            Shot("Snow", new Vector3(1.65f,1.87f,3.71f), DogPose.SnowDive, 0);
        }

        public static void Build()
        {
            RoomGenerator.GenerateMoka();
            Batch();
        }
    }
}
