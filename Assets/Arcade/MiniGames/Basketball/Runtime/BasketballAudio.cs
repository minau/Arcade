using System;
using Arcade.Sound;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.Basketball
{
    public sealed class BasketballAudio : IDisposable
    {
        public enum Sound { Throw, Ramp, Board, Rim, Net, Basket, Swish, Combo, Count, Warning, Horn, Record }
        readonly ArcadeAudio bus;
        readonly BasketballConfiguration c;
        readonly AudioClip[] clips = new AudioClip[12];
        float pulseTime, hitTime;

        public BasketballAudio(ArcadeAudio audio, BasketballConfiguration config)
        {
            bus = audio;
            c = config;
            int[] frequencies = { 200, 125, 172, 740, 460, 524, 790, 660, 540, 920, 208, 784 };
            var random = new System.Random(238);
            for (int n = 0; n < clips.Length; n++)
            {
                const int rate = 22050;
                var kind = (Sound)n;
                float duration = kind == Sound.Record ? .76f : kind == Sound.Horn || kind == Sound.Combo ? .44f : .23f;
                var data = new float[(int)(rate * duration)];
                float filtered = 0;
                for (int i = 0; i < data.Length; i++)
                {
                    float t = (float)i / rate, f = 2 * PI * frequencies[n], a = t * f;
                    float noise = (float)random.NextDouble() * 2 - 1;
                    filtered = .68f * filtered + .32f * noise;
                    float note = kind switch
                    {
                        Sound.Throw => filtered * 2.4f * Sin(PI * t / duration),
                        Sound.Net => noise * .78f * (.64f + .34f * Sin(129 * t)),
                        Sound.Rim => (Sin(a) + .4f * Sin(a * 2.73f) + .27f * Sin(a * 4.08f)) * Exp(-16 * t),
                        Sound.Board or Sound.Ramp => (Sin(a + 2.1f * Sin(57 * t)) + .39f * filtered) * Exp(-24 * t),
                        Sound.Horn => .54f * (Sin(a) + .53f * Sin(a * 1.032f) + .32f * Sin(a * 3)),
                        Sound.Combo or Sound.Record => Sin(a * Pow(2, Floor(t * 5 / duration) * .19f)) * (.63f - .37f * Cos(t * 10 * PI / duration)),
                        _ => (Sin(a) + .39f * Sin(a * 1.5f)) * Exp(-11 * t)
                    };
                    data[i] = note * .32f * Min(1, t * 280) * (1 - t / duration);
                }
                var clip = clips[n] = AudioClip.Create(kind.ToString(), data.Length, 1, rate, false);
                clip.SetData(data, 0);
            }
        }

        public void Play(Sound sound, float gain = 1, float pulse = 0, float pitch = 1)
        {
            bus.Effect(clips[(int)sound], gain, pitch);
            if (pulse == 0 || Time.unscaledTime < pulseTime) return;
            bus.Pulse(c.hapticStrength * pulse);
            pulseTime = Time.unscaledTime + c.hapticCooldown;
        }

        public void Impact(Surface kind, float speed)
        {
            if (Time.unscaledTime < hitTime) return;
            hitTime = Time.unscaledTime + .061f;
            var sound = kind == Surface.Rim ? Sound.Rim : kind == Surface.Board ? Sound.Board : Sound.Ramp;
            float v = Clamp01(speed / 5);
            Play(sound, v * .75f, v > .65f ? .38f * v : 0, .9f + v * .23f);
        }

        public void Dispose()
        {
            foreach (var clip in clips) UnityEngine.Object.Destroy(clip);
        }
    }
}
