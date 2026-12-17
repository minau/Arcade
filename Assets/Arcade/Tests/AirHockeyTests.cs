using System;
using Arcade.AirHockey;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Tests
{
    public sealed class AirHockeyTests
    {
        AirHockeyConfiguration c;
        AirHockeyPhysics table;
        AirHockeyRules rules;

        [SetUp]
        public void Setup()
        {
            c = ScriptableObject.CreateInstance<AirHockeyConfiguration>();
            table = new AirHockeyPhysics(c);
            rules = new AirHockeyRules(c);
        }

        [TearDown] public void Cleanup() => Object.DestroyImmediate(c);

        [Test]
        public void CountdownPauseGoalServeAndSevenPoints()
        {
            Assert.AreEqual(MatchState.Loading, rules.State);
            rules.Ready();
            rules.Start();
            rules.Tick(1);
            rules.Pause();
            var left = rules.TimeLeft;
            rules.Tick(10);
            Assert.AreEqual(left, rules.TimeLeft);
            Assert.IsFalse(rules.Goal(Side.Lower));
            rules.Resume();
            rules.Tick(left);
            for (int i = 1; i <= 7; i++)
            {
                Assert.AreEqual(MatchState.Playing, rules.State);
                Assert.IsTrue(rules.Goal(Side.Upper));
                Assert.IsFalse(rules.Goal(Side.Upper));
                Assert.AreEqual(i, rules.Lower);
                Assert.AreEqual(Side.Upper, rules.Server);
                rules.Tick(c.goalDelay);
                if (i < 7)
                {
                    Assert.AreEqual(MatchState.Countdown, rules.State);
                    table.Reset(rules.Server);
                    Assert.Greater(table.Puck.y, 0);
                    Assert.AreEqual(table.Lower, -table.Upper);
                    rules.Tick(c.serveDelay);
                }
            }
            Assert.AreEqual(MatchState.MatchFinished, rules.State);
            Assert.AreEqual(Side.Lower, rules.Winner);
            Assert.IsFalse(rules.Goal(Side.Lower));
        }

        [Test]
        public void HighSpeedBoardAndStrikerContactsAreContinuous()
        {
            c.puckSpeed = 35;
            table.SetPuck(new Vector2(2.6f, 0), Vector2.right * 100);
            Assert.AreEqual(35, table.Velocity.magnitude, .001);
            table.Step(default, default, .04f);
            Assert.Less(table.Velocity.x, 0);
            Assert.Less(table.Puck.x, c.X - c.puckRadius);
            table.SetPuck(table.Upper - Vector2.up, Vector2.up * 35);
            table.Step(default, new Command(Vector2.zero, 10), .042f);
            Assert.Less(table.Velocity.y, 0);
            Assert.Less(table.Puck.y, table.Upper.y);
            Assert.LessOrEqual(table.Velocity.magnitude, 35.001f);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void GoalOnlyInsideMouth(int sign)
        {
            table.SetPuck(new Vector2(.76f, sign * (c.Z - .65f)), Vector2.up * sign * c.puckSpeed);
            Assert.AreEqual((Side)sign, table.Step(default, default, .055f));
            table.SetPuck(new Vector2(1.7f, sign * (c.Z - .65f)), Vector2.up * sign * c.puckSpeed);
            Assert.IsNull(table.Step(default, default, .055f));
            Assert.Less(table.Velocity.y * sign, 0);
        }

        [Test]
        public void MalletCannotCrossCenterOrMoveFasterThanLimit()
        {
            table.SetPuck(Vector2.right * 2, default);
            for (int i = 0; i < 180; i++)
            {
                var old = table.Lower;
                table.Step(new Command(Vector2.one * 100, 100), new Command(-Vector2.one * 100, 100), c.Step);
                Assert.LessOrEqual((table.Lower - old).magnitude, c.malletSpeed * c.Step + .0001f);
                Assert.LessOrEqual(table.Lower.y, -c.malletRadius + .0001f);
                Assert.GreaterOrEqual(table.Upper.y, c.malletRadius - .0001f);
                Assert.LessOrEqual(Mathf.Abs(table.Lower.x), c.X - c.malletRadius + .0001f);
            }
        }

        [Test]
        public void RecoveryWaitsForARealStall()
        {
            table.SetPuck(new Vector2(c.X - .3f, c.Z - .8f), default);
            for (int i = 0; i < (int)(c.stuckSeconds / c.Step) - 1; i++) table.Step(default, default, c.Step);
            Assert.AreEqual(0, table.Recoveries);
            for (int i = 0; i < 10; i++) table.Step(default, default, c.Step);
            Assert.AreEqual(1, table.Recoveries);
            Assert.Less(table.Velocity.x, 0);
            Assert.Less(table.Velocity.y, 0);
        }

        [Test]
        public void ContactsKeepTheSideTheyStartedOn()
        {
            var fingers = new AirHockeyInputController(c, null);
            fingers.Begin(8, table.Lower, true);
            fingers.Begin(12, table.Upper, true);
            fingers.Move(8, new Vector2(-4, 3));
            fingers.Move(12, new Vector2(4, -3));
            table.Step(fingers.Read(table, Side.Lower, c.Step), fingers.Read(table, Side.Upper, c.Step), c.Step);
            Assert.Less(table.Lower.x, 0);
            Assert.Greater(table.Upper.x, 0);
            fingers.Release(8);
            Assert.AreEqual(0, fingers.Read(table, Side.Lower, c.Step).Speed);
            Assert.Greater(fingers.Read(table, Side.Upper, c.Step).Speed, 0);
        }

        [Test]
        public void StatsAreSeparatedAndWrittenOnce()
        {
            string key = "hockey.test." + Guid.NewGuid();
            try
            {
                var stats = new AirHockeyStatistics();
                c.winningScore = 1;
                foreach (var mode in new[] { Mode.Easy, Mode.Normal, Mode.Hard, Mode.Local, Mode.Normal })
                {
                    var game = new AirHockeyRules(c);
                    game.Ready();
                    game.Start();
                    game.Tick(c.countdown);
                    stats.Record(game, mode, key);
                    game.Tick(4);
                    game.Goal(stats.soloWins == 3 ? Side.Lower : Side.Upper);
                    game.Tick(c.goalDelay);
                    stats.Record(game, mode, key);
                    stats.Record(game, mode, key);
                }
                stats = AirHockeyStatistics.Load(key);
                Assert.AreEqual(5, stats.Total);
                Assert.AreEqual(3, stats.soloWins);
                Assert.AreEqual(1, stats.soloLosses);
                Assert.AreEqual(1, stats.localGames);
                Assert.AreEqual(1, stats.localUpper);
                Assert.AreEqual(3, stats.bestStreak);
                Assert.AreEqual(1, stats.hardWins);
                Assert.AreEqual(4, stats.fastest);
                Assert.AreEqual(75, stats.Rate);
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }

        [Test]
        public void CompressionAtCenterDoesNotTrapTheDiscOrTeleportTheStrikers()
        {
            table.SetPuck(Vector2.zero, default);
            var push = new Command(Vector2.zero, c.malletSpeed);
            float maxTravel = c.malletSpeed * c.Step + .0001f;
            float farthest = 0;
            for (int i = 0; i < 600; i++)
            {
                var old = table.Lower;
                var top = table.Upper;
                var goal = table.Step(push, push, c.Step);
                if (goal.HasValue) break;
                Assert.LessOrEqual(Vector2.Distance(table.Lower, old), maxTravel);
                Assert.LessOrEqual(Vector2.Distance(table.Upper, top), maxTravel);
                farthest = Mathf.Max(farthest, table.Puck.magnitude);
            }
            Assert.Greater(farthest, c.puckRadius * 2);
        }

        [Test]
        public void RandomDrivesStayBoundedAgainstMovingStrikersAndCorners()
        {
            var random = new System.Random(614);
            float F() => (float)random.NextDouble() * 2 - 1;
            c.puckSpeed = 34;
            c.malletSpeed = 22;
            var a = default(Command);
            var b = default(Command);
            for (int i = 0; i < 50000; i++)
            {
                if (i % 10 == 0)
                {
                    a = new Command(new Vector2(F() * 5, -Mathf.Abs(F()) * 7), c.malletSpeed);
                    b = new Command(new Vector2(F() * 5, Mathf.Abs(F()) * 7), c.malletSpeed);
                }
                var oldA = table.Lower;
                var oldB = table.Upper;
                var goal = table.Step(a, b, c.Step);
                float cap = c.malletSpeed * c.Step + .0001f;
                if (Vector2.Distance(oldA, table.Lower) > cap || Vector2.Distance(oldB, table.Upper) > cap)
                    Assert.Fail($"Excess displacement at step {i}, {oldA} to {table.Lower}, {oldB} to {table.Upper}");
                if (!(table.Velocity.magnitude <= c.puckSpeed + .001f && Mathf.Abs(table.Puck.x) <= c.X - c.puckRadius + .001f &&
                    Mathf.Abs(table.Puck.y) <= c.Z + .001f)) Assert.Fail("Unbounded disc at step " + i);
                if (goal.HasValue)
                {
                    table.Reset(goal.Value);
                    table.Serve(goal.Value);
                }
            }
        }

        [TestCase(Mode.Easy)]
        [TestCase(Mode.Normal)]
        [TestCase(Mode.Hard)]
        public void SimulateGames(Mode mode)
        {
            Assert.Less(c.easy.speed, c.normal.speed);
            Assert.Less(c.normal.speed, c.hard.speed);
            Assert.Greater(c.easy.reaction, c.hard.reaction);
            int wins = 0, steps = 0, recoveries = 0, goals = 0;
            const int count = 36;
            for (int seed = 1; seed <= count; seed++)
            {
                var a = new AirHockeyAIController(c, Mode.Normal, seed * 71);
                var b = new AirHockeyAIController(c, mode, seed);
                var state = new AirHockeyRules(c);
                state.Ready();
                state.Start();
                int max = (int)(300 / c.Step);
                int start = table.Recoveries;
                table.Reset(state.Server);
                table.Serve(state.Server);
                state.Tick(c.countdown);
                while (!state.Decided && max-- > 0)
                {
                    var lower = table.Lower;
                    var upper = table.Upper;
                    var goal = table.Step(a.Read(table, Side.Lower, c.Step), b.Read(table, Side.Upper, c.Step), c.Step);
                    if (!(table.Velocity.magnitude <= c.puckSpeed + .001f && Mathf.Abs(table.Puck.x) <= c.X - c.puckRadius + .001f
                        && Mathf.Abs(table.Puck.y) <= c.Z + .001f && table.Lower.y <= -c.malletRadius + .001f && table.Upper.y >= c.malletRadius - .001f))
                        Assert.Fail($"Out of bounds {table.Puck} {table.Velocity}");
                    if ((upper - table.Upper).magnitude > c.Level(mode).speed * c.Step + .001f ||
                        (lower - table.Lower).magnitude > c.normal.speed * c.Step + .001f)
                        Assert.Fail($"Mallet over speed: {upper} to {table.Upper}, {lower} to {table.Lower}");
                    steps++;
                    state.Tick(c.Step);
                    if (!goal.HasValue) continue;
                    goals++;
                    Assert.IsTrue(state.Goal(goal.Value));
                    state.Tick(c.goalDelay);
                    state.Tick(c.serveDelay);
                    table.Reset(state.Server);
                    table.Serve(state.Server);
                    a.Reset();
                    b.Reset();
                }
                Assert.IsTrue(state.Decided, $"Stall {mode} #{seed} {state.Lower}-{state.Upper} at {table.Puck}, {table.Velocity}");
                if (state.Winner == Side.Upper) wins++;
                recoveries += table.Recoveries - start;
            }
            Debug.Log($"Arcade: {mode} {wins}/{count} wins vs normal. {steps} steps, {goals} goals, {recoveries} recoveries");
        }
    }
}
