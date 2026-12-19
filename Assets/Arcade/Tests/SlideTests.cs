using System;
using Arcade.Core;
using NUnit.Framework;
using UnityEngine;

namespace Arcade.Tests
{
    public sealed class SlideTests
    {
        [Test]
        public void ContinuousSteeringInertiaAndRelease()
        {
            var game = new SlideRun(new SlideTuning());
            game.Reset(542);
            game.Step(.5f);
            Assert.That(game.X, Is.InRange(.0001f, .01f));
            for (int i = 0; i < 30; i++) game.Step(.5f);
            float previous = game.X;
            game.Step(0);
            Assert.Greater(game.X, previous);
            for (int i = 0; i < 90; i++) game.Step(0);
            Assert.That(game.Lateral, Is.InRange(-.08f, .08f));
            for (int i = 0; i < 300; i++) game.Step(-1);
            Assert.AreEqual(SlideLoss.Edge, game.Loss);
            var stats = new SlideStats();
            stats.Add(game);
            stats.Add(game);
            Assert.AreEqual(1, stats.games);
            Assert.AreEqual((int)game.Distance, stats.bestDistance);
            game.Reset(543);
            Assert.Zero(game.Score.Points);
            Assert.IsFalse(game.Finished);
        }

        [Test]
        public void ContinuousCourseWithReservedPassagesAndLandings()
        {
            var c = new SlideTuning();
            var a = new SlideCourse(c);
            var b = new SlideCourse(c);
            a.Reset(878);
            b.Reset(878);
            int ramps = 0;
            float minTime = 10;
            for (int i = 0; i < 260; i++)
            {
                var s = a[1];
                var next = a[2];
                Assert.AreEqual(s.Gate, b[1].Gate);
                Assert.AreEqual(s.Style, b[1].Style);
                Assert.AreEqual(s.Sample(s.End).X, next.Sample(next.Start).X, .001f);
                Assert.AreEqual(s.Sample(s.End).Y, next.Sample(next.Start).Y, .001f);
                Assert.AreEqual(s.Sample(s.End).Grade, next.Sample(next.Start).Grade, .001f);
                Assert.AreEqual(s.Sample(s.End).Turn, next.Sample(next.Start).Turn, .001f);
                Assert.Less(Math.Abs(s.Gate) + c.safeRadius, s.Sample(s.Mark).Width);
                for (int j = 0; j < s.Count; j++)
                    Assert.GreaterOrEqual(Math.Abs(s.Gate - s.Blocks[j].Offset) - s.Blocks[j].Radius, c.safeRadius - .001f);
                if (s.Style == Feature.Ramp)
                {
                    ramps++;
                    Assert.Zero(next.Count);
                    Assert.AreEqual(Feature.Landing, next.Style);
                    Assert.Greater(next.End - s.Mark, c.maxSpeed * 1.05f);
                }
                minTime = Math.Min(minTime, s.Length / c.Pace(s.Mark));
                a.Stream(s.Start + 15, c.Pace(s.Start));
                b.Stream(s.Start + 15, c.Pace(s.Start));
            }
            Debug.Log($"SLIDE course {a[1].Start:F0} m, {ramps} ramps, min planned interval {minTime:F3} s");
            Assert.Greater(ramps, 26);
            Assert.GreaterOrEqual(minTime, c.minReaction - .001f);
        }

        [Test]
        public void JumpsAwardsNearMissAndPauseFreeClock()
        {
            var game = new SlideRun(new SlideTuning());
            game.Reset(171);
            while (game.Distance < 78 && !game.Finished) game.Step(Aim(game));
            bool flew = false;
            for (int i = 0; i < 850 && game.Score.Jumps == 0; i++)
            {
                game.Step(Mathf.Clamp(-game.X * .47f, -1, 1));
                flew |= game.Height > 1.7f && game.Airborne;
            }
            Assert.IsTrue(flew);
            Assert.AreEqual(1, game.Score.Jumps);
            Assert.Greater(game.Score.Points, (int)game.Distance * 10);
            game.Score.Award(SlideEvent.Near);
            Assert.GreaterOrEqual(game.Score.Factor, 2);
            game.Score.Award(SlideEvent.Scrape);
            Assert.Zero(game.Score.Chain);
        }

