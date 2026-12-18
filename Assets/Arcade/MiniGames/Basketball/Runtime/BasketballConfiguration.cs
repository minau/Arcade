using System;
using UnityEngine;

namespace Arcade.Basketball
{
    public enum Challenge { TimeTrial, Endless }

    // Geometric presets also used by the legacy statistics and physics regression tests.
    public enum Difficulty { Easy, Normal, Hard }

    [Serializable]
    public sealed class HoopProfile
    {
        [Range(.24f, .38f)] public float hoopRadius;
        [Range(2, 2.7f)] public float distance;
        [Range(.35f, 1.5f)] public float sensitivity;
        [Range(0, .48f)] public float travel;
        [Range(.2f, 4)] public float angularSpeed = 1.45f;

        public HoopProfile(float radius, float distance, float sensitivity, float travel = 0)
        {
            hoopRadius = radius;
            this.distance = distance;
            this.sensitivity = sensitivity;
            this.travel = travel;
        }
    }

    [CreateAssetMenu(menuName = "Arcade/Basketball")]
    public sealed class BasketballConfiguration : ScriptableObject
    {
        [Header("Match")]
        [Min(1)] public float duration = 60;
        [Min(0)] public float countdown = 1, finalWindow = 10;
        [Min(.5f)] public float resolution = 3, shotLimit = 3.6f;
        [Min(1)] public int basket = 2, swish = 3;
        [Min(0)] public int bonus = 1;
        [Min(1)] public int firstThreshold = 3, secondThreshold = 5, firstFactor = 2, secondFactor = 3;

        [Header("Endless · radians per second")]
        [Range(.05f, 1)] public float transitionTime = .2f;
        [Range(.1f, 1.5f)] public float firstSpeed = .55f;
        [Range(.05f, 1)] public float speedStep = .28f;
        [Range(.5f, 4)] public float maxSpeed = 2.23f;
        [Range(.1f, .48f)] public float endlessTravel = .39f;
        public float EndlessSpeed(int baskets)
        {
            int tier = baskets / 10;
            return tier == 0 ? 0 : Mathf.Min(maxSpeed, firstSpeed + (tier - 1) * speedStep);
        }

        [Header("Machine · metres")]
        public HoopProfile easy = new(.347f, 2.16f, .69f);
        public HoopProfile normal = new(.308f, 2.5f, 1);
        public HoopProfile hard = new(.297f, 2.5f, 1.04f, .43f);
        [Range(.015f, .04f)] public float rimTube = .023f;
        [Range(.12f, .19f)] public float radius = .157f;
        [Range(1, 8)] public int balls = 5, activeLimit = 5;
        [Min(.12f)] public float reload = .24f;
        [Min(.2f)] public float stuckTime = 1.25f;
        public const int Segments = 32;
        public const float HalfWidth = 1.12f, RimY = 1.58f, RimZ = 2.5f, Slope = .16f, RampOrigin = -.16f;
        public const float BoardZ = .445f, BoardWidth = 1.24f, BoardHeight = .8f, BoardY = .25f;
        public Vector3 Launch(Difficulty level) => new(0, .39f, RimZ - Profile(level).distance);
        public Vector3 Center(Difficulty level, float time)
        {
            var p = Profile(level);
            return new Vector3(p.travel * Mathf.Sin(time * p.angularSpeed), RimY, RimZ);
        }
        public HoopProfile Profile(Difficulty d) => d == Difficulty.Easy ? easy : d == Difficulty.Hard ? hard : normal;

        [Header("Physics · SI")]
        [Range(90, 180)] public int frequency = 120;
        [Range(.15f, 1)] public float mass = .59f;
        [Range(6, 14)] public float gravity = 9.81f;
        [Range(.01f, .7f)] public float friction = .22f;
        [Range(.05f, .9f)] public float rimBounce = .59f, boardBounce = .67f, floorBounce = .46f, wallBounce = .46f;
        [Range(0, .3f)] public float damping = .018f;
        [Range(7, 16)] public float speedLimit = 10;
        [Range(0, 15)] public float backspin = 6;
        public float Step => 1f / frequency;

        [Header("Swipe · fraction of screen and seconds")]
        [Range(.025f, .2f)] public float minSwipe = .062f;
        [Range(.15f, .65f)] public float neutralSwipe = .34f;
        [Range(.5f, 4)] public float neutralSpeed = 1.7f;
        [Range(.2f, 2)] public float gestureWindow = .85f;
        [Range(.1f, .6f)] public float startZone = .41f;
        [Range(.1f, .6f)] public float startWidth = .4f;
        [Range(0, 1)] public float speedWeight = .32f;
        [Range(.5f, 4)] public float horizontal = 2;
        [Range(.2f, 1.8f)] public float vertical = 1;
        [Range(.4f, 1)] public float minPower = .67f;
        [Range(1, 1.55f)] public float maxPower = 1.31f;
        [Range(.78f, 1.1f)] public float flightTime = .935f;
        public AnimationCurve response = new(new Keyframe(0, -.33f, .6f, .6f),
            new Keyframe(.65f, -.066f, .32f, .32f), new Keyframe(1, 0, .12f, .12f),
            new Keyframe(1.35f, .066f, .32f, .32f), new Keyframe(2, .31f, .45f, .45f));

        [Header("Feedback")]
        [Range(0, 1.5f)] public float effects = 1;
        [Range(0, 1)] public float hapticStrength = .72f;
        [Min(.06f)] public float hapticCooldown = .13f;
    }
}
