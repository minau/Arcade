using System;
using System.IO;
using Arcade.Core;
using Arcade.SausageSlide;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Editor
{
    public static class SlidePreview
    {
        public static void Batch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException();
            EditorSceneManager.OpenScene(RoomGenerator.SlideScene);
            var prior = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(0,true);
            var game = Object.FindAnyObjectByType<SlideController>();
            game.SaveRecords = false;
            game.Setup(new SlideStats());
            var canvas = game.Hud.Canvas;
            var camera = Camera.main;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            Directory.CreateDirectory("Logs/Previews/Slide");
            void Shot(string name,int w = 900,int h = 1950)
            {
                RoomPreview.Capture(camera,"Slide/"+name,w,h,() =>
                {
                    game.Resize(w,h,new Rect(0,h*.038f,w,h*.907f));
                    game.CameraRig.ResetShot();
                    game.Advance(0,0);
                });
            }

            game.Advance(.46f,0);
            Shot("Menu");
            Shot("TabletMenu",1024,1366);
            game.BeginSeed(457);
            Shot("Tutorial");
            game.Advance(.12f,-.21f);
            game.Advance(.12f,0);
            var run = game.Run;
            Shot("Biscuits");
            Shot("BiscuitsTablet",1024,1366);
            bool shot = false, middle = false, flying = false, cliff = false;
            bool branch = false, chair = false, crouched = false, rare = false, gap = false;
            bool jump = false, curve = false, ramp = false, normal = false, ice = false, expert = false;
            for (int i = 0; i < 6500 && !run.Finished; i++)
            {
                var section = run.Trail.At(run.Distance);
                var target = section.Mark < run.Distance ? run.Trail.At(section.End+.02f) : section;
                float steer = Mathf.Clamp((target.Gate - run.X - .12f*run.Lateral)*.32f,-1,1);
                if (run.Distance < 13.95f)
                    steer = Mathf.Clamp((-1.12f - run.X - .12f*run.Lateral) * .32f,-1,1);
                if (run.Distance > 152 && run.Distance < 192)
                    steer = Mathf.Clamp((-2 - run.X - .12f*run.Lateral) * .36f,-1,1);
                if (target.Style == Feature.Branch && target.Mark - run.Distance < run.Speed*.42f) run.Duck();
                game.Advance(1f/30,steer);
                if (target.Shot && run.ShotProgress(target) > .71f && run.Distance < target.Mark)
                {
                    if (run.Suspended && !flying) { Shot("CableShot"); flying = true; }
                    if (!run.Suspended && !shot) { Shot("Snowball"); shot = true; }
                }
                if (!middle && target.LiftGate == 2 && target.Mark-run.Distance < 13)
                {
                    Shot("CenterLane");
                    Shot("CenterTablet",1024,1366);
                    middle = true;
                }
                if (!cliff && target.CliffSide != 0 && target.Mark-run.Distance < 30)
                {
                    Shot("Cliff");
                    cliff = true;
                }
                if (!branch && target.Style == Feature.Branch && target.Mark-run.Distance < 13)
                {
                    Shot("Branch");
                    branch = true;
                }
                if (!crouched && run.Ducking && target.Mark-run.Distance < 3)
                {
                    Shot("Duck");
                    crouched = true;
                }
                if (!chair && run.Suspended && target.Style == Feature.Lift && target.Mark-run.Distance < 15)
                {
                    Shot("Chairlift");
                    Shot("ChairTablet",1024,1366);
                    chair = true;
                }
                if (!gap && run.Airborne && run.Distance > 104) { Shot("Gap"); gap = true; }
                if (!rare && target.BiscuitCount > 0 && target.Biscuits[target.BiscuitCount-1].Power != TreatPower.None &&
                    target.Mark-run.Distance < 5)
                {
                    Shot("Rare");
                    rare = true;
                }
                if (i == 21) Shot("Pickup");
                if (i == 320)
                {
                    if (run.Score.DoubleLeft <= 0) throw new InvalidOperationException("Expected purple biscuit");
                    Shot("Double");
                }
                if (i == 66) Shot("Slalom");
                if (!ramp && section.Style == Feature.Ramp && section.Mark - run.Distance < 13)
                {
                    Shot("Ramp");
                    ramp = true;
                }
                if (!jump && run.Airborne && run.Height > 1.87f) { Shot("Jump"); jump = true; }
                if (!normal && run.Distance > 257 && target.Count > 0 && target.Mark - run.Distance < 16)
                {
                    Shot("Run");
                    Shot("Compact",750,1334);
                    Shot("Tablet",1024,1366);
                    game.TogglePause();
                    Shot("Pause");
                    game.TogglePause();
                    normal = true;
                }
                if (!curve && Mathf.Abs(run.Ground.Turn) > .21f && Mathf.Abs(steer) > .4f)
                {
                    Shot("Curve");
                    curve = true;
                }
                if (!ice && section.Style == Feature.Ice && section.Mark - run.Distance < 18) { Shot("Ice"); ice = true; }
                if (!expert && run.Distance > 3000 && target.Count >= 2 && target.Mark-run.Distance < 16)
                {
                    Shot("Expert");
                    expert = true;
                }
                if (curve && expert && ice && rare) break;
            }
            if (!shot || !middle || !flying || !cliff || !chair || !branch || !crouched || !gap || !jump || !normal || !curve || !ramp || !expert || !ice)
                throw new InvalidOperationException($"Missing capture {jump} {normal} {curve} {ramp} {expert} {ice} at {run.Distance} {run.Loss}");
            while (!run.Finished) game.Advance(1f/60,1);
            game.Advance(SlideCamera.LossDuration+.72f,0);
            Shot("Record");
            Shot("TabletResult",1024,1366);
            for (int i = 0; i < 24; i++) game.Advance(1f/60,0);
            Shot("Celebrate");
            game.BeginSeed(3);
            for (int i = 0; i < 360 && !run.Finished; i++)
            {
                game.Advance(1f/60,-1);
                if (run.Spinning && run.SpinPhase > .35f && run.SpinPhase < .38f) Shot("Spin");
            }
            game.Advance(SlideCamera.LossDuration+.78f,0);
            Shot("Finish");
            game.BeginSeed(457);
            while (!run.Finished && run.Distance < 115)
            {
                float aim = run.Distance < 63 ? run.Next.Gate : -2.54f;
                game.Advance(1f/30,Mathf.Clamp((aim-run.X-.12f*run.Lateral)*.32f,-1,1));
            }
            if (run.Loss != SlideLoss.Ravine) throw new InvalidOperationException("Missed gap test");
            game.Advance(.58f,0);
            Shot("Fall");
            game.Advance(SlideCamera.LossDuration+.15f,0);
            Shot("Ravine");
            game.BeginSeed(457);
            for (int i = 0; i < 240 && !run.Finished; i++) game.Advance(1f/30,0);
            if (run.Loss != SlideLoss.Pine) throw new InvalidOperationException("Expected pine impact");
            game.Advance(.27f,0);
            Shot("Impact");
            game.BeginSeed(457);
            for (int i = 0; i < 620 && !run.Finished; i++)
            {
                var next = run.Next;
                if (next.Style == Feature.Branch && next.Mark-run.Distance < run.Speed*.42f) run.Duck();
                float axis = Mathf.Clamp((next.Gate-run.X-.12f*run.Lateral)*.32f,-1,1);
                float before = run.Distance;
                game.Advance(1f/30,run.Distance > 248 ? 1 : axis);
                if (before < 261 && run.Distance >= 261) Shot("CliffApproach");
            }
            if (run.Loss != SlideLoss.Cliff) throw new InvalidOperationException($"Expected cliff {run.Distance} {run.Loss}");
            game.Advance(.64f,0);
            Shot("CliffFall");
            QualitySettings.SetQualityLevel(prior,true);
        }
    }
}
