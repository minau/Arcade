using System;
using UnityEngine;

namespace Arcade.Persistence
{
    [Serializable]
    public sealed class Preferences
    {
        public float master = .78f;
        public float music = .42f;
        public float effects = .8f;
        public bool haptics = true;
        const string Key = "arcade.preferences.v0";

        public static Preferences Load(string key = Key)
        {
            var settings = LocalData.Load<Preferences>(key);
            settings.Clamp();
            return settings;
        }

        public void Save(string key = Key)
        {
            Clamp();
            LocalData.Save(key, this);
        }

        void Clamp()
        {
            master = Mathf.Clamp01(master);
            music = Mathf.Clamp01(music);
            effects = Mathf.Clamp01(effects);
        }
    }
}
