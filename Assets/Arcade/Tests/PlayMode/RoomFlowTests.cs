using System.Collections;
using System.Linq;
using Arcade.Room;
using Arcade.AirHockey;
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
    public sealed partial class RoomFlowTests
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
                Assert.IsTrue(labels.Any(t => t.text == (machine.definition.available ? Copy.Play : Copy.Soon)));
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

        IEnumerator Press(string caption)
        {
            var label = Object.FindObjectsByType<Text>().Single(t => t.text == caption);
            yield return Click(label.rectTransform.position);
        }

        IEnumerator WaitForScene(string name)
        {
            float until = Time.realtimeSinceStartup + 9;
            while ((SceneManager.GetActiveScene().name != name || Object.FindAnyObjectByType<Arcade.UI.SceneTransition>()) && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>().Length);
            Assert.AreEqual(1, Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length);
        }

        [UnityTest]
        public IEnumerator RoomToSoloPauseRestartAbandonAndBack()
        {
            yield return Click(lens.WorldToScreenPoint(machines.Single(m => m.definition.id == "AirHockey").Target));
            yield return new WaitForSecondsRealtime(.52f);
            yield return Press(Copy.Play);
            yield return WaitForScene("AirHockey");
            var game = Object.FindAnyObjectByType<AirHockeyGameController>();
            game.StatisticsKey = null;
            yield return Press(Copy.Stats);
            Assert.AreEqual(Page.Scores, game.Hud.Current);
            yield return Press(Copy.Back);
            yield return Press(Copy.Solo);
            yield return Press(Copy.Hard);
            Assert.AreEqual(Mode.Hard, game.Mode);
            Assert.AreEqual(MatchState.Countdown, game.Match.State);
            game.Advance(game.config.countdown);
            yield return Click(game.Hud.PauseButton.position);
            Assert.AreEqual(MatchState.Paused, game.Match.State);
            var position = game.Table.Puck;
            game.Advance(1);
            Assert.AreEqual(position, game.Table.Puck);
            yield return Press(Copy.Resume);
            Assert.AreEqual(MatchState.Playing, game.Match.State);
            game.SendMessage("OnApplicationFocus", false);
            yield return null;
            Assert.AreEqual(Page.Pause, game.Hud.Current);
            yield return Press(Copy.Restart);
            Assert.AreEqual(Page.Restart, game.Hud.Current);
            yield return Press(Copy.Restart);
            Assert.AreEqual(MatchState.Countdown, game.Match.State);
            game.PauseMatch();
            yield return null;
            yield return Press(Copy.Leave);
            Assert.AreEqual(Page.Quit, game.Hud.Current);
            yield return Press(Copy.Cancel);
            yield return Press(Copy.Leave);
            yield return Press(Copy.Leave);
            yield return WaitForScene("ArcadeRoom");
            Assert.IsFalse(game);
            Assert.AreEqual(3, Object.FindObjectsByType<ArcadeMachine>().Length);
        }

        [UnityTest]
        public IEnumerator TwoFingersMoveIndependentlyAndRespectTheEdges()
        {
            yield return SceneManager.LoadSceneAsync("AirHockey");
            yield return null;
            var game = Object.FindAnyObjectByType<AirHockeyGameController>();
            game.StatisticsKey = null;
            yield return Press(Copy.Local);
            Assert.AreEqual(Mode.Local, game.Mode);
            game.Advance(game.config.countdown);
            Vector2 Point(float x, float z) => Camera.main.WorldToScreenPoint(new Vector3(x, 0, z));
            Finger(1, Point(0, -3.5f), UnityEngine.InputSystem.TouchPhase.Began);
            Finger(2, Point(0, 3.5f), UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Finger(1, Point(-4, 1), UnityEngine.InputSystem.TouchPhase.Moved);
            Finger(2, Point(4, -1), UnityEngine.InputSystem.TouchPhase.Moved);
            yield return new WaitForSecondsRealtime(.65f);
            var t = game.Table;
            Assert.Less(t.Lower.x, -.4f);
            Assert.Greater(t.Upper.x, .4f);
            Assert.LessOrEqual(t.Lower.y, -game.config.malletRadius + .0001f);
            Assert.GreaterOrEqual(t.Upper.y, game.config.malletRadius - .0001f);
            // Keep both contacts down through a goal, all the way to the new serve.
            game.Table.SetPuck(new Vector2(.51f, game.config.Z - .11f), Vector2.up * 10);
            game.Advance(.03f);
            Assert.AreEqual(MatchState.GoalScored, game.Match.State);
            game.Advance(game.config.goalDelay);
            game.Advance(game.config.serveDelay);
            yield return new WaitForSecondsRealtime(.32f);
            Assert.Less(t.Lower.x, -.4f);
            Assert.Greater(t.Upper.x, .4f);
            Finger(1, Point(-4, 1), UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            var released = t.Lower;
            Finger(2, Point(-2, 3), UnityEngine.InputSystem.TouchPhase.Moved);
            yield return new WaitForSecondsRealtime(.5f);
            Assert.AreEqual(released, t.Lower);
            Assert.Less(t.Upper.x, 0);
            Finger(2, Point(-2, 3), UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MouseStrokeHitsDiscAndReleaseStopsMallet()
        {
            yield return SceneManager.LoadSceneAsync("AirHockey");
            yield return null;
            var game = Object.FindAnyObjectByType<AirHockeyGameController>();
            game.StatisticsKey = null;
            game.Begin(Mode.Local);
            game.Advance(game.config.countdown);
            Vector2 Point(float z) => Camera.main.WorldToScreenPoint(new Vector3(0, 0, z));
            game.Table.SetPuck(Vector2.down * 1.72f, Vector2.zero);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = Point(game.Table.Lower.y), buttons = 1 });
            yield return new WaitForSecondsRealtime(.05f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = Point(-.51f), buttons = 1 });
            yield return new WaitForSecondsRealtime(.21f);
            Assert.Greater(game.Table.Velocity.y, 5);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = Point(-.51f) });
            yield return null;
            var released = game.Table.Lower;
            yield return new WaitForSecondsRealtime(.08f);
            Assert.AreEqual(released, game.Table.Lower);
        }

        [UnityTest]
        public IEnumerator FullMatchesReplayAndCleanup()
        {
            yield return SceneManager.LoadSceneAsync("AirHockey");
            yield return null;
            var game = Object.FindAnyObjectByType<AirHockeyGameController>();
            game.StatisticsKey = null;
            int total = game.Stats.Total;
            int transforms = game.GetComponentsInChildren<Transform>(true).Length;
            game.Begin(Mode.Normal);
            var c = game.config;
            for (int round = 0; round < 6; round++)
            {
                game.Advance(c.countdown);
                int sign = round % 2 == 0 ? 1 : -1;
                for (int point = 0; point < c.winningScore; point++)
                {
                    game.Table.SetPuck(new Vector2(.58f, sign * (c.Z - .13f)), Vector2.up * sign * 12);
                    game.Advance(.03f);
                    Assert.AreEqual(MatchState.GoalScored, game.Match.State);
                    game.Advance(c.goalDelay);
                    if (point < c.winningScore - 1) game.Advance(c.serveDelay);
                }
                Assert.AreEqual(MatchState.MatchFinished, game.Match.State);
                Assert.AreEqual(Page.Result, game.Hud.Current);
                Assert.AreEqual(++total, game.Stats.Total);
                Assert.AreEqual(transforms, game.GetComponentsInChildren<Transform>(true).Length);
                Assert.AreEqual(2, game.GetComponents<AudioSource>().Length);
                yield return null;
                if (round < 5) yield return Press(Copy.Replay);
            }
            yield return Press(Copy.Leave);
            yield return WaitForScene("ArcadeRoom");
            Assert.IsFalse(game);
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
