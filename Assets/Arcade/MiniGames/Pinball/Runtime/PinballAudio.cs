using System;
using Arcade.Sound;
using UnityEngine;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace Arcade.Pinball
{
    public enum Chime { Launch, Flipper, Pop, Sling, Pad, Metal, Lane, Combo, Mission, Multiply, Drain, Record, End, Saved }

    public sealed class PinballAudio : IDisposable
    {
        const int Rate = 22050;
        readonly ArcadeAudio bus;
        readonly PinballConfiguration c;
        readonly PinballTheme theme;
        readonly AudioClip[] clips = new AudioClip[14];
        readonly bool[] owned = new bool[14];
        readonly float[] next = new float[14];
        float haptic;
        public bool Quiet { get; set; }

        public PinballAudio(ArcadeAudio audio, PinballConfiguration config, PinballTheme skin)
        {
            bus = audio;
            c = config;
            theme = skin;
            int[] notes = { 172, 115, 530, 290, 665, 1170, 880, 785, 587, 1047, 247, 740, 330, 480 };
            var random = new System.Random(730);
            for (int n = 0; n < clips.Length; n++)
            {
                if (n < skin.sounds.Length && skin.sounds[n]) { clips[n] = skin.sounds[n]; continue; }
                owned[n] = true;
                var kind = (Chime)n;
                float length = n >= 7 ? .48f : kind == Chime.Flipper ? .072f : .171f;
                var data = new float[(int)(Rate * length)];
                for (int i = 0; i < data.Length; i++)
                {
                    float t = i / (float)Rate, f = 2 * PI * notes[n], a = t * f;
                    float noise = (float)random.NextDouble() * 2 - 1;
                    float u = t / length;
                    float wave = kind switch
                    {
                        Chime.Launch => Sin(a * (1 + 1.7f * u)) + .43f * noise,
                        Chime.Flipper => (noise * .7f + Sin(a)) * Exp(-38 * t),
                        Chime.Pop => Sin(a + 3 * Sin(83 * t)) + .26f * Sin(2 * a),
                        Chime.Sling => Sin(a * (1.65f - u)),
                        Chime.Metal => Sin(a) + .4f * Sin(a * 2.7f),
                        Chime.Drain or Chime.End => Sin(a * (1 - .39f * u)) + .4f * Sin(.5f * a),
                        Chime.Lane or Chime.Pad => Sin(a) + .45f * Sin(1.5f * a),
                        _ => Sin(a * Pow(2,Floor(u * 4) * .205f)) * (.61f - .39f * Cos(8 * PI * u))
                    };
                    data[i] = wave * .305f * Min(1, t * 490) * (1 - u) * Exp(-1.3f * u);
                }
                clips[n] = Clip(kind.ToString(), data);
            }
        }

        static AudioClip Clip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public static AudioClip Ambience()
        {
            int[] keys = { 220, 330, 440, 523, 196, 294, 392, 494, 175, 262, 349, 440, 165, 247, 330, 392 };
            var data = new float[Rate * 8];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                int index = (int)(2 * t);
                float a = PI * keys[index] * (t % .5f);
                data[i] = .105f * Sin(a * 2) * Sin(2 * PI * (t % .5f))
                    + .088f * Sin(PI * keys[index / 4 * 4] * (t % 2)) * Sin(PI * .5f * (t % 2));
            }
            return Clip("Neon Galaxy", data);
        }

        public void Play(Chime kind, float volume = .85f, float pulse = 0, float pitch = 1)
        {
            int i = (int)kind;
            float now = Time.unscaledTime;
            if (now < next[i] || Quiet && kind == Chime.Flipper) return;
            next[i] = now + (kind == Chime.Metal ? .123f : .063f);
            bus.Effect(clips[i], volume, pitch * theme.pitch);
            if (now < haptic || pulse <= 0) return;
            bus.Pulse(c.hapticStrength * pulse);
            haptic = now + c.hapticDelay;
        }

        public void Dispose()
        {
            for (int i = 0; i < clips.Length; i++) if (owned[i]) Object.Destroy(clips[i]);
        }
    }
}
