using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.Mascot
{
    public enum DogPose { Rest, Waiting, Excited, Drive, Left, Right, Jump, Land, Surprise, Celebrate, SnowDive }

    // Local +Z points towards the nose. A game supplies pose and time, so pauses
    // and previews need neither an Animator state machine nor a physics scene.
    public sealed class DachshundRig : MonoBehaviour
    {
        public Transform spine, head, eyes, earsLeft, earsRight, tail, tongue, scarf, pennant, fringe;
        public Transform[] feet;
        public GameObject startled, smile, snow;
        public DogPose Current { get; private set; }

        public void WearScarf(bool visible) => scarf.gameObject.SetActive(visible);

        public void Pose(DogPose pose, float time, float speed = 0, float turn = 0, float phase = 0)
        {
            Current = pose;
            float wave = Sin(time * 4.3f);
            float wag = Sin(time * (pose == DogPose.Rest ? 4 : 12));
            float sway = Sin(time * 2.4f);
            bool show = pose is DogPose.Celebrate or DogPose.Excited;
            bool flop = pose == DogPose.SnowDive;
            bool air = pose == DogPose.Jump;
            bool surprised = pose == DogPose.Surprise || air || flop && phase < .7f;
            float jump = show ? Abs(wag) * .17f : 0;
            float perk = pose == DogPose.Waiting ? Max(0, Sin(time * 3.2f)) : 0;
            float squash = pose == DogPose.Land ? .21f * (1 - Clamp01(phase)) : 0;
            float lean = pose == DogPose.Left ? -1 : pose == DogPose.Right ? 1 : turn;
            float idle = pose is DogPose.Waiting or DogPose.Rest ? 1 : 0;
            float pop = flop ? SmoothStep(0, 1, (phase - .23f) * 2.1f) : 0;
            float dive = flop ? 1 - pop : 0;
            spine.localPosition = new Vector3(.054f * lean, .46f + .015f * wave + jump + .037f * perk - squash * .56f
                - dive * .41f + .10f * pop, 0);
            spine.localScale = new Vector3(1 + .26f * squash, 1 - squash + wave * .015f, 1);
            spine.localRotation = Quaternion.Euler((air ? -10 : 0) + dive * 24 - pop * 8 + squash * 34,
                0, -lean * 14 + (flop ? 13 : 0));
            head.localRotation = Quaternion.Euler(-9 * idle + wave * 3 - (show ? 9 : 0) - (surprised ? 9 : 0),
                sway * 11 * idle + lean * 31 + (flop ? 14 : 0), 9 * wave * idle - perk * 4 + 12 * pop * wag - 7 * lean);
            float blink = Clamp01((Sin(time * 2.1f + 2.3f) - .976f) * 44);
            eyes.localScale = new Vector3(1, surprised ? 1.17f : 1 - .93f * blink, 1);
            smile.SetActive(!surprised);
            startled.SetActive(surprised);
            snow.SetActive(flop && phase > .35f);
            tongue.localRotation = Quaternion.Euler(9 + wag * 8 + speed * 11, 0, sway * 8);
            float ears = speed * 46 + (air ? 26 : 0) + jump * 58 + 7 * wag + 12 * perk;
            earsLeft.localRotation = Quaternion.Euler(ears, 9 + lean * 9, -7 - ears * .24f);
            earsRight.localRotation = Quaternion.Euler(ears + 5 * wave, -9 + lean * 9, 7 + ears * .24f);
            tail.localRotation = Quaternion.Euler(-12 + 10 * wave, wag * 42, 0);
            for (int i = 0; i < feet.Length; i++)
                feet[i].localRotation = Quaternion.Euler((i < 2 ? -1 : 1) * (air ? 38 : jump * 89), 0, (i % 2 == 0 ? -1 : 1) * (air ? 23 : 0));
            Wind(time, speed, lean);
        }

        public void Wag(float time, float joy)
        {
            tail.localRotation = Quaternion.Euler(13, Sin(time * 29) * 55, 0);
            head.localRotation *= Quaternion.Euler(-9 * joy, 0, 7 * Sin(time * 19) * joy);
            earsLeft.localRotation *= Quaternion.Euler(12 * joy, 0, -14 * joy);
            earsRight.localRotation *= Quaternion.Euler(12 * joy, 0, 14 * joy);
        }

        public void Wind(float time, float speed, float turn)
        {
            float flutter = Sin(14 * time) * (5 + 6 * speed);
            pennant.localRotation = Quaternion.Euler(3 + 22 * speed + flutter * .52f,
                -28 + turn * 18 + 5 * Cos(time * 6), 24 + 16 * turn);
            fringe.localRotation = Quaternion.Euler(-38 + speed * 28 + flutter,
                10 + Sin(time * 8) * 8, 8 + flutter);
        }
    }
}
