using Arcade.Core;
using Arcade.Persistence;
using Arcade.Room;
using Arcade.Sound;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.SausageSlide
{
    public sealed class SlideAudio
    {
        const int Rate = 22050;
        readonly ArcadeAudio bus;
        readonly AudioClip[] calls = new AudioClip[9];
        readonly AudioSource wind, runners, drums;
        readonly float effects, music;
        public SlideAudio(ArcadeAudio audio)
        {
            bus = audio;
            var prefs = Preferences.Load();
            effects = prefs.master * prefs.effects;
            music = prefs.master * prefs.music;
            var beat = new float[Rate * 8];
            bus.Initialize(prefs, System.Array.Empty<ArcadeMachine>(), Song(beat));
            drums = Loop(Clip("Bells",beat));
            wind = Loop(Noise(false));
            runners = Loop(Noise(true));
            for (int i = 0; i < calls.Length; i++) calls[i] = Call(i);
        }

        AudioSource Loop(AudioClip clip)
        {
            var source = bus.gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = 0;
            source.Play();
            return source;
        }

        static AudioClip Clip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name,samples.Length,1,Rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        static AudioClip Song(float[] beat)
        {
            int[] bass = { 147,110,123,98,147,110,98,110 };
            int[] notes = { 74,78,81,78, 76,73,69,76, 71,74,78,83, 79,78,74,71,
                74,81,86,81, 85,81,76,73, 79,78,76,71, 73,69,71,73 };
            var data = new float[beat.Length];
            for (int i = 0; i < data.Length; i++)
            {
                int n = i * 4 / Rate;
                float t = i/(float)Rate - n*.25f;
                float b = t + (n%2) * .25f;
                float key = 2*PI*440*Pow(2,(notes[n]-69)/12f)*t;
                float low = 2*PI*bass[n/4]*b;
                data[i] = .14f * (Sin(key) + .27f*Sin(2.01f*key)) * Exp(-16*t)*Min(1,t*245)
                    + .16f * (Sin(low)+.21f*Sin(2*low)) * Exp(-9*b)*Min(1,b*135);
                beat[i] = .16f * Sin(2*PI*(91-89*b)*b)*Exp(-18*b) +
                    .052f * (Sin(key*4)+Sin(key*5.87f)) * Exp(-43*t);
            }
            return Clip("Moka on the slopes",data);
        }

        static AudioClip Noise(bool slide)
        {
            var samples = new float[Rate*2];
            var rng = new System.Random(slide ? 2 : 1);
            float a = 0, b = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float n = (float)rng.NextDouble() * 2 - 1;
                a = Lerp(a,n,slide ? .34f : .039f);
                b = Lerp(b,a,.009f);
                samples[i] = (a-b) * (slide ? .38f : .87f) * (.83f + .17f * Sin(i*.011f));
            }
            return Clip(slide ? "Carve" : "Powder wind",samples);
        }

        static AudioClip Call(int id)
        {
            var data = new float[Rate / 2];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i/(float)Rate;
                float pitch = id switch
                {
                    0 => 320 + 1050*t, 1 or 2 => 178 - 180*t, 4 => 784,
                    5 => 107 + 31*Sin(77*t), 6 => 375 - t*480 + 35*Sin(40*t),
                    7 => 523 + 132*Floor(t*9), 8 => 745 + 660*t, _ => 660 + 320*t
                };
                float a = 2*PI*pitch*t;
                float u = id == 7 ? Repeat(t,1f/9) : t;
                float body = Sin(a) + .32f*Sin(2*a) + .24f*Sin(3*a);
                data[i] = .24f*body*Min(1,u*190)*Exp(-(id==0 || id==6 ? 9 : 17)*u)*Clamp01((.5f-t)*18);
            }
            return Clip("Slide " + id,data);
        }

        public void Update(SlideRun game, bool active)
        {
            float pace = active ? game.Speed/32 : 0;
            wind.volume = effects * pace * .46f;
            wind.pitch = .68f + pace*.64f;
            runners.volume = active && !game.Airborne ? effects * (.12f + game.Slip*.63f) : 0;
            runners.pitch = game.Icy ? 1.86f : .58f + pace * .71f;
            drums.volume = music * pace;
        }

        public void Cue(SlideEvent action, int combo)
        {
            bus.Effect(calls[(int)action], .8f, 1 + .044f * Min(7,combo));
            if (action is SlideEvent.Jump or SlideEvent.Land or SlideEvent.SoftLand or SlideEvent.Crash or SlideEvent.Scrape)
                bus.Pulse(action == SlideEvent.Land ? .42f : .23f);
        }

        public void Treat(int collected, bool complete)
        {
            bus.Effect(calls[8],complete ? .82f : .52f,1 + .091f * (collected - 1) + (complete ? .22f : 0));
            if (complete) bus.Pulse(.17f);
        }

        public void Record() => bus.Effect(calls[7],.78f);
        public void Click() => bus.Cue();
        public void Dispose()
        {
            Object.Destroy(wind.clip);
            Object.Destroy(runners.clip);
            Object.Destroy(drums.clip);
            foreach (var clip in calls) Object.Destroy(clip);
        }
    }
}
