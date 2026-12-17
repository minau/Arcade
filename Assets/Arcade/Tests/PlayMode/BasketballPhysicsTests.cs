using Arcade.Basketball;
using NUnit.Framework;
using UnityEngine;
using System.Collections;
using UnityEngine.TestTools;

namespace Arcade.Tests
{
    public sealed class BasketballPhysicsTests
    {
        BasketballConfiguration c;
        BasketballPhysics physics;
        BasketballRules match;
        BasketballThrow gesture;

        [SetUp]
        public void Setup()
        {
            c = ScriptableObject.CreateInstance<BasketballConfiguration>();
            match = new BasketballRules(c);
            physics = new BasketballPhysics(c, match);
            gesture = new BasketballThrow(c);
        }

        [TearDown]
        public void Teardown()
        {
            physics.Dispose();
            Object.Destroy(c);
        }

        Vector3 Flick(float dx, float dy, float duration, Difficulty level)
        {
            gesture.Begin(1, new Vector2(.5f, .16f), 0);
            if (!gesture.Release(1, new Vector2(.5f + dx, .16f + dy), duration, level, out var v))
                throw new System.Exception("Gesture rejected");
            return v;
        }

        [Test]
        public void CentralShotSwishesAndReturnsToRack()
        {
            match.Start(true);
            Assert.IsTrue(physics.Launch(Flick(0, .34f, .2f, Difficulty.Normal)));
            var first = physics.Balls[0];
            for (int i = 0; i < c.frequency * 6 && first.Active; i++)
            {
                physics.Step();
                if (i == 45) Assert.That(first.Body.position.y, Is.GreaterThan(1.6f));
            }
            Assert.AreEqual(1, match.Score.swishes);
            Assert.IsFalse(first.HitBoard || first.HitRim);
            Assert.AreEqual(1, physics.Returns);
            Assert.AreEqual(0, physics.Recoveries);
        }

        [Test]
        public void JamIsReleasedAndPauseFreezesMovingHoop()
        {
            physics.Reset(Difficulty.Hard);
            match.Start(false);
            for (int i = 0; i < c.frequency * 4; i++) physics.Step();
            Assert.AreEqual(c.Center(Difficulty.Hard, match.Elapsed).x, physics.Center.x, .002f);
            physics.Launch(Vector3.up * 3);
            var ball = physics.Balls[0].Body;
            match.Pause();
            var center = physics.Center;
            var point = ball.position;
            for (int i = 0; i < 30; i++) physics.Step();
            Assert.AreEqual(center, physics.Center);
            Assert.AreEqual(point, ball.position);
            match.Resume();
            ball.constraints = RigidbodyConstraints.FreezeAll;
            for (int i = 0; i < c.frequency * (c.shotLimit + .15f); i++) physics.Step();
            Assert.AreEqual(1, physics.Recoveries);
            ball.constraints = RigidbodyConstraints.None;
            for (int i = 0; i < c.frequency * 5; i++) physics.Step();
            Assert.AreEqual(1, physics.Returns);
        }

        [Test]
        public void BoardAndRimContactsCanScoreButNeverSwish()
        {
            bool bank = false, rim = false;
            for (int i = 0; i < 42; i++)
            {
                physics.Reset(Difficulty.Normal);
                match.Start(true);
                Assert.IsTrue(physics.Launch(new Vector3(0, 5.94f, 2.2f + i * .045f)));
                var b = physics.Balls[0];
                for (int j = 0; j < 220 && match.Score.baskets == 0; j++) physics.Step();
                if (match.Score.baskets == 0 || !b.HitBoard && !b.HitRim) continue;
                Assert.AreEqual(0, match.Score.swishes);
                bank |= b.HitBoard;
                rim |= b.HitRim;
            }
            Assert.IsTrue(bank, "No bank shot");
            Assert.IsTrue(rim, "No rim shot");
        }

        [Test]
        public void CapacityBlocksNewThrowUntilARealReturn()
        {
            c.activeLimit = 2;
            match.Start(true);
            var shot = Flick(0, .34f, .2f, Difficulty.Normal);
            Assert.IsTrue(physics.Launch(shot));
            Assert.IsFalse(physics.Launch(shot));
            for (int i = 0; i < 40; i++) physics.Step();
            Assert.IsTrue(physics.Launch(shot));
            for (int i = 0; i < 40; i++) physics.Step();
            Assert.IsFalse(physics.Launch(shot));
            for (int i = 0; i < 720 && !physics.Ready; i++) physics.Step();
            Assert.Greater(physics.Returns, 0);
            Assert.IsTrue(physics.Launch(shot));
            Assert.AreEqual(3, match.Score.shots);
        }

