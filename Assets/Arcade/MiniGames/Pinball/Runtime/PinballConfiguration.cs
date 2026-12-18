using UnityEngine;

namespace Arcade.Pinball
{
    [CreateAssetMenu(menuName = "Arcade/Pinball settings")]
    public sealed class PinballConfiguration : ScriptableObject
    {
        [Header("Match")]
        [Range(1, 5)] public int balls = 3;
        [Min(0)] public float protection = 4;
        [Range(.2f, 3)] public float serveDelay = .62f;
        [Range(.2f, 2)] public float fullPull = .83f;
        [Range(.05f, .4f)] public float dragDistance = .16f;
        [Header("Playfield units and seconds")]
        [Range(120, 300)] public int frequency = 180;
        [Range(4, 12)] public float slopeDegrees = 6;
        [Range(50, 130)] public float gravity = 63;
        [Range(.13f, .18f)] public float radius = .167f;
        [Range(.01f, .25f)] public float rollingDrag = .087f;
        [Range(0, .15f)] public float friction = .038f;
        [Range(.5f, 1)] public float steel = .75f, rubber = .78f;
        [Range(12, 23)] public float launchMin = 14.7f;
        [Range(15, 28)] public float launchMax = 18.6f;
        [Range(16, 34)] public float speedLimit = 20;
        [Range(4, 18)] public float bumperKick = 8.6f, slingKick = 7.24f;
        [Range(1, 5)] public float jamDelay = 2.15f;
        [Header("Flippers")]
        [Range(-32, -14)] public float resting = -25;
        [Range(24, 42)] public float raised = 32;
        [Range(.04f, .12f)] public float upTime = .066f;
        [Range(.07f, .23f)] public float downTime = .108f;
        [Range(.5f, 1.25f)] public float strength = .81f;
        [Header("Scoring")]
        [Min(1)] public int bumper = 100, sling = 50, target = 250, lane = 500, mission = 2000;
        [Min(0)] public int comboStep = 25;
        [Range(2, 15)] public int comboCap = 8;
        [Range(.35f, 3)] public float comboWindow = .98f;
        [Range(1, 8)] public int maxFactor = 5;
        [Header("Feedback")]
        [Range(0, 1)] public float hapticStrength = .78f;
        [Range(.07f, .3f)] public float hapticDelay = .12f;

        public float Step => 1f / frequency;
        public float Acceleration => gravity * Mathf.Sin(slopeDegrees * Mathf.Deg2Rad);
    }
}
