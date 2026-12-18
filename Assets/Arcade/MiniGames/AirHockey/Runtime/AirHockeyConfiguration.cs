using System;
using UnityEngine;

namespace Arcade.AirHockey
{
    public enum Mode { Easy, Normal, Hard, Local, Network }

    [Serializable]
    public struct Opponent
    {
        [Range(.02f, .5f)] public float reaction;
        [Min(1)] public float speed;
        [Range(0, 1)] public float prediction;
        [Range(0, 1)] public float error;
        [Range(0, 1)] public float bankChance;
        [Range(0, 1)] public float aggression;
        public Opponent(float delay, float speed, float prediction, float error, float bank, float attack)
        {
            reaction = delay;
            this.speed = speed;
            this.prediction = prediction;
            this.error = error;
            bankChance = bank;
            aggression = attack;
        }
    }

    [CreateAssetMenu(menuName = "Arcade/Air Hockey")]
    public sealed class AirHockeyConfiguration : ScriptableObject
    {
        [Header("Geometry • regenerate the table after editing dimensions")]
        [Range(4, 9)] public float width = 6;
        [Range(8, 15)] public float length = 10.15f;
        [Range(1.4f, 3.8f)] public float goalWidth = 2.64f;
        [Range(.14f, .38f)] public float puckRadius = .235f;
        [Range(.32f, .64f)] public float malletRadius = .475f;
        [Range(.13f, .24f)] public float postRadius = .14f;
        [Range(.25f, .9f)] public float corner = .46f;
        [Header("Simulation • metres, seconds, kilograms")]
        [Range(90, 240)] public int frequency = 120;
        [Range(.012f, .1f)] public float mass = .032f;
        [Range(.1f, .6f)] public float malletMass = .285f;
        [Range(0, .15f)] public float friction = .016f;
        [Range(.5f, 1)] public float restitution = .955f;
        [Range(.5f, 1)] public float strikeRestitution = .77f;
        [Range(0, .45f)] public float damping = .105f;
        [Range(6, 35)] public float puckSpeed = 14.8f;
        [Range(4, 24)] public float malletSpeed = 14.5f;
        [Range(1, 8)] public float grabSpeed = 4.8f;
        [Range(.5f, 5)] public float stuckSeconds = 1.65f;
        [Range(.1f, 1)] public float stuckSpeed = .28f;
        [Range(1, 5)] public float releaseSpeed = 2.25f;
        [Header("Match")]
        [Range(1, 21)] public int winningScore = 7;
        [Range(.3f, 6)] public float countdown = 3;
        [Range(.45f, 4)] public float goalDelay = 1.3f;
        [Range(.25f, 2)] public float serveDelay = .72f;
        [Range(.4f, 2.4f)] public float serveSpeed = 1.2f;
        [Range(.5f, .82f)] public float startFraction = .72f;
        [Header("Opponent")]
        public Opponent easy = new(.225f, 4, .28f, .61f, .03f, .42f);
        public Opponent normal = new(.15f, 6.15f, .64f, .45f, .23f, .74f);
        public Opponent hard = new(.096f, 7.3f, .86f, .21f, .23f, .74f);
        [Header("Feedback")]
        [Range(0, 1.5f)] public float effects = 1;
        [Range(0, 1)] public float hapticStrength = .75f;
        [Range(.06f, .4f)] public float hapticCooldown = .14f;
        public float X => width * .5f;
        public float Z => length * .5f;
        public float Mouth => goalWidth * .5f;
        public float Step => 1f / frequency;
        public Opponent Level(Mode mode) => mode switch { Mode.Easy => easy, Mode.Hard => hard, _ => normal };

        void OnValidate()
        {
            goalWidth = Mathf.Min(goalWidth, width - 2 * (corner + postRadius + .1f));
            length = Mathf.Max(length, width + 1);
            grabSpeed = Mathf.Min(grabSpeed, malletSpeed);
        }
    }
}
