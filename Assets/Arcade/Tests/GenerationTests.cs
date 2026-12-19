using System;
using System.Linq;
using Arcade.Editor;
using Arcade.Room;
using Arcade.View;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Arcade.Tests
{
    public sealed class GenerationTests
    {
        [Test]
        public void RebuildPreservesAssetsAndSelectionInAnIsolatedScene()
        {
            string name = "ArcadeTest-" + Guid.NewGuid().ToString("N");
            string folder = "Assets/" + name;
            AssetDatabase.CreateFolder("Assets", name);
            string[] Assets() => AssetDatabase.FindAssets("", new[] { folder }).OrderBy(x => x).ToArray();
            try
            {
                var initial = SceneManager.GetActiveScene();
                if (string.IsNullOrEmpty(initial.path))
                {
                    if (!Application.isBatchMode) Assert.Ignore("Save the untitled scene before running generation tests.");
                    Assert.IsTrue(EditorSceneManager.SaveScene(initial, folder + "/Runner.unity"));
                }
                RoomGenerator.BuildFixture(folder);
                var ids = Assets();
                Assert.Greater(ids.Length, 30);
                RoomGenerator.BuildFixture(folder);
                CollectionAssert.AreEqual(ids, Assets());
                var scene = EditorSceneManager.OpenScene(folder + "/ArcadeRoom.unity", OpenSceneMode.Additive);
                try { Verify(scene); }
                finally { EditorSceneManager.CloseScene(scene, true); }
            }
            finally
            {
                if (SceneManager.GetActiveScene().path == folder + "/Runner.unity")
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.DeleteAsset(folder);
            }
        }

        static void Verify(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            var machines = roots.SelectMany(r => r.GetComponentsInChildren<ArcadeMachine>()).ToArray();
            Assert.AreEqual(5, machines.Length);
            CollectionAssert.AreEquivalent(new[] { "AirHockey", "Basketball", "Pinball", "NeonReflex", "SausageSlide" }, machines.Select(m => m.definition.id));
            var rig = roots.SelectMany(r => r.GetComponentsInChildren<RoomCamera>()).Single();
            var camera = rig.GetComponent<Camera>();
            camera.aspect = 390f / 844;
            rig.Initialize(camera);
            Physics.SyncTransforms();
            foreach (var m in machines)
            {
                Assert.IsTrue(PrefabUtility.IsPartOfPrefabInstance(m));
                Assert.IsTrue(m.definition.available);
                Assert.IsNotEmpty(m.definition.gameScene);
                Assert.IsFalse(m.highlight.activeSelf);
                m.SetSelected(true);
                Assert.IsTrue(m.highlight.activeSelf);
                m.SetSelected(false);
                var position = camera.WorldToViewportPoint(m.Target);
                Assert.That(position.x, Is.InRange(.05f, .95f));
                Assert.That(position.y, Is.InRange(.18f, .82f));
                var ray = camera.ViewportPointToRay(position);
                var nearest = Physics.RaycastAll(ray).Where(h => h.collider.gameObject.scene == scene)
                    .OrderBy(h => h.distance).First();
                Assert.AreSame(m, nearest.collider.GetComponentInParent<ArcadeMachine>());
                rig.Frame(m, true);
                Assert.Less(rig.DesiredWidth, rig.MaxWidth);
                Assert.AreEqual(.5f, camera.WorldToViewportPoint(m.Target).x, .01f);
                rig.Frame(null, true);
            }
            foreach (var filter in roots.SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true)))
            {
                Assert.Greater(filter.sharedMesh.vertexCount, 0);
                Assert.IsNotNull(filter.GetComponent<MeshRenderer>().sharedMaterial);
            }
        }
    }
}
