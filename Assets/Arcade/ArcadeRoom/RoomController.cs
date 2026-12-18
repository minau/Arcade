using Arcade.Controls;
using Arcade.Core;
using Arcade.Persistence;
using Arcade.Sound;
using Arcade.UI;
using Arcade.View;
using UnityEngine;

namespace Arcade.Room
{
    public sealed class RoomController : MonoBehaviour
    {
        public RoomCamera view;
        readonly RoomNavigation navigation = new();
        ArcadeMachine selected;
        ArcadeAudio sound;
        RoomHud hud;
        Preferences preferences;
        Camera lens;

        void Awake()
        {
            Application.targetFrameRate = 60;
#if UNITY_IOS || UNITY_ANDROID
            Screen.orientation = ScreenOrientation.Portrait;
#endif
            lens = view.GetComponent<Camera>();
            view.Initialize(lens);
            var machines = FindObjectsByType<ArcadeMachine>();
            foreach (var machine in machines) navigation.Register(machine.definition.id);

            preferences = Preferences.Load();
            sound = GetComponent<ArcadeAudio>();
            sound.Initialize(preferences, machines);
            hud = GetComponent<RoomHud>();
            hud.Build(preferences, Back, OpenSettings, sound.Apply, Launch);
            var input = GetComponent<RoomInput>();
            input.Tap += SelectAt;
            input.Navigate += (delta, ratio) =>
            {
                if (!navigation.SettingsOpen && !selected) view.Navigate(delta, ratio);
            };
            input.Back += Back;
        }

        public void SelectAt(Vector2 point)
        {
            if (hud.ReadingRules) return;
            if (!Physics.Raycast(lens.ScreenPointToRay(point), out RaycastHit hit)) return;
            var machine = hit.collider.GetComponentInParent<ArcadeMachine>();
            if (!machine || !navigation.Select(machine.definition.id)) return;
            if (selected) selected.SetSelected(false);
            selected = machine;
            selected.SetSelected(true);
            hud.ShowMachine(machine.definition);
            sound.Cue(machine.definition);
            view.Frame(machine);
        }

        void Launch()
        {
            if (!selected || !selected.definition.available || navigation.SettingsOpen) return;
            sound.Cue();
            SceneTransition.Load(selected.definition.gameScene);
        }

        public void OpenSettings()
        {
            navigation.OpenSettings();
            hud.ShowSettings(true);
            sound.Cue();
        }

        public void Back()
        {
            sound.Cue();
            if (hud.CloseRules()) return;
            bool wasSettings = navigation.SettingsOpen;
            navigation.Back();
            if (wasSettings)
            {
                preferences.Save();
                hud.ShowSettings(false);
                return;
            }
            if (selected) selected.SetSelected(false);
            selected = null;
            hud.ShowMachine(null);
            view.Frame(null);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) preferences?.Save();
        }

        void OnApplicationQuit() => preferences?.Save();
    }
}
