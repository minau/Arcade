using System.Collections.Generic;
using Arcade.Persistence;
using Arcade.Room;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.Sound
{
    public sealed class ArcadeAudio : MonoBehaviour
    {
        const int Rate = 22050;
        readonly Dictionary<string, AudioClip> tones = new();
        AudioSource music, fx;
        AudioClip click;
        Preferences settings;

        public void Initialize(Preferences values, ArcadeMachine[] machines, AudioClip ambience = null)
        {
            settings = values;
            music = gameObject.AddComponent<AudioSource>();
            fx = gameObject.AddComponent<AudioSource>();
            Apply();
            music.loop = true;
            music.clip = ambience ? ambience : Compose();
            click = Tone(792, false);
            foreach (var m in machines) tones.Add(m.definition.id, Tone(m.definition.chimeHz, true));
            music.Play();
        }

        public void Apply()
        {
            music.volume = settings.master * settings.music;
            fx.volume = settings.master * settings.effects;
        }

        public void Cue(MachineDefinition machine = null)
        {
            fx.pitch = 1;
            fx.PlayOneShot(machine ? tones[machine.id] : click);
            if (settings.haptics) Haptics.Play(machine != null);
        }

        public void Effect(AudioClip clip, float gain, float pitch = 1)
        {
            fx.pitch = pitch;
            fx.PlayOneShot(clip, Mathf.Clamp01(gain));
        }

        public void Pulse(float strength)
        {
            if (settings.haptics && strength > 0) Haptics.Play(true, Mathf.Clamp01(strength));
        }

        static AudioClip Clip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip Tone(int frequency, bool chord)
        {
            var data = new float[chord ? Rate / 3 : Rate / 12];
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                float a = 2 * PI * frequency * t;
                float note = Sin(a) + (chord ? .43f * Sin(a * 1.5f) + .29f * Sin(a * 2) : 0);
                data[i] = .24f * note * Min(1, t * 200) * Exp((chord ? -17 : -60) * t);
            }
            return Clip("Chime", data);
        }

        static AudioClip Compose()
        {
            // Four original two-bar arpeggios, with a quiet syncopated bass.
            int[] bass = { 110, 87, 131, 98 };
            float[] notes = { 2, 3, 4, 4.75f, 3, 4, 6, 4 };
            const int step = Rate / 4;
            var data = new float[step * 64];
            for (int i = 0; i < data.Length; i++)
            {
                int n = i / step;
                float t = (float)(i % step) / Rate;
                float f = 2 * PI * bass[n / 16];
                float key = f * notes[(n + (n / 8 % 2) * 3) % 8] * t;
                float padT = (float)(i % (step * 4)) / Rate;
                data[i] = .12f * Sin(f * padT) * Sin(PI * padT) * Exp(-1.6f * padT)
                    + .095f * (Sin(key) + .23f * Sin(2 * key)) * Sin(4 * PI * t) * Exp(-8 * t);
            }
            return Clip("After hours", data);
        }

        void OnDestroy()
        {
            if (music) Destroy(music.clip);
            if (click) Destroy(click);
            foreach (var clip in tones.Values) Destroy(clip);
        }
    }
}
