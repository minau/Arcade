using System;
using Arcade.Basketball;
using Arcade.Editor;
using Arcade.Persistence;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Tests
{
    public sealed class BasketballTests
    {
        BasketballConfiguration c;
        BasketballRules rules;
        BasketballThrow gesture;
        [SetUp]
        public void Setup()
        {
            c = ScriptableObject.CreateInstance<BasketballConfiguration>();
            gesture = new BasketballThrow(c);
            rules = new BasketballRules(c);
        }

        [TearDown]
        public void Close() => Object.DestroyImmediate(c);

        Vector3 Flick(float dx, float dy, float duration, int samples = 1, int width = 390, int height = 844)
        {
            var area = new Rect(0, 0, width, height);
            Vector2 Point(float t) => Rect.PointToNormalized(area, new Vector2((.5f + dx * t) * width, (.12f + dy * t) * height));
            Assert.IsTrue(gesture.Begin(7, Point(0), 2));
            for (int i = 1; i < samples; i++) gesture.Move(7, Point((float)i / samples));
            Assert.IsTrue(gesture.Release(7, Point(1), 2 + duration, Difficulty.Normal, out var velocity));
            return velocity;
        }

        [Test]
        public void SwipeIsNormalizedByScreenAndDeviceTime()
        {
            var v = Flick(-.06f, .34f, .2f, 6);
            Assert.Less(Vector3.Distance(v, Flick(-.06f, .34f, .2f, 24, 1170, 2532)), .0001f);
            Assert.Less(Vector3.Distance(v, Flick(-.06f, .34f, .2f, 12, 750, 1334)), .0001f);
            Assert.Less(v.x, 0);
            Assert.Greater(Flick(.06f, .34f, .2f).x, 0);
        }

        [Test]
        public void PowerAndLoftVaryAndAreBounded()
        {
            var shortShot = Flick(0, .13f, .3f);
            var longShot = Flick(0, .54f, .16f);
            var quick = Flick(0, .34f, .09f);
            var soft = Flick(0, .34f, .4f);
            Assert.Greater(longShot.magnitude, shortShot.magnitude);
            Assert.Greater(quick.z, soft.z);
            Assert.Greater(Mathf.Abs(quick.y / quick.z - soft.y / soft.z), .01f);
            c.speedLimit = 5;
            Assert.LessOrEqual(Flick(.39f, .8f, .001f).magnitude, 5.0001f);
        }

        [Test]
        public void RejectsWrongOriginSecondFingerTapAndDownwardSwipe()
        {
            Assert.IsFalse(gesture.Begin(4, new Vector2(.5f, .7f), 0));
            Assert.IsTrue(gesture.Begin(1, new Vector2(.5f, .22f), 0));
            Assert.IsFalse(gesture.Begin(2, new Vector2(.5f, .18f), 0));
            Assert.IsFalse(gesture.Release(2, Vector2.up, .1, Difficulty.Easy, out _));
            Assert.IsTrue(gesture.Held);
            Assert.IsFalse(gesture.Release(1, new Vector2(.51f, .24f), .13, Difficulty.Normal, out _));
            gesture.Begin(1, new Vector2(.5f, .22f), 1);
            Assert.IsFalse(gesture.Release(1, new Vector2(.5f, .1f), 1.2, Difficulty.Normal, out _));
        }

        [Test]
        public void CrossingNeedsDownwardOrderAndAnOpenCenter()
        {
            var gate = new ScoreDetector();
            Assert.AreEqual(Outcome.Open, gate.Cross(Vector3.down, Vector3.up, .13f));
            Assert.AreEqual(Outcome.Open, gate.Cross(Vector3.up + Vector3.right, Vector3.down + Vector3.right, .13f));
            Assert.AreEqual(Outcome.Open, gate.Cross(Vector3.up, Vector3.down * .02f, .13f));
            Assert.AreEqual(Outcome.Swish, gate.Cross(Vector3.down * .02f, Vector3.down * .1f, .13f));
            Assert.AreEqual(Outcome.Open, gate.Cross(Vector3.up, Vector3.down, .13f));
            var touched = new ScoreDetector { Contact = true };
            Assert.AreEqual(Outcome.Basket, touched.Cross(Vector3.up, Vector3.down, .13f));
        }

        [Test]
        public void RejectsUnlaunchedDuplicateAndPreviousRound()
        {
            Assert.AreEqual(0, rules.Shoot());
            rules.Start(true);
            Assert.IsFalse(rules.Resolve(0, Outcome.Basket));
            var first = rules.Shoot();
            rules.Start(true);
            var second = rules.Shoot();
            Assert.IsFalse(rules.Resolve(first, Outcome.Swish));
            Assert.IsTrue(rules.Resolve(second, Outcome.Basket));
            Assert.IsFalse(rules.Resolve(second, Outcome.Basket));
            Assert.AreEqual(2, rules.Score.points);
        }

        [Test]
        public void ResolvesCombosInThrowOrderAndMissResets()
        {
            rules.Start(true);
            long one = rules.Shoot(), two = rules.Shoot(), three = rules.Shoot();
            rules.Resolve(three, Outcome.Swish);
            rules.Resolve(two, Outcome.Basket);
            Assert.AreEqual(0, rules.Score.points);
            rules.Resolve(one, Outcome.Basket);
            Assert.AreEqual(10, rules.Score.points);
            rules.Resolve(rules.Shoot(), Outcome.Swish);
            rules.Resolve(rules.Shoot(), Outcome.Basket);
            Assert.AreEqual(22, rules.Score.points);
            Assert.AreEqual(3, rules.Factor);
            var miss = rules.Shoot();
            rules.Resolve(rules.Shoot(), Outcome.Swish);
            rules.Resolve(miss, Outcome.Miss);
            Assert.AreEqual(25, rules.Score.points);
            Assert.AreEqual(1, rules.Streak);
            Assert.AreEqual(5, rules.Score.best);
        }

        [Test]
        public void FinalBonusUsesTimeOfBasketNotTimeOfQueueFlush()
        {
            rules.Start(false);
            rules.Tick(c.countdown);
            rules.Tick(49);
            long one = rules.Shoot(), two = rules.Shoot();
            rules.Resolve(two, Outcome.Swish);
            rules.Tick(2);
            rules.Resolve(one, Outcome.Basket);
            Assert.AreEqual(6, rules.Score.points);
        }

        [Test]
        public void PauseAndLastShotAtBuzzer()
        {
            rules.Start(false);
            Assert.AreEqual(RoundState.Countdown, rules.State);
            rules.Pause();
            rules.Tick(55);
            Assert.AreEqual(c.countdown, rules.Countdown);
            rules.Resume();
            rules.Tick(c.countdown);
            rules.Tick(59.8f);
            long id = rules.Shoot();
            rules.Tick(.2f);
            Assert.AreEqual(RoundState.Finishing, rules.State);
            Assert.AreEqual(0, rules.Shoot());
            rules.Pause();
            rules.Tick(10);
            Assert.IsFalse(rules.Resolve(id, Outcome.Swish));
            rules.Resume();
            Assert.IsTrue(rules.Resolve(id, Outcome.Swish));
            rules.Tick(.01f);
            Assert.AreEqual(4, rules.Score.points);
            Assert.AreEqual(RoundState.MatchFinished, rules.State);
            Assert.IsFalse(rules.Resolve(id, Outcome.Basket));
        }

        [Test]
        public void OutstandingShotsExpireExactlyOnce()
        {
            rules.Start(false);
            rules.Tick(c.countdown);
            rules.Tick(59.9f);
            int misses = 0;
            rules.Award += (o, _) => { if (o == Outcome.Miss) misses++; };
            long id = rules.Shoot();
            rules.Tick(.1f);
            rules.Tick(c.resolution);
            rules.Tick(1);
            Assert.AreEqual(1, misses);
            Assert.AreEqual(RoundState.MatchFinished, rules.State);
            Assert.IsFalse(rules.Resolve(id, Outcome.Swish));
        }

        [Test]
        public void LocalStatsAreSeparateAndHockeyIsUntouched()
        {
            string key = "test." + Guid.NewGuid().ToString("N");
            const string hockey = Arcade.AirHockey.AirHockeyStatistics.Key;
            Assert.AreNotEqual(hockey, BasketballStatistics.Key);
            var testHockey = key + ".v1";
            var before = PlayerPrefs.GetString(hockey);
            try
            {
                LocalData.Save(testHockey, new Arcade.AirHockey.AirHockeyStatistics { soloWins = 19, localGames = 4 });
                var stats = new BasketballStatistics();
                var result = new RoundResult { points = 7, shots = 4, baskets = 3, swishes = 1, best = 2 };
                stats.Record(Difficulty.Normal, result, null, key);
                stats.Record(Difficulty.Hard, result, result, key);
                var saved = LocalData.Load<BasketballStatistics>(key);
                Assert.AreEqual(1, saved.version);
                Assert.AreEqual(1, saved.local.games);
                Assert.AreEqual(8, saved.local.shots);
                Assert.AreEqual(1, saved.solo.games);
                Assert.AreEqual(7, saved.solo.normal.best);
                Assert.AreEqual(0, saved.solo.hard.best);
                Assert.AreEqual(7, saved.local.hard.Average);
                Assert.AreEqual(75, saved.local.topAccuracy);
                Assert.AreEqual(before, PlayerPrefs.GetString(hockey));
                Assert.AreEqual(23, Arcade.AirHockey.AirHockeyStatistics.Load(testHockey).Total);
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.DeleteKey(testHockey); }
        }

        [Test]
        public void EndlessHasNoBuzzerAndLocksEachShotUntilResolved()
        {
            rules.Start(false, Challenge.Endless);
            rules.Tick(2 * c.duration);
            for (int i = 0; i < 32; i++)
            {
                long id = rules.Shoot();
                Assert.Greater(id, 0);
                Assert.Zero(rules.Shoot());
                Assert.IsTrue(rules.Resolve(id, i % 2 == 0 ? Outcome.Swish : Outcome.Basket));
                Assert.IsFalse(rules.Resolve(id, Outcome.Miss));
                Assert.AreEqual(i + 1, rules.Score.points);
                Assert.AreEqual(1, rules.Factor);
            }
            Assert.IsTrue(rules.Resolve(rules.Shoot(), Outcome.Miss));
            Assert.AreEqual(RoundState.MatchFinished, rules.State);
            Assert.AreEqual(32, rules.Score.best);
            Assert.Zero(rules.Shoot());
            rules.Start(false, Challenge.Endless);
            rules.Shoot();
            rules.Tick(c.shotLimit + .1f);
            Assert.AreEqual(RoundState.MatchFinished, rules.State);
            Assert.Zero(rules.Score.points);
        }

        [Test]
        public void SpeedTiersAreBoundedWithoutChangingTheGesture()
        {
            Assert.Zero(c.EndlessSpeed(9));
            for (int n = 10; n <= 100; n += 10)
            {
                Assert.AreEqual(Mathf.Min(c.maxSpeed, c.firstSpeed + (n / 10 - 1) * c.speedStep), c.EndlessSpeed(n));
                Assert.AreEqual(c.EndlessSpeed(n), c.EndlessSpeed(n + 9));
            }
            Assert.AreEqual(c.maxSpeed, c.EndlessSpeed(10000));
        }

        [Test]
        public void LegacyRecordsSurviveBothNewModes()
        {
            var key = Guid.NewGuid().ToString();
            try
            {
                PlayerPrefs.SetString(key, "{\"trained\":true,\"solo\":{\"games\":4,\"easy\":{\"best\":150},\"normal\":{\"best\":120},\"hard\":{\"best\":90}}}");
                var data = LocalData.Load<BasketballStatistics>(key);
                Assert.AreEqual(90, data.solo.For(Challenge.TimeTrial).best);
                var streak = new RoundResult { points = 11, baskets = 11, shots = 12 };
                Assert.IsTrue(data.Record(Challenge.Endless, streak, null, key));
                Assert.IsFalse(data.Record(Challenge.TimeTrial, new RoundResult { points = 30 }, null, key));
                var saved = LocalData.Load<BasketballStatistics>(key);
                Assert.AreEqual(150, saved.solo.easy.best);
                Assert.AreEqual(120, saved.solo.normal.best);
                Assert.AreEqual(90, saved.solo.hard.best);
                Assert.AreEqual(11, saved.solo.endless.best);
                Assert.AreEqual(6, saved.solo.games);
                Assert.IsTrue(saved.trained);
            }
            finally { PlayerPrefs.DeleteKey(key); }
        }

        [Test]
        public void GeneratedSceneAndConfigurationShipWithBothPlayableGames()
        {
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(RoomGenerator.BasketballScene));
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<BasketballConfiguration>(RoomGenerator.BasketballSettings));
            var scenes = EditorBuildSettings.scenes;
            Assert.AreEqual(RoomGenerator.ScenePath, scenes[0].path);
            foreach (string path in new[] { RoomGenerator.HockeyScene, RoomGenerator.BasketballScene })
                Assert.AreEqual(1, Array.FindAll(scenes, s => s.enabled && s.path == path).Length);
        }
    }
}