        [Test]
        public void FastSphereBouncesBeforeItCanPassThroughBoard()
        {
            match.Start(true);
            Assert.IsTrue(physics.Launch(new Vector3(0, 6.42f, 7.36f)));
            var first = physics.Balls[0];
            float farthest = 0;
            for (int i = 0; i < 60; i++)
            {
                physics.Step();
                farthest = Mathf.Max(farthest, first.Body.position.z);
            }
            Assert.IsTrue(first.HitBoard);
            Assert.Less(farthest, BasketballConfiguration.RimZ + BasketballConfiguration.BoardZ - c.radius + .025f);
            Assert.Less(first.Body.linearVelocity.z, 0);
            physics.Reset(Difficulty.Normal);
            match.Start(true);
            Assert.IsTrue(physics.Launch(new Vector3(0, 5.85f, 8.07f)));
            for (int i = 0; i < 60; i++) physics.Step();
            Assert.IsTrue(first.HitRim);
            Assert.IsFalse(first.HitBoard);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator StressTestWithConcurrentThrows()
        {
            foreach (Difficulty level in System.Enum.GetValues(typeof(Difficulty)))
            {
                var random = new System.Random(218);
                float Sample() => (float)random.NextDouble();
                match.Start(true);
                physics.Reset(level);
                int resolved = 0, rims = 0, boards = 0, walls = 0, ramps = 0, peak = 0, escapes = 0;
                void Count(Outcome outcome, int points) => resolved++;
                void Contact(Surface kind, Vector3 p, float speed)
                {
                    if (kind == Surface.Rim) rims++;
                    if (kind == Surface.Board) boards++;
                    if (kind == Surface.Wall) walls++;
                    if (kind == Surface.Ramp) ramps++;
                }
                match.Award += Count;
                physics.Hit += Contact;
                int next = 0, step = 0;
                const int shots = 1000;
                for (; step < 300000 && (match.Score.shots < shots || physics.Active != 0); step++)
                {
                    if (match.Score.shots < shots && step >= next && physics.Ready)
                    {
                        bool extreme = match.Score.shots % 5 == 0;
                        float dx = (Sample() - .5f) * (extreme ? .68f : .155f);
                        float dy = extreme ? Mathf.Max(.084f + Sample() * .69f, Mathf.Abs(dx) * .52f) : .24f + Sample() * .205f;
                        float duration = extreme ? .04f + Sample() * .56f : .11f + Sample() * .2f;
                        Assert.IsTrue(physics.Launch(Flick(dx, dy, duration, level)));
                        next = step + random.Next(31, 120);
                    }
                    physics.Step();
                    peak = Mathf.Max(peak, physics.Active);
                    foreach (var b in physics.Balls)
                    {
                        if (!b.Active) continue;
                        var p = b.Body.position;
                        if (!(p.y > -.42f && p.y < 3.85f && p.z < 3.14f && p.z > -.83f && Mathf.Abs(p.x) < 1.14f
                            && b.Body.linearVelocity.magnitude <= c.speedLimit + .05f)) escapes++;
                    }
                    if (step % 5000 == 0) yield return null;
                }
                match.Award -= Count;
                physics.Hit -= Contact;
                var score = match.Score;
                Debug.Log($"Arcade: {level} {score.shots} throws, {resolved} resolved, {score.baskets} scored, {score.swishes} swish, {rims} rim, {boards} board, {walls} wall, {ramps} ramp, {physics.Returns} returned, {physics.Recoveries} recoveries, {peak} simultaneous, {escapes} invalid steps");
                Assert.AreEqual(shots, resolved);
                Assert.AreEqual(shots, physics.Returns);
                Assert.AreEqual(0, escapes);
                Assert.Greater(peak, 1);
                Assert.Greater(rims, 0);
                Assert.Greater(boards, 0);
                Assert.Greater(walls, 0);
                Assert.Greater(ramps, 0);
                Assert.Greater(score.baskets, score.swishes);
                Assert.Greater(score.swishes, 0);
            }
        }
    }
}
