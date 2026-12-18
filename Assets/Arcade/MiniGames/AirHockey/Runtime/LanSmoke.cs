#if ((UNITY_STANDALONE_OSX && DEBUG) || (UNITY_IOS && ARCADE_DEVICE_TESTS)) && !UNITY_EDITOR
using System;
using System.Collections;
using Arcade.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Arcade.AirHockey
{
    // Opt-in two-process development test. Never writes the player's results.
    public sealed class LanSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
#if UNITY_IOS
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ARCADE_CHECK"))) return;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
#else
            if (!Debug.isDebugBuild) return;
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-lanHost") < 0 && Array.IndexOf(args, "-lanGuest") < 0) return;
            Application.runInBackground = true;
#endif
            var go = new GameObject("LAN validation", typeof(LanSmoke));
            DontDestroyOnLoad(go);
        }

        LanHub hub;
        bool host;
        int scored;
#if UNITY_IOS
        float logAt;
#endif
        void Update()
        {
#if UNITY_IOS
            if (hub && Time.unscaledTime >= logAt)
            {
                logAt = Time.unscaledTime + 2;
                var r = hub.Report;
                Debug.Log($"LAN401 {hub.State} {r.Local} {r.Endpoint} {r.Nearby} UDP={r.ProbeTx}/{r.ProbeRx} UTP={r.Tx}/{r.Rx} {r.Stage} {r.LastError}");
            }
#endif
            if (Time.realtimeSinceStartup > 105)
            {
                Debug.LogError($"LAN timeout {hub.State} {hub.Notice} {hub.Discovery.Error}");
                Application.Quit(2);
            }
        }

        // Use the two opening rallies for a bank shot and a shot at a moving mallet.
        // Exclude the setup, the scripted goals and the countdown from the counters.
        static float RallySeconds(int goals) => goals == 0 ? 5.5f : goals == 1 ? 3f : .22f;

        sealed class MotionTrace
        {
            readonly float[] intervals = new float[1024];
            int sequence, frames, stalls, jumps, fast, bounces, rally = -1;
            Vector2 previous, velocity;
            double last, maxGap;
            float age;

            public void Observe(Packet p)
            {
                if (p.op == Op.Change && p.stage == (int)MatchState.Playing)
                {
                    rally = p.a + p.b;
                    last = 0;
                    age = 0;
                    velocity = default;
                    return;
                }
                if (p.op != Op.Snapshot || p.stage != (int)MatchState.Playing || p.a + p.b != rally ||
                    rally < 0 || rally > 1 || p.seq <= sequence) return;
                sequence = p.seq;
                double now = Time.unscaledTimeAsDouble;
                if (last > 0) maxGap = Math.Max(maxGap, now - last);
                last = now;
                if (Vector2.Dot(velocity, p.velocity) < 0) bounces++;
                velocity = p.velocity;
            }

            public void Tick(Vector2 point)
            {
                float dt = Time.unscaledDeltaTime;
                age += dt;
                float speed = velocity.magnitude;
                if (rally >= 0 && rally < 2 && age > .35f && age < RallySeconds(rally) - .3f &&
                    speed > .5f && dt > 0 && frames < intervals.Length)
                {
                    intervals[frames++] = dt;
                    if (speed > 7) fast++;
                    float ratio = (point - previous).magnitude / (speed * dt);
                    if (ratio < .1f) stalls++;
                    if (ratio > 2.2f) jumps++;
                }
                previous = point;
            }

            public void Report()
            {
                Array.Sort(intervals, 0, frames);
                Debug.Log($"SMOOTH frames {frames} fast {fast} reversals {bounces} maxGapMs {1000 * maxGap:F1} p95FrameMs {1000 * intervals[(int)(frames * .95f)]:F2} stalls {stalls} jumps {jumps}");
            }
        }

        IEnumerator Start()
        {
            yield return null;
            var args = Environment.GetCommandLineArgs();
            host = Array.IndexOf(args, "-lanHost") >= 0;
            hub = LanHub.Ensure();
            hub.Changed += op => Debug.Log($"LAN {op} {hub.State} {hub.Clock:F3} {hub.Notice}");
#if UNITY_IOS
            string role = Environment.GetEnvironmentVariable("ARCADE_CHECK");
            host = role == "host";
            if (host) hub.Open(true, null, LanHub.DefaultPort);
            else
            {
                if (BonjourRooms.Local(role))
                {
                    hub.Probe.Test(role, Time.realtimeSinceStartupAsDouble);
                    yield return new WaitForSecondsRealtime(3.2f);
                    hub.Open(false, role, LanHub.DefaultPort);
                    while (hub.State == LinkState.Connecting) yield return null;
                    yield return new WaitForSecondsRealtime(.8f);
                }
                if (hub.State == LinkState.Offline)
                {
                    hub.Browse();
                    while (hub.Nearby.Names.Length != 1) yield return null;
                    Debug.Log("LAN401 Bonjour Apple détecté");
                    hub.JoinNearby(hub.Nearby.Names[0]);
                }
            }
#else
            ushort port = Array.IndexOf(args, "-lanImpair") >= 0 ? (ushort)47776 : (ushort)47775;
            if (host) hub.Open(true, null, port);
            else
            {
                hub.Discovery.Browse();
                float end = Time.realtimeSinceStartup + 6;
                while (Time.realtimeSinceStartup < end && !hub.Discovery.Rooms.Exists(r => r.Port == port)) yield return null;
                var room = hub.Discovery.Rooms.Find(r => r.Port == port);
                Debug.Log($"LAN discovered {room.Name} {room.Address}:{room.Port} {hub.Discovery.Error}");
                hub.Open(false, room.Port == 0 ? "127.0.0.1" : room.Address, port);
            }
#endif
            // The welcome and first invitation can arrive together on a busy radio.
            while (hub.State != LinkState.Room && (host || hub.State != LinkState.Offered)) yield return null;
            yield return new WaitForSecondsRealtime(.6f);
            if (host) hub.Session.Act(Op.Invite);
            else
            {
                while (hub.State != LinkState.Offered) yield return null;
                hub.Session.Act(Op.Decline);
            }
            while (hub.State != LinkState.Room) yield return null;
            yield return new WaitForSecondsRealtime(.5f);
            if (host) hub.Session.Act(Op.Invite);
            else
            {
                while (hub.State != LinkState.Offered) yield return null;
                hub.Session.Act(Op.Accept);
            }
            for (int round = 0; round < 2; round++)
            {
                while (hub.State != LinkState.Playing) yield return null;
                var game = FindAnyObjectByType<AirHockeyGameController>();
                game.StatisticsKey = null;
                var original = game.Stats.LanGames;
                float next = 0;
                int goals = 0;
                float max = 0, sum = 0, ping = 0, motion = 0;
                int samples = 0;
                var trace = new MotionTrace();
                if (!host) hub.Session.Game += trace.Observe;
                while (hub.State == LinkState.Playing)
                {
                    if (hub.Session == null) { Application.Quit(5); yield break; }
                    if (game.Match.State == MatchState.Playing)
                    {
                        if (next == 0)
                        {
                            next = Time.unscaledTime + RallySeconds(goals);
                            if (host && goals < 2)
                            {
                                int direction = round == 0 ? 1 : -1;
                                var shot = goals == 0 ? new Vector2(13.4f, direction * 1.15f) : new Vector2(.35f, direction * 9f);
                                game.Table.SetPuck(Vector2.zero, shot);
                            }
                        }
                        if (!host && goals < 2) trace.Tick(game.Table.Puck);
                        game.DriveTestMallet(Time.unscaledTime);
                        max = Mathf.Max(max, game.Stream.Correction);
                        motion = Mathf.Max(motion, Mathf.Abs(game.Table.Upper.x));
                        sum += game.Stream.Correction;
                        ping += hub.Ping;
                        samples++;
                        if (host && Time.unscaledTime > next)
                        {
                            int sign = round == 0 ? 1 : -1;
                            game.Table.SetPuck(new Vector2(0, sign * (game.config.Z - .25f)), Vector2.up * sign * 6);
                            next = float.PositiveInfinity;
                        }
                    }
                    if (goals != game.Match.Lower + game.Match.Upper)
                    {
                        goals = game.Match.Lower + game.Match.Upper;
                        next = 0;
                        Debug.Log($"LAN goal {game.Match.Lower}-{game.Match.Upper}");
                    }
                    yield return null;
                }
                if (!host)
                {
                    hub.Session.Game -= trace.Observe;
                    trace.Report();
                }
                bool won = host == (round == 0);
                if (hub.State != LinkState.Finished || game.Stats.LanGames != original + 1 ||
                    (game.Match.Winner == Side.Lower) != won || motion < .25f) { Application.Quit(3); yield break; }
                var stream = game.Stream;
                Debug.Log($"LAN result {game.Match.Lower}-{game.Match.Upper} ping {ping/samples:F1} loss {stream.Loss:F2} rate {stream.Rate:F1} corrections {sum/samples:F4} max {max:F4} samples {stream.Received} motion {motion:F2}");
                scored++;
                if (round == 0) game.Replay();
            }
            yield return new WaitForSecondsRealtime(.55f);
            if (host) hub.Session.Act(Op.Return);
            while (SceneManager.GetActiveScene().name != "ArcadeRoom") yield return null;
            yield return new WaitForSecondsRealtime(1.2f);
            // The invitation may already be in the guest's queue when its fade finishes.
            if (hub.State != LinkState.Room && (host || hub.State != LinkState.Offered))
            { Application.Quit(4); yield break; }
            if (host) hub.Session.Act(Op.Invite);
            else
            {
                while (hub.State != LinkState.Offered) yield return null;
                hub.Session.Act(Op.Accept);
            }
            while (hub.State != LinkState.Playing) yield return null;
            var interrupted = FindAnyObjectByType<AirHockeyGameController>();
            interrupted.StatisticsKey = null;
            var stats = interrupted.Stats;
            int before = stats.LanGames;
            while (interrupted.Match.State != MatchState.Playing) yield return null;
            yield return new WaitForSecondsRealtime(.35f);
            bool cutGuest = Array.IndexOf(args, "-lanImpair") >= 0;
            if (host != cutGuest) hub.Close();
            while (hub.State != LinkState.Offline || SceneManager.GetActiveScene().name != "ArcadeRoom") yield return null;
            if (stats.LanGames != before) { Application.Quit(6); yield break; }
            Debug.Log("LAN interruption OK");
            Debug.Log($"LAN PASS {scored}");
#if UNITY_IOS
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            enabled = false;
            yield break;
#else
            yield return new WaitForSecondsRealtime(.6f);
            Application.Quit();
#endif
        }
    }

    public sealed partial class AirHockeyGameController
    {
        internal void DriveTestMallet(float time)
        {
            var p = new Vector2(1.7f * Mathf.Sin(time * 3), -3);
            input.Begin(99, p, false);
            input.Move(99, p);
        }
    }
}
#endif