        [TestCase(Hazard.Pine, SlideLoss.Pine)]
        [TestCase(Hazard.Log, SlideLoss.Log)]
        [TestCase(Hazard.Stone, SlideLoss.Stone)]
        [TestCase(Hazard.Fence, SlideLoss.Fence)]
        [TestCase(Hazard.Powder, SlideLoss.None)]
        public void CollisionOnlyInsideTheCore(Hazard kind, SlideLoss expected)
        {
            var game = new SlideRun(new SlideTuning());
            game.Reset(63);
            var section = game.Trail.At(0);
            section.Start = -18;
            section.Count = 1;
            section.Blocks[0] = new Block(kind,0);
            for (int i = 0; i < 130; i++) game.Step(0);
            Assert.AreEqual(expected,game.Loss);
            if (kind == Hazard.Powder) Assert.Less(game.Speed,new SlideTuning().Pace(0));
        }

        [Test]
        public void GrazeAndNearMissAreDifferentFromCollision()
        {
            var game = new SlideRun(new SlideTuning());
            foreach (float margin in new[] { .18f,.7f,1.3f })
            {
                game.Reset(63);
                var s = game.Trail.At(0);
                s.Start = -18;
                s.Count = 1;
                s.BiscuitCount = 0;
                s.Blocks[0] = new Block(Hazard.Pine,.8f+margin);
                for (int i = 0; i < 130; i++) game.Step(0);
                Assert.IsFalse(game.Finished);
                Assert.AreEqual(margin == .7f ? 180 : 0,game.Score.Points-(int)game.Distance*10);
                if (margin < .43f) Assert.Less(game.Speed,new SlideTuning().Pace(0));
            }
        }

        [Test]
        public void IceReleasesAndLongExpertRunKeepsTheSamePool()
        {
            var c = new SlideTuning();
            var game = new SlideRun(c);
            game.Reset(457);
            var first = game.Trail[0];
            bool icy = false, regained = false;
            for (int i = 0; i < 44000; i++)
            {
                var s = game.Trail.At(game.Distance);
                if (s.Mark < game.Distance) s = game.Trail.At(s.End+.02f);
                Dodge(game);
                game.Step(Mathf.Clamp((s.Gate - game.X - game.Lateral * .12f) * .32f,-1,1));
                if (game.Icy)
                {
                    Assert.AreEqual(c.iceGrip,game.Grip);
                    icy = true;
                }
                else if (icy && game.Grip == 1) regained = true;
                if (game.Speed > c.MaxBoostSpeed || game.Finished) Assert.Fail($"Unexpected stop at {game.Distance} {game.Loss}");
            }
            Assert.IsTrue(icy && regained);
            Assert.Greater(game.Distance,10000);
            bool recycled = false;
            for (int i = 0; i < SlideCourse.Pool; i++) recycled |= game.Trail[i] == first;
            Assert.IsTrue(recycled);
            Debug.Log($"SLIDE endurance {game.Distance:F0} m {game.Score.Jumps} jumps {game.Score.Points} points");
        }

        static void Dodge(SlideRun run)
        {
            var next = run.Next;
            if (next.Style == Feature.Branch && next.Mark - run.Distance < run.Speed * .42f) run.Duck();
        }

        static float Aim(SlideRun run)
        {
            Dodge(run);
            var s = run.Trail.At(run.Distance);
            if (s.Mark < run.Distance) s = run.Trail.At(s.End + .01f);
            return Mathf.Clamp((s.Gate - run.X - .12f * run.Lateral) * .32f, -1, 1);
        }

