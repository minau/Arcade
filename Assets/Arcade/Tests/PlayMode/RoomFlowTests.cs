using System.Collections;
using System.Linq;
using Arcade.Room;
using Arcade.Shared;
using Arcade.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Arcade.Tests
{
    public sealed class RoomFlowTests
    {
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode previousPolicy;
#endif
        InputSettings.BackgroundBehavior previousBackground;
        Mouse mouse;
        Touchscreen screen;
        RoomCamera rig;
        Camera lens;
        ArcadeMachine[] machines;

        [UnitySetUp]
        public IEnumerator Load()
        {
#if UNITY_EDITOR
            previousPolicy=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            previousBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            yield return SceneManager.LoadSceneAsync("ArcadeRoom");
            yield return null;
            mouse = InputSystem.AddDevice<Mouse>();
            screen = InputSystem.AddDevice<Touchscreen>();
            InputSystem.EnableDevice(mouse);
            InputSystem.EnableDevice(screen);
            lens = Camera.main;
            rig = lens.GetComponent<RoomCamera>();
            machines = Object.FindObjectsByType<ArcadeMachine>();
            Assert.AreEqual(3, machines.Length);
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode=previousPolicy;
#endif
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            if (screen != null) InputSystem.RemoveDevice(screen);
            InputSystem.settings.backgroundBehavior = previousBackground;
            yield return null;
        }

        IEnumerator Click(Vector2 point)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator MouseSelectsEveryMachineAndReturnsViaButton()
        {
            foreach (var machine in machines)
            {
                yield return Click(lens.WorldToScreenPoint(machine.Target));
                Assert.IsTrue(machine.highlight.activeSelf, machine.name);
                Assert.AreEqual(1, machines.Count(m => m.highlight.activeSelf));
                Assert.Less(rig.DesiredWidth, rig.MaxWidth);
                var labels = Object.FindObjectsByType<Text>();
                Assert.IsTrue(labels.Any(t => t.text == Copy.Soon));
                Assert.IsTrue(labels.Any(t => t.text == machine.definition.title));
                yield return new WaitForSecondsRealtime(.55f);
                Assert.Less(lens.orthographicSize, rig.MaxWidth / (2 * lens.aspect));
                var back = labels.Single(t => t.text == Copy.Back);
                yield return Click(back.rectTransform.position);
                Assert.IsFalse(machine.highlight.activeSelf);
                Assert.AreEqual(rig.MaxWidth, rig.DesiredWidth);
                yield return new WaitForSecondsRealtime(.65f);
            }
        }

        [UnityTest]
        public IEnumerator SettingsShieldTheRoom()
        {
            var button = Object.FindObjectsByType<Button>().Single(b => !b.GetComponentInChildren<Text>());
            yield return Click(button.transform.position);
            Assert.AreEqual(3, Object.FindObjectsByType<Slider>().Length);
            var app = Object.FindAnyObjectByType<RoomController>();
            app.SelectAt(lens.WorldToScreenPoint(machines[0].Target));
            Assert.IsFalse(machines.Any(m => m.highlight.activeSelf));
            yield return Click(Object.FindObjectsByType<Text>().Single(t => t.text == Copy.Done).rectTransform.position);
            Assert.IsEmpty(Object.FindObjectsByType<Slider>());
        }

        [UnityTest]
        public IEnumerator MouseDragAndScrollDoNotSelectAndCenterRestoresTheView()
        {
            Vector2 start = lens.WorldToScreenPoint(machines[0].Target);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = start, buttons = 1 });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = start + Vector2.right * 54, buttons = 1 });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = start });
            yield return null;
            Assert.AreNotEqual(RoomCamera.Center, rig.Pivot);
            Assert.IsFalse(machines.Any(m => m.highlight.activeSelf));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = start, scroll = Vector2.up * 120 });
            yield return null;
            Assert.Less(rig.DesiredWidth, rig.MaxWidth);
            yield return Click(Object.FindObjectsByType<Text>().Single(t => t.text == Copy.Center).rectTransform.position);
            Assert.AreEqual(RoomCamera.Center, rig.Pivot);
            Assert.AreEqual(rig.MaxWidth, rig.DesiredWidth);
        }

        void Finger(int id, Vector2 p, UnityEngine.InputSystem.TouchPhase phase)
        {
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, position = p, phase = phase });
        }

        [UnityTest]
        public IEnumerator TouchPinchNeverSelectsAndTapDoes()
        {
            var machine = machines.Single(m => m.definition.id == "AirHockey");
            Vector2 start = lens.WorldToScreenPoint(machine.Target);
            Finger(1, start, UnityEngine.InputSystem.TouchPhase.Began);
            Finger(2, start + Vector2.right * 24, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Finger(2, start + Vector2.right * 64, UnityEngine.InputSystem.TouchPhase.Moved);
            yield return null;
            Assert.Less(rig.DesiredWidth, rig.MaxWidth);
            Finger(2, start + Vector2.right * 64, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            Finger(1, start, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            yield return null;
            Assert.IsFalse(machines.Any(m => m.highlight.activeSelf));
            rig.Frame(null, true);
            Finger(3, start, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Finger(3, start, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            Assert.IsTrue(machine.highlight.activeSelf);
        }
    }
}
