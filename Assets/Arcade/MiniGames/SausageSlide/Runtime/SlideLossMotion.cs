using Arcade.Core;
using Arcade.Mascot;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.SausageSlide
{
    public sealed partial class SlideCamera
    {
        public const float LossDuration = 1.06f;

        // The simulation and the score stop on contact. Continue the motion in
        // the frozen section so that the player can see what ended the run.
        void DrawLoss(SlideRun run, float time, float elapsed)
        {
            Vector3 lip = world.Position(run.Ground,run.Distance,run.X);
            float t = Clamp01(elapsed/LossDuration);
            float side = run.X > 0 ? 1 : -1;
            var view = lens.transform;
            float yaw = Atan(run.Ground.Turn)*Rad2Deg;
            Quaternion frame = Quaternion.Euler(0,yaw,0);
            dog.pennant.gameObject.SetActive(true);
            world.Scarf(run,dog.pennant);
            var position = lip;
            Vector3 eye;
            if (run.Falling)
            {
                bool lateral = run.Loss != SlideLoss.Ravine;
                float fall = 9.81f * elapsed * elapsed;
                float travel = Min(run.Speed * .41f,7) * elapsed;
                position += frame * new Vector3(lateral ? side*(.17f+4.05f*elapsed) : run.Lateral*.17f*t,
                    .11f + elapsed*.91f - fall + travel*run.Ground.Grade, travel);
                sled.rotation = frame * Quaternion.Euler(13 + t*98,side*t*52,side*t*81);
                dog.Pose(DogPose.Jump,time,1,-side*.54f);
                dog.spine.localPosition += Vector3.up * (.48f*Sin(t*PI));
                dog.head.localRotation *= Quaternion.Euler(-32*t,0,9*Sin(16*t));
                for (int i = 0; i < dog.feet.Length; i++)
                    dog.feet[i].localRotation *= Quaternion.Euler(32*Sin(25*t + i*PI*.5f),0,0);
                // Move out over the lip before descending, keeping the snow bank visible.
                eye = lip + frame * new Vector3(lateral ? side*(1+4*t) : side*(.22f+2.42f*t),
                    5.3f-2.55f*t, lateral ? travel-5.8f : -5.3f+9.4f*t);
                world.Shadow.gameObject.SetActive(false);
                world.ShowStars(position,0,time);
            }
            else
            {
                float bounce = Max(0,1 - elapsed/.69f);
                float rise = .87f * Abs(Sin(elapsed*PI*2.7f))*bounce;
                float recoil = 1 - Exp(-elapsed*9);
                float drop = Max(0,run.Height-9.81f*elapsed*elapsed);
                position += new Vector3(-side*.91f*recoil,.04f+rise+drop,-.81f-1.6f*recoil);
                sled.rotation = frame * Quaternion.Euler(12-35*Sin(13*t)*bounce,
                    side*124*SmoothStep(0,1,t*1.35f),side*35*Sin(t*12)*bounce);
                dog.Pose(t < .65f ? DogPose.Surprise : DogPose.SnowDive,time,0,-side*.3f,Max(0,(t-.65f)*2));
                dog.spine.localScale = Vector3.Scale(dog.spine.localScale,
                    new Vector3(1,1 - .27f*Max(0,1-t*6),1));
                dog.head.localRotation *= Quaternion.Euler(29*Sin(t*17)*bounce,0,14*Sin(t*21)*bounce);
                world.ShowStars(position,Clamp01((1-t)*4),time);
                world.Shadow.position = position - Vector3.up*(rise+drop);
                eye = position + frame * new Vector3(-side*2.4f*t,4.1f-t,-5.9f+1.6f*t);
                eye += new Vector3(Sin(83*t),Cos(58*t),0)*(.175f*Exp(-9*t));
            }
            sled.position = position;
            view.position = eye;
            view.LookAt(position + Vector3.up*.71f);
            lens.fieldOfView = Lerp(68,56,t);
        }
    }
}
