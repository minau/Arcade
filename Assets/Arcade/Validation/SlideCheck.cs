#if ((UNITY_STANDALONE_OSX && DEBUG) || (UNITY_IOS && ARCADE_SLIDE_TESTS)) && !UNITY_EDITOR
using System;
using System.Collections;
using Arcade.Core;
using Arcade.SausageSlide;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace Arcade.Validation
{
    // Explicit on-device render probe. Same view, sounds, scoring and simulation.
    // Replace the input sampler with a fixed driver. Never save a practice run.
    public sealed class SlideCheck : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
#if UNITY_IOS
            if (Environment.GetEnvironmentVariable("ARCADE_SLIDE") != "1") return;
#else
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-slideCheck") < 0) return;
#endif
            var probe = new GameObject("Slide frames").AddComponent<SlideCheck>();
            DontDestroyOnLoad(probe);
            Application.runInBackground = true;
        }

        IEnumerator Start()
        {
            yield return null;
            yield return SceneManager.LoadSceneAsync("SausageSlide");
            var player = FindAnyObjectByType<SlideController>();
            player.enabled = false;
            player.SaveRecords = false;
            player.Stats.trained = true;
            player.BeginSeed(457);
            var run = player.Run;
            const int count = 900;
            float[] delta = new float[count];
            long initial = 0;
            int collections = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                float start = 0;
                if (pass == 1)
                {
                    for (int i = 0; i < 6500 && run.Distance < 2940 && !run.Finished; i++)
                        run.Step(Axis(run));
                    while (run.Distance < 2940 && !run.Finished)
                    {
                        for (int j = 0; j < 360 && !run.Finished; j++) run.Step(Axis(run));
                        yield return null;
                    }
                    player.CameraRig.ResetShot();
                }
                int slow = 0;
                for (int i = -90; i < count; i++)
                {
                    if (i == 0)
                    {
                        start = Time.realtimeSinceStartup;
                        initial = Profiler.GetTotalAllocatedMemoryLong();
                        collections = GC.CollectionCount(0);
                    }
                    player.Advance(Mathf.Min(Time.unscaledDeltaTime,.12f),Axis(run));
                    if (run.Finished) { Debug.LogError($"SLIDE CHECK STOP {run.Distance} {run.Loss}"); yield break; }
                    yield return null;
                    if (i < 0) continue;
                    delta[i] = Time.unscaledDeltaTime * 1000;
                    if (delta[i] > 22) slow++;
                }
                float elapsed = Time.realtimeSinceStartup - start;
                long used = Profiler.GetTotalAllocatedMemoryLong();
                Array.Sort(delta);
                Debug.Log($"SLIDE PASS {pass} {SystemInfo.deviceModel} {Screen.width}x{Screen.height} " +
                    $"{run.Distance:F0}m {count / elapsed:F2}fps median={delta[count/2]:F2}ms p95={delta[count*95/100]:F2}ms " +
                    $"over22={slow}/{count} gc={GC.CollectionCount(0)-collections} alloc={used/1048576f:F1}MiB change={(used-initial)/1024}KiB");
            }
            Debug.Log("SLIDE CHECK OK");
            player.enabled = true;
            player.Menu();
            player.SaveRecords = true;
#if UNITY_STANDALONE_OSX
            Application.Quit();
#endif
            Destroy(gameObject);
        }

        static float Axis(SlideRun run)
        {
            var s = run.Next;
            if (s.Style == Feature.Branch && s.Mark - run.Distance < run.Speed * .42f) run.Duck();
            return Mathf.Clamp((s.Gate - run.X - .12f*run.Lateral)*.32f,-1,1);
        }
    }
}
#endif
