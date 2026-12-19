#if ((UNITY_STANDALONE_OSX && DEBUG) || (UNITY_IOS && ARCADE_DEVICE_TESTS)) && !UNITY_EDITOR
using System;
using System.Collections;
using Arcade.Basketball;
using Arcade.Multiplayer;
using Arcade.Pinball;
using Arcade.Core;
using Arcade.NeonReflex;
using Arcade.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Arcade.Validation
{
    // Explicit, opt-in player integration test. Only advance the normal fixed-step
    // loops faster. Never write a record, directly set a score or manufacture a drain.
    public sealed class DuelSmoke : MonoBehaviour
    {
        LanHub hub;
        bool host, reflex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
#if UNITY_IOS
            string role = Environment.GetEnvironmentVariable("ARCADE_DUEL");
#else
            var args = Environment.GetCommandLineArgs();
            bool reflex = Array.IndexOf(args, "-reflexHost") >= 0 || Array.IndexOf(args, "-reflexGuest") >= 0;
            string role = Array.IndexOf(args, reflex ? "-reflexHost" : "-duelHost") >= 0 ? "host" :
                Array.IndexOf(args, reflex ? "-reflexGuest" : "-duelGuest") >= 0 ? "guest" : "";
#endif
            if (role != "host" && role != "guest") return;
            var test = new GameObject("Local duel checks").AddComponent<DuelSmoke>();
            test.host = role == "host";
#if !UNITY_IOS
            test.reflex = reflex;
#endif
            DontDestroyOnLoad(test.gameObject);
            Application.runInBackground = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void Update()
        {
            if (Time.realtimeSinceStartup < 155) return;
            Debug.LogError($"DUEL timeout {hub.State} {hub.Notice} {hub.Session?.Contest}");
            Stop(3);
        }

        void Stop(int code)
        {
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            enabled = false;
            StopAllCoroutines();
#if !UNITY_IOS
            Application.Quit(code);
#endif
        }

        IEnumerator Start()
        {
            yield return null;
            hub = LanHub.Ensure();
            hub.Changed += op => Debug.Log($"DUEL {op} {hub.State} {hub.Notice}");
#if UNITY_IOS
            if (host) hub.Open(true, null, LanHub.DefaultPort);
            else
            {
                hub.Browse();
                while (hub.Nearby.Names.Length != 1) yield return null;
                hub.JoinNearby(hub.Nearby.Names[0]);
            }
#else
            ushort port = (ushort)(reflex ? 47781 : 47779);
            if (host) hub.Open(true, null, port);
            else
            {
                hub.Discovery.Browse();
                float end = Time.realtimeSinceStartup + 6;
                while (Time.realtimeSinceStartup < end && !hub.Discovery.Rooms.Exists(r => r.Port == port)) yield return null;
                var room = hub.Discovery.Rooms.Find(r => r.Port == port);
                Debug.Log($"DUEL discovery {room.Address}:{room.Port}");
                hub.Open(false, room.Port == 0 ? "127.0.0.1" : room.Address, port);
            }
#endif
            while (hub.State != LinkState.Room && hub.State != LinkState.Offered) yield return null;
            var modes = reflex ? new[] { Duel.ReflexTime, Duel.ReflexSurvival } :
                new[] { Duel.TimeTrial, Duel.Endless, Duel.Pinball };
            foreach (var contest in modes)
            {
                if (host)
                {
                    yield return new WaitForSecondsRealtime(1.5f);
                    hub.Session.Select(reflex ? 4 : contest == Duel.Pinball ? 3 : 2);
                    hub.Session.Invite(contest);
                }
                else
                {
                    while (hub.State != LinkState.Offered) yield return null;
                    if (hub.Session.Contest != contest) { Stop(4); yield break; }
                    hub.Session.Act(Op.Accept);
                }
                int matches = contest is Duel.TimeTrial or Duel.ReflexTime ? 1 : 2;
                for (int i = 0; i < matches; i++)
                {
                    while (hub.State != LinkState.Playing) yield return null;
                    var session = hub.Session;
                    var panel = FindAnyObjectByType<DuelPanel>();
                    var basket = FindAnyObjectByType<BasketballGameController>();
                    var pin = FindAnyObjectByType<PinballGameController>();
                    var pads = FindAnyObjectByType<ReflexGameController>();
                    if (!panel || (reflex ? !pads : contest == Duel.Pinball ? !pin : !basket)) { Stop(5); yield break; }
                    if (basket) basket.StatisticsKey = null;
                    if (pin) pin.StatisticsKey = null;
                    if (pads) pads.SaveRecords = false;
                    var swipe = basket ? new BasketballThrow(basket.config) : null;
                    yield return new WaitForSecondsRealtime(.8f);
                    if (host) session.Act(Op.Pause);
                    while (!session.Paused) yield return null;
                    yield return new WaitForSecondsRealtime(.3f);
                    if (!host) session.Act(Op.Resume);
                    while (session.Paused) yield return null;
                    int launched = 0;
                    while (hub.State == LinkState.Playing)
                    {
                        if (panel.Active)
                        {
                            if (pads)
                            {
                                var match = pads.Match;
                                bool play = match.Timed || (host == (i == 0) && match.Ticks < 480);
                                if (play)
                                    for (int k = 0; k < ReflexRules.Count; k++)
                                        if (match[k].kind is LightKind.Cyan or LightKind.Gold) pads.Press(k);
                            }
                            else if (pin)
                            {
                                if (pin.Match.State == BallState.Ready) pin.Launch(host ? .74f : .89f);
                                pin.Advance(.09f, false, false);
                            }
                            else
                            {
                                if (basket.Match.CanShoot && basket.Court.Ready)
                                {
                                    var c = basket.config;
                                    float dx = c.Center(basket.Level, basket.Match.Elapsed + c.flightTime).x /
                                        (c.horizontal * c.Profile(basket.Level).sensitivity);
                                    if (contest == Duel.Endless) dx = launched >= (host ? 2 : 1) ? .44f : 0;
                                    swipe.Begin(1, new Vector2(.5f, .14f), 0);
                                    float duration = Mathf.Sqrt(dx * dx + .34f * .34f) / c.neutralSpeed;
                                    if (swipe.Release(1, new Vector2(.5f + dx, .48f), duration, basket.Level, out var velocity) &&
                                        basket.Launch(velocity)) launched++;
                                }
                                basket.Advance(.08f);
                            }
                        }
                        yield return null;
                    }
                    if (hub.State != LinkState.Finished || panel.Match.Record == null) { Stop(6); yield break; }
                    Debug.Log($"DUEL result {contest} round {session.Round} {panel.Match.Mine} vs {panel.Match.Other}");
                    if (pads)
                    {
                        var result = panel.Match;
                        Debug.Log($"REFLEX seed {session.Seed} ticks {result.MyTicks} vs {result.OtherTicks}");
                        int expected = pads.Match.Timed ? 0 : host == (i == 0) ? 1 : -1;
                        if (result.Outcome != expected || pads.Match.Timed && result.Mine <= 0)
                        {
                            Stop(7);
                            yield break;
                        }
                    }
                    if (i + 1 < matches)
                    {
                        session.Act(Op.Again);
                        while (hub.State == LinkState.Finished) yield return null;
                    }
                }
                yield return new WaitForSecondsRealtime(.5f);
                if (host) hub.Session.Act(Op.Return);
                while (hub.State != LinkState.Room || SceneManager.GetActiveScene().name != "ArcadeRoom") yield return null;
            }
            Debug.Log(reflex ? "REFLEX PASS 3" : "DUEL PASS 5");
            yield return new WaitForSecondsRealtime(.4f);
            hub.Close();
            Stop(0);
        }
    }
}
#endif
