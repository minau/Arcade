using Arcade.Core;
using Arcade.Mascot;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.SausageSlide
{
    public sealed partial class SlideCamera : MonoBehaviour
    {
        public Camera lens;
        public Transform sled;
        public DachshundRig dog;
        public SnowWorld world;
        public SlideConfiguration config;
        float turn, look, x, height, pitch, lean, crouch;
        bool snap;
        float cheer;
        public void Reward(bool complete) => cheer = complete ? .48f : .19f;
        public void ResetShot() { snap = true; cheer = crouch = 0; }

        public void Draw(SlideRun run, float dt, float time, bool display, bool record, float end)
        {
            bool replayLoss = run.Finished && end < LossDuration;
            world.Refresh(run,false,replayLoss);
            if (replayLoss)
            {
                DrawLoss(run,time,end);
                return;
            }
            end = Max(0,end - LossDuration);
            float speed = display || run.Finished ? 0 : run.Speed / config.tuning.maxSpeed;
            var ground = run.Ground;
            var floor = world.Position(ground,run.Distance,run.X);
            float t = snap ? 1 : 1 - Exp(-dt * 12f);
            float yaw = Atan(ground.Turn) * Rad2Deg;
            float steer = run.Steer;
            lean = Lerp(lean, display || run.Finished ? 0 : steer, t);
            float drift = run.Lateral * .84f;
            float angle = display || run.Finished ? 0 : Clamp(lean * 16 + drift, -25, 25);
            float slope = -Atan(ground.Grade) * Rad2Deg;
            float air = run.Airborne ? -run.Lift * 1.88f : run.Height > 0 ? -15 * Sqrt(run.Height) : 0;
            float bump = run.Impact * run.Impact;
            float bounce = run.Finished ? 0 : Sin(time*27) * .009f * speed;
            if (run.Finished)
            {
                if (run.Loss == SlideLoss.Ravine)
                    floor = world.Position(run.Trail.Sample(run.Distance - 5),run.Distance - 5,0);
                else floor.x -= run.X * .57f;
            }
            sled.position = floor + Vector3.up * (.045f + (run.Finished ? 0 : run.Height) + bounce);
            float swing = run.Suspended && !run.Finished ? run.X * 5.4f : 0;
            sled.rotation = Quaternion.Euler(slope + air, yaw + angle, swing - lean * 9 + bump * 4);
            if (run.Finished) world.Shadow.position = floor + Vector3.up * .053f;
            float spin = run.SpinPhase;
            if (run.Spinning && !run.Finished)
            {
                float wobble = Sin(spin*PI);
                sled.rotation *= Quaternion.Euler(8*wobble,run.SpinSide * 360*SmoothStep(0,1,spin),
                    run.SpinSide*26*Sin(spin*PI*3)*wobble);
                sled.position += Vector3.up * (.118f*wobble);
            }
            world.ShowStars(sled.position,run.Finished ? 0 : .74f*Sin(spin*PI),time);
            var pose = display ? DogPose.Waiting :
                run.Finished ? end < .95f || !record ? DogPose.SnowDive : DogPose.Celebrate :
                run.Airborne ? DogPose.Jump : run.Spinning || run.Impact > .66f ? DogPose.Surprise :
                run.Impact > .1f ? DogPose.Land : DogPose.Drive;
            crouch = MoveTowards(crouch,run.Ducking && !run.Finished ? 1 : 0,snap ? 1 : dt*13);
            dog.Pose(pose, time, speed, lean, run.Finished ? end : 1 - run.Impact);
            if (!display && !run.Finished && cheer > 0)
            {
                dog.Wag(time, Mathf.Min(1,cheer*5));
                cheer = Max(0,cheer - dt);
            }

            if (crouch > 0)
            {
                dog.spine.localPosition -= Vector3.up * (.214f*crouch);
                dog.spine.localScale = Vector3.Scale(dog.spine.localScale,new Vector3(1,1-.42f*crouch,1));
                dog.head.localRotation *= Quaternion.Euler(22*crouch,0,0);
                dog.tail.localRotation *= Quaternion.Euler(-33*crouch,0,0);
            }
            dog.pennant.gameObject.SetActive(!run.Suspended || run.Finished);
            world.Scarf(run,dog.pennant);
            var view = lens.transform;
            if (display || run.Finished)
            {
                // Face the player on the results screen even if a pine is at the impact point.
                float zoom = Max(display ? 1.27f : 1.53f, .682f / lens.aspect);
                float orbit = display ? Sin(time*.56f)*.41f : .04f;
                Vector3 target = sled.position + Vector3.up * (display ? .74f : .19f) + sled.forward * .08f;
                view.position = target + Quaternion.Euler(0,yaw,0) * new Vector3(2.27f + orbit,.78f,3.70f - orbit) * zoom;
                view.LookAt(target);
                lens.fieldOfView = 53;
                return;
            }

            var ahead = run.Trail.Sample(run.Distance + 12);
            float direction = Atan((ahead.X - ground.X) / 12) * Rad2Deg;
            turn = Lerp(turn, yaw, t);
            look = Lerp(look, direction * .32f + yaw * .68f, t);
            float width = Max(1,.454f / lens.aspect);
            float follow = config.followDistance * width + .24f * run.Height;
            x = Lerp(x, run.X, t);
            height = Lerp(height, config.cameraHeight + 1.5f + run.Height * .95f + .55f * (width - 1), t);
            float rise = (ahead.Y - ground.Y) / 12;
            pitch = Lerp(pitch, 11.7f - 19 * rise + bump * .63f + (run.Suspended ? -4 : run.Height), t);
            float offset = Clamp(run.X - x, -.56f, .56f);
            var back = Quaternion.Euler(0,turn,0) * Vector3.back * follow;
            view.position = floor + back + new Vector3(-offset,height + .025f * speed * Sin(time*6),0);
            view.rotation = Quaternion.Euler(pitch, look + offset * 3.2f + lean * 1.8f, -lean * 1.37f);
            lens.fieldOfView = Lerp(lens.fieldOfView, config.fieldOfView + speed * 7.4f + run.Height * 1.23f, t);
            snap = false;
        }
    }
}
