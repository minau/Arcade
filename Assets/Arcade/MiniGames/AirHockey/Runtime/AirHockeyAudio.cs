using System;
using Arcade.Sound;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.AirHockey
{
    internal sealed class AirHockeyAudio : IDisposable
    {
        readonly ArcadeAudio bus;
        readonly AirHockeyConfiguration c;
        readonly AudioClip rail, stick, goal, ready, start, win, loss;
        float nextImpact, nextPulse;

        public AirHockeyAudio(ArcadeAudio audio, AirHockeyConfiguration config)
        {
            bus = audio;
            c = config;
            rail = Notes(.073f, 396);
            stick = Notes(.106f, 226);
            goal = Notes(.092f, 523, 659, 784, 1047);
            ready = Notes(.103f, 587);
            start = Notes(.082f, 784, 1175);
            win = Notes(.129f, 523, 659, 784, 988, 1047, 1319);
            loss = Notes(.162f, 392, 330, 294, 220);
        }

        static AudioClip Notes(float seconds, params int[] notes)
        {
            const int rate = 22050;
            int length = (int)(rate * seconds);
            var samples = new float[length * notes.Length];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)(i % length) / rate;
                float angle = 2 * PI * notes[i / length] * t;
                if (notes.Length == 1) angle *= 1 + .17f * Exp(-t * 48);
                samples[i] = .34f * (Sin(angle) + .35f * Sin(angle * 2.013f) + .21f * Sin(angle * 3.94f)) *
                    Min(1, t * 1200) * Exp(-5 * t / seconds);
            }
            var clip = AudioClip.Create("Air Hockey", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Impact(float speed, bool mallet)
        {
            float power = Clamp01(speed / c.puckSpeed);
            float now = Time.unscaledTime;
            if (now < nextImpact) return;
            nextImpact = now + .032f;
            bus.Effect(mallet ? stick : rail, .23f + power * .69f, .83f + .41f * power);
            if (now >= nextPulse && power > (mallet ? .35f : .73f))
            {
                bus.Pulse(c.hapticStrength * power);
                nextPulse = now + c.hapticCooldown;
            }
        }

        public void Tick(bool go) => bus.Effect(go ? start : ready, .68f);
        public void Goal()
        {
            bus.Effect(goal, .88f);
            bus.Pulse(c.hapticStrength);
            nextPulse = Time.unscaledTime + .36f;
        }
        public void Finish(bool victory)
        {
            bus.Effect(victory ? win : loss, 1);
            if (victory) bus.Pulse(c.hapticStrength);
        }
        public void Dispose()
        {
            foreach (var clip in new[] { rail, stick, goal, ready, start, win, loss }) UnityEngine.Object.Destroy(clip);
        }
    }
}
