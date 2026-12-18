using System;
using UnityEngine;

namespace Arcade.Pinball
{
    // Cosmetic references only. Simulated dimensions and collision shapes live in PinballLayout.
    [CreateAssetMenu(menuName = "Arcade/Pinball theme")]
    public sealed class PinballTheme : ScriptableObject
    {
        public string id = "pinball.neon-galaxy";
        [Serializable]
        public struct Part
        {
            public string slot, id;
            public Mesh mesh;
            public Material material;
        }

        public Part[] parts;
        public string cabinetId = "pinball.neon-galaxy.cabinet";
        public GameObject cabinet;
        public string animationId = "pinball.neon-galaxy.pulse";
        public AnimationCurve pulse = AnimationCurve.EaseInOut(0, 0, 1, 1);
        public string soundId = "pinball.neon-galaxy.synth";
        public AudioClip ambience;
        public AudioClip[] sounds = new AudioClip[14];
        [Range(.5f, 1.5f)] public float pitch = 1;
        public string lightId = "pinball.neon-galaxy.neon";
        public Color lightColor = new(1, .86f, .9f);
        [Range(0, 1)] public float particles = .9f;
    }
}
