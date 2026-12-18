using System.Collections;
using System.Linq;
using Arcade.Basketball;
using Arcade.Room;
using Arcade.Shared;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace Arcade.Tests
{
    public sealed partial class RoomFlowTests
    {
        static BasketballGameController Isolated(bool trained = true)
        {
            var game = Object.FindAnyObjectByType<BasketballGameController>();
            game.StatisticsKey = null;
            game.Stats.trained = trained;
            game.Stats.solo = new BasketballStatistics.Totals();
            game.Stats.local = new BasketballStatistics.Totals();
            return game;
        }

        static Vector3 CenterThrow(BasketballGameController game)
        {
            var swipe = new BasketballThrow(game.config);
            swipe.Begin(1, new Vector2(.5f, .15f), 0);
            swipe.Release(1, new Vector2(.5f, .49f), .2, game.Level, out var velocity);
            return velocity;
        }

        [UnityTest]
        public IEnumerator BasketballTrainingTouchPauseRestartExit()
        {
            yield return Click(lens.WorldToScreenPoint(machines.Single(m => m.definition.id == "Basketball").Target));
            yield return new WaitForSecondsRealtime(.52f);
            yield return Press(Copy.Play);
            yield return WaitForScene("Basketball");
            var game = Isolated(false);
            yield return Press(Copy.Solo);
            yield return Press(Copy.TimeTrial);
            Assert.AreEqual(RoundState.Practice, game.Match.State);
            var p = Screen.safeArea;
            Vector2 Point(float y) => new(p.center.x, p.yMin + p.height * y);
            Finger(1, Point(.17f), Phase.Began);
            yield return null;
            Finger(1, Point(.35f), Phase.Moved);
            yield return null;
            Finger(1, Point(.49f), Phase.Ended);
            yield return null;
            yield return null;
            Assert.AreEqual(1, game.Match.Score.shots);
            game.Advance(3);
            yield return Press(Copy.Start);
            Assert.IsTrue(game.Stats.trained);
            Assert.AreEqual(0, game.Match.Score.shots);
            Assert.AreEqual(0, game.Court.Active);
            game.Advance(3.2f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = Point(.15f), buttons = 1 });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = Point(.5f) });
            yield return null;
            Assert.AreEqual(1, game.Match.Score.shots);
            game.SendMessage("OnApplicationFocus", false);
            var remaining = game.Match.TimeLeft;
            game.Advance(5);
            Assert.AreEqual(remaining, game.Match.TimeLeft);
            Assert.AreEqual(RoundState.Paused, game.Match.State);
            yield return Press(Copy.Resume);
            game.SendMessage("OnApplicationPause", true);
            yield return Press(Copy.Restart);
            yield return Press(Copy.Restart);
            Assert.AreEqual(0, game.Match.Score.shots);
            Assert.AreEqual(RoundState.Countdown, game.Match.State);
            game.PauseMatch();
            yield return Press(Copy.Leave);
            yield return Press(Copy.Cancel);
            Assert.AreEqual(ScreenPage.Pause, game.Hud.Current);
            yield return Press(Copy.Leave);
            Assert.AreEqual(0, game.Stats.solo.games);
            yield return Press(Copy.Leave);
            yield return WaitForScene("ArcadeRoom");
            Assert.AreEqual(3, Object.FindObjectsByType<ArcadeMachine>().Length);
            Assert.IsEmpty(Object.FindObjectsByType<BasketballBall>(FindObjectsInactive.Include));
        }

        [UnityTest]
        public IEnumerator LocalRoundsShareHoopPhaseAndSaveOnceAfterPlayerTwo()
        {
            yield return SceneManager.LoadSceneAsync("Basketball");
            yield return null;
            var game = Isolated();
            yield return Press(Copy.Local);
            yield return Press(Copy.TimeTrial);
            game.Prepare();
            game.Advance(game.config.countdown + 1.5f);
            var center = game.Court.Center;
            game.Advance(62);
            Assert.AreEqual(ScreenPage.Pass, game.Hud.Current);
            Assert.AreEqual(0, game.Stats.local.games);
            Assert.AreEqual(0, game.Stats.solo.games);
            Assert.IsTrue(game.First.HasValue);
            yield return Press(Copy.Next);
            Assert.AreEqual(RoundState.Countdown, game.Match.State);
            game.Advance(1.5f + game.Match.Countdown);
            Assert.AreEqual(center.x, game.Court.Center.x, .025f);
            game.Advance(63);
            Assert.AreEqual(ScreenPage.Results, game.Hud.Current);
            Assert.IsTrue(Object.FindObjectsByType<Text>().Any(t => t.text == Copy.Equal));
            game.Advance(4);
            Assert.AreEqual(1, game.Stats.local.games);
            Assert.AreEqual(2, game.Stats.local.hard.rounds);
            yield return Press(Copy.Replay);
            Assert.IsFalse(game.First.HasValue);
            Assert.AreEqual(RoundState.Countdown, game.Match.State);
        }

        [UnityTest]
        public IEnumerator EndlessMovesOnlyBetweenThrowsAndRestartsForPlayerTwo()
        {
            yield return SceneManager.LoadSceneAsync("Basketball");
            yield return null;
            var game = Isolated();
            yield return Press(Copy.Local);
            yield return Press(Copy.Endless);
            var shot = CenterThrow(game);
            for (int i = 0; i < 10; i++)
            {
                Assert.IsTrue(game.Launch(shot));
                Assert.IsFalse(game.Launch(shot));
                for (int frame = 0; frame < 180 && game.Match.Score.points == i; frame++)
                {
                    Assert.Zero(game.Court.Center.x);
                    game.Advance(game.config.Step);
                }
                Assert.AreEqual(i + 1, game.Match.Score.points);
                if (i < 9) Assert.IsTrue(game.Court.Ready);
            }
            Assert.IsFalse(game.Court.Ready);
            game.Advance(game.config.transitionTime / 2);
            Assert.That(game.Court.AngularSpeed, Is.InRange(.01f, game.config.firstSpeed - .01f));
            game.Advance(game.config.transitionTime);
            Assert.AreEqual(game.config.firstSpeed, game.Court.AngularSpeed, .0001f);
            Assert.AreNotEqual(0, game.Court.Center.x);
            Assert.AreEqual(shot, CenterThrow(game));
            Assert.IsTrue(game.Launch(Vector3.down));
            game.Advance(4);
            Assert.AreEqual(ScreenPage.Pass, game.Hud.Current);
            Assert.Zero(game.Stats.local.games);
            yield return Press(Copy.Next);
            Assert.Zero(game.Court.Center.x);
            Assert.Zero(game.Match.Score.points);
            Assert.IsTrue(game.Launch(Vector3.down));
            game.Advance(4);
            Assert.AreEqual(ScreenPage.Results, game.Hud.Current);
            Assert.AreEqual(10, game.Stats.local.endless.best);
            Assert.AreEqual(1, game.Stats.local.games);
            Assert.Zero(game.Stats.local.hard.rounds);
            Assert.Zero(game.Stats.solo.games);
            yield return Press(Copy.Replay);
            Assert.IsTrue(game.Court.Ready);
            Assert.IsFalse(game.First.HasValue);
        }

        [UnityTest]
        public IEnumerator BuzzerBeatAndSixReplaysKeepSamePoolAndAudioSources()
        {
            yield return SceneManager.LoadSceneAsync("Basketball");
            yield return null;
            var game = Isolated();
            int children = game.GetComponentsInChildren<Transform>(true).Length;
            var pool = game.Court.Balls;
            for (int i = 0; i < 6; i++)
            {
                game.Begin(Challenge.TimeTrial);
                game.Advance(game.config.duration + game.config.countdown - .25f);
                var velocity = CenterThrow(game);
                velocity.x = game.config.Center(game.Level, game.Match.Elapsed + game.config.flightTime).x / game.config.flightTime;
                Assert.IsTrue(game.Launch(velocity));
                game.Advance(.4f);
                Assert.AreEqual(RoundState.Finishing, game.Match.State);
                Assert.IsFalse(game.Launch(CenterThrow(game)));
                game.Advance(2);
                Assert.AreEqual(4, game.Match.Score.points);
                Assert.AreEqual(ScreenPage.Results, game.Hud.Current);
                Assert.AreEqual(i + 1, game.Stats.solo.games);
                Assert.AreEqual(0, game.Stats.local.games);
                Assert.AreEqual(children, game.GetComponentsInChildren<Transform>(true).Length);
                Assert.AreEqual(2, game.GetComponents<AudioSource>().Length);
                Assert.AreSame(pool, game.Court.Balls);
                yield return null;
            }
        }
    }
}