        [TestCase(457)]
        [TestCase(208)]
        public void FirstTenSecondsRequireTurnsAndAGapJump(int seed)
        {
            var game = new SlideRun(new SlideTuning());
            game.Reset(seed);
            var first = game.Trail[1];
            var second = game.Trail[2];
            Assert.Less(first.Gate * second.Gate, 0);
            Assert.AreEqual(Hazard.Powder, first.Blocks[0].Kind);
            Assert.GreaterOrEqual(second.Count, 1);
            Assert.GreaterOrEqual(game.Trail[0].BiscuitCount, 3);
            float powder = 0, pine = 0, takeoff = 0;
            for (int i = 0; i < SlideRun.Hz * 10; i++)
            {
                float detour = -Math.Sign(first.Gate) * 1.12f;
                game.Step(game.Distance < 13.95f ? (detour-game.X-.12f*game.Lateral)*.32f : Aim(game));
                if (powder == 0 && game.Distance >= 31) powder = game.Seconds;
                if (pine == 0 && game.Distance >= 63) pine = game.Seconds;
                if (takeoff == 0 && game.Airborne) takeoff = game.Seconds;
            }
            Debug.Log($"SLIDE opening {seed} first={powder:F2}s second={pine:F2}s jump={takeoff:F2}s " +
                $"distance={game.Distance:F0} biscuits={game.Score.Biscuits} rows={game.Score.FullRows}");
            Assert.That(powder, Is.InRange(1.4f,1.95f));
            Assert.That(pine, Is.InRange(3f,4f));
            Assert.That(takeoff, Is.InRange(4.5f,6f));
            Assert.AreEqual(1,game.Score.Jumps);
            Assert.GreaterOrEqual(game.Score.Biscuits,3);
            Assert.IsFalse(game.Finished);
            game.Reset(seed);
            for (int i = 0; i < SlideRun.Hz * 10; i++) game.Step(0);
            Assert.AreEqual(SlideLoss.Pine, game.Loss);
        }

        [Test]
        public void FullRowPaysOnceThenReplayClearsPickupState()
        {
            var c = new SlideTuning();
            var game = new SlideRun(c);
            game.Reset(91);
            var s = game.Trail[0];
            int collected = 0, paid = 0;
            game.Score.Pickup += (amount,index,complete) =>
            {
                Assert.AreEqual(++collected,index);
                Assert.AreEqual(index == 3,complete);
                paid += amount;
            };
            for (int i = 0; i < s.BiscuitCount; i++)
                s.Biscuits[i] = new Biscuit(s.Biscuits[i].Distance,0);
            game.Score.Award(SlideEvent.Near);
            while (game.Distance < 15) game.Step(0);
            Assert.AreEqual(3,collected);
            Assert.AreEqual(500,paid);
            Assert.AreEqual(1,game.Score.FullRows);
            Assert.AreEqual(1,game.Score.Chain);
            Assert.AreEqual(15*c.pointsPerMeter + c.nearBonus + paid,game.Score.Points);
            game.Reset(91);
            Assert.Zero(game.Score.Biscuits);
            Assert.Zero(game.Score.FullRows);
            Assert.Zero(game.Trail[0].PassedBiscuits);
        }

        [Test]
        public void MissingOneTreatDoesNotBreakSkillComboAndStatsStaySeparate()
        {
            var game = new SlideRun(new SlideTuning());
            game.Reset(91);
            var first = game.Trail[0];
            first.Biscuits[0] = new Biscuit(5,0);
            first.Biscuits[1] = new Biscuit(9.5f,-4);
            first.Biscuits[2] = new Biscuit(14,0);
            game.Score.Award(SlideEvent.Drift);
            while (game.Distance < 15) game.Step(0);
            Assert.AreEqual(2,game.Score.Biscuits);
            Assert.Zero(game.Score.FullRows);
            Assert.AreEqual(1,game.Score.Chain);
            Assert.AreEqual(440,game.Score.Points);
            var stats = JsonUtility.FromJson<SlideStats>("{\"games\":3,\"bestScore\":99999}");
            Assert.Zero(stats.biscuits);
            for (int i = 0; i < 250; i++) game.Step(-1);
            stats.Add(game);
            stats.Add(game);
            Assert.AreEqual(4,stats.games);
            Assert.AreEqual(99999,stats.bestScore);
            Assert.AreEqual(game.Score.Biscuits,stats.biscuits);
        }

