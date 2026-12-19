using System.Collections;
using System.Linq;
using Arcade.Core;
using Arcade.SausageSlide;
using Arcade.Shared;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace Arcade.Tests
{
    public sealed partial class RoomFlowTests
    {
        [UnityTest]
        public IEnumerator SlideTutorialTouchPauseRetryAndReturn()
        {
            var slide = machines.Single(m => m.definition.id == "SausageSlide");
            yield return Click(lens.WorldToScreenPoint(slide.Target));
            yield return new WaitForSecondsRealtime(.56f);
            yield return Press(Copy.Rules);
            yield return Press(Copy.Done);
            yield return Press(Copy.Play);
            yield return WaitForScene("SausageSlide");
            var game = Object.FindAnyObjectByType<SlideController>();
            game.SaveRecords = false;
            game.Stats.trained = false;
            int before = game.Stats.games;
            int audio = Object.FindObjectsByType<AudioSource>().Length;
            int meshes = Object.FindObjectsByType<MeshFilter>().Length;
            yield return Press(Copy.SlidePlay);
            Assert.AreEqual(1,game.Tutorial);
            Assert.Zero(game.Run.Distance);
            Vector2 start = new(Screen.width*.45f,Screen.height*.33f);
            Finger(1,start,Phase.Began);
            yield return null;
            Finger(1,start + Vector2.right * Screen.width*.12f,Phase.Moved);
            yield return null;
            yield return null;
            Assert.AreEqual(2,game.Tutorial);
            Assert.Greater(game.Run.Steer,0);
            Finger(1,start,Phase.Ended);
            yield return null;
            yield return null;
            Assert.IsTrue(game.Stats.trained);
            Finger(2,start,Phase.Began);
            yield return null;
            Finger(2,start+Vector2.down*Screen.height*.12f,Phase.Moved);
            yield return null;
            yield return null;
            Assert.IsTrue(game.Run.Ducking);
            Finger(2,start,Phase.Ended);
            yield return null;
            var button = Object.FindObjectsByType<Button>().Single(b => b.name == Copy.Pause);
            yield return Click(button.transform.position);
            Assert.IsTrue(game.Paused);
            float at = game.Run.Distance;
            game.Advance(.4f,1);
            Assert.AreEqual(at,game.Run.Distance);
            yield return Press(Copy.Resume);
            Assert.IsTrue(game.Playing);
            game.SendMessage("OnApplicationPause",true);
            Assert.IsTrue(game.Paused);
            yield return Press(Copy.Restart);
            Assert.AreEqual(before,game.Stats.games);
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 80 && !game.Run.Finished; j++) game.Advance(.04f,1);
                Assert.IsTrue(game.Run.Finished);
                Assert.AreEqual(before + i + 1,game.Stats.games);
                var impact = game.CameraRig.sled.position;
                game.Advance(.37f,0);
                Assert.Greater(Vector3.Distance(impact,game.CameraRig.sled.position),.25f);
                game.Advance(.72f,0);
                Assert.AreEqual(before + i + 1,game.Stats.games);
                yield return Press(Copy.SlideRetry);
                Assert.AreEqual(0,game.Tutorial);
                Assert.AreEqual(audio,Object.FindObjectsByType<AudioSource>().Length);
                Assert.LessOrEqual(Object.FindObjectsByType<MeshFilter>().Length,meshes+1);
            }
            game.TogglePause();
            yield return Press(Copy.SlideMenu);
            yield return Press(Copy.Stats);
            yield return Press(Copy.Back);
            yield return Press(Copy.Back);
            yield return WaitForScene("ArcadeRoom");
        }

        [UnityTest]
        public IEnumerator SlideSeedAtThirtyAndSixtyHertzAndScarfRemoval()
        {
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("SausageSlide");
            var game = Object.FindAnyObjectByType<SlideController>();
            game.SaveRecords = false;
            game.Stats.trained = true;
            game.CameraRig.dog.WearScarf(false);
            Assert.IsFalse(game.CameraRig.dog.scarf.gameObject.activeSelf);
            game.CameraRig.dog.WearScarf(true);
            game.BeginSeed(257);
            float Axis()
            {
                var run = game.Run;
                if (run.Distance < 13.95f)
                    return (-1.12f - run.X - .12f*run.Lateral)*.32f;
                if (run.Next.Style == Feature.Branch && run.Next.Mark - run.Distance < run.Speed*.42f) run.Duck();
                var section = run.Trail.At(run.Distance);
                if (section.Mark < run.Distance) section = run.Trail.At(section.End+.02f);
                return Mathf.Clamp((section.Gate - run.X - .12f*run.Lateral)*.32f,-1,1);
            }
            for (int i = 0; i < 450; i++) game.Advance(1f/30,Axis());
            float distance = game.Run.Distance, x = game.Run.X;
            int points = game.Run.Score.Points;
            int treats = game.Run.Score.Biscuits;
            Assert.GreaterOrEqual(treats, 3);
            Assert.Greater(distance,245);
            game.BeginSeed(257);
            for (int i = 0; i < 450; i++)
            {
                float axis = Axis();
                game.Advance(1f/60,axis);
                game.Advance(1f/60,axis);
            }
            Assert.AreEqual(treats,game.Run.Score.Biscuits);
            Assert.AreEqual(distance,game.Run.Distance,.001f);
            Assert.AreEqual(x,game.Run.X,.001f);
            Assert.AreEqual(points,game.Run.Score.Points);
            var json = JsonUtility.ToJson(new SlideStats { games = 23, totalDistance = 40000123, bestChain = 24 });
            var copy = JsonUtility.FromJson<SlideStats>(json);
            Assert.AreEqual(40000123,copy.totalDistance);
            Assert.AreEqual(24,copy.bestChain);
        }
    }
}
