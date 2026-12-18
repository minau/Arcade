using System.Collections;
using System.Linq;
using Arcade.Pinball;
using Arcade.Shared;
using Arcade.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace Arcade.Tests
{
    public sealed partial class RoomFlowTests
    {
        static PinballGameController Flipper()
        {
            var game = Object.FindAnyObjectByType<PinballGameController>();
            game.StatisticsKey = null;
            return game;
        }

        [UnityTest]
        public IEnumerator PinballSheetRulesTouchAndReturn()
        {
            yield return Click(lens.WorldToScreenPoint(machines.Single(m => m.definition.id == "Pinball").Target));
            yield return new WaitForSecondsRealtime(.52f);
            yield return Press(Copy.Rules);
            var sheet = Object.FindAnyObjectByType<RoomHud>();
            Assert.IsTrue(sheet.ReadingRules);
            yield return Press(Copy.Done);
            Assert.IsFalse(sheet.ReadingRules);
            yield return Press(Copy.Play);
            yield return WaitForScene("Pinball");
            var game = Flipper();
            int before = game.Stats.games;
            Assert.AreEqual(BallState.Ready, game.Match.State);
            var safe = Screen.safeArea;
            Vector2 Point(float x, float y) => new(safe.xMin + x * safe.width, safe.yMin + y * safe.height);
            Finger(1, Point(.8f, .35f), Phase.Began);
            yield return null;
            Finger(1, Point(.8f, .17f), Phase.Moved);
            yield return null;
            Finger(1, Point(.8f, .17f), Phase.Ended);
            yield return null;
            yield return null;
            Assert.AreEqual(BallState.Running, game.Match.State);
            Assert.Greater(game.Table.Velocity.y, game.config.launchMin);
            Finger(2, Point(.21f, .12f), Phase.Began);
            Finger(3, Point(.78f, .14f), Phase.Began);
            yield return new WaitForSecondsRealtime(.17f);
            Assert.Greater(game.Table.Left, .47f);
            Assert.Greater(game.Table.Right, .47f);
            Finger(2, Point(.78f, .14f), Phase.Moved);
            Finger(3, Point(.78f, .14f), Phase.Ended);
            yield return new WaitForSecondsRealtime(.21f);
            Assert.Greater(game.Table.Left, .47f);
            Assert.Less(game.Table.Right, 0);
            Finger(2, Point(.78f, .14f), Phase.Ended);
            yield return null;
            yield return Click(game.Hud.PauseButton.position);
            Assert.AreEqual(BallState.Paused, game.Match.State);
            var held = game.Table.Position;
            game.Advance(.5f, true, true);
            Assert.AreEqual(held, game.Table.Position);
            yield return Press(Copy.Resume);
            Assert.AreEqual(BallState.Running, game.Match.State);
            game.SendMessage("OnApplicationFocus", false);
            yield return Press(Copy.Restart);
            yield return Press(Copy.Restart);
            Assert.AreEqual(BallState.Ready, game.Match.State);
            Assert.AreEqual(3, game.Match.Balls);
            game.SendMessage("OnApplicationPause", true);
            yield return Press(Copy.Leave);
            yield return Press(Copy.Cancel);
            yield return Press(Copy.Leave);
            Assert.AreEqual(before, game.Stats.games);
            yield return Press(Copy.Leave);
            yield return WaitForScene("ArcadeRoom");
            Assert.IsFalse(game);
        }

        [UnityTest]
        public IEnumerator PinballKeyboardLaunchAndIndependentHold()
        {
            yield return SceneManager.LoadSceneAsync("Pinball");
            yield return null;
            var game = Flipper();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.EnableDevice(keyboard);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                yield return new WaitForSecondsRealtime(.14f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftArrow, Key.RightArrow));
                yield return new WaitForSecondsRealtime(.16f);
                Assert.AreEqual(BallState.Running, game.Match.State);
                Assert.Greater(game.Table.Left, 0);
                Assert.Greater(game.Table.Right, 0);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow));
                yield return new WaitForSecondsRealtime(.17f);
                Assert.Less(game.Table.Left, 0);
                Assert.Greater(game.Table.Right, 0);
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        [UnityTest]
        public IEnumerator PinballSceneCyclesReleaseAudioAndMatchAtDifferentFrameRates()
        {
            // Compare at identical input boundaries. Each visit uses a fresh simulation.
            const int samples = 30 * 6;
            var positions = new Vector2[samples];
            var scores = new int[samples];
            var states = new BallState[samples];
            int roomSources = Object.FindObjectsByType<AudioSource>().Length;
            foreach (int fps in new[] { 30, 60, 120 })
            {
                SceneTransition.Load("Pinball");
                yield return WaitForScene("Pinball");
                var game = Flipper();
                var music = game.GetComponents<AudioSource>().Single(source => source.loop).clip;
                var model = game.GetComponentInChildren<MeshFilter>();
                Assert.IsTrue(music && model);
                game.Launch(.73f);
                for (int i = 0; i < samples; i++)
                {
                    for (int frame = 0; frame < fps / 30; frame++)
                        game.Advance(1f / fps, i % 23 < 5, i % 17 < 6);
                    if (fps == 30)
                    {
                        positions[i] = game.Table.Position;
                        scores[i] = game.Match.Score.Points;
                        states[i] = game.Match.State;
                    }
                    else
                    {
                        Assert.AreEqual(positions[i], game.Table.Position);
                        Assert.AreEqual(scores[i], game.Match.Score.Points);
                        Assert.AreEqual(states[i], game.Match.State);
                    }
                    if (game.Match.State != BallState.Running) break;
                }
                game.Leave();
                yield return WaitForScene("ArcadeRoom");
                Assert.IsFalse(game);
                Assert.IsFalse(music);
                Assert.IsFalse(model);
                Assert.AreEqual(roomSources, Object.FindObjectsByType<AudioSource>().Length);
            }
        }

        [UnityTest]
        public IEnumerator PinballSixFreeReplaysPublishOnceAndReuseModels()
        {
            yield return SceneManager.LoadSceneAsync("Pinball");
            yield return null;
            var game = Flipper();
            int models = game.GetComponentsInChildren<Transform>(true).Length;
            int first = game.Stats.games;
            var ids = new System.Collections.Generic.HashSet<System.Guid>();
            int completed = 0;
            game.Completed += result => { completed++; ids.Add(result.MatchId); };
            for (int round = 0; round < 6; round++)
            {
                for (int i = 0; i < 1500 && game.Match.State != BallState.Finished; i++)
                {
                    if (game.Match.State == BallState.Ready) game.Launch(.15f * round);
                    game.Advance(.2f, false, false);
                }
                Assert.AreEqual(PinPage.Summary, game.Hud.Page);
                Assert.Greater(game.Match.Score.Points, 0);
                Assert.AreEqual(first + round + 1, game.Stats.games);
                Assert.AreEqual(round + 1, completed);
                Assert.AreEqual(completed, ids.Count);
                Assert.AreEqual(models, game.GetComponentsInChildren<Transform>(true).Length);
                Assert.AreEqual(2, game.GetComponents<AudioSource>().Length);
                if (round < 5) yield return Press(Copy.Replay);
            }
            yield return Press(Copy.Leave);
            yield return WaitForScene("ArcadeRoom");
            Assert.IsFalse(game);
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>().Length);
        }
    }
}
