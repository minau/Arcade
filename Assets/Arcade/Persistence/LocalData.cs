using System;
using UnityEngine;

namespace Arcade.Persistence
{
    public static class LocalData
    {
        public static T Load<T>(string key) where T : class, new()
        {
            var data = new T();
            if (PlayerPrefs.HasKey(key))
            {
                try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(key), data); }
                catch (ArgumentException) { return new T(); }
            }
            return data;
        }

        public static void Save<T>(string key, T data)
        {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }
    }
}
