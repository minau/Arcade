using System;
using System.Linq;
using Arcade.Core;
using Arcade.Editor;
using Arcade.Persistence;
using Arcade.Pinball;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Tests
{
    public sealed class PinballRulesTests
    {
        PinballConfiguration config;
        PinballRules rules;
        string key;

        [SetUp]
        public void Setup()
        {
            config = ScriptableObject.CreateInstance<PinballConfiguration>();
            rules = new PinballRules(config);
            key = "test.pinball." + Guid.NewGuid().ToString("N");
        }

        [TearDown]
        public void Close()
        {
            PlayerPrefs.DeleteKey(key);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void StartsWithThreeBallsAndScoresOnlyAfterLaunch()
        {
            Assert.AreEqual(BallState.Ready, rules.State);
            Assert.AreEqual(3, rules.Balls);
            rules.Hit(ContactKind.Bumper, 0);
            Assert.AreEqual(0, rules.Score.Points);
            Assert.IsTrue(rules.Launch());
            Assert.IsFalse(rules.Launch());
            rules.Hit(ContactKind.Bumper, 0);
            Assert.AreEqual(100, rules.Score.Points);
            rules.Hit(ContactKind.Sling, 0);
            Assert.AreEqual(175, rules.Score.Points);
            rules.Hit(ContactKind.Rail, 0);
            Assert.AreEqual(175, rules.Score.Points);
        }

        [TestCase(ContactKind.Target, 250)]
        [TestCase(ContactKind.Lane, 500)]
        [TestCase(ContactKind.Bumper, 100)]
        public void DistinctInsertsCompleteMissionThenMultiplyNextHit(ContactKind kind, int value)
        {
            rules.Launch();
            foreach (int i in new[] { 0, 0, 1, 2 })
            {
                rules.Tick(1.7f);
                rules.Hit(kind, i);
            }
            Assert.AreEqual(1, rules.Score.Missions);
            Assert.AreEqual(value * 4 + config.mission, rules.Score.Points);
            Assert.AreEqual(2, rules.Score.Factor);
            rules.Tick(2);
            rules.Hit(kind, 1);
            Assert.AreEqual(value * 6 + config.mission, rules.Score.Points);
            for (int i = 0; i < 30; i++) rules.Hit(kind, i % 3);
            Assert.AreEqual(config.maxFactor, rules.Score.Factor);
        }

        [Test]
        public void MirroredTargetsShareColorAndComboExpires()
        {
            rules.Launch();
            rules.Hit(ContactKind.Target, 2);
            rules.Hit(ContactKind.Target, 5);
            Assert.AreEqual(1, rules.Score.Count(Mission.Targets));
            Assert.AreEqual(2, rules.Score.Combo);
            rules.Tick(config.comboWindow + .05f);
            Assert.AreEqual(0, rules.Score.Combo);
            Assert.AreEqual(2, rules.Score.BestCombo);
        }

        [Test]
        public void ShieldProtectsOnceAndDrainCannotRepeat()
        {
            rules.Launch();
            rules.Drain(0);
            Assert.IsTrue(rules.Saved);
            Assert.AreEqual(3, rules.Balls);
            Assert.IsFalse(rules.Launch());
            rules.Tick(config.serveDelay);
            Assert.IsTrue(rules.Launch());
            Assert.AreEqual(0, rules.Shield);
            rules.Drain(0);
            rules.Drain(0);
            Assert.AreEqual(2, rules.Balls);
            rules.Tick(2);
            rules.Launch();
            Assert.Greater(rules.Shield, 0);
        }

        [Test]
        public void PauseSuspendsClockAndHitProcessing()
        {
            rules.Launch();
            rules.Tick(.2f);
            rules.Pause();
            float t = rules.Shield;
            rules.Tick(5);
            rules.Hit(ContactKind.Lane, 1);
            rules.Drain(0);
            rules.Resume();
            Assert.AreEqual(t, rules.Shield);
            Assert.AreEqual(.2f, rules.Seconds);
            Assert.AreEqual(0, rules.Score.Points);
            Assert.AreEqual(BallState.Running, rules.State);
        }

        GameResult Complete(int prior)
        {
            for (int i = 0; i < 3; i++)
            {
                rules.Launch();
                rules.Hit(ContactKind.Lane, i);
                rules.Tick(5);
                rules.Drain(prior);
                rules.Tick(2);
            }
            return rules.Result;
        }

        [Test]
        public void FinalResultIsStableAndSavedOnlyOnceAcrossReload()
        {
            Assert.IsNull(rules.Result);
            var result = Complete(100);
            Assert.AreEqual(BallState.Finished, rules.State);
            Assert.AreEqual(0, rules.Balls);
            Assert.AreEqual(3500, result.Score);
            Assert.AreEqual(15, result.Seconds);
            Assert.AreEqual("Pinball", result.GameId);
            Assert.AreEqual(1, result.Missions);
            Assert.IsTrue(result.NewRecord && result.Completed);
            Assert.IsFalse(rules.Launch());
            rules.Drain(0);
            Assert.AreSame(result, rules.Result);
            var s = new PinballStatistics { quietBats = true, reducedEffects = true };
            Assert.IsTrue(s.Record(result, key));
            var loaded = PinballStatistics.Load(key);
            Assert.IsFalse(loaded.Record(result, key));
            Assert.IsTrue(loaded.quietBats && loaded.reducedEffects);
            Assert.AreEqual(3500, LocalData.Load<MachineRecord>(key).bestScore);
            Assert.AreEqual(1, loaded.games);
            Assert.AreEqual(3, loaded.hits);
            rules = new PinballRules(config);
            var replay = Complete(3500);
            Assert.AreNotEqual(result.MatchId, replay.MatchId);
            Assert.IsFalse(replay.NewRecord);
        }

        [Test]
        public void MissingOlderAndInvalidSavesKeepOtherGamesIntact()
        {
            string hockey = PlayerPrefs.GetString(AirHockey.AirHockeyStatistics.Key);
            string basket = PlayerPrefs.GetString(Basketball.BasketballStatistics.Key);
            Assert.AreEqual(0, PinballStatistics.Load(key).games);
            PlayerPrefs.SetString(key, "{\"bestScore\":1770}");
            Assert.AreEqual(1770, PinballStatistics.Load(key).bestScore);
            PlayerPrefs.SetString(key, "not json");
            Assert.AreEqual(0, PinballStatistics.Load(key).bestScore);
            PlayerPrefs.SetString(key, "{\"bestScore\":-1,\"games\":-20}");
            var data = PinballStatistics.Load(key);
            Assert.AreEqual(0, data.games);
            Assert.AreEqual(0, data.bestScore);
            Assert.AreEqual(hockey, PlayerPrefs.GetString(AirHockey.AirHockeyStatistics.Key));
            Assert.AreEqual(basket, PlayerPrefs.GetString(Basketball.BasketballStatistics.Key));
        }

        [Test]
        public void CosmeticsHaveSeparateStableSlotsAndCannotChangeTheSolver()
        {
            var theme = AssetDatabase.LoadAssetAtPath<PinballTheme>(RoomGenerator.GalaxyTheme);
            var variant = Object.Instantiate(theme);
            try
            {
                Assert.AreEqual(theme.parts.Length, theme.parts.Select(p => p.slot).Distinct().Count());
                Assert.IsTrue(theme.parts.All(p => p.mesh && p.material && p.id.StartsWith(theme.id + ".")));
                var map = new PinballLayout();
                var a = new PinballPhysics(config, map);
                var b = new PinballPhysics(config, map);
                a.Launch(.52f);
                b.Launch(.52f);
                string settings = JsonUtility.ToJson(config);
                variant.parts[0].mesh = variant.parts[1].mesh;
                variant.lightColor = Color.red;
                variant.particles = 0;
                for (int i = 0; i < 1000; i++)
                {
                    bool end = a.Step(i % 23 < 8, i % 37 < 8);
                    Assert.AreEqual(end, b.Step(i % 23 < 8, i % 37 < 8));
                    Assert.AreEqual(a.Position, b.Position);
                    if (end) break;
                }
                Assert.AreEqual(settings, JsonUtility.ToJson(config));
                Assert.AreEqual(1, EditorBuildSettings.scenes.Count(s => s.enabled && s.path == RoomGenerator.PinScene));
            }
            finally { Object.DestroyImmediate(variant); }
        }
    }
}
