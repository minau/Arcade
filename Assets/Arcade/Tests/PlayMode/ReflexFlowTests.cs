using System.Collections;
using System.Linq;
using Arcade.Core;
using Arcade.NeonReflex;
using Arcade.Shared;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arcade.Tests
{
    public sealed partial class RoomFlowTests
    {
        [UnityTest]
        public IEnumerator ReflexTouchPauseReplaySurvivalAndReturn()
        {
            yield return Click(lens.WorldToScreenPoint(machines.Single(m => m.definition.id == "NeonReflex").Target));
            yield return new WaitForSecondsRealtime(.55f);
            yield return Press(Copy.Rules);
            yield return Press(Copy.Done);
            yield return Press(Copy.Play);
            yield return WaitForScene("NeonReflex");
            var game = Object.FindAnyObjectByType<ReflexGameController>();
            game.SaveRecords = false;
            yield return Press(Copy.Stats);
            yield return Press(Copy.Back);
            yield return Press(Copy.TimeTrial);
            Assert.IsTrue(game.Match.Timed);
            game.Advance(game.config.rules.countdown);
            int i = Enumerable.Range(0, 9).Single(k => game.Match[k].kind == LightKind.Cyan);
            var point = game.Board.Center(i);
            Finger(1, point, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Assert.AreEqual(100, game.Match.Score);
            Assert.Less(game.Board.buttons[i].transform.localPosition.y, 0);
            Finger(1, point, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            yield return Press(Copy.Pause);
            int tick = game.Match.Ticks;
            game.Advance(1);
            Assert.AreEqual(tick, game.Match.Ticks);
            yield return Press(Copy.Resume);
            game.Advance(31);
            Assert.IsTrue(game.Match.Finished);
            yield return Press(Copy.Replay);
            Assert.Zero(game.Match.Score);
            Assert.IsTrue(game.Active);
            yield return Press(Copy.Pause);
            yield return Press(Copy.ChooseMode);
            yield return Press(Copy.Survival);
            Assert.IsFalse(game.Match.Timed);
            game.Advance(12);
            Assert.IsTrue(game.Match.Finished);
            Assert.Zero(game.Match.Lives);
            yield return Press(Copy.Leave);
            yield return WaitForScene("ArcadeRoom");
        }

        [UnityTest]
        public IEnumerator ReflexPhoneAndTabletKeepAllNineTouchCentersSelectable()
        {
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("NeonReflex");
            var game = Object.FindAnyObjectByType<ReflexGameController>();
            game.SaveRecords = false;
            game.Begin(ReflexMode.Survival);
            foreach (var size in new[] { new Vector2Int(390, 844), new Vector2Int(768, 1024), new Vector2Int(375, 667) })
            {
                var area = new Rect(0, 25, size.x, size.y - 72);
                game.Board.lens.aspect = size.x / (float)size.y;
                game.Resize(size.x, size.y, area);
                for (int i = 0; i < ReflexRules.Count; i++)
                {
                    Vector2 screenPoint = game.Board.Center(i);
                    Assert.AreEqual(i, game.Board.Pick(screenPoint, game.config.touchRadius));
                    var point = game.Board.lens.WorldToViewportPoint(ReflexView.Position(i));
                    Assert.That(point.x, Is.InRange(.1f, .9f));
                    Assert.That(point.y, Is.InRange(.18f, .82f));
                }
            }
        }
    }
}
