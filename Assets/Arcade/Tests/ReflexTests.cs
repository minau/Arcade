using Arcade.Core;
using Arcade.Multiplayer;
using Arcade.NeonReflex;
using NUnit.Framework;

namespace Arcade.Tests
{
    public sealed class ReflexTests
    {
        static int Find(ReflexRules game, LightKind kind)
        {
            for (int i = 0; i < ReflexRules.Count; i++)
                if (game[i].kind == kind) return i;
            return -1;
        }

        static void Advance(ReflexRules game, int count)
        {
            for (int i = 0; i < count; i++) game.Step();
        }

        [Test]
        public void CountdownAndThirtySecondsAreSeparateAndFinalScoreIsFrozen()
        {
            var c = new ReflexSettings();
            var game = new ReflexRules(c, ReflexMode.Timed, 31);
            Assert.IsFalse(game.Press(0));
            Advance(game, c.countdown * 120);
            Assert.Zero(game.Ticks);
            Assert.IsTrue(game.Press(Find(game, LightKind.Cyan)));
            Assert.AreEqual(100, game.Score);
            Advance(game, 3599);
            Assert.IsFalse(game.Finished);
            game.Step();
            Assert.IsTrue(game.Finished);
            Assert.IsFalse(game.Press(3));
            game.Step();
            Assert.AreEqual(3600, game.Ticks);
            Assert.AreEqual(100, game.Score);
            Assert.Zero(game.Combo);
        }

        [Test]
        public void GoldIsShorterAndTriplesBasePoints()
        {
            var c = new ReflexSettings { countdown = 0, goldPercent = 100 };
            var game = new ReflexRules(c, ReflexMode.Timed, 31);
            Advance(game, c.interval);
            int gold = Find(game, LightKind.Gold);
            Assert.Less(game[gold].end - game[gold].start, c.lifetime);
            game.Press(gold);
            Assert.AreEqual(300, game.Score);
            game.Press(gold);
            Assert.AreEqual(300, game.Score);
            Assert.Zero(game.Combo);
        }

        [Test]
        public void ComboCapsAtFiveAndMissingAPositiveResetsIt()
        {
            var c = new ReflexSettings { countdown = 0, goldPercent = 0, trapPercent = 0 };
            var game = new ReflexRules(c, ReflexMode.Timed, 42);
            for (int i = 1; i <= 16; i++)
            {
                int target = Find(game, LightKind.Cyan);
                int before = game.Score;
                Assert.IsTrue(game.Press(target));
                Assert.AreEqual(System.Math.Min(5, 1 + i / 3) * 100, game.Score - before);
                while (Find(game, LightKind.Cyan) < 0 && !game.Finished) game.Step();
            }
            Assert.AreEqual(5, game.Multiplier);
            Advance(game, c.lifetime);
            Assert.Zero(game.Combo);
            Assert.AreEqual(16, game.BestCombo);
        }

        [Test]
        public void SurvivalPenalizesEmptyTrapAndMissExactlyOnce()
        {
            var c = new ReflexSettings { countdown = 0, goldPercent = 0, trapPercent = 100 };
            var game = new ReflexRules(c, ReflexMode.Survival, 12);
            Assert.IsFalse(game.Press(9));
            game.Press(Find(game, LightKind.Off));
            Assert.AreEqual(2, game.Lives);
            Advance(game, c.interval);
            game.Press(Find(game, LightKind.Trap));
            Assert.AreEqual(1, game.Lives);
            Advance(game, c.lifetime);
            Assert.IsTrue(game.Finished);
            Assert.Zero(game.Lives);
            Assert.AreEqual(c.lifetime, game.Ticks);
            Assert.IsFalse(game.Press(2));
        }

        [Test]
        public void IgnoringTrapsCostsNothingAndSurvivalHasNoTimeLimit()
        {
            var c = new ReflexSettings { countdown = 0, goldPercent = 0, trapPercent = 100 };
            var game = new ReflexRules(c, ReflexMode.Survival, 99);
            for (int i = 0; i < 31 * 120; i++)
            {
                int cyan = Find(game, LightKind.Cyan);
                if (cyan >= 0) game.Press(cyan);
                game.Step();
            }
            Assert.AreEqual(3, game.Lives);
            Assert.Greater(game.Combo, 10);
            Assert.IsFalse(game.Finished);
        }

        [Test]
        public void SameSeedGivesIdenticalScheduleRegardlessOfPriorHits()
        {
            var c = new ReflexSettings { countdown = 0 };
            var first = new ReflexRules(c, ReflexMode.Timed, -13);
            var second = new ReflexRules(c, ReflexMode.Timed, -13);
            int last = 0, interval = 0, overlap = 0, lifetime = 0;
            while (!first.Finished)
            {
                int active = 0;
                for (int i = 0; i < ReflexRules.Count; i++)
                {
                    Assert.AreEqual(first[i].end, second[i].end);
                    if (second[i].kind == LightKind.Off) continue;
                    active++;
                    if (second[i].start != first.Ticks) continue;
                    Assert.AreEqual(second[i].kind, first[i].kind);
                    interval = first.Ticks - last;
                    last = first.Ticks;
                    lifetime = first[i].end - last;
                    first.Press(i);
                }
                overlap = System.Math.Max(active, overlap);
                first.Step();
                second.Step();
            }
            Assert.GreaterOrEqual(overlap, 3);
            Assert.Less(interval, c.interval);
            Assert.Less(lifetime, c.lifetime);
            Assert.Greater(first.Score, second.Score);
        }

        [Test]
        public void HostRejectsTapBeforeGoBadIndexAndInflatedScore()
        {
            var c = new ReflexSettings();
            ReflexJudge NewJudge() => new(c, ReflexMode.Survival, 47);
            Packet Tap(int tick, int index) => new() { seq = 1, ack = tick, stage = (int)PlayAction.Tap, a = index };
            Assert.IsFalse(NewJudge().Accept(Tap(0, 3)));
            Assert.IsFalse(NewJudge().Accept(Tap(240, -1)));
            var judge = NewJudge();
            Assert.IsTrue(judge.Accept(Tap(240, 1)));
            Assert.IsFalse(judge.Accept(new Packet { seq = 2, ack = 241, stage = (int)PlayAction.End, a = 9999 }));
        }

        [Test]
        public void SurvivalRanksTimeThenPointsAndKeepsSeparateRecords()
        {
            var stats = new DuelRecord();
            stats.Add(0, 300, 128, 127);
            stats.Add(300, 0, 127, 128);
            stats.Add(100, 300, 99, 99);
            stats.Add(100, 100, 99, 99);
            Assert.AreEqual(1, stats.wins);
            Assert.AreEqual(2, stats.losses);
            Assert.AreEqual(1, stats.draws);
            Assert.AreEqual(128, stats.bestTicks);
            Assert.AreNotEqual(ReflexStats.Key(ReflexMode.Survival), ReflexStats.Key(ReflexMode.Timed));
            Assert.AreNotEqual(DuelRecord.Key(Duel.ReflexTime), DuelRecord.Key(Duel.ReflexSurvival));
            var solo = new ReflexStats();
            var game = new ReflexRules(new ReflexSettings { countdown = 0 }, ReflexMode.Survival, 77);
            game.Press(Find(game, LightKind.Cyan));
            solo.Add(game);
            Assert.Zero(solo.rounds);
            Advance(game, 1200);
            solo.Add(game);
            Assert.AreEqual(1, solo.rounds);
            Assert.AreEqual(game.Ticks, solo.bestTicks);
            Assert.AreEqual(100, solo.bestScore);
        }
    }
}