        [Test]
        public void BiscuitLinesAreSeededReachableAndClearOfLandingZones()
        {
            var c = new SlideTuning();
            var a = new SlideCourse(c);
            var b = new SlideCourse(c);
            a.Reset(188);
            b.Reset(188);
            for (int i = 0; i < 140; i++)
            {
                var s = a[0];
                Assert.AreEqual(s.BiscuitCount,b[0].BiscuitCount);
                Assert.Zero(s.PassedBiscuits);
                if (s.Style == Feature.Landing) Assert.Zero(s.BiscuitCount);
                for (int k = 0; k < s.BiscuitCount; k++)
                {
                    var item = s.Biscuits[k];
                    Assert.AreEqual(item.Offset,b[0].Biscuits[k].Offset);
                    Assert.AreEqual(item.Distance,b[0].Biscuits[k].Distance);
                    Assert.Greater(item.Distance,k==0 ? s.Start : s.Biscuits[k-1].Distance+3);
                    Assert.Less(item.Distance,s.End);
                    Assert.Less(Math.Abs(item.Offset)+c.pickupRadius,s.Sample(item.Distance).Width);
                    if (s.Style == Feature.Ramp) Assert.Less(item.Distance,s.Mark-SlideCourse.RampLength);
                    if (Math.Abs(s.Mark-item.Distance) > 3) continue;
                    for (int n = 0; n < s.Count; n++)
                        Assert.Greater(Math.Abs(s.Blocks[n].Offset-item.Offset)-s.Blocks[n].Radius,c.pickupRadius);
                }
                float next = s.End+15;
                a.Stream(next,c.Pace(next));
                b.Stream(next,c.Pace(next));
            }
        }

        [Test]
        public void BoostedJumpClearsTheRavineAndAwardsOneLanding()
        {
            var game = new SlideRun(new SlideTuning());
            game.Reset(457);
            bool boosted = false, crossed = false;
            while (!game.Finished && game.Distance < 154)
            {
                if (!boosted && game.Distance > 68)
                {
                    game.Score.Collect(1,false,TreatPower.Turbo);
                    boosted = true;
                }
                game.Step(Aim(game));
                if (!game.Trail.At(game.Distance).IsGap(game.Distance)) continue;
                Assert.IsTrue(game.Airborne);
                Assert.Greater(game.Speed,21);
                crossed = true;
            }
            Assert.IsTrue(crossed);
            Assert.IsFalse(game.Finished);
            Assert.AreEqual(1,game.Score.Jumps);
        }

