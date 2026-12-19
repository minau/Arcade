using Arcade.Core;
using UnityEngine;

namespace Arcade.NeonReflex
{
    [CreateAssetMenu(menuName = "Arcade/Neon Reflex")]
    public sealed class ReflexConfiguration : ScriptableObject
    {
        public ReflexSettings rules = new();
        [Range(.80f, 1.03f)] public float touchRadius = .99f;
        [Range(.1f, .4f)] public float travel = .24f;
        [Range(0, .6f)] public float haptic = .19f;
    }
}
