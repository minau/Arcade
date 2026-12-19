using System;
using Arcade.AirHockey;
using Arcade.Multiplayer;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Tests
{
    public sealed class MultiplayerTests
    {
        sealed class Pipe : ILanLink
        {
            public event Action<Packet> Received;
            public event Action<string> Lost { add { } remove { } }
            public event Action<string> Connected { add { } remove { } }
            public double Clock { get; set; }
            public ulong Ping => 40;
            public Pipe other;
            public void Send(Packet p) => other.Received?.Invoke(p);
            public void Dispose() => Received = null;
        }
        Pipe server, client;
        LanSession host, guest;

        [SetUp]
        public void Setup()
        {
            server = new Pipe();
            client = new Pipe { other = server };
            server.other = client;
            host = new LanSession(server, true);
            guest = new LanSession(client, false);
            host.Join();
            guest.Join();
        }

        void Start()
        {
            host.Act(Op.Invite);
            guest.Act(Op.Accept);
            host.Act(Op.Ready);
            Assert.AreEqual(LinkState.Loading, host.State);
            guest.Act(Op.Ready);
            Assert.AreEqual(LinkState.Scheduled, guest.State);
            Assert.AreEqual(host.StartsAt, guest.StartsAt);
            server.Clock = client.Clock = host.StartsAt;
            host.Tick();
            guest.Tick();
            Assert.AreEqual(LinkState.Playing, guest.State);
        }

        [TestCase(Duel.Hockey, "AirHockey")]
        [TestCase(Duel.TimeTrial, "Basketball")]
        [TestCase(Duel.Endless, "Basketball")]
        [TestCase(Duel.Pinball, "Pinball")]
        [TestCase(Duel.ReflexTime, "NeonReflex")]
        [TestCase(Duel.ReflexSurvival, "NeonReflex")]
        public void InvitationLocksTheModeAcrossLoadAndRematch(Duel mode, string scene)
        {
            guest.Invite(mode);
            Assert.AreEqual(LinkState.Room, host.State);
            host.Invite(mode);
            host.Invite(Duel.Pinball);
            Assert.AreEqual(mode, guest.Contest);
            Assert.AreEqual(mode, host.Contest);
            guest.Act(Op.Accept);
            Assert.AreEqual(scene, guest.Scene);
            int seed = guest.Seed;
            Assert.AreEqual(host.Seed, seed);
            host.Act(Op.Ready);
            guest.Act(Op.Ready);
            server.Clock = client.Clock = host.StartsAt;
            host.Tick();
            guest.Tick();
            host.Publish(new Packet { op = Op.Result });
            host.Act(Op.Again);
            guest.Act(Op.Again);
            Assert.AreEqual(LinkState.Loading, guest.State);
            Assert.AreEqual(mode, guest.Contest);
            Assert.AreEqual(scene, host.Scene);
            Assert.AreEqual(host.Seed, guest.Seed);
            Assert.AreNotEqual(seed, guest.Seed);
            host.Act(Op.Return);
            Assert.AreEqual(LinkState.Room, guest.State);
        }

        [Test]
        public void UnknownModesAndCrossGameMessagesCannotChangeTheMatch()
        {
            Assert.AreEqual(LanText.Version, LanSession.CheckJoin("5|Sam", false, out _));
            server.Send(new Packet { op = Op.Invite, round = 1, stage = 77 });
            Assert.AreEqual(LinkState.Room, guest.State);
            host.Invite(Duel.Endless);
            server.Send(new Packet { op = Op.Load, round = 1, stage = (int)Duel.Pinball });
            Assert.AreEqual(LinkState.Offered, guest.State);
            guest.Act(Op.Accept);
            host.Act(Op.Ready);
            guest.Act(Op.Ready);
            server.Clock = client.Clock = host.StartsAt;
            host.Tick();
            guest.Tick();
            int received = 0;
            host.Game += _ => received++;
            guest.Game += _ => received++;
            client.Send(new Packet { op = Op.Input, round = 1 });
            server.Send(new Packet { op = Op.Snapshot, round = 1 });
            client.Send(new Packet { op = Op.Progress, round = 1 });
            client.Send(new Packet { op = Op.PlayEvent, round = 0 });
            guest.Publish(new Packet { op = Op.Result });
            Assert.Zero(received);
            Assert.AreEqual(LinkState.Playing, host.State);
        }

        [Test]
        public void HostRecomputesEndlessScoreAndWaitsForBothPlayers()
        {
            var c = ScriptableObject.CreateInstance<Basketball.BasketballConfiguration>();
            try
            {
                host.Invite(Duel.Endless);
                guest.Act(Op.Accept);
                using var owner = new ScoreDuel(host, new Basketball.BasketballJudge(c, Basketball.Challenge.Endless));
                using var visitor = new ScoreDuel(guest, null);
                host.Act(Op.Ready);
                guest.Act(Op.Ready);
                server.Clock = client.Clock = host.StartsAt;
                host.Tick();
                guest.Tick();
                owner.UpdateLocal(2, 0, true);
                owner.Pump();
                Assert.AreEqual(2, visitor.Other);
                Assert.IsTrue(visitor.OtherDone);
                Assert.AreEqual(LinkState.Playing, host.State);
                visitor.Send(PlayAction.Launch);
                for (int i = 0; i < 75; i++) visitor.Step();
                visitor.Send(PlayAction.Resolve, 1, (int)Basketball.Outcome.Swish);
                owner.Pump();
                Assert.AreEqual(1, owner.Other);
                guest.Act(Op.Pause);
                Assert.IsFalse(visitor.Active);
                host.Act(Op.Resume);
                visitor.Send(PlayAction.Launch);
                visitor.Send(PlayAction.Resolve, 2, (int)Basketball.Outcome.Miss);
                visitor.UpdateLocal(1, 0, true);
                owner.Pump();
                Assert.AreEqual(LinkState.Finished, guest.State);
                visitor.Commit(false);
                visitor.Commit(false);
                owner.Commit(false);
                Assert.AreEqual(1, visitor.Record.losses);
                Assert.AreEqual(1, owner.Record.wins);
                Assert.AreEqual(2, owner.Record.best);
            }
            finally { Object.DestroyImmediate(c); }
        }

        static Packet Event(int seq, int tick, PlayAction action, int a = 0, int b = 0)
            => new Packet { op = Op.PlayEvent, seq = seq, ack = tick, stage = (int)action, a = a, b = b };

        [Test]
        public void ClockAndShotOrderAreVerifiedOnTheHost()
        {
            var c = ScriptableObject.CreateInstance<Basketball.BasketballConfiguration>();
            try
            {
                c.countdown = 0;
                c.duration = 1;
                c.finalWindow = 0;
                var judge = new Basketball.BasketballJudge(c, Basketball.Challenge.TimeTrial);
                Assert.IsTrue(judge.Accept(Event(1, 0, PlayAction.Launch)));
                Assert.IsFalse(judge.Accept(Event(1, 0, PlayAction.Launch)));
                Assert.IsTrue(judge.Accept(Event(2, 40, PlayAction.Launch)));
                Assert.IsTrue(judge.Accept(Event(3, 80, PlayAction.Resolve, 2, (int)Basketball.Outcome.Swish)));
                Assert.Zero(judge.Points);
                Assert.IsTrue(judge.Accept(Event(4, 90, PlayAction.Resolve, 1, (int)Basketball.Outcome.Basket)));
                Assert.AreEqual(c.basket + c.swish, judge.Points);
                Assert.IsTrue(judge.Accept(Event(5, 125, PlayAction.End, judge.Points)));
                Assert.IsTrue(judge.Confirmed);
            }
            finally { Object.DestroyImmediate(c); }
        }

        [Test]
        public void PinballShieldMissionsAndLastBallAreReplayedByTheHost()
        {
            var c = ScriptableObject.CreateInstance<Pinball.PinballConfiguration>();
            try
            {
                c.balls = 1;
                c.protection = .5f;
                var judge = new Pinball.PinballJudge(c);
                Assert.IsTrue(judge.Accept(Event(1, 0, PlayAction.Launch)));
                for (int i = 0; i < 3; i++)
                    Assert.IsTrue(judge.Accept(Event(2 + i, 10 + i * 20, PlayAction.Contact, (int)Pinball.ContactKind.Bumper, i)));
                Assert.Greater(judge.Points, c.mission);
                Assert.IsTrue(judge.Accept(Event(5, 60, PlayAction.Drain)));
                Assert.AreEqual(1, judge.Balls);
                Assert.IsTrue(judge.Accept(Event(6, 250, PlayAction.Launch)));
                Assert.IsTrue(judge.Accept(Event(7, 260, PlayAction.Drain)));
                Assert.Zero(judge.Balls);
                Assert.IsTrue(judge.Accept(Event(8, 260, PlayAction.End, judge.Points)));
            }
            finally { Object.DestroyImmediate(c); }
        }

        [Test]
        public void ImpossibleEventsAndInflatedScoresAreRejected()
        {
            var c = ScriptableObject.CreateInstance<Pinball.PinballConfiguration>();
            try
            {
                var judge = new Pinball.PinballJudge(c);
                Assert.IsFalse(judge.Accept(Event(1, 5000, PlayAction.Launch)));
                Assert.IsTrue(judge.Accept(Event(1, 0, PlayAction.Launch)));
                Assert.IsFalse(judge.Accept(Event(2, 0, PlayAction.Contact, (int)Pinball.ContactKind.Target, 6)));
                Assert.IsFalse(judge.Accept(Event(3, 1, PlayAction.End, 999999)));
                Assert.IsFalse(judge.Confirmed);
                Assert.Zero(judge.Points);
                var record = new DuelRecord();
                record.Add(10, 10);
                Assert.AreEqual(1, record.draws);
            }
            finally { Object.DestroyImmediate(c); }
        }

        [Test]
        public void OnlyTheHostInvitesAndBothCanDeclineOrLeave()
        {
            guest.Act(Op.Invite);
            Assert.AreEqual(LinkState.Room, host.State);
            guest.Act(Op.Away);
            host.Act(Op.Invite);
            Assert.AreEqual(LinkState.Room, host.State);
            guest.Act(Op.Present);
            host.Act(Op.Invite);
            guest.Act(Op.Decline);
            Assert.AreEqual(LinkState.Room, host.State);
            host.Act(Op.Invite);
            server.Clock = 31;
            host.Tick();
            Assert.AreEqual(LinkState.Room, guest.State);
            Start();
            guest.Act(Op.Pause);
            Assert.IsTrue(host.Paused && guest.Paused);
            host.Act(Op.Resume);
            Assert.IsFalse(host.Paused || guest.Paused);
            guest.Act(Op.Return);
            Assert.AreEqual(LinkState.Room, guest.State);
            Assert.AreEqual(LinkState.Room, host.State);
        }

        [Test]
        public void RematchRequiresBothVotesAndDropsOldInputs()
        {
            Start();
            int received = 0;
            host.Game += _ => received++;
            client.Send(new Packet { op = Op.Result, round = host.Round });
            Assert.AreEqual(LinkState.Playing, host.State);
            host.Publish(new Packet { op = Op.Result });
            host.Act(Op.Again);
            Assert.AreEqual(LinkState.Finished, guest.State);
            guest.Act(Op.Again);
            Assert.AreEqual(LinkState.Loading, host.State);
            Assert.AreEqual(2, guest.Round);
            host.Act(Op.Ready);
            guest.Act(Op.Ready);
            server.Clock = client.Clock = host.StartsAt;
            host.Tick();
            guest.Tick();
            client.Send(new Packet { op = Op.Input, round = 1 });
            Assert.Zero(received);
            guest.Publish(new Packet { op = Op.Input });
            Assert.AreEqual(1, received);
        }

        [Test]
        public void OnlyHostSelectsTheSharedMachine()
        {
            host.Select(1);
            Assert.AreEqual(1, guest.Focus);
            guest.Select(2);
            client.Send(new Packet { op = Op.Focus, a = 2 });
            Assert.AreEqual(1, host.Focus);
            host.Select(4);
            Assert.AreEqual(4, guest.Focus);
            host.Select(5);
            Assert.AreEqual(5, guest.Focus);
            host.Select(6);
            Assert.AreEqual(5, guest.Focus);
            Start();
            host.Act(Op.Return);
            Assert.Zero(guest.Focus);
        }

        [Test]
        public void LoadingTimeoutReturnsBothToRoom()
        {
            host.Act(Op.Invite);
            guest.Act(Op.Accept);
            host.Act(Op.Ready);
            server.Clock = 26;
            host.Tick();
            Assert.AreEqual(LinkState.Room, guest.State);
            Assert.AreEqual(LinkState.Room, host.State);
        }

        [Test]
        public void LateInvalidAndOutOfBoundsTargets()
        {
            var c = ScriptableObject.CreateInstance<AirHockeyConfiguration>();
            try
            {
                var sim = new AirHockeyPhysics(c);
                var stream = new HockeyStream(c);
                var cmd = new Packet { seq = 1, remaining = 100, lower = Vector2.zero };
                Assert.IsFalse(stream.Input(cmd, sim, 0));
                cmd.remaining = c.malletSpeed;
                cmd.lower = new Vector2(float.NaN, 0);
                Assert.IsFalse(stream.Input(cmd, sim, 0));
                cmd.lower = new Vector2(999, 44);
                Assert.IsTrue(stream.Input(cmd, sim, Time.unscaledTimeAsDouble));
                var target = stream.Read(sim, Side.Upper, c.Step).Target;
                Assert.AreEqual(sim.Limit(-cmd.lower, Side.Upper), target);
                cmd.seq = 3;
                Assert.IsTrue(stream.Input(cmd, sim, 1));
                cmd.seq = 2;
                Assert.IsFalse(stream.Input(cmd, sim, 2));
                Assert.AreEqual(1, stream.Missing);
            }
            finally { Object.DestroyImmediate(c); }
        }

        [Test]
        public void InterpolationUsesRotatedCoordinatesAndReplaysUnacknowledgedInputs()
        {
            var c = ScriptableObject.CreateInstance<AirHockeyConfiguration>();
            try
            {
                var sim = new AirHockeyPhysics(c);
                var stream = new HockeyStream(c);
                sim.SetPuck(Vector2.zero, Vector2.zero);
                var cmd = new Command(sim.Lower + Vector2.right, 5);
                stream.Queue(cmd, .02f);
                var first = new Packet { seq = 1, lower = sim.Lower, upper = sim.Upper, puck = Vector2.zero };
                Assert.IsTrue(stream.Snapshot(first, sim, 0));
                Assert.AreEqual(.1f, stream.Correction, .001f);
                first.seq = 3;
                first.duration = .04f;
                first.puck = Vector2.right * .4f;
                Assert.IsTrue(stream.Snapshot(first, sim, .04));
                Assert.IsFalse(stream.Snapshot(first, sim, .05));
                stream.Draw(sim, cmd, .016f, HockeyStream.Buffer + .02);
                Assert.AreEqual(-.2f, sim.Puck.x, .002f);
                Assert.Greater(sim.Lower.x, 0);
                Assert.Greater(sim.Upper.y, 0);
            }
            finally { Object.DestroyImmediate(c); }
        }

        [TestCase(60)]
        [TestCase(120)]
        public void GuestMaintainsMotionDuringBatchesAndMissingPackets(int fps)
        {
            var c = ScriptableObject.CreateInstance<AirHockeyConfiguration>();
            try
            {
                var sim = new AirHockeyPhysics(c);
                sim.SetPuck(Vector2.zero, Vector2.zero);
                var stream = new HockeyStream(c);
                var packet = new Packet { lower = sim.Lower, upper = sim.Upper + Vector2.right, velocity = Vector2.up * 6 };
                int tick = 0;
                for (int frame = 0; frame <= fps * 2 / 3; frame++)
                {
                    double now = (double)frame / fps;
                    // Six 60 Hz samples delivered together every 100 ms. Drop one per batch.
                    if (frame % (fps / 10) == 0)
                    {
                        for (; tick <= frame * 60 / fps; tick++)
                        {
                            if (tick % 6 == 3) continue;
                            packet.seq = tick + 1;
                            packet.duration = tick / 60f;
                            packet.puck = packet.velocity * packet.duration;
                            Assert.IsTrue(stream.Snapshot(packet, sim, now));
                        }
                    }
                    float old = sim.Puck.y;
                    stream.Draw(sim, default, 1f / fps, now);
                    if (now < .06) continue;
                    Assert.AreEqual(6f / fps, old - sim.Puck.y, .005f, $"frame {frame}");
                    Assert.AreEqual(-6 * (now - HockeyStream.Buffer), sim.Puck.y, .005);
                }
                Assert.Greater(stream.Missing, 0);
            }
            finally { Object.DestroyImmediate(c); }
        }

        [Test]
        public void GuestPredictsRailDuringRadioGapThenStopsAndResetsOnServe()
        {
            var c = ScriptableObject.CreateInstance<AirHockeyConfiguration>();
            try
            {
                var sim = new AirHockeyPhysics(c);
                var stream = new HockeyStream(c);
                var p = new Packet { seq = 1, duration = 7, lower = sim.Lower, upper = sim.Upper,
                    puck = new Vector2(c.X - c.puckRadius - .1f, 0), velocity = new Vector2(10, 5) };
                sim.SetPuck(-p.puck, -p.velocity);
                int hits = 0;
                sim.Impact += (_, _, _) => hits++;
                Assert.IsTrue(stream.Snapshot(p, sim, 10));
                for (int i = 0; i < 20; i++) stream.Draw(sim, default, .01f, 10 + i * .01);
                Assert.Greater(sim.Puck.x, -1.5f);
                Assert.Greater(sim.Velocity.x, 9);
                Assert.AreEqual(0, hits);
                for (int i = 20; i < 50; i++) stream.Draw(sim, default, .01f, 10 + i * .01);
                var frozen = sim.Puck;
                stream.Draw(sim, default, .01f, 10.5);
                Assert.AreEqual(frozen, sim.Puck);
                p.seq++;
                p.duration = 6;
                Assert.IsFalse(stream.Snapshot(p, sim, 10.51));
                p.duration = 7.51f;
                p.puck = Vector2.zero;
                Assert.IsTrue(stream.Snapshot(p, sim, 10.51));
                stream.Draw(sim, default, .01f, 10.51);
                Assert.Less((frozen - sim.Puck).magnitude, c.puckSpeed * .012f);
                stream.ResetMotion();
                sim.Reset(Side.Lower);
                var serve = sim.Puck;
                stream.Draw(sim, default, .02f, 45);
                Assert.AreEqual(serve, sim.Puck);
            }
            finally { Object.DestroyImmediate(c); }
        }

        [TestCase(60)]
        [TestCase(120)]
        public void FastBankShotsKeepMovingAcrossRepeatedThreeHundredMillisecondGaps(int fps)
        {
            var c = ScriptableObject.CreateInstance<AirHockeyConfiguration>();
            try
            {
                var hostTable = new AirHockeyPhysics(c);
                var guestTable = new AirHockeyPhysics(c);
                var stream = new HockeyStream(c);
                hostTable.SetPuck(Vector2.zero, Vector2.right * c.puckSpeed);
                guestTable.SetPuck(Vector2.zero, -hostTable.Velocity);
                int reversals = 0, slow = 0;
                for (int tick = 0; tick <= 360; tick++)
                {
                    if (tick > 0) hostTable.Step(default, default, c.Step);
                    if (tick % (120 / fps) != 0) continue;
                    double now = tick / 120d;
                    if (tick % 36 == 0)
                    {
                        var packet = new Packet { seq = tick / 2 + 1, lower = hostTable.Lower, upper = hostTable.Upper,
                            duration = (float)now, velocity = hostTable.Velocity, puck = hostTable.Puck };
                        Assert.IsTrue(stream.Snapshot(packet, guestTable, now));
                    }
                    var previous = guestTable.Puck;
                    var velocity = guestTable.Velocity;
                    stream.Draw(guestTable, default, 1f / fps, now);
                    if (tick <= 6) continue;
                    float step = Vector2.Distance(previous, guestTable.Puck);
                    if (velocity.x * guestTable.Velocity.x < 0) reversals++;
                    if (step < .1f * hostTable.Velocity.magnitude / fps) slow++;
                    Assert.LessOrEqual(step, c.puckSpeed * 1.13f / fps);
                    Assert.LessOrEqual(Mathf.Abs(guestTable.Puck.x), c.X - c.puckRadius + .0001f);
                }
                Assert.GreaterOrEqual(reversals, 6);
                Assert.LessOrEqual(slow, reversals); // A frame can straddle the exact bounce.
            }
            finally { Object.DestroyImmediate(c); }
        }

        [Test]
        public void PredictedGoalWaitsForHostAndRecoversFromCorrection()
        {
            var c = ScriptableObject.CreateInstance<AirHockeyConfiguration>();
            try
            {
                var table = new AirHockeyPhysics(c);
                var stream = new HockeyStream(c);
                var p = new Packet { seq = 1, lower = table.Lower, upper = table.Upper,
                    puck = Vector2.up * (c.Z - .25f), velocity = Vector2.up * 10 };
                table.SetPuck(-p.puck, -p.velocity);
                stream.Snapshot(p, table, 0);
                for (int i = 0; i <= 20; i++) stream.Draw(table, default, .01f, i * .01);
                Assert.AreEqual(-c.Z, table.Puck.y, .001f);
                Assert.AreEqual(Vector2.zero, table.Velocity);
                p.seq++;
                p.puck = Vector2.up * 3;
                p.duration = .21f;
                p.velocity = Vector2.down * 7;
                Assert.IsTrue(stream.Snapshot(p, table, .21));
                stream.Draw(table, default, .01f, .21);
                Assert.Less(table.Puck.y + c.Z, .18f);
                for (int i = 22; i <= 44; i++) stream.Draw(table, default, .01f, i * .01);
                Assert.Greater(table.Puck.y, -3);
            }
            finally { Object.DestroyImmediate(c); }
        }

        [TestCase(2f, .389f)]
        [TestCase(.9f, .072f)]
        public void SlowServeCoversRadioGapWithoutCrossingMallet(float distance, float expected)
        {
            var c = ScriptableObject.CreateInstance<AirHockeyConfiguration>();
            try
            {
                var sim = new AirHockeyPhysics(c);
                sim.SetPuck(Vector2.zero, Vector2.zero);
                var stream = new HockeyStream(c);
                var p = new Packet { seq = 1, lower = Vector2.down * distance, upper = sim.Upper,
                    velocity = Vector2.down * c.serveSpeed };
                Assert.IsTrue(stream.Snapshot(p, sim, 0));
                for (int i = 0; i <= 50; i++) stream.Draw(sim, default, .01f, i * .01);
                Assert.AreEqual(expected, sim.Puck.y, .005f);
            }
            finally { Object.DestroyImmediate(c); }
        }

        [Test]
        public void ActiveTouchDoesNotFightDelayedAcknowledgement()
        {
            var c = ScriptableObject.CreateInstance<AirHockeyConfiguration>();
            try
            {
                var sim = new AirHockeyPhysics(c);
                var stream = new HockeyStream(c);
                var p = new Packet { seq = 1, lower = sim.Lower, upper = sim.Upper + Vector2.right, puck = -sim.Puck };
                stream.Snapshot(p, sim, 0);
                stream.Draw(sim, new Command(sim.Lower + Vector2.right, 5), .02f, .02);
                Assert.AreEqual(.1f, sim.Lower.x, .001f);
                stream.Draw(sim, default, .02f, .04);
                Assert.That(sim.Lower.x, Is.InRange(-.05f, .099f));
            }
            finally { Object.DestroyImmediate(c); }
        }

        [Test]
        public void OnlyCompletedMatchesCountOnce()
        {
            var c = ScriptableObject.CreateInstance<AirHockeyConfiguration>();
            try
            {
                c.winningScore = 1;
                var match = new AirHockeyRules(c);
                var stats = new AirHockeyStatistics { localGames = 5, soloWins = 3 };
                match.Ready();
                match.Start();
                match.Tick(c.countdown);
                match.Goal(Side.Upper);
                stats.Record(match, Mode.Network, null);
                Assert.Zero(stats.LanGames);
                match.Tick(c.goalDelay);
                stats.Record(match, Mode.Network, null);
                stats.Record(match, Mode.Network, null);
                Assert.AreEqual(1, stats.LanGames);
                Assert.AreEqual(100, stats.LanRate);
                Assert.AreEqual(1, stats.lanScored);
                Assert.AreEqual(8, stats.Total);
            }
            finally { Object.DestroyImmediate(c); }
        }

        [Test]
        public void RejectsWrongProtocolAndThirdPlayer()
        {
            string hello = LanSession.Version + "|<Zoé>";
            Assert.AreEqual(LanText.Version, LanSession.CheckJoin("3|Luc", false, out _));
            Assert.AreEqual(LanText.Full, LanSession.CheckJoin(hello, true, out _));
            Assert.IsNull(LanSession.CheckJoin(hello, false, out var name));
            Assert.AreEqual("Zoé", name);
        }

        [Test]
        public void DiagnosticSeparatesListenerDestinationAndLastFailure()
        {
            var log = new LanDiagnostics();
            log.Begin(true, null, LanHub.DefaultPort);
            Assert.AreEqual("0.0.0.0:47774", log.Listener);
            Assert.AreEqual("—", log.Destination);
            log.Add("bind errno 48", true);
            log.Begin(false, "192.168.1.181", LanHub.DefaultPort);
            Assert.AreEqual("—", log.Listener);
            Assert.AreEqual("192.168.1.181:47774", log.Destination);
            Assert.That(log.Report(LinkState.Connecting, true), Does.Contain("bind errno 48"));
            Assert.That(log.LastError, Does.Match(@"^\d\d:\d\d:\d\d\.\d{3}"));
        }

        [Test]
        public void IndependentProbeRejectsExternalAddressesAndCanTimeOut()
        {
            var log = new LanDiagnostics();
            using var probe = new UdpProbe(log);
            Assert.IsFalse(probe.Test("8.8.8.8", 0));
            Assert.IsFalse(probe.Active);
            Assert.IsTrue(probe.Test("127.0.0.1", 0));
            probe.Tick(0);
            probe.Tick(4);
            Assert.IsFalse(probe.Active);
            Assert.That(log.LastError, Does.Contain("127.0.0.1"));
        }

        [Test]
        public void OnlyLocalEndpointsAndPlainNicknames()
        {
            Assert.IsTrue(BonjourRooms.Local("192.168.0.4"));
            Assert.IsTrue(BonjourRooms.Local("127.0.0.1"));
            Assert.IsFalse(BonjourRooms.Local("8.8.8.8"));
            Assert.IsFalse(BonjourRooms.Local("192.168.0.256"));
            Assert.AreEqual("Zoé", LanHub.Clean(" <Zoé> "));
            Assert.AreEqual(12, LanHub.Clean("123456789012345").Length);
        }
    }
}
