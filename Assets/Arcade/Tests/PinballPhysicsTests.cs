using System;
using Arcade.Pinball;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Tests
{
    public sealed class PinballPhysicsTests
    {
        PinballConfiguration c;
        PinballLayout map;

        [SetUp]
        public void Setup()
        {
            c = ScriptableObject.CreateInstance<PinballConfiguration>();
            map = new PinballLayout();
        }
        [TearDown] public void Dispose() => Object.DestroyImmediate(c);

        [Test]
        public void MovingBatsStrikeUpwardsAndCapsulesStopFastShots()
        {
            var sim = new PinballPhysics(c, map);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                sim.Prepare();
                sim.SetBall(new Vector2(.76f * sign, 1.75f), Vector2.down * 4, true);
                for (int i = 0; i < 10; i++) sim.Step(sign < 0, sign > 0);
                Assert.Greater(sim.Velocity.y, 6);
                sim.SetBall(new Vector2(2.65f * sign, 4.65f), Vector2.right * sign * 50, true);
                for (int i = 0; i < 4; i++) sim.Step(false, false);
                Assert.Less(sim.Velocity.x * sign, 0);
            }
        }

        [Test]
        public void CaptiveBallReceivesRecoveryImpulse()
        {
            c.gravity = 0;
            var sim = new PinballPhysics(c, map);
            sim.SetBall(new Vector2(0, 4), Vector2.zero, true);
            for (int i = 0; i < 2.4f * c.frequency; i++) sim.Step(false, false);
            Assert.AreEqual(1, sim.Recoveries);
            Assert.Greater(sim.Velocity.magnitude, 3);
            Assert.AreEqual(0, sim.Reserves);
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void OutlaneLeadsBehindTheBatToTheDrain(int side)
        {
            var sim = new PinballPhysics(c, map);
            sim.SetBall(new Vector2(side * 2.82f, 3.18f), Vector2.down * 2, true);
            for (int i = 0; i < c.frequency * 2; i++)
            {
                if (!sim.Step(true, true)) continue;
                Assert.Greater(side * sim.Position.x, PinballLayout.Outlane);
                Assert.Zero(sim.Reserves);
                return;
            }
            Assert.Fail("Side drain blocked");
        }

        [Test]
        public void RaisedBatCanHoldThenReleaseBall()
        {
            var sim = new PinballPhysics(c, map);
            for (int i = 0; i < 20; i++) sim.AtRest(true, false);
            sim.SetBall(new Vector2(-1.69f, 2.02f), Vector2.down, true);
            for (int i = 0; i < c.frequency * 4; i++) Assert.IsFalse(sim.Step(true, false));
            Assert.Less(sim.Velocity.magnitude, .15f);
            Assert.Zero(sim.Recoveries);
            for (int i = 0; i < 70; i++) sim.Step(false, false);
            Assert.Greater(sim.Velocity.magnitude, .4f);
        }

        [Test, Timeout(150000)]
        public void FullGamesWithDifferentPullsAndBatTiming()
        {
            const int games = 360;
            var timer = System.Diagnostics.Stopwatch.StartNew();
            int complete = 0, steps = 0, shots = 0, saves = 0, hits = 0, missions = 0, best = 0;
            int recovered = 0, rescued = 0, invalid = 0, maxScore = 0, minScore = int.MaxValue;
            float seconds = 0;
            double speed = 0;
            float peak = 0;
            int leftExits = 0, rightExits = 0, sideSaves = 0;
            int[] contacts = new int[7];
            for (int seed = 0; seed < games; seed++)
            {
                var sim = new PinballPhysics(c, map);
                var rules = new PinballRules(c);
                var random = new System.Random(seed);
                int total = 0;
                rules.Score.Awarded += award => total += award.points;
                sim.Impact += (kind, id, point, speed) =>
                {
                    contacts[(int)kind]++;
                    rules.Hit(kind, id);
                };
                int a = 0, b = 0;
                for (int frame = 0; frame < 60 * 900 && rules.State != BallState.Finished; frame++)
                {
                    if (rules.State == BallState.Ready)
                    {
                        sim.Prepare();
                        sim.Launch((float)random.NextDouble());
                        rules.Launch();
                        shots++;
                    }
                    var ball = sim.Position;
                    if (seed % 4 != 0 && frame % 4 == 0 && ball.y < 2.16f && sim.Velocity.y < 0)
                    {
                        if (random.NextDouble() > .31)
                        {
                            if (ball.x < 0) a = 7; else b = 7;
                        }
                    }
                    for (int i = 0; i < c.frequency / 60; i++)
                    {
                        rules.Tick(c.Step);
                        if (rules.State != BallState.Running) break;
                        steps++;
                        bool drained = sim.Step(a > 0, b > 0);
                        var p = sim.Position;
                        speed += sim.Velocity.magnitude;
                        peak = Mathf.Max(peak, sim.Velocity.magnitude);
                        if (!(sim.Velocity.magnitude <= c.speedLimit + .001f && p.x >= -3.1f && p.x <= 3.87f && p.y < 11.83f)) { if (invalid < 14) Debug.Log($"Invalid seed {seed}, {p}, {sim.Velocity}"); invalid++; }
                        if (drained)
                        {
                            rules.Drain(0);
                            if (rules.Saved) saves++;
                            if (Mathf.Abs(p.x) > 2.45f)
                            {
                                if (rules.Saved) sideSaves++;
                                else if (p.x < 0) leftExits++;
                                else rightExits++;
                            }
                            break;
                        }
                    }
                    a--; b--;
                }
                if (rules.State == BallState.Finished) complete++;
                else Debug.Log($"Incomplete seed {seed} at {sim.Position} velocity {sim.Velocity}");
                recovered += sim.Recoveries;
                rescued += sim.Reserves;
                Assert.AreEqual(total, rules.Score.Points);
                hits += rules.Score.Hits;
                missions += rules.Score.Missions;
                best = Mathf.Max(best, rules.Score.BestCombo);
                minScore = Mathf.Min(minScore, total);
                maxScore = Mathf.Max(maxScore, total);
                seconds += rules.Seconds;
            }
            Debug.Log($"Arcade: Pinball {complete}/{games}, {shots} launches, {saves} saves, {seconds:F1}s active, {hits} hits, {missions} missions, max combo {best}, scores {minScore}-{maxScore}, {recovered} nudges, {rescued} reserves, {invalid} invalid, {steps} steps in {timer.ElapsedMilliseconds}ms");
            Debug.Log("Arcade: rails,gate,bat,pop,sling,target,lane " + string.Join(",", contacts));
            Debug.Log($"Arcade: speed {speed / steps:F4} peak {peak:F3} left {leftExits} right {rightExits} saved sideways {sideSaves}");
            Assert.AreEqual(games, complete);
            Assert.AreEqual(games * c.balls + saves, shots);
            Assert.AreEqual(0, invalid);
            Assert.AreEqual(0, rescued);
            Assert.Greater(missions, 0);
            Assert.Greater(leftExits, 0);
            Assert.Greater(rightExits, 0);
            Assert.Less(leftExits + rightExits, games * c.balls * .15f);
            Assert.That(speed / steps, Is.InRange(6.3, 7.4));
            for (int i = 2; i < contacts.Length; i++) Assert.Greater(contacts[i], 0);
        }
    }
}