        [Test]
        public void MissedRampAndLowBranchAreFatal()
        {
            var game = new SlideRun(new SlideTuning());
            game.Reset(457);
            Assert.AreEqual(18,game.Speed);
            while (!game.Finished && game.Distance < 110)
                game.Step(game.Distance < 63 ? Aim(game) : Mathf.Clamp((-2.5f-game.X)*.4f,-1,1));
            Assert.AreEqual(SlideLoss.Ravine,game.Loss);
            Assert.Zero(game.Score.Jumps);
            game.Reset(457);
            float peak = 0;
            while (!game.Finished && game.Distance < 220)
            {
                var s = game.Next;
                game.Step(Mathf.Clamp((s.Gate-game.X-.12f*game.Lateral)*.32f,-1,1));
                peak = Mathf.Max(game.Height,peak);
            }
            Assert.Greater(peak,4);
            Assert.AreEqual(1,game.Score.Jumps);
            Assert.AreEqual(SlideLoss.Branch,game.Loss);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ScarfCatchesAndThreeDodgesAreRequiredBeforeLanding(bool dodge)
        {
            var game = new SlideRun(new SlideTuning());
            game.Reset(457);
            bool hooked = false, landed = false;
            int gates = 0;
            for (int i = 0; i < 50 * SlideRun.Hz && !game.Finished && !landed; i++)
            {
                var next = game.Next;
                game.Step(!dodge && game.Suspended ? -game.X*.37f : Aim(game));
                if (game.Suspended)
                {
                    Assert.IsTrue(game.Airborne);
                    Assert.GreaterOrEqual(game.Height,4);
                    Assert.LessOrEqual(Math.Abs(game.X),SlideCourse.Swing+.001f);
                    if (next.LiftGate > 0 && game.Distance >= next.Mark) gates++;
                    hooked = true;
                }
                if (hooked && !game.Airborne) landed = true;
            }
            Assert.IsTrue(hooked);
            Assert.AreEqual(dodge,landed);
            Assert.AreEqual(dodge ? 3 : 1,gates);
            Assert.AreEqual(dodge ? SlideLoss.None : SlideLoss.Treetop,game.Loss);
            game.Reset(457);
            Assert.IsFalse(game.Suspended || game.Ducking);
        }

        [Test]
        public void PowerBiscuitsAreTemporaryAndRespectScoreBoundaries()
        {
            var c = new SlideTuning();
            var game = new SlideRun(c);
            game.Reset(208);
            game.Trail.At(0).BiscuitCount = 0;
            game.Score.Collect(1,false,TreatPower.Double);
            Assert.AreEqual(200,game.Score.Points);
            game.Score.Collect(2,true,TreatPower.Turbo);
            Assert.AreEqual(800,game.Score.Points);
            game.Duck();
            for (int i = 0; i < SlideRun.Hz; i++) game.Step(0);
            Assert.IsFalse(game.Ducking);
            Assert.Greater(game.Speed,20);
            Assert.AreEqual(800 + (int)game.Distance*20,game.Score.Points);
            Assert.Greater(game.Score.DoubleLeft,4.9f);
            game.Score.Tick(game.Distance,7);
            Assert.Zero(game.Score.DoubleLeft);
            Assert.Zero(game.Score.TurboLeft);
            int before = game.Score.Points;
            game.Score.Award(SlideEvent.Near);
            Assert.AreEqual(before+c.nearBonus,game.Score.Points);
            game.Score.Collect(1,false,TreatPower.Double);
            game.Reset(208);
            Assert.Zero(game.Score.DoubleLeft);
            Assert.Zero(game.Score.Points);
        }

        [Test]
        public void RareBonesHaveBothPowersAndRequireADetour()
        {
            var settings = new SlideTuning();
            var course = new SlideCourse(settings);
            course.Reset(257);
            int turbo = 0, twice = 0, rows = 0, total = 0;
            for (int i = 0; i < 240; i++)
            {
                var s = course[0];
                if (s.BiscuitCount > 0)
                {
                    rows++;
                    total += s.BiscuitCount;
                    var last = s.Biscuits[s.BiscuitCount-1];
                    Assert.Greater(Math.Abs(last.Offset-s.Gate),settings.pickupRadius);
                    if (last.Power == TreatPower.Turbo) turbo++;
                    if (last.Power == TreatPower.Double) twice++;
                }
                course.Stream(s.End+15,settings.Pace(s.End));
            }
            Debug.Log($"SLIDE rewards {rows} rows, {total} biscuits, {turbo} turbo, {twice} double");
            Assert.Greater(turbo,0);
            Assert.Greater(twice,0);
            Assert.Less(turbo+twice,total/8);
            Assert.Less(rows,100);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GroundShotCanBeDuckedOrAvoided(bool duck)
        {
            var game = new SlideRun(new SlideTuning());
            game.Reset(457);
            bool seen = false;
            for (int tick = 0; tick < SlideRun.Hz * 16 && !game.Finished && game.Distance < 240; tick++)
            {
                var next = game.Next;
                if (!next.Shot) { game.Step(Aim(game)); continue; }
                seen |= game.ShotProgress(next) > 0;
                if (duck && next.Mark - game.Distance < game.Speed*.4f) game.Duck();
                game.Step(-game.X*.35f);
            }
            Assert.IsTrue(seen);
            Assert.AreEqual(duck ? SlideLoss.None : SlideLoss.Snowball,game.Loss);
            if (!duck)
            {
                Assert.IsFalse(game.Falling);
                Assert.That(game.Distance,Is.InRange(230f,231f));
            }
        }

        [TestCase(457)]
        [TestCase(208)]
        public void LiftOffersThreeDistinctOpeningsAndAnAirborneShot(int seed)
        {
            var game = new SlideRun(new SlideTuning());
            game.Reset(seed);
            int lanes = 0;
            for (int tick = 0; tick < SlideRun.Hz*40 && !game.Finished; tick++)
            {
                var s = game.Next;
                if (s.LiftGate == 0) { game.Step(Aim(game)); continue; }
                lanes |= 1 << (s.FreeLane+1);
                for (int lane = -1; lane <= 1; lane++)
                    Assert.AreEqual(lane != s.FreeLane, s.HasTree(lane) || s.Shot && lane == 0);
                if (s.Shot)
                {
                    game.Duck();
                    Assert.IsFalse(game.Ducking);
                    game.Step(-game.X*.36f);
                }
                else game.Step(Aim(game));
            }
            Assert.AreEqual(7,lanes);
            Assert.IsTrue(game.Suspended);
            Assert.AreEqual(SlideLoss.Snowball,game.Loss);
        }

        [TestCase(457,1)]
        [TestCase(208,-1)]
        public void OpenLedgeDropsImmediatelyButTheOtherBankIsIntact(int seed, int side)
        {
            var game = new SlideRun(new SlideTuning());
            game.Reset(seed);
            for (int i = 0; i < SlideRun.Hz*20 && !game.Finished; i++)
                game.Step(game.Distance < 248 ? Aim(game) : side);
            Assert.AreEqual(SlideLoss.Cliff,game.Loss);
            Assert.IsTrue(game.Falling);
            Assert.IsFalse(game.Spinning);
            var s = game.Trail.At(game.Distance);
            Assert.IsTrue(s.IsCliff(game.Distance,game.X));
            Assert.IsFalse(s.IsCliff(game.Distance,-game.X));
            Assert.IsFalse(s.IsCliff(s.End,game.X));
            game.Reset(seed);
            Assert.IsFalse(game.Falling);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void EdgeSpinTemporarilyLocksDirectionThenReleases(int side)
        {
            var game = new SlideRun(new SlideTuning());
            game.Reset(457);
            for (int i = 0; i < 215 && !game.Spinning; i++) game.Step(side);
            Assert.IsTrue(game.Spinning);
            Assert.AreEqual(side,game.SpinSide);
            float at = game.X;
            for (int i = 0; i < 42; i++) game.Step(side);
            Assert.IsTrue(game.Spinning);
            Assert.Zero(game.Steer);
            Assert.Less(Math.Abs(game.X),Math.Abs(at));
            for (int i = 0; i < 35; i++) game.Step(-side*.65f);
            Assert.IsFalse(game.Spinning);
            Assert.AreEqual(-side*.65f,game.Steer);
            Assert.IsFalse(game.Finished);
            game.Reset(457);
            Assert.Zero(game.SpinSide);
        }

        [TestCase(5.2f)]
        [TestCase(7.6f)]
        [TestCase(11f)]
        public void ControlSweep(float response)
        {
            var c = new SlideTuning { response = response };
            var game = new SlideRun(c);
            foreach (int delay in new[] { 12, 48, 78 })
            {
                float sum = 0, longest = 0;
                for (int n = 0; n < 4; n++)
                {
                    game.Reset(452 + n);
                    float input = 0;
                    for (int tick = 0; tick < 36000 && !game.Finished; tick++)
                    {
                        if (tick % delay == 0)
                        {
                            var s = game.Trail.At(game.Distance + game.Speed * .14f);
                            if (s.Mark < game.Distance + game.Speed * .14f) s = game.Trail.At(s.End + .01f);
                            Dodge(game);
                            input = Mathf.Clamp((s.Gate - game.X - game.Lateral * .12f) * .32f, -1, 1);
                        }
                        game.Step(input);
                    }
                    sum += game.Seconds;
                    longest = Mathf.Max(longest, game.Distance);
                }
                Debug.Log($"SLIDE response {response} delay {delay} mean {sum / 4:F1}s max {longest:F0}m");
            }
        }
    }
}
