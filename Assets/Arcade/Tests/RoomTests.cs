using System;
using System.Collections.Generic;
using Arcade.Controls;
using Arcade.Core;
using Arcade.Persistence;
using Arcade.View;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Tests
{
    public sealed class RoomTests
    {
        [Test]
        public void SelectionRejectsInvalidOrDuplicateIds()
        {
            var nav = new RoomNavigation();
            nav.Register("A");
            Assert.Throws<ArgumentException>(() => nav.Register("A"));
            Assert.Throws<ArgumentException>(() => nav.Register(""));
            Assert.IsFalse(nav.Select("B"));
            Assert.IsTrue(nav.Select("A"));
            Assert.IsFalse(nav.Select("A"));
            Assert.AreEqual("A", nav.Selected);
        }

        [Test]
        public void BackClosesTheTopmostScreen()
        {
            var nav = new RoomNavigation();
            nav.Register("A");
            nav.Register("B");
            nav.Select("A");
            nav.OpenSettings();
            Assert.IsFalse(nav.Select("B"));
            nav.Back();
            Assert.IsFalse(nav.SettingsOpen);
            Assert.AreEqual("A", nav.Selected);
            Assert.IsTrue(nav.Select("B"));
            nav.Back();
            Assert.IsNull(nav.Selected);
        }

        [Test]
        public void TapAllowsJitterButNeverACompletedDrag()
        {
            var g = new Gesture();
            g.Begin(default, 10, false);
            Assert.IsTrue(g.End(new Vector2(6, 4), false));
            g.Begin(default, 10, false);
            Assert.AreNotEqual(Vector2.zero, g.Move(new Vector2(12, 1)));
            Assert.IsFalse(g.End(default, false));
            g.Begin(default, 10, false);
            Assert.IsFalse(g.End(new Vector2(0, 100), false));
        }

        [Test]
        public void MultiTouchOrUiNeverBecomesATap()
        {
            var g = new Gesture();
            g.Begin(default, 6, false);
            g.Cancel();
            Assert.AreEqual(Vector2.zero, g.Move(Vector2.one * 100));
            Assert.IsFalse(g.End(default, false));
            g.Begin(default, 6, true);
            Assert.IsFalse(g.End(default, false));
            g.Begin(default, 6, false);
            Assert.IsFalse(g.End(default, true));
        }

        [TestCase(.462f)]
        [TestCase(.562f)]
        [TestCase(1.778f)]
        public void CameraStaysInsideBoundsAndRecenters(float aspect)
        {
            var go = new GameObject("Test camera", typeof(Camera), typeof(RoomCamera));
            try
            {
                var lens = go.GetComponent<Camera>();
                lens.aspect = aspect;
                var rig = go.GetComponent<RoomCamera>();
                rig.Initialize(lens);
                Assert.IsTrue(lens.orthographic);
                rig.Navigate(Vector2.one * 100000, .00001f);
                Assert.AreEqual(rig.SmallestWidth, rig.DesiredWidth);
                Assert.LessOrEqual(Mathf.Abs(rig.Pivot.x), 4.25f);
                Assert.LessOrEqual(Mathf.Abs(rig.Pivot.z), 5.6f);
                rig.Navigate(Vector2.zero, 1000);
                Assert.AreEqual(rig.MaxWidth, rig.DesiredWidth);
                rig.Frame(null, true);
                Assert.AreEqual(RoomCamera.Center, rig.Pivot);
                Assert.Less(Vector3.Distance(lens.transform.position + lens.transform.forward * RoomCamera.Distance, rig.Pivot), .0001f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void PreferencesSurviveReloadWithoutModifyingRealSettings()
        {
            string key = "test." + Guid.NewGuid();
            try
            {
                new Preferences { master = .21f, music = .78f, effects = 1.2f, haptics = false }.Save(key);
                var prefs = Preferences.Load(key);
                Assert.AreEqual(.21f, prefs.master, .001f);
                Assert.AreEqual(.78f, prefs.music, .001f);
                Assert.AreEqual(1, prefs.effects);
                Assert.IsFalse(prefs.haptics);
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }

        sealed class Game : IMiniGame
        {
            public readonly List<string> Calls = new();
            public event Action ReturnRequested;
            public void Initialize() => Calls.Add("init");
            public void StartGame() => Calls.Add("start");
            public void Pause() => Calls.Add("pause");
            public void Resume() => Calls.Add("resume");
            public void EndGame() => Calls.Add("end");
            public void Cleanup() => Calls.Add("clean");
            public void Leave() => ReturnRequested?.Invoke();
        }

        [Test]
        public void GameLifecycleEndsAndCleansUpOnce()
        {
            var game = new Game();
            using var session = new GameSession(game, () => game.Calls.Add("room"));
            Assert.Throws<InvalidOperationException>(session.Resume);
            session.Start();
            session.Pause();
            session.Resume();
            session.End();
            game.Leave();
            game.Leave();
            Assert.AreEqual(Phase.Closed, session.State);
            CollectionAssert.AreEqual(new[] { "init", "start", "pause", "resume", "end", "clean", "room" }, game.Calls);
        }

        [Test]
        public void ReturningFromPauseEndsBeforeCleaningUp()
        {
            var game = new Game();
            var session = new GameSession(game, () => game.Calls.Add("room"));
            session.Start();
            session.Pause();
            session.ReturnToRoom();
            Assert.Throws<InvalidOperationException>(session.Start);
            CollectionAssert.AreEqual(new[] { "init", "start", "pause", "end", "clean", "room" }, game.Calls);
        }
    }
}
