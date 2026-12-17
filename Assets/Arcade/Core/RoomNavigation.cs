using System;
using System.Collections.Generic;

namespace Arcade.Core
{
    public sealed class RoomNavigation
    {
        readonly HashSet<string> ids = new();
        public string Selected { get; private set; }
        public bool SettingsOpen { get; private set; }

        public void Register(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                throw new ArgumentException("Missing or duplicate machine ID", nameof(id));
        }

        public bool Select(string id)
        {
            if (SettingsOpen || Selected == id || !ids.Contains(id)) return false;
            Selected = id;
            return true;
        }

        public void OpenSettings() => SettingsOpen = true;

        public void Back()
        {
            if (SettingsOpen) SettingsOpen = false;
            else Selected = null;
        }
    }
}
