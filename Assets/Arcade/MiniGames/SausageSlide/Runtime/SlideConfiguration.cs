using Arcade.Core;
using UnityEngine;

namespace Arcade.SausageSlide
{
    [CreateAssetMenu(menuName = "Arcade/Sausage Slide")]
    public sealed class SlideConfiguration : ScriptableObject
    {
        public SlideTuning tuning = new();
        [Tooltip("0 generates a fresh course on each run.")] public int fixedSeed;
        public float followDistance = 6.05f, cameraHeight = 3.55f, fieldOfView = 64;
    }
}
